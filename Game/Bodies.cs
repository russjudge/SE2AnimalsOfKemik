using Keen.Game2.Simulation.GameSystems.GridPrefabs;
using Keen.Game2.Simulation.Utils;
using Keen.Game2.Simulation.WorldObjects.CubeBlocks;
using Keen.Game2.Simulation.WorldObjects.CubeBlocks.Pilotable;
using Keen.Game2.Simulation.WorldObjects.CubeGrids;
using Keen.Game2.Simulation.WorldObjects.CubeGrids.Physicss;
using Keen.Game2.Simulation.WorldObjects.Shared;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.Core.Game.Definitions;
using Keen.VRage.Core.Game.Extensions;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Components;
using Keen.VRage.DCS.ObjectBuilders;
using Keen.VRage.Library.Definitions;
using Keen.VRage.Library.Localization;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Library.Utils;
using Keen.VRage.Physics.Data;
using SE2Core;

namespace SE2AnimalsOfKemik.Game;

/// <summary>
/// What makes the Windmares near the player solid, and seats their rider. Each of them carries a grid of one block of
/// the plugin's own (Art\blockdefs.py): a box that is never drawn. On a saddled Windmare the box is a seat of the game:
/// the player gets in with the game's own key, looking at the saddle, or is put in when mounting with the plugin's key.
/// The grids are pushed along with the animals every tick. Server thread only.
/// </summary>
internal sealed class Bodies(Session server)
{
    /// <summary>The names of the grids: those left over in a save are found by them and removed.</summary>
    internal const string SaddleName = "Windmare saddle", BodyName = "Windmare body", VesselName = "Containment body";
    /// <summary>The name of one more such grid begins like this: what follows is what a saved game is to bring back
    /// (Zoo.Keep). That grid is saved with the world as every grid is, so each saved game has its own.</summary>
    internal const string KeepName = "Kemik keep ";
    private Entity? _keep;
    /// <summary>What the saved game that was loaded had written down ("" if nothing).</summary>
    public string Kept { get; private set; } = "";

    /// <summary>Writes down what a saved game is to bring back: in the name of a box that stands deep under the
    /// ground (made when first needed, under this place; renamed from then on; taken away when there is nothing).</summary>
    public void Keep(string what, Vector3D under, Vector3D up)
    {
        // (Not "Works": the Windmares' boxes failing is no reason to stop writing down the contract.)
        // (Without the hook that lets it stand, the box would fall: then nothing is kept.)
        if (!Content.Blocks || !Hooks.Anchors.On || what == Kept && !_fallen && (what == "" || Whole()))
            return;
        _fallen = false;
        try
        {
            Kept = what;
            if (what == "")
            {
                if (_keep?.CompositionData != null)
                    server.MarkEntityForClose(_keep);
                _keep = null;
                return;
            }
            var name = new LocalizableText(KeepName + what);
            // One that has come loose (an older version's box, or the game's doing) is taken away once a new one stands.
            var loose = _keep?.CompositionData != null && !Whole() ? _keep : null;
            if (loose == null && _keep?.CompositionData != null && _keep.TryGet<CubeGridComponent>() is { } grid)
            {
                grid.DisplayName = name;
                return;
            }
            if (!Singleton<DefinitionManager>.Instance.TryGetDefinition<PrefabDefinition>(Content.BodyPrefab, out var prefab))
                return;
            var block = prefab.Get();
            block.GetChildTransform() = RelativeTransform.Identity;
            var root = server.Get<IGridPrefabProvider>().GridPrefab.Get();
            root.OB<CubeGridComponent, CubeGridObjectBuilder>().DisplayName = name;
            root.OB<GridPhysicsComponent, GridPhysicsObjectBuilder>().MotionType = BodyArgs.Motion.Static;
            root.AddDirectChild(block);
            root.OB<WorldTransformComponent, WorldTransformComponentObjectBuilder>().Transform = new WorldTransform(under - up * 40, Rig.Facing((Vector3)Vector3D.Normalize(Vector3D.Cross(up, Vector3D.Cross(up.X * up.X < .5 ? Vector3D.UnitX : Vector3D.UnitY, up))), (Vector3)up));
            _keep = server.Get<IEntitySpawner>().SpawnEntity(root);
            if (loose != null)
            {
                server.MarkEntityForClose(loose);
                Log.Write("The box that carries the saved game's line had come loose: a new one stands, the old one is taken away.");
            }
            if (!_saidKeep)
            {
                _saidKeep = true;
                Log.Write("What a saved game is to bring back is written into the world (a box 40 m under the ground).");
            }
        }
        catch (Exception e)
        {
            if (_keepErrors++ < 3)
                Log.Write($"Writing down what a saved game is to bring back failed: {e.GetBaseException().Message}");
        }
    }

