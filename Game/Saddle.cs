using Keen.Game2.Simulation.GameSystems.GridPrefabs;
using Keen.Game2.Simulation.Utils;
using Keen.Game2.Simulation.WorldObjects.CubeBlocks.Pilotable;
using Keen.Game2.Simulation.WorldObjects.CubeGrids;
using Keen.Game2.Simulation.WorldObjects.CubeGrids.Physicss;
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
/// The rider sits as in any seat of the game: a grid of one stock passenger seat is kept on the Windmare's back while it
/// is ridden, and the game's own seat code puts the player in it. Server thread only.
/// </summary>
internal sealed class Saddle(Session server)
{
    /// <summary>The name of the seat's grid: one left over in a save is found by it and removed.</summary>
    private const string GridName = "Windmare saddle";
    /// <summary>The stock passenger seat, by the ids its files carry (the first the game knows as a prefab is used).</summary>
    private static readonly Guid[] SeatPrefabs = [new("1df65476-693e-4cfe-87cf-563cab9bad2b"), new("310ff4f9-6f4f-4e87-a8d8-8bc39a74fa57"), new("45fedc87-d06c-4499-bc06-05a7864a8343")];

    private Entity? _grid;
    private SeatComponent? _seat;
    private Keen.VRage.Library.Threading.Task<bool>? _seating, _leaving;
    private bool _sat, _swept;
    private int _waited, _leaveTicks;
    private Vector3D _last;
    /// <summary>Seating doesn't work here: the rider is carried the plain way instead.</summary>
    public bool Failed { get; private set; }
    /// <summary>The player is in the seat.</summary>
    public bool Seated => _sat && _seat?.Entity.CompositionData != null && _seat.Pilot != null;

    /// <summary>Every tick. seat: where the saddle is and how it is turned, or null when nobody rides. True: the rider got off by themselves.</summary>
    public bool Tick(Entity? player, Tuple<Vector3D, Vector3, Vector3>? seat)
    {
        try
        {
            return Step(player, seat);
        }
        catch (Exception e)
        {
            Fail($"it went wrong: {e.GetBaseException().Message}");
            return false;
        }
    }

