using System.Globalization;
using System.Text;
using Keen.Game2.Simulation.WorldObjects.CubeBlocks;
using Keen.Game2.Simulation.WorldObjects.CubeBlocks.Doors;
using Keen.Game2.Simulation.WorldObjects.CubeGrids;
using Keen.Game2.Simulation.WorldObjects.CubeGrids.Physicss;
using Keen.VRage.Physics.Data;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.Core.Game.Extensions;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Components;
using Keen.VRage.Library.Mathematics;
using SE2Core;

namespace SE2AnimalsOfKemik.Game;

/// <summary>
/// The Side Contracts terminal at Dustspire Junction: one block of the plugin's own (Art\blockdefs.py) in a grid of
/// its own that stands still, saved with the world like any grid and found again by its name. Where none stands the
/// plugin looks for the place itself - the station is the game's, its layout is not known beforehand: against the
/// outside wall beside the station's lowest door that leads out of doors, found with lines cast through the game's
/// physics - and the player can put it against any wall they look at (a key). Server thread only.
/// </summary>
internal sealed class Desks(Session server, ServerSide side, Works works)
{
    private const int Site = 0;
    /// <summary>The terminal is 1 m wide and 0.5 m deep; its back stands this far off the wall.</summary>
    private const double HalfDeep = .25, Gap = .02;
    /// <summary>How near the station's own contract terminal the player must be for the place to be looked for.</summary>
    private const double Near = 80;
    private (Vector3D At, Vector3 Forward, Vector3 Up)? _pose;
    /// <summary>A place the player chose, looked over and found good: the terminal goes up there a few ticks
    /// after the one that stood was taken away.</summary>
    private (Vector3D Foot, Vector3D Out, Vector3D Up, WorldTransform? Home, int At)? _move;
    private int _tick, _next, _tries;
    private bool _written, _saidFar;

    /// <summary>Where it stands, if it does: the middle of its foot, which way its screen looks, its up.</summary>
    public (Vector3D At, Vector3 Forward, Vector3 Up)? Pose => _pose;

    /// <summary>terminal: the station's own contract terminal (a block), if that is in the world.</summary>
    public void Tick(Entity? terminal, PlayerView? view)
    {
        _tick++;
        if (!Content.Desk || !Hooks.Desk.On)
            return;
        if (_move is { } move && _tick >= move.At)
        {
            _move = null;
            Hooks.Desk.Run(() =>
            {
                if (Spawn(move.Foot, move.Out, move.Up, move.Home, "where the player looked (their key)"))
                    Board.Notes.Enqueue("The Side Contracts terminal stands here now.");
            });
            _next = _tick + 120;
            return;
        }
        if (_tick < _next || _move != null)
            return;
        _next = _tick + 120;
        if (works.Standing(Site) is { } grid)
        {
            Vector3D f = grid.Forward, u = grid.Up, r = Vector3D.Cross(f, u);
            var m = Stations.DeskMiddle;
            _pose = (grid.At + r * m.X + u * m.Y - f * m.Z, grid.Forward, grid.Up);
            return;
        }
        _pose = null;
        // (The station and the ground about it are there to cast lines at once the player is near.)
        if (terminal?.CompositionData == null || view == null || _tries >= 4)
            return;
        if (Vector3D.Distance(terminal.Data.GetWorldTransform().Position, view.At) > Near)
        {
            if (!_saidFar)
                Log.Write($"No Side Contracts terminal stands at Dustspire Junction yet: its place is looked for when the player is within {Near:0} m of the station's contract terminal.");
            _saidFar = true;
            return;
        }
        _tries++;
        // (A try that finds nothing is tried again ten seconds on: more of the place may be there by then.)
        _next = _tick + 600;
        Hooks.Desk.Run(() => Place(terminal));
    }

    /// <summary>The key: the terminal is put against the wall the player looks at. The one that stands is only
    /// taken away once the new place is found good (the lines that are cast go through it).</summary>
    public void Here(PlayerView view, Entity? terminal)
    {
        if (!Content.Desk || !Hooks.Desk.On)
        {
            Board.Notes.Enqueue("The Side Contracts terminal is not to be had in this world.");
            return;
        }
        if (_move != null)
            return;
        Hooks.Desk.Run(() =>
        {
            if (Looked(view.Eyes, view.Look, terminal) is not { } spot)
                return;
            works.Raze(Site);
            (_pose, _move) = (null, (spot.Foot, spot.Out, spot.Up, spot.Home, _tick + 3));
        });
    }