    private bool _saidKeep;
    private int _keepErrors;
    /// <summary>The loaded game's box was taken away: its line is written into a new one though nothing changed.</summary>
    private bool _fallen;
    /// <summary>The loaded game's box has to be made anew: written again as soon as there is a player to write it under.</summary>
    public bool Fallen => _fallen && Hooks.Anchors.On && Content.Blocks;

    /// <summary>The keep box is there and stands still.</summary>
    private bool Whole() => _keep?.CompositionData != null && _keep.TryGet<GridPhysicsComponent>() is { GridMotionType: BodyArgs.Motion.Static };
    /// <summary>Where the rider sits, from the block's middle (its "Seat" dummy, see Art\blockdefs.py): up and ahead.</summary>
    internal const double SeatHigh = .24, SeatAhead = .216;

    private sealed class One
    {
        public required Entity Grid;
        public SeatComponent? Seat;
        public CubeBlockComponent? Block;
        public bool Saddled, Vessel;
        /// <summary>For how many ticks something has held it back.</summary>
        public int Held;
        public Vector3D Last;
        public Keen.VRage.Library.Threading.Task<bool>? Seating, Leaving;
        /// <summary>Sat: the rider has been in the seat on this ride. GotUp: and left it with the game's key.</summary>
        public bool Sat, GotUp;
        public int WantIn, Waited, Closing, Astray, LeaveTicks;
    }

    private readonly Dictionary<int, One> _all = new();
    private readonly List<One> _closing = new();
    private bool _swept, _said, _saidVessel, _noVessel;
    private int _hurt;
    /// <summary>The blocks can't be made here: nothing is solid, and the rider is carried the plain way instead.</summary>
    public bool Failed { get; private set; }
    public bool Works => Content.Blocks && !Failed;
    /// <summary>The rider is in the seat of the Windmare they ride: the seat carries them.</summary>
    public bool Carries { get; private set; }

    /// <summary>The blocks of these boxes never lose health: what the game does to a block that hits something at speed
    /// (a share of its health, whatever its health is) would put the rider out and blow the box up.</summary>
    public static void Declare(Feature f) =>
        f.Prefix(typeof(Keen.Game2.Simulation.WorldObjects.CubeGrids.Damage.GridDamageReceiverComponent), "DealDamage", typeof(Bodies), nameof(Spared));

    /// <summary>The game turns a grid that stands still into a loose one when it finds no ground touching it
    /// (ConvertGridToDynamicWhenNotAnchoredComponent; it looks again when the ground near it is unloaded). The box
    /// that carries the saved game's line is deep in the rock, touching no surface: it fell to the middle of the
    /// planet, which the game reports as a crash. So the plugin's own standing grids are not looked at.</summary>
    public static void DeclareAnchor(Feature f) =>
        f.Prefix(typeof(ConvertGridToDynamicWhenNotAnchoredComponent), "RunAnchoringTest", typeof(Bodies), nameof(Anchored));

    /// <summary>False (the game's test is skipped) only for the plugin's own standing grids - not for a piece broken
    /// off one, which bears its name: that one is the game's to let fall.</summary>
    private static bool Anchored(ConvertGridToDynamicWhenNotAnchoredComponent __instance) =>
        !(__instance.Entity?.TryGet<CubeGridComponent>() is { SpawnedFromSplit: false } grid && grid.DisplayName.RawText is { } name && Stands(name));

    /// <summary>A grid of the plugin's that is to stand where it was put: the keep box, a station of the contract.</summary>
    internal static bool Stands(string name) => name.StartsWith(KeepName, StringComparison.Ordinal) || name == Stations.FirstName || name == Stations.SecondName || name == Stations.DeskName;

    /// <summary>False (the game's damage is skipped) only for the plugin's own two blocks.</summary>
    private static bool Spared(CubeBlockComponent block) => !(block?.Definition.Guid is { } kind && (kind == Content.SaddleBlock || kind == Content.BodyBlock || kind == Content.VesselBlock));

    /// <summary>One of the boxes.</summary>
    public bool Owns(Entity e)
    {
        // (A containment's box is not one of them here: it stands there like a rock, and is gone round like one.)
        foreach (var one in _all.Values)
            if (ReferenceEquals(one.Grid, e))
                return !one.Vessel;
        foreach (var one in _closing)
            if (ReferenceEquals(one.Grid, e))
                return true;
        return false;
    }

