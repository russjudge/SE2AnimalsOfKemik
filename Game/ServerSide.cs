using Keen.Game2.Simulation.GameSystems.ProjectileSystems;
using Keen.VRage.Core.Game.Components;
using Keen.Game2.Simulation.WorldObjects.Characters;
using Keen.Game2.Simulation.WorldObjects.Characters.Damage;
using Keen.Game2.Simulation.WorldObjects.Tools;
using Keen.Game2.Simulation.WorldObjects.Tools.ToolDamage;
using Keen.Game2.Simulation.WorldObjects.Tools.Voxels.TerrainBrushes;
using Keen.Game2.Simulation.GameSystems.Ownership;
using Keen.Game2.Simulation.GameSystems.Relations;
using Keen.Game2.Simulation.WorldObjects.CubeGrids;
using Keen.Game2.Simulation.WorldObjects.CubeGrids.Physicss;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Components;
using Keen.VRage.Library.Definitions;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Library.Utils;
using Keen.VRage.Core.Game.GameSystems.Queries;
using Keen.VRage.DCS.Accessors;
using Keen.VRage.Library.Memory;
using Keen.VRage.Physics;
using Keen.VRage.Physics.Character;
using Keen.VRage.Physics.Queries;
using Keen.VRage.Physics.Data;
using Keen.VRage.Voxels.Components;
using Keen.VRage.Voxels.Storage;
using Keen.VRage.Voxels.Storage.Operations;
using Keen.VRage.Voxels.Storage.Planet;
using SE2Core;

namespace SE2AnimalsOfKemik.Game;

/// <summary>Runs the animals on the server's own tick and gives them ground, people and the means to bite.</summary>
internal sealed class ServerSide : ISurroundings
{
    private static readonly Guid WeaponDamage = new("19b07230-a7eb-400d-aa70-1a4eea2428e5");

    private static ServerSide? _current;

    private readonly Session _session;
    private readonly Zoo _zoo;
    private readonly PlanetTrackerSessionComponent? _planets;
    private readonly IRelations? _relations;
    private readonly DamageSourceDefinition _harm = null!;
    private readonly Dictionary<Entity, Person> _known = new();
    private readonly Dictionary<Entity, double> _grounded = new();
    private List<Person> _people = new();
    private VoxelPlanetComponent? _planet;
    private WorldTransform _planetAt;
    private Entity? _player;
    private bool _kemik, _wasNear, _stopped, _digFailed;
    private int _tick, _errors, _viewTick, _dug;
    private PlayerView? _view;
    private double _cost, _worst;
    private Vector3D _lastSeat;
    private readonly Bodies _saddle;
    private readonly Woods _woods;
    private readonly Holes _holes;
    private readonly IPhysics? _physics;
    private bool _carried, _restored;
    private int _keepTick, _keepMark, _questMark;
    private readonly Mission _mission;
    private readonly Contract _contract;
    private bool _questRestored;

    private ServerSide(Session server)
    {
        _session = server;
        _saddle = new Bodies(server);
        _woods = new Woods(server);
        _holes = new Holes(at => Ground(at, out var p) ? p : at);
        _physics = server.Get<IPhysics>();
        _zoo = new Zoo(this, Environment.TickCount, Log.Write);
        _mission = new Mission(server, this);
        _contract = new Contract(_mission, Log.Write);
        _zoo.AimElsewhere = view => Hooks.Quest.On ? _contract.Aim(view) : null;
        _zoo.UseElsewhere = id => Hooks.Quest.Run(() => _contract.Use(id));
        _relations = server.SessionComponents.Components.OfType<IRelations>().FirstOrDefault();
        _planets = server.SessionComponents.Components.OfType<PlanetTrackerSessionComponent>().FirstOrDefault();
        if (!Singleton<DefinitionManager>.Instance.TryGetDefinition(WeaponDamage, out _harm!))
            Log.Write("The game's damage kind 'Weapon' is gone: animals can't hurt anyone.");
        Log.Write($"World running, planets {(_planets == null ? "NOT tracked: no animals" : "tracked")}.");
    }