    /// <summary>The floor under a point: what the game's physics has there or, where that has nothing (the planet's
    /// ground is only solid near something that moves), the planet's own ground.</summary>
    private (double Far, bool Built)? Floor(Vector3D from, Vector3D up, double reach)
    {
        if (side.Cast(from, -up, reach) is { } hit)
            return (hit.Far, hit.Built);
        if (side.OnKemik && side.Ground(from, out var ground) && Vector3D.Dot(from - ground, up) is > 0 and var far && far <= reach)
            return (far, false);
        return null;
    }

    private static Vector3D Turned(Vector3 local, in WorldTransform pose) => (Vector3D)Vector3.Transform(local, pose.Orientation);

    /// <summary>The station's own up: the one of its grid's six ways that points most away from the planet.</summary>
    private Vector3D UpOf(in WorldTransform grid, Vector3D at)
    {
        var away = side.OnKemik ? Vector3D.Normalize(at - side.PlanetCentre) : Turned(Vector3.Up, grid);
        Vector3D best = Turned(Vector3.Up, grid);
        foreach (var axis in new[] { Vector3.Up, Vector3.Down, Vector3.Left, Vector3.Right, Vector3.Forward, Vector3.Backward })
            if (Turned(axis, grid) is var w && Vector3D.Dot(w, away) > Vector3D.Dot(best, away))
                best = w;
        return best;
    }

    /// <summary>A block as the search sees it: its middle, its own forward, and half its size up, along that
    /// forward, and across.</summary>
    private readonly record struct Gate(Vector3D Middle, Vector3D Forward, double HalfUp, double HalfThick, double HalfWide, string Name);

    /// <summary>thin: the block is a door - the way through it is the level way in which it is thinnest (its own
    /// forward where it is as thick as wide).</summary>
    private static Gate GateOf(CubeBlockComponent block, in WorldTransform grid, Vector3D up, bool thin = false)
    {
        var box = block.AABB;
        Vector3 middle = new Vector3(box.Min.X + box.Max.X, box.Min.Y + box.Max.Y, box.Min.Z + box.Max.Z) * .125f;
        Vector3 size = new Vector3(box.Max.X - box.Min.X + 1, box.Max.Y - box.Min.Y + 1, box.Max.Z - box.Min.Z + 1) * .25f;
        Vector3D x = Turned(Vector3.Right, grid), y = Turned(Vector3.Up, grid), z = Turned(Vector3.Backward, grid);
        var forward = Turned(Vector3.Transform(Vector3.Forward, block.BlockOrientation.GetQuaternion()), grid);
        forward = forward - up * Vector3D.Dot(forward, up);
        double flat = forward.Length();
        forward = flat > .5 ? forward / flat : Vector3D.Zero;
        if (thin)
        {
            // (Of the grid's three ways the two that are level, and the block's size along each.)
            var level = new[] { (Way: x, Size: size.X), (Way: y, Size: size.Y), (Way: z, Size: size.Z) }.OrderBy(a => Math.Abs(Vector3D.Dot(a.Way, up))).Take(2).OrderBy(a => a.Size).ToArray();
            if (level[0].Size < level[1].Size - .01 || forward == Vector3D.Zero)
                forward = level[0].Way;
        }
        var across = Vector3D.Cross(forward, up);
        double Half(Vector3D way) => .5 * (Math.Abs(Vector3D.Dot(x, way)) * size.X + Math.Abs(Vector3D.Dot(y, way)) * size.Y + Math.Abs(Vector3D.Dot(z, way)) * size.Z);
        return new Gate(grid.Position + Turned(middle, grid), forward, Half(up), Half(forward), Half(across), Short(block.Definition.DebugName));
    }

    private static string Short(string? name) => name == null ? "?" : Path.GetFileNameWithoutExtension(name.Replace('\\', '/').Split('/')[^1]);

    private static bool IsDoor(CubeBlockComponent block) =>
        block.Entity.TryGet<DoorServerComponent>() != null || Short(block.Definition.DebugName).Contains("Door", StringComparison.OrdinalIgnoreCase);