    /// <summary>Every tick, with the animals that are to be solid now.</summary>
    public void Tick(Entity? player, Solid[] solids)
    {
        if (!Works)
            return;
        try
        {
            Step(player, solids);
        }
        catch (Exception e)
        {
            Fail($"it went wrong: {e.GetBaseException().Message}");
        }
    }

    private void Step(Entity? player, Solid[] solids)
    {
        for (int i = _closing.Count - 1; i >= 0; i--)
            if (Gone(_closing[i]))
                _closing.RemoveAt(i);
        // Those that are no longer near, or that got or lost their saddle.
        List<int>? drop = null;
        foreach (var (id, one) in _all)
        {
            Solid? now = null;
            foreach (var s in solids)
                if (s.Id == id) { now = s; break; }
            if (one.Grid.CompositionData == null || now == null || now.Saddled != one.Saddled)
                (drop ??= []).Add(id);
        }
        if (drop != null)
            foreach (int id in drop)
            {
                _closing.Add(_all[id]);
                _all.Remove(id);
            }
        var t = Tuning.Current;
        int made = 0;
        bool carries = false;
        Tuple<Vector3D>? stuck = null;
        foreach (var s in solids)
        {
            Vector3D up = s.Up, ahead = s.Facing;
            // (A containment's box is where the containment is: what moves the seat about is for the Windmares.)
            var at = s.Vessel ? s.Seat : s.Seat + up * t.SeatUp + ahead * t.SeatForward + (Vector3D)Vector3.Cross(s.Facing, s.Up) * t.SeatRight;
            Vector3 front = s.Facing, top = s.Up;
            if (s.Ridden && t.RideLean > 0)
            {
                // The rider leans forward: the seat's box is tipped about the point the rider sits on, which stays.
                double lean = t.RideLean * Math.PI / 180, c = Math.Cos(lean), sn = Math.Sin(lean);
                Vector3D f = ahead * c - up * sn, u = up * c + ahead * sn;
                at += up * SeatHigh + ahead * SeatAhead - u * SeatHigh - f * SeatAhead;
                (front, top) = ((Vector3)f, (Vector3)u);
            }
            var pose = new WorldTransform(at, Rig.Facing(front, top));
            if (!_all.TryGetValue(s.Id, out var one))
            {
                // A few a tick; the one that is ridden first.
                if (made >= 2 && !s.Ridden || Spawn(s, pose) is not { } fresh)
                    continue;
                made++;
                _all[s.Id] = one = fresh;
                one.Last = at;
                continue;
            }
            if (one.Vessel)
                continue;
            var lag = Follow(one, pose, at, s.Ridden);
            // Left behind by more than its own pace explains, for a good moment: something holds it.
            if (s.Ridden && Vector3D.Dot(lag, (Vector3D)s.Facing) < -1.5)
            {
                if (++one.Held >= 5)
                    stuck = Tuple.Create(lag);
            }
            else
                one.Held = 0;
            // Caught on something the animal went through: after two seconds it gets a new box where the animal is
            // (a rider is put back into it).
            one.Astray = Vector3D.Distance(one.Grid.Data.GetWorldTransform().Position, at) > 8 ? one.Astray + 1 : 0;
            // The box is made not to take damage (its definition); should the game have hurt it all the same, it is
            // replaced: the game puts a rider out of a damaged seat.
            bool hurt = one.Block is { } block && block.Entity.CompositionData != null && (block.IsDestroyed || block.HealthIntegrity < .98f);
            if (hurt && _hurt++ < 5)
                Log.Write($"A Windmare's box was damaged ({one.Block!.HealthIntegrity:P0} left): replaced.");
            if (one.Astray > 120 || hurt)
            {
                _closing.Add(one);
                _all.Remove(s.Id);
                continue;
            }
            if (one.Seat != null && Rider(one, s, player))
                carries = true;
        }
        Carries = carries;
        Board.Stuck = stuck;
    }