    public static void Tick(Session server)
    {
        if (_current == null || !ReferenceEquals(_current._session, server))
        {
            Leave();
            _current = new ServerSide(server);
        }
        _current.Step();
    }

    public static void Leave()
    {
        if (_current == null)
            return;
        _current._saddle.Close();
        _current._holes.Leave();
        if (_current._probing)
        {
            _current._probing = false;
            try { _current._probe.Dispose(); } catch (Exception) { /* the world is going anyway */ }
        }
        _current = null;
        Board.Clear();
    }

    /// <summary>The person a character of the game is to the animals (server thread).</summary>
    public static Person? Who(Entity? body) => body != null && _current != null && _current._known.TryGetValue(body, out var p) ? p : null;

    /// <summary>The character who holds a gun, or the ship a gun is on.</summary>
    public static Entity Holder(Entity weapon) => weapon.TryGet<ToolComponent>()?.Holder ?? weapon.GetTopLevelParent() ?? weapon;

    private void Step()
    {
        if (_stopped || _planets == null)
        {
            Board.Live = false;
            return;
        }
        try
        {
            _tick++;
            _saddle.Sweep(); // once, wherever the player is
            if (_tick % 30 == 1)
                FindPlanet();
            // On the death screen the client has nobody to look from for a while. The animals stay where they are.
            if (Board.Player is { } seen)
                (_view, _viewTick) = (seen, _tick);
            else if (_tick - _viewTick > 20 * 60)
                _view = null;
            Hooks.Quest.Run(Quest);
            if (_planet == null || !_kemik || _view is not { } view)
            {
                _restored = false; // what is written down comes back when the player is back
                if (_zoo.Beasts.Count + _zoo.Things.Count > 0)
                {
                    _zoo.Clear();
                    Board.Things = _zoo.Snapshot();
                    _saddle.Close();
                }
                Board.Shots.Clear();
                Board.Gunfire.Clear();
                Board.Blasts.Clear();
                Board.Orders.Clear();
                Board.Throws.Clear();
                Board.Live = false;
                return;
            }
            Board.Live = true;
            LookAround(view);
            if (_tick % 60 == 7)
                LookForYards(view.At);
            Hooks.Rocks.Run(() => _woods.Tick(view.At));
            _holes.Tick(_planet, PlanetCentre, view.At);
            _zoo.Tuning = Tuning.Current;
            if (_tick % 30 == 2 && Ground(view.At, out var g))
            {
                bool near = Vector3D.Distance(view.At, g) < Tuning.Current.MaxAltitude;
                if (near != _wasNear)
                    Log.Write(near ? "Near the ground of Kemik." : "Away from the ground of Kemik.");
                _wasNear = near;
            }
            if (_tick % 6 == 0)
                UseTool(view);
            // What the saved game wrote down is put back once the animals run; from then on what is there is written
            // down every two seconds, to be in the next saved game.
            if (!_restored)
            {
                _restored = true;
                _keepTick = _tick;
                if (_saddle.Kept.Split('#')[0] is { Length: > 0 } kept)
                    _zoo.Restore(kept);
            }
            else if (_tick - _keepTick >= 120 || _zoo.KeepMark != _keepMark)
            {
                (_keepTick, _keepMark) = (_tick, _zoo.KeepMark);
                WriteDown(view);
            }
            long start = System.Diagnostics.Stopwatch.GetTimestamp();
            _zoo.NoSeats = !_saddle.Works;
            _zoo.Step(_people, view, _wasNear);
            double ms = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            (_cost, _worst) = (_cost + ms, Math.Max(_worst, ms));
            if (_tick % 1800 == 0)
            {
                if (_zoo.Beasts.Count > 0)
                    Log.Write($"{_zoo.Beasts.Count} animals ({string.Join(", ", _zoo.Beasts.GroupBy(b => b.Kind).Select(k => $"{k.Count()} {k.Key}"))}); they take {_cost / 1800:0.000} ms of each tick, {_worst:0.00} ms at most.");
                _cost = _worst = 0;
            }
            Board.Things = _zoo.Snapshot();
            Carry();
        }
        catch (Exception e)
        {
            // The feature would be switched off after a few errors; the animals stop instead, and the game goes on.
            Log.Write($"Animals stumbled: {e}");
            if (++_errors >= 10)
            {
                _stopped = true;
                _zoo.Clear();
                Board.Clear();
                _saddle.Close();
                Log.Write("Too many errors: no animals until the world is loaded again.");
            }
        }
    }