    /// <summary>Every grid within 400 m that stands still and is not the plugin's: the station - not a ship or a
    /// rover that is parked there.</summary>
    private List<(CubeGridComponent Grid, WorldTransform Pose)> Around(Vector3D at)
    {
        var found = new List<(CubeGridComponent, WorldTransform)>();
        foreach (var e in server.GetEntitiesOfType<CubeGridComponent>())
        {
            if (e.CompositionData == null || e.TryGet<CubeGridComponent>() is not { } g || g.DisplayName.RawText is { } name && Works.Ours(name)
                || e.TryGet<GridPhysicsComponent>() is not { GridMotionType: BodyArgs.Motion.Static })
                continue;
            var pose = e.Data.GetWorldTransform();
            if (Vector3D.Distance(pose.Position, at) < 400)
                found.Add((g, pose));
        }
        return found;
    }

    /// <summary>Looks for the place by itself and puts the terminal there.</summary>
    private void Place(Entity terminal)
    {
        if (terminal.TryGet<CubeBlockComponent>() is not { Grid: { } home } stock)
        {
            Log.Write("The station's contract terminal is no block of a grid: no place for the Side Contracts terminal is looked for.");
            _tries = 99;
            return;
        }
        var homePose = home.Entity.Data.GetWorldTransform();
        var at = terminal.Data.GetWorldTransform().Position;
        var up = UpOf(homePose, at);
        var grids = Around(at);
        if (!_written)
        {
            _written = true;
            WriteDown(grids, homePose);
        }
        // The doors, and which of them lead out of doors: open sky on one side, a roof on the other, a floor to stand on outside.
        var doors = new List<Gate>();
        foreach (var (grid, pose) in grids)
            foreach (var block in grid.CubeBlockStorage.GetAllCubeBlocks())
                if (block != null && IsDoor(block) && GateOf(block, pose, up, thin: true) is { Forward: var f } gate && f != Vector3D.Zero)
                    doors.Add(gate);
        var ways = new List<(Gate Door, Vector3D Out, Vector3D Floor, bool Ground, double Height, double Far)>();
        foreach (var door in doors)
            foreach (int sign in new[] { 1, -1 })
            {
                var d = door.Forward * sign;
                Vector3D outside = door.Middle + d * (door.HalfThick + 1.2), inside = door.Middle - d * (door.HalfThick + 1.2);
                // (A porch over the door is no roof: the sky may be open a few steps further out.)
                bool sky = false;
                foreach (double step in new[] { 0, 2.5, 5.5 })
                    sky |= (step == 0 || side.Cast(outside, d, step) == null) && side.Cast(outside + d * step, up, 60) == null;
                if (!sky || side.Cast(inside, up, 40) is not { Built: true })
                    continue;
                if (Floor(outside, up, door.HalfUp + 3) is not { } floor)
                    continue;
                var foot = outside - up * floor.Far;
                ways.Add((door, d, foot, !floor.Built, Vector3D.Dot(foot - homePose.Position, up), Vector3D.Distance(door.Middle, at)));
            }
        // The ground entrance: one that opens onto the planet's ground if there is one, the lowest, the nearest to the contract terminal.
        var order = ways.OrderBy(w => w.Ground ? 0 : 1).ThenBy(w => Math.Round(w.Height * 2)).ThenBy(w => w.Far).Take(6).ToList();
        string seen = $"{doors.Count} doors in {grids.Count} grids, {ways.Count} of them lead out of doors ({ways.Count(w => w.Ground)} onto the ground)";
        foreach (var way in order)
            if (Against(way.Floor, way.Out, up, way.Door.HalfWide + 1.0, doors) is { } spot)
            {
                Spawn(spot.At, way.Out, up, homePose,
                    $"against the outside wall, {spot.Off:0.0} m to the {(spot.Sign > 0 ? "left" : "right")} (seen from outside) of the door \"{way.Door.Name}\" {way.Height:0.0} m above the station's own middle{(way.Ground ? ", which opens onto the ground" : "")} ({seen})");
                return;
            }
        // No such wall: beside the station's own contract terminal then.
        var own = GateOf(stock, homePose, up);
        if (own.Forward != Vector3D.Zero && Floor(own.Middle + own.Forward * (own.HalfThick + 1.2), up, own.HalfUp + 3) is { } under
            && Against(own.Middle + own.Forward * (own.HalfThick + 1.2) - up * under.Far, own.Forward, up, own.HalfWide + .8, doors) is { } beside)
        {
            Spawn(beside.At, own.Forward, up, homePose, $"beside the station's own contract terminal - no wall by a door that leads out of doors was found for it ({seen})");
            return;
        }
        Log.Write($"No place found for the Side Contracts terminal at try {_tries} ({seen}){(_tries >= 4 ? $": it is left out - put it against a wall yourself (look at the wall, {PluginKeys.Label("hitch_with", "Keyboard::Shift")} + {PluginKeys.Label("use", "Keyboard::Numpad6")}); until then the contract is accepted at the station's contract terminal with {PluginKeys.Label("use", "Keyboard::Numpad6")}" : "")}.");
    }

    /// <summary>A flat piece of wall to stand the terminal against, to one side of a place in front of that wall.
    /// foot: a point of the floor in front of the wall. outward: the way the wall looks. from: the first distance to
    /// the side that is tried. Returns the middle of the terminal's foot.</summary>
    private (Vector3D At, double Off, int Sign)? Against(Vector3D foot, Vector3D outward, Vector3D up, double from, List<Gate> doors)
    {
        var across = Vector3D.Cross(outward, up);
        for (double off = from; off <= from + 6; off += .5)
            foreach (int sign in new[] { 1, -1 })
                if (Wall(foot + across * (sign * off), outward, up, 4) is { } spot && !doors.Any(d => Vector3D.Distance(d.Middle - up * d.HalfUp, spot) < d.HalfWide + 1.2))
                    return (spot, off, sign);
        return null;
    }

    /// <summary>The terminal's place against the wall that is before a point, if that wall is flat where the
    /// terminal's back would be, nothing is in the way, and there is floor under it and in front of it.
    /// before: a point of the floor (or a little above or below it), reach metres or less in front of the wall.</summary>
    private Vector3D? Wall(Vector3D before, Vector3D outward, Vector3D up, double reach)
    {
        var across = Vector3D.Cross(outward, up);
        double near = double.MaxValue, far = 0;
        foreach (double h in new[] { .35, 1.0, 1.6 })
            foreach (double l in new[] { -.45, 0, .45 })
            {
                if (side.Cast(before + up * h + across * l, -outward, reach) is not { Built: true } hit || Math.Abs(Vector3D.Dot(hit.Normal, outward)) < .8)
                    return null;
                (near, far) = (Math.Min(near, hit.Far), Math.Max(far, hit.Far));
            }
        if (far - near > .12 || near < HalfDeep * 2 + .3)
            return null;
        var spot = before - outward * (near - HalfDeep - Gap);
        if (Floor(spot + up, up, 2.5) is not { Far: > .3 and < 1.7 } under || Floor(spot + outward * .6 + up, up, 2.5) is not { } front || Math.Abs(front.Far - under.Far) > .3)
            return null;
        return spot + up * (1 - under.Far);
    }

    /// <summary>The place against the wall the player looks at from close by - or null, and a note says why not.</summary>
    private (Vector3D Foot, Vector3D Out, Vector3D Up, WorldTransform? Home)? Looked(Vector3D eyes, Vector3 look, Entity? terminal)
    {
        if (side.Cast(eyes, look, 8) is not { } hit)
        {
            Board.Notes.Enqueue("Look at a wall from close by to put the Side Contracts terminal against it.");
            return null;
        }
        WorldTransform? homePose = terminal?.CompositionData != null && terminal.TryGet<CubeBlockComponent>() is { Grid: { } home } ? home.Entity.Data.GetWorldTransform() : null;
        var up = homePose is { } known && Vector3D.Distance(known.Position, eyes) < 600 ? UpOf(known, eyes) : side.OnKemik ? Vector3D.Normalize(eyes - side.PlanetCentre) : Vector3D.Up;
        Vector3D normal = hit.Normal;
        if (Vector3D.Dot(normal, look) > 0)
            normal = -normal;
        var outward = normal - up * Vector3D.Dot(normal, up);
        if (outward.Length() < .85)
        {
            Board.Notes.Enqueue("That is no wall: look at an upright wall to put the Side Contracts terminal against it.");
            return null;
        }
        outward = Vector3D.Normalize(outward);
        // (Square with the station, where the wall is a wall of it.)
        if (homePose is { } grid)
            foreach (var axis in new[] { Vector3.Left, Vector3.Right, Vector3.Forward, Vector3.Backward, Vector3.Up, Vector3.Down })
                if (Turned(axis, grid) is var w && Vector3D.Dot(w, outward) > .94)
                    outward = w;
        var spot = eyes + (Vector3D)look * hit.Far + outward * (HalfDeep + Gap);
        if (Floor(spot, up, 4) is not { } under)
        {
            Board.Notes.Enqueue("There is no floor under that place for the Side Contracts terminal.");
            return null;
        }
        return (spot - up * under.Far, outward, up, homePose);
    }

    private bool Spawn(Vector3D foot, Vector3D outward, Vector3D up, WorldTransform? home, string how)
    {
        Vector3D f = outward, u = up, r = Vector3D.Cross(f, u);
        var m = Stations.DeskMiddle;
        if (!works.Raise(Site, Stations.Desk(), foot - r * m.X - u * m.Y + f * m.Z, (Vector3)f, (Vector3)u))
            return false;
        _pose = (foot, (Vector3)f, (Vector3)u);
        string where = "";
        if (home is { } grid)
        {
            // (For whoever wants this place as the one it always goes to: in the station's own measure.)
            var back = Quaternion.Inverse(grid.Orientation);
            var local = Vector3.Transform((Vector3)(foot - grid.Position), back);
            var looks = Vector3.Transform((Vector3)f, back);
            where = string.Create(CultureInfo.InvariantCulture, $" In the station's own measure: {local.X:0.00}, {local.Y:0.00}, {local.Z:0.00} m from its middle, its screen looking {looks.X:0.0}, {looks.Y:0.0}, {looks.Z:0.0}.");
        }
        Log.Write(string.Create(CultureInfo.InvariantCulture, $"The Side Contracts terminal is put up {how}: at {foot.X:0.0}, {foot.Y:0.0}, {foot.Z:0.0}.{where}"));
        return true;
    }

    /// <summary>What is built at the station, block by block, into a file beside the log: for working out layouts
    /// from (its landing pads, its doors) without the game running.</summary>
    private static void WriteDown(List<(CubeGridComponent Grid, WorldTransform Pose)> grids, WorldTransform home)
    {
        try
        {
            if (Log.Path is not { } log || Path.GetDirectoryName(log) is not { } folder)
                return;
            var text = new StringBuilder("# Dustspire Junction as the plugin found it. Cells are 0.25 m; forward and up are each block's own, in its grid's cells.\n");
            int blocks = 0;
            var back = Quaternion.Inverse(home.Orientation);
            foreach (var (grid, pose) in grids)
            {
                var off = Vector3.Transform((Vector3)(pose.Position - home.Position), back);
                text.Append(CultureInfo.InvariantCulture, $"grid \"{grid.DisplayName.RawText}\" {grid.CubeBlockStorage.CubeBlockCount} blocks, its middle {off.X:0.00} {off.Y:0.00} {off.Z:0.00} m from the contract terminal's grid\n");
                foreach (var block in grid.CubeBlockStorage.GetAllCubeBlocks())
                {
                    if (block == null)
                        continue;
                    var q = block.BlockOrientation.GetQuaternion();
                    Vector3 f = Vector3.Transform(Vector3.Forward, q), u = Vector3.Transform(Vector3.Up, q);
                    var box = block.AABB;
                    text.Append(CultureInfo.InvariantCulture, $"{Short(block.Definition.DebugName)} {box.Min.X} {box.Min.Y} {box.Min.Z} {box.Max.X} {box.Max.Y} {box.Max.Z} f {MathF.Round(f.X)} {MathF.Round(f.Y)} {MathF.Round(f.Z)} u {MathF.Round(u.X)} {MathF.Round(u.Y)} {MathF.Round(u.Z)}\n");
                    blocks++;
                }
            }
            string file = Path.Combine(folder, "dustspire-junction-blocks.txt");
            File.WriteAllText(file, text.ToString());
            Log.Write($"What is built at Dustspire Junction is written down ({grids.Count} grids, {blocks} blocks): {file}");
        }
        catch (Exception e)
        {
            Log.Write($"What is built at Dustspire Junction could not be written down ({e.GetType().Name}: {e.Message}).");
        }
    }
}