    /// <summary>Who is in the seat, and who should be. True: the rider is in it.</summary>
    private bool Rider(One one, Solid s, Entity? player)
    {
        var seat = one.Seat!;
        if (seat.Entity.CompositionData == null)
            return false;
        bool taken = seat.Pilot != null;
        if (!s.Ridden)
        {
            if (!taken)
            {
                (one.Sat, one.GotUp, one.WantIn, one.Waited, one.Seating, one.Leaving) = (false, false, 0, 0, null, null);
                return false;
            }
            if (one.Sat || one.WantIn > 90)
            {
                // Dismounted with the plugin's key, or the Windmare won't have a rider: out of the seat
                // (asked again every second for as long as it takes).
                if (one.Leaving == null || ++one.LeaveTicks > 60)
                    (one.Leaving, one.LeaveTicks) = (seat.TryClearPilotAsync(), 0);
            }
            else if (one.WantIn++ == 0)
                Board.Orders.Enqueue(new Order(Ask.Mount, s.Id)); // got in with the game's own key
            return false;
        }
        if (taken)
        {
            (one.Sat, one.WantIn) = (true, 0);
            return true;
        }
        if (one.Sat)
        {
            // Got up with the game's own key (or the game put them out: the line in the log tells which it may be).
            (one.Sat, one.GotUp) = (false, true);
            Log.Write($"The rider left the saddle's seat (the seat works: {seat.IsFunctional}; its box is at {one.Block?.HealthIntegrity ?? -1:P0}).");
            Board.Orders.Enqueue(new Order(Ask.Dismount));
        }
        else if (one.GotUp || player?.CompositionData == null)
            return false;
        else if (one.Seating is { } asked)
        {
            // Asked for, and the seat is still empty: once the game has said no, the ride is over.
            if (asked.IsCompleted && !(asked.TryGetResult(out bool ok) && ok) || ++one.Waited > 300)
                Refuse(one, "The game wouldn't seat the rider: dismounted.");
        }
        else if (player.TryGet<SeatableComponent>()?.CurrentSeat != null)
        {
            // Still in the box this one takes the place of: wait. In a ship's seat beside the Windmare: no.
            if (!_closing.Exists(c => c.Seat?.Entity.CompositionData != null && c.Seat.Pilot != null))
                Refuse(one, "The rider sits somewhere else already: not mounted.");
        }
        else if (seat.CanSeat(player) || ++one.Waited > 120)
            (one.Seating, one.Waited) = (seat.TrySetPilotAsync(player), 0); // mounted with the plugin's key
        return false;
    }

    private static void Refuse(One one, string why)
    {
        one.GotUp = true; // not again on this ride
        Board.Orders.Enqueue(new Order(Ask.Dismount));
        Log.Write(why);
    }

    private One? Spawn(Solid s, WorldTransform pose)
    {
        if (!Singleton<DefinitionManager>.Instance.TryGetDefinition<PrefabDefinition>(s.Vessel ? Content.VesselPrefab : s.Saddled ? Content.SaddlePrefab : Content.BodyPrefab, out var prefab))
        {
            if (s.Vessel)
            {
                if (!_noVessel) Log.Write("The containment stays without a body: the game doesn't know its block.");
                _noVessel = true;
                return null;
            }
            Fail("the game doesn't know the Windmare's blocks");
            return null;
        }
        var block = prefab.Get();
        block.GetChildTransform() = RelativeTransform.Identity;
        var root = server.Get<IGridPrefabProvider>().GridPrefab.Get();
        root.OB<CubeGridComponent, CubeGridObjectBuilder>().DisplayName = new LocalizableText(s.Vessel ? VesselName : s.Saddled ? SaddleName : BodyName);
        // A Windmare's box is carried along by its speed. A containment's stands where it was put down.
        root.OB<GridPhysicsComponent, GridPhysicsObjectBuilder>().MotionType = s.Vessel ? BodyArgs.Motion.Static : BodyArgs.Motion.Dynamic;
        root.AddDirectChild(block);
        root.OB<WorldTransformComponent, WorldTransformComponentObjectBuilder>().Transform = pose;
        var one = new One { Grid = server.Get<IEntitySpawner>().SpawnEntity(root), Saddled = s.Saddled, Vessel = s.Vessel };
        foreach (var b in one.Grid.Get<CubeGridComponent>().CubeBlockStorage.GetAllCubeBlocks())
        {
            one.Block ??= b;
            if (s.Saddled && b?.Entity.TryGet<SeatComponent>() is { } seat)
                one.Seat = seat;
        }
        if (s.Saddled)
        {
            if (one.Seat == null)
            {
                server.MarkEntityForClose(one.Grid);
                Fail("the saddle's grid was made, but there is no seat in it");
                return null;
            }
        }
        if (s.Vessel)
        {
            if (!_saidVessel) Log.Write("The first containment vessel is solid now.");
            _saidVessel = true;
        }
        else if (!_said)
        {
            _said = true;
            Log.Write($"The first Windmare near you is solid now{(s.Saddled ? ", and its saddle is a seat" : "")}.");
        }
        return one;
    }