    /// <summary>Kemik is the planet at hand.</summary>
    public bool OnKemik => _planet != null && _kemik;

    /// <summary>The contract: it goes on wherever the player is (it is accepted at a station, its stations are on
    /// Kemik). What it has come to is written down with the animals' line, after a '#'.</summary>
    private void Quest()
    {
        _mission.Tick(_view);
        if (!_questRestored)
        {
            _questRestored = true;
            if (_saddle.Kept.Split('#') is { Length: > 1 } bits && bits[1].Length > 0)
                _contract.Restore(bits[1]);
            _questMark = _contract.Mark;
        }
        while (Board.Deeds.TryDequeue(out var deed))
            if (_view == null)
                continue;
            else if (deed == Ask.DeskHere)
                _mission.DeskHere(_view);
            else
                _contract.Order(deed, _view);
        while (Board.SideOrders.TryDequeue(out var asked))
            if (_view != null)
                _contract.Side(asked, _view);
        _contract.Step(_view, Zoo.Dt);
        // (The rooms of the contract's stations that animals are kept in.)
        _zoo.Enclose(_contract.Pens);
        if (_contract.Props.Count != Board.Props.Count || _contract.Props.Count > 0)
            Board.Props = _contract.Props.ToArray();
        if ((_contract.Mark != _questMark || _saddle.Fallen) && _view != null)
        {
            _questMark = _contract.Mark;
            WriteDown(_view);
        }
    }

    /// <summary>What a saved game is to bring back: the animals' line (as it was last written while the player is
    /// away from Kemik: they are not there then) and the contract's.</summary>
    private void WriteDown(PlayerView view)
    {
        string was = _saddle.Kept, zoo = _restored && OnKemik ? _zoo.Keep() : was.Split('#')[0];
        string quest = Hooks.Quest.On ? _contract.Keep() : was.Contains('#') ? was[(was.IndexOf('#') + 1)..] : "";
        var up = _planet != null ? Vector3D.Normalize(view.At - PlanetCentre) : Vector3D.Up;
        // (Away from any ground the box is 2 km off: it is not seen, and touches nothing.)
        _saddle.Keep(quest == "" ? zoo : zoo + "#" + quest, _planet != null && Ground(view.At, out var under) ? under : view.At - up * 2000, up);
    }

    private void FindPlanet()
    {
        VoxelPlanetComponent? found = null;
        if ((Board.Player ?? _view) is { } view)
            if (_planets!.TryGetClosestPlanet(view.At) is { } closest && closest.Distance < closest.Planet.Component.MaxAltimeterRadius + 2000)
                found = closest.Planet.Component;
        bool kemik = found != null && (Tuning.Current.AnyPlanet || (found.Name ?? "").Contains("Kemik", StringComparison.OrdinalIgnoreCase));
        if (ReferenceEquals(found, _planet) && found != null)
        {
            _planetAt = found.Data.GetWorldTransform();
            if (kemik != _kemik)
                Log.Write(kemik ? "Animals may live here now (tuning)." : "No animals here any more (tuning).");
            _kemik = kemik;
            return;
        }
        if (_zoo.Beasts.Count + _zoo.Things.Count > 0)
        {
            _zoo.Clear();
            Board.Things = _zoo.Snapshot();
            _saddle.Close();
        }
        _planet = found;
        _kemik = kemik;
        _wasNear = false;
        if (found == null)
            return;
        _planetAt = found.Data.GetWorldTransform();
        Log.Write($"Planet '{found.Name}' ({found.Generator.Guid}): {(_kemik ? "Kemik" : "no animals here (set \"AnyPlanet\": true in tuning.json to test elsewhere)")}.");
    }