    private bool Step(Entity? player, Tuple<Vector3D, Vector3, Vector3>? seat)
    {
        if (Failed)
            return false;
        if (_grid != null && _grid.CompositionData == null)
            Forget(); // gone by other means
        if (seat == null)
        {
            Leave();
            return false;
        }
        var t = Tuning.Current;
        var up = seat.Item2;
        var at = seat.Item1 + (Vector3D)up * t.SeatUp + (Vector3D)seat.Item3 * t.SeatForward;
        var pose = new WorldTransform(at, Rig.Facing(seat.Item3, up));
        if (_grid == null)
        {
            if (player?.CompositionData == null)
                return false;
            Spawn(pose);
            _last = at;
            return false;
        }
        Follow(pose, at);
        if (_seat == null)
            return false;
        if (_seating == null)
        {
            if (player?.CompositionData == null)
                return false;
            if (!_seat.CanSeat(player) && ++_waited < 120)
                return false; // the seat may need a moment
            Log.Write($"Seating the rider (the seat says it {(_seat.CanSeat(player) ? "can" : "can't")}).");
            _seating = _seat.TrySetPilotAsync(player);
            return false;
        }
        if (!_sat)
        {
            if (!_seating.Value.IsCompleted)
                return false;
            bool ok;
            string why = "";
            try { ok = _seating.Value.TryGetResult(out bool result) && result; }
            catch (Exception e) { (ok, why) = (false, ": " + e.GetBaseException().Message); }
            if (!ok)
            {
                Fail($"the game didn't seat the rider{why}");
                return false;
            }
            _sat = true;
            Log.Write("The rider is seated.");
            return false;
        }
        // Seated once, and the seat is empty now: the rider got up with the game's own key.
        return _seat.Pilot == null && _leaving == null;
    }

    private void Spawn(WorldTransform pose)
    {
        try
        {
            PrefabDefinition? prefab = null;
            foreach (var id in SeatPrefabs)
                if (Singleton<DefinitionManager>.Instance.TryGetDefinition<PrefabDefinition>(id, out var found))
                {
                    prefab = found;
                    break;
                }
            if (prefab == null)
            {
                Fail("the stock passenger seat is not among the game's prefabs");
                return;
            }
            var block = prefab.Get();
            block.GetChildTransform() = RelativeTransform.Identity;
            var root = server.Get<IGridPrefabProvider>().GridPrefab.Get();
            root.OB<CubeGridComponent, CubeGridObjectBuilder>().DisplayName = new LocalizableText(GridName);
            root.OB<GridPhysicsComponent, GridPhysicsObjectBuilder>().MotionType = BodyArgs.Motion.Dynamic;
            root.AddDirectChild(block);
            root.OB<WorldTransformComponent, WorldTransformComponentObjectBuilder>().Transform = pose;
            _grid = server.Get<IEntitySpawner>().SpawnEntity(root);
            foreach (var b in _grid.Get<CubeGridComponent>().CubeBlockStorage.GetAllCubeBlocks())
                if (b?.Entity.TryGet<SeatComponent>() is { } s)
                    _seat = s;
            if (_seat == null)
                Fail("the seat's grid was made, but there is no seat in it");
            else
                Log.Write($"A seat is on the Windmare's back (prefab {prefab.Guid}).");
        }
        catch (Exception e)
        {
            Fail($"the seat's grid couldn't be made: {e.GetBaseException().Message}");
        }
    }

    /// <summary>The seat is pushed to where the saddle is: the game's physics then carries it, and the rider with it.</summary>
    private void Follow(WorldTransform want, Vector3D at)
    {
        if (!_grid!.Data.Has<RigidBodyData>())
            return;
        var now = _grid.Data.GetWorldTransform();
        var moves = (at - _last) * 60;
        _last = at;
        var pull = (at - now.Position) * 20;
        if (pull.Length() > 80)
            pull *= 80 / pull.Length();
        // Turned as the saddle is: the further off, the faster it turns there.
        Vector3 f0 = Vector3.Transform(Vector3.Forward, now.Orientation), u0 = Vector3.Transform(Vector3.Up, now.Orientation);
        Vector3 f1 = Vector3.Transform(Vector3.Forward, want.Orientation), u1 = Vector3.Transform(Vector3.Up, want.Orientation);
        var turn = (Vector3.Cross(f0, f1) + Vector3.Cross(u0, u1)) * 12;
        if (turn.Length() > 8)
            turn *= 8 / turn.Length();
        ref var body = ref _grid.Data.GetWritePtr<RigidBodyData>();
        body.LinearVelocity = (Vector3)(moves.Length() > 200 ? pull : moves + pull);
        body.AngularVelocity = turn;
    }

    private void Leave()
    {
        if (_grid == null)
            return;
        if (_seat?.Entity.CompositionData != null && _seat.Pilot != null)
        {
            // Out of the seat first; the seat goes when it is empty (or after two seconds at the latest).
            if (_leaving == null)
                _leaving = _seat.TryClearPilotAsync();
            if (++_leaveTicks < 120)
                return;
        }
        server.MarkEntityForClose(_grid);
        Forget();
    }

    private void Forget()
    {
        (_grid, _seat, _seating, _leaving, _sat, _waited, _leaveTicks) = (null, null, null, null, false, 0, 0);
    }

    private void Fail(string why)
    {
        Failed = true;
        Log.Write($"No seat on the Windmare, the rider is carried standing instead: {why}.");
        if (_grid?.CompositionData != null)
            server.MarkEntityForClose(_grid);
        Forget();
    }

    /// <summary>The world is left, or everything is cleared.</summary>
    public void Close()
    {
        try
        {
            if (_grid?.CompositionData != null)
                server.MarkEntityForClose(_grid);
        }
        catch (Exception e)
        {
            Log.Write($"The seat couldn't be taken away: {e.Message}"); // the world may be going already
        }
        Forget();
    }

    /// <summary>A seat that was on a Windmare when the game was saved is in that save: it is taken away.</summary>
    public void Sweep()
    {
        if (_swept)
            return;
        _swept = true;
        try
        {
            int gone = 0;
            foreach (var e in server.GetEntitiesOfType<CubeGridComponent>().ToList())
                if (e.TryGet<CubeGridComponent>() is { } g && g.DisplayName.RawText == GridName)
                {
                    server.MarkEntityForClose(e);
                    gone++;
                }
            if (gone > 0)
                Log.Write($"{gone} seat(s) left over from a save removed.");
        }
        catch (Exception e)
        {
            Log.Write($"Looking for left-over seats failed: {e.Message}");
        }
    }
}