    /// <summary>The box is pushed to where the animal is: the game's physics then carries it, and the rider with it.</summary>
    /// <returns>From where it should be to where it is.</returns>
    private static Vector3D Follow(One one, WorldTransform want, Vector3D at, bool ridden)
    {
        if (one.Grid.CompositionData == null || !one.Grid.Data.Has<RigidBodyData>())
            return default;
        var now = one.Grid.Data.GetWorldTransform();
        var moves = (at - one.Last) * 60;
        one.Last = at;
        var pull = (at - now.Position) * 20;
        // Held back by something (the mount is told, and comes back to it): it isn't rammed through. One that nobody
        // rides is hardly pushed at all: left behind, it is made anew where the animal is.
        double most = !ridden ? 12 : pull.Length() > 30 ? 20 : 80;
        if (pull.Length() > most)
            pull *= most / pull.Length();
        // Turned as the animal is: the further off, the faster it turns there.
        Vector3 f0 = Vector3.Transform(Vector3.Forward, now.Orientation), u0 = Vector3.Transform(Vector3.Up, now.Orientation);
        Vector3 f1 = Vector3.Transform(Vector3.Forward, want.Orientation), u1 = Vector3.Transform(Vector3.Up, want.Orientation);
        var turn = (Vector3.Cross(f0, f1) + Vector3.Cross(u0, u1)) * 12;
        if (turn.Length() > 8)
            turn *= 8 / turn.Length();
        ref var body = ref one.Grid.Data.GetWritePtr<RigidBodyData>();
        body.LinearVelocity = (Vector3)(moves.Length() > 200 ? pull : moves + pull);
        body.AngularVelocity = turn;
        return now.Position - at;
    }

    /// <summary>A grid that is no longer needed goes once nobody sits in it (after two seconds at the latest).</summary>
    private bool Gone(One one)
    {
        if (one.Grid.CompositionData == null)
            return true;
        if (one.Seat?.Entity.CompositionData != null && one.Seat.Pilot != null && ++one.Closing < 120)
        {
            if (one.Leaving == null)
                one.Leaving = one.Seat.TryClearPilotAsync();
            return false;
        }
        server.MarkEntityForClose(one.Grid);
        return true;
    }

    private void Fail(string why)
    {
        Failed = true;
        Log.Write($"The Windmares stay without a body and a seat, the rider is carried standing instead: {why}.");
        Close();
    }

    /// <summary>The world is left, everything is cleared, or the animals have stopped.</summary>
    public void Close()
    {
        foreach (var one in _all.Values.Concat(_closing))
            try
            {
                if (one.Grid.CompositionData != null)
                    server.MarkEntityForClose(one.Grid);
            }
            catch (Exception) when (Sessions.Server == null)
            {
                // The world is gone already, and everything in it. (One that was saved with it goes when it is loaded.)
            }
            catch (Exception e)
            {
                Log.Write($"A Windmare's body couldn't be taken away: {e.Message}"); // the world may be going already
            }
        _all.Clear();
        _closing.Clear();
        Carries = false;
        Board.Stuck = null;
    }

    /// <summary>The grids that were there when the game was saved are in that save: they are taken away, once.</summary>
    public void Sweep()
    {
        if (_swept)
            return;
        _swept = true;
        try
        {
            int gone = 0;
            foreach (var e in server.GetEntitiesOfType<CubeGridComponent>().ToList())
            {
                if (e.TryGet<CubeGridComponent>() is not { } g || g.DisplayName.RawText is not { } name)
                    continue;
                if (name.StartsWith(KeepName, StringComparison.Ordinal) && _keep == null)
                {
                    // What this saved game wrote down: the box stays, and is written on again.
                    (_keep, Kept) = (e, name[KeepName.Length..]);
                    Log.Write($"The saved game wrote down: {Kept}");
                    if (!Whole())
                    {
                        // An older version's box, fallen into the planet: it carries the line until a new one is made.
                        _fallen = true;
                        Log.Write("The box that carries it has fallen into the planet (an older version's fault): a new one is made, then this one is taken away.");
                    }
                }
                else if (name is SaddleName or BodyName or VesselName || name.StartsWith(KeepName, StringComparison.Ordinal))
                {
                    server.MarkEntityForClose(e);
                    gone++;
                }
            }
            if (gone > 0)
                Log.Write($"{gone} Windmare bodies left over from a save removed.");
        }
        catch (Exception e)
        {
            Log.Write($"Looking for left-over Windmare bodies failed: {e.Message}");
        }
    }
}