    // ------------------------------------------------------------------ people

    private void LookAround(PlayerView view)
    {
        if (_player?.CompositionData == null || Vector3D.Distance(_player.Data.GetWorldTransform().Position, view.At) > 60)
            _player = null;
        if (_tick % 20 == 0 || _player == null && _tick % 5 == 0)
        {
            var here = new HashSet<Entity>();
            Entity? nearest = null;
            double best = 6;
            foreach (var e in _session.GetEntitiesOfType<CharacterComponent>())
            {
                var at = e.Data.GetWorldTransform().Position;
                double d = Vector3D.Distance(at, view.At);
                if (d > 600)
                    continue;
                here.Add(e);
                if (!_known.ContainsKey(e))
                    _known[e] = new Person { Body = e, Feet = at };
                if (d < best && Living(e))
                    (nearest, best) = (e, d);
            }
            foreach (var gone in _known.Keys.Where(k => !here.Contains(k)).ToList())
            {
                _known.Remove(gone);
                _grounded.Remove(gone);
            }
            if (nearest != null && !ReferenceEquals(nearest, _player) && (_player == null || IsNewBody(best, view)))
                _player = nearest;
        }
        var people = new List<Person>(_known.Count + 1);
        var mine = _player?.CompositionData == null ? null : _player.TryGet<OwnershipComponent>();
        foreach (var (e, p) in _known)
        {
            if (e.CompositionData == null)
                continue;
            var pose = e.Data.GetWorldTransform();
            var up = Vector3D.Normalize(pose.Position - _planetAt.Position);
            var moved = (pose.Position - p.Feet) * 60;
            p.Velocity = moved.Length() > 400 ? new Vector3D(0, 0, 0) : p.Velocity + (moved - p.Velocity) * .2;
            p.Feet = pose.Position;
            p.Middle = BoundingBoxData.TryGetWorldAABB(e.Data) is { } box ? box.Center : p.Feet + up * .9;
            p.Eyes = p.Feet + up * 1.6;
            p.Alive = Living(e);
            p.IsPlayer = ReferenceEquals(e, _player);
            p.Hostile = !p.IsPlayer && _relations != null && mine != null && e.TryGet<OwnershipComponent>() is { } theirs && _relations.GetRelationFromOwners(mine.Owner, theirs.Owner) == RelationState.Hostile;
            if (e.Data.TryGet<CharacterPhysicsState>(out var state) && state.Supported)
                _grounded[e] = _tick;
            p.OnFoot = _grounded.TryGetValue(e, out double when) && _tick - when < 120;
            if (p.IsPlayer)
            {
                p.Look = view.Look;
                p.OnFoot &= view.OnFoot && !_carried;
            }
            // Steps are heard through the ground; the faster, the further.
            double speed = (p.Velocity - up * Vector3D.Dot(p.Velocity, up)).Length();
            p.Noise = !p.OnFoot || _tick - when > 10 ? 0 : speed > 5.5 ? 45 : speed > 1.5 ? 25 : 0;
            people.Add(p);
        }
        // Without a body of their own (in a vehicle, or respawning) the player is still somewhere.
        if (_player == null || !_known.ContainsKey(_player))
            people.Add(new Person { Body = this, Feet = view.At, Middle = view.At, Eyes = view.Eyes, Look = view.Look, IsPlayer = true, Alive = true, OnFoot = false });
        _people = people;
    }

    private static bool Living(Entity e) => e.TryGet<CharacterLifeComponent>()?.IsAlive != false;

    /// <summary>The player respawned near their old body: somebody living stands exactly where the player is, and the old body doesn't.</summary>
    private bool IsNewBody(double distance, PlayerView view)
    {
        double old = Vector3D.Distance(_player!.Data.GetWorldTransform().Position, view.At);
        return view.OnFoot && (distance < 2 && old > distance + 3 || distance < .5 && !Living(_player));
    }

    /// <summary>Welder, grinder and drill reach the animals too, though these have no body the game's tools could find.</summary>
    private void UseTool(PlayerView view)
    {
        if (_player?.CompositionData == null || !view.OnFoot || _zoo.Beasts.Count == 0 || _player.TryGet<ToolsComponent>()?.CurrentTool is not { } tool)
            return;
        if (tool.TryGet<ToolComponent>() is { IsActive: true } && tool.TryGet<ToolDamageComponent>() != null)
            Board.Shots.Enqueue(new Shot(view.Eyes, view.Look, 3.5, 6, Who(_player)));
    }

    /// <summary>A mount carries the player, a Vorathorn holds them: the player's body is pushed to where it has to be.</summary>
    private void Carry()
    {
        var seat = Board.Seat;
        _saddle.Tick(_player, Board.Solids);
        if (seat != null && _saddle.Works)
        {
            _carried = _saddle.Carries; // the seat carries the rider
            return;
        }
        Vector3D? want = seat?.Item1 ?? Board.Drag?.Item1;
        if (want is not { } to || _player?.CompositionData == null || !Living(_player) || !_player.Data.Has<RigidBodyData>())
        {
            _carried = false;
            return;
        }
        var at = _player.Data.GetWorldTransform().Position;
        var moves = _carried && seat != null ? (to - _lastSeat) * 60 : new Vector3D(0, 0, 0);
        var pull = (to - at) * 12;
        if (pull.Length() > 60)
            pull *= 60 / pull.Length();
        ref var body = ref _player.Data.GetWritePtr<RigidBodyData>();
        body.LinearVelocity = (Vector3)(moves + pull);
        (_lastSeat, _carried) = (to, true);
    }

    // ------------------------------------------------------------------ what the animals ask for

    public Vector3D PlanetCentre => _planetAt.Position;

    public bool Ground(Vector3D at, out Vector3D point)
    {
        point = at;
        if (_planet?.Entity.CompositionData == null)
            return false;
        var local = (Vector3)WorldTransform.TransformInv(at, _planetAt);
        if (!_planet.QuerySurfacePosition(local, out SampledPlanetPosition p))
            return false;
        point = WorldTransform.Transform((Vector3D)p.SurfacePosition, in _planetAt);
        // Where rock was raised for a station the ground is as high as that rock.
        if (_contract != null)
            point = _contract.Lift(point);
        return true;
    }

    private StorageData _probe;
    private bool _probing;

    /// <summary>Is there rock at that place now (the rock itself is asked, not the planet's plan of it)?</summary>
    private bool RockAt(Vector3D at)
    {
        if (!_probing)
            (_probe, _probing) = (new StorageData(Vector3I.One, StorageDataTypeFlags.Content, true, "KemikRise"), true);
        var voxel = _planet!.WorldToStoragePosition(at);
        _planet.ReadRange(ref _probe, StorageDataTypeFlags.Content, 0, voxel, voxel);
        return _probe.Content(0) > VoxelDataConstants.ISO_LEVEL;
    }

    /// <summary>A place to ask the rock at, under the rise's top that far along its right and its forward: one whose
    /// own point in the planet's grid (the rock is kept at whole steps of that grid, which lies askew to "up") is
    /// between half a metre and a metre and a half under the top - air before (the top is two metres above all the
    /// ground under it), rock after.</summary>
    private Vector3D? ProbePlace(Mesa mesa, double right, double forward)
    {
        Vector3D up = mesa.Up, r = mesa.Right, f = mesa.Forward;
        for (double deep = .5; deep <= 4.5; deep += .25)
        {
            var at = mesa.Top + r * right + f * forward - up * deep;
            var corner = _planet!.StorageToWorldPosition(_planet.WorldToStoragePosition(at)) - mesa.Top;
            if (-Vector3D.Dot(corner, up) is > .5 and < 1.5 && Math.Abs(Vector3D.Dot(corner, r)) < mesa.HalfX - 1 && Math.Abs(Vector3D.Dot(corner, f)) < mesa.HalfZ - 1)
                return at;
        }
        return null;
    }

    private sealed class Shaping(Mesa mesa, List<(Vector3D Middle, Vector3D Half)> boxes, Keen.VRage.Voxels.Definitions.VoxelMaterialDefinition rock)
    {
        public readonly Mesa Mesa = mesa;
        public readonly List<(Vector3D Middle, Vector3D Half)> Boxes = boxes;
        public readonly Keen.VRage.Voxels.Definitions.VoxelMaterialDefinition Rock = rock;
        public Vector3D? Mid, Rim;
        public bool Before;
        public int Done, Ticks;
        public double Ms, Slowest;
    }
    private Shaping? _shaping;

    /// <summary>Raises rock into that shape, box on box of the rock the ground is of there - as many boxes with every
    /// asking as fit into a few milliseconds - and at the end looks whether the rock is there. 0: still at it. 1: it
    /// is there. -1: it is not (no station should count on it).</summary>
    public int Shape(Mesa mesa)
    {
        if (!Hooks.Terrain.On || _planet?.Entity.CompositionData == null)
            return -1;
        var job = _shaping;
        try
        {
            if (job == null || !ReferenceEquals(job.Mesa, mesa))
            {
                var local = (Vector3)WorldTransform.TransformInv(mesa.Top, _planetAt);
                if (!_planet.QuerySurfacePosition(local, out SampledPlanetPosition p) || _planet.QueryVoxelMaterial(in p) is not { } rock)
                {
                    Log.Write("No rock can be raised for the station: the ground there does not say what it is made of.");
                    return -1;
                }
                job = _shaping = new Shaping(mesa, mesa.Boxes().ToList(), rock);
                (job.Mid, job.Rim) = (ProbePlace(mesa, 0, 0), ProbePlace(mesa, mesa.HalfX - 3, mesa.HalfZ - 3));
                job.Before = job.Mid is { } m && RockAt(m);
            }
            var shaper = _planet.Entity.Get<VoxelOperationsComponent>();
            var facing = Rig.Facing(mesa.Forward, mesa.Up);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            job.Ticks++;
            while (job.Done < job.Boxes.Count && watch.Elapsed.TotalMilliseconds < 4)
            {
                double began = watch.Elapsed.TotalMilliseconds;
                var (middle, half) = job.Boxes[job.Done];
                var fill = new OperationFill(job.Rock);
                var where = new WorldTransform(middle, facing);
                shaper.ApplyVoxelOperator(ref fill, new ShapeBox((Vector3)half), in where);
                job.Done++;
                job.Slowest = Math.Max(job.Slowest, watch.Elapsed.TotalMilliseconds - began);
            }
            job.Ms += watch.Elapsed.TotalMilliseconds;
            if (job.Done < job.Boxes.Count)
                return 0;
            _shaping = null;
            // (Where no place to ask at was found, the boxes are taken at their word.)
            bool there = (job.Mid is not { } mid || RockAt(mid)) && (job.Rim is not { } rim || RockAt(rim));
            Log.Write($"Rock raised for a station: a flat top of {mesa.HalfX * 2:0} m by {mesa.HalfZ * 2:0} m, its sides falling {mesa.Steps * mesa.Rise:0.0} m over {mesa.Steps * mesa.Run:0} m - {job.Done} boxes of \"{job.Rock.DebugName}\" in {job.Ticks} ticks, {job.Ms:0} ms in all, the slowest box {job.Slowest:0.0} ms; the planet's voxels are {_planet.VoxelSize:0.##} m. "
                + (there ? $"The rock is there{(job.Mid == null || job.Rim == null ? " (as far as could be asked)" : "")}{(job.Before ? " - it was before, too: this place was raised already" : "")}."
                         : "But the rock is NOT there when asked (the game may not let rock be changed here): the station is put on the ground as it was."));
            return there ? 1 : -1;
        }
        catch (Exception e)
        {
            _shaping = null;
            int done = job?.Done ?? 0;
            Log.Write($"Rock can't be raised for the station ({e.GetType().Name}: {e.Message}) after {done} boxes{(done > 0 ? ": its top is there at least in part, so the station is put on it" : "")}.");
            // (The top's tiles are the first boxes: with any of them in, the station must not be put under them.)
            return done > 0 ? 1 : -1;
        }
    }

    public double Pit(Vector3D surface) => _holes.Depth(surface);

    public bool Items => Gear.Real;
    public bool Holding => Hooks.Items.Run(() => Gear.Holding(_player), false);
    public bool Holds(string item) => Hooks.Items.Run(() => Gear.Holds(_player, item), false);
    public bool Give(string item) => Gear.Give(_player, item);

    /// <summary>Where these are not items of the game, the things are free as they were.</summary>
    public bool Take(string item) => !Gear.Real || Gear.Take(_player, item);

    public (double Far, Vector3 Normal)? Solid(Vector3D from, Vector3D way, double length)
    {
        (double Far, Vector3 Normal)? best = null;
        if (_physics != null)
        {
            // What the game's physics has there: the ground with its holes, grids, and rocks and trees near a moving body.
            var start = from;
            double gone = 0;
            for (int i = 0; i < 8 && length - gone > .05; i++)
            {
                using Buffer<SweepQueryHit, Inline4<SweepQueryHit>> hits = default;
                var ray = new RayCastArgs(in start, (Vector3)way * (float)(length - gone));
                _physics.CastRay(hits, in ray, CollisionPreset.Closest);
                if (hits.Count == 0)
                    break;
                var hit = hits[0];
                double far = Vector3D.Distance(hit.Position, start);
                if (!Ours(in hit))
                {
                    best = (gone + far, hit.Normal);
                    break;
                }
                // A Windmare's own box, or a person: on from behind it.
                gone += far + .6;
                start = from + way * gone;
            }
        }
        // Rocks and trees further off are not in the physics: the list of them is.
        (double, Vector3)? rock = null;
        // (Only the near ones: a long line through the list costs too much.)
        double within = Math.Min(best?.Far ?? length, 32);
        Hooks.Rocks.Run(() => rock = _woods.Cast(from, (Vector3)way, within));
        return rock ?? best;
    }

    /// <summary>The first thing the game's physics has on a line, whatever it is - but not a person, a Windmare's
    /// box or the plugin's own terminal: how far, which way its surface faces, and whether it is something built that
    /// stands still (a block of a station) and not the ground or a ship. Null: nothing, or no physics to ask.</summary>
    public (double Far, Vector3 Normal, bool Built)? Cast(Vector3D from, Vector3D way, double length)
    {
        if (_physics == null)
            return null;
        var start = from;
        double gone = 0;
        for (int i = 0; i < 6 && length - gone > .05; i++)
        {
            using Buffer<SweepQueryHit, Inline4<SweepQueryHit>> hits = default;
            var ray = new RayCastArgs(in start, (Vector3)way * (float)(length - gone));
            _physics.CastRay(hits, in ray, CollisionPreset.Closest);
            if (hits.Count == 0)
                return null;
            var hit = hits[0];
            double far = Vector3D.Distance(hit.Position, start);
            var entity = Entity.TryGetFromDataEntity(new DEntityContext(_session.Scene, hit.Body));
            var grid = entity?.TryGet<CubeGridComponent>() ?? entity?.GetTopLevelParent()?.TryGet<CubeGridComponent>();
            // (Built: a grid that stands still - a station, a base. A ship that is parked there is in the way, no wall.)
            if (!Ours(in hit) && grid?.DisplayName.RawText != Stations.DeskName)
                return (gone + far, hit.Normal, grid?.Entity.TryGet<GridPhysicsComponent>() is { GridMotionType: BodyArgs.Motion.Static });
            gone += far + .6;
            start = from + way * gone;
        }
        return null;
    }

    private bool Ours(in SweepQueryHit hit)
    {
        if (Entity.TryGetFromDataEntity(new DEntityContext(_session.Scene, hit.Body)) is not { } e)
            return false;
        return e.TryGet<CharacterComponent>() != null || _saddle.Owns(e) || e.GetTopLevelParent() is { } top && _saddle.Owns(top);
    }

    public void Hurt(Person who, double damage, Vector3D at, Vector3 way)
    {
        if ((object?)_harm != null && who.Body is Entity { CompositionData: not null } e)
            e.TryGet<CharacterHitReceiverComponent>()?.ReceiveToolDamage((float)damage, _harm, at, way, 0, null);
    }

    /// <summary>Outside it is the air of Kemik. Sealed rooms come with the contract's bases.</summary>
    public Air AirAt(Vector3D at) => Rooms.AirAt?.Invoke(at) ?? Air.Kemik;

    private Yard[] _yards = [];
    public IReadOnlyList<Yard> Yards => _yards;

    /// <summary>What is built within half a kilometre of the player, as boxes (once a second).</summary>
    private void LookForYards(Vector3D from)
    {
        var found = new List<Yard>();
        foreach (var e in _session.GetEntitiesOfType<CubeGridComponent>())
        {
            if (e.TryGet<CubeGridComponent>() is not { } grid || grid.DisplayName.RawText is Bodies.SaddleName or Bodies.BodyName or Bodies.VesselName
                || grid.DisplayName.RawText?.StartsWith(Bodies.KeepName, StringComparison.Ordinal) == true
                || BoundingBoxData.TryGetWorldOriented(e.Data) is not { } box)
                continue;
            if (Vector3D.Distance(box.Center, from) - box.HalfExtent.Length() > 500)
                continue;
            found.Add(new Yard(box.Center, Vector3D.Transform(Vector3D.Right, box.Orientation), Vector3D.Transform(Vector3D.Up, box.Orientation),
                Vector3D.Transform(Vector3D.Backward, box.Orientation), box.HalfExtent));
        }
        if (found.Count != _yards.Length && !_saidYards)
        {
            _saidYards = true;
            Log.Write($"{found.Count} built things near the player: the animals that walk keep out of them.");
        }
        _yards = [.. found];
    }

    private bool _saidYards;

    public Vector3D? Post(Vector3D at, double within)
    {
        Vector3D? best = null;
        foreach (var e in _session.GetEntitiesOfType<CubeGridComponent>())
        {
            if (e.TryGet<GridPhysicsComponent>() is not { GridMotionType: BodyArgs.Motion.Static } || BoundingBoxData.TryGetWorldAABB(e.Data) is not { } box)
                continue;
            var near = Vector3D.Clamp(at, box.Min, box.Max);
            if (Vector3D.Distance(near, at) is var d && d < within)
                (best, within) = (near, d);
        }
        return best;
    }

    public void Dig(Vector3D at, double radius)
    {
        if (_digFailed || _planet?.Entity.CompositionData == null)
            return;
        try
        {
            var op = new OperationCutOut();
            var ball = TerrainBrushHelper.GetSphere((float)radius);
            var where = new WorldTransform(at, Quaternion.Identity);
            _planet.Entity.Get<VoxelOperationsComponent>().ApplyVoxelOperator(ref op, ball, in where);
            _holes.Dug(at, radius);
            if (_dug++ == 0)
                Log.Write($"First rock taken away: a ball of {radius:0} m.");
        }
        catch (Exception e)
        {
            _digFailed = true;
            Log.Write($"Rock can't be taken away, the Leviathan leaves no tunnel: {e.Message}");
        }
    }
}

/// <summary>Filled in by whoever knows what air a sealed room holds.</summary>
internal static class Rooms
{
    public static Func<Vector3D, Air?>? AirAt { get; set; }
}
