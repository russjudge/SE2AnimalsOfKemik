using System;
using System.Collections.Generic;
using System.Linq;
using Keen.VRage.Library.Mathematics;

namespace SE2AnimalsOfKemik;

/// <summary>The six ways a block can face in its grid (x right, y up, z back: "forward" is -z).</summary>
public enum Dir { Forward, Backward, Left, Right, Up, Down }

/// <summary>One block of a station: where its own middle is (cells of 0.25 m), how it is turned, how far it is built
/// (under 1: a wreck of it), and what it is there for ("" for most).</summary>
public readonly record struct Part(string Block, Vector3I At, Dir Forward, Dir Up, float Build, string Tag, Vector3I Cell);

/// <summary>What goes into a locker or a container: one of the plugin's items by name ("Trap"), a datapad by its id
/// ("Pad1"), or a stock item by its GUID.</summary>
public readonly record struct Stock(string Tag, string Item, int Count);

/// <summary>
/// The plan of a station of the contract: a list of stock blocks in one grid, worked out here from plain numbers
/// (no game code), so that it can be checked offline - no two blocks in the same cell. The game side (Game\Works.cs)
/// builds it. Cells: the floor's top layer is y = 0, things standing on it begin at y = 1.
/// </summary>
public sealed class Plan
{
    public string Name = "";
    public readonly List<Part> Parts = new();
    public readonly List<Stock> Stocks = new();
    /// <summary>Places the contract needs, in metres of the grid: "specimen".</summary>
    public readonly Dictionary<string, Vector3D> Spots = new();
    /// <summary>The rooms animals are kept in.</summary>
    public readonly List<PenPlan> Pens = new();
    /// <summary>Doors (by tag) that are shut and switched off when the station is put up: they can't be opened by hand.</summary>
    public readonly List<string> Locked = new();
    /// <summary>Buttons that switch doors on again (a button triggers its timer; the timer's actions do it).</summary>
    public readonly List<Release> Releases = new();
    /// <summary>What a screen says (by tag), and what a block is called in the grid's list (by tag).</summary>
    public readonly Dictionary<string, (string Text, float Font)> Signs = new();
    public readonly Dictionary<string, string> Names = new();
    /// <summary>Blocks that were left out because something was in their place already (none, in a good plan).</summary>
    public readonly List<string> Clashes = new();
    private readonly HashSet<Vector3I> _filled = new();
    /// <summary>The ground under it is looked at from here to here (cells, x and z).</summary>
    public int LowX = int.MaxValue, LowZ = int.MaxValue, HighX = int.MinValue, HighZ = int.MinValue;

    public static Vector3I Way(Dir d) => d switch
    {
        Dir.Forward => new(0, 0, -1), Dir.Backward => new(0, 0, 1), Dir.Left => new(-1, 0, 0), Dir.Right => new(1, 0, 0), Dir.Up => new(0, 1, 0), _ => new(0, -1, 0),
    };

    /// <summary>A cell of a block, turned as the block is: the block's own right is forward x up.</summary>
    public static Vector3I Turn(Vector3I local, Dir forward, Dir up)
    {
        Vector3I f = Way(forward), u = Way(up);
        var r = new Vector3I(f.Y * u.Z - f.Z * u.Y, f.Z * u.X - f.X * u.Z, f.X * u.Y - f.Y * u.X);
        return new Vector3I(local.X * r.X + local.Y * u.X - local.Z * f.X, local.X * r.Y + local.Y * u.Y - local.Z * f.Y, local.X * r.Z + local.Y * u.Z - local.Z * f.Z);
    }

    /// <summary>The blocks that do not hold on to the rest: in the game they would break off as a grid of their own
    /// and fall. Two blocks whose cells touch are joined where each has a side it can be held by towards the other
    /// (Blocks.Kind.Held - by whole sides, which is coarser than the game's own mount points, but finds a block that
    /// is put with its back to the room instead of the wall).</summary>
    public List<Part> Loose()
    {
        var owner = new Dictionary<Vector3I, int>();
        var sides = new List<HashSet<Vector3I>>();
        var cells = new List<List<Vector3I>>();
        for (int i = 0; i < Parts.Count; i++)
        {
            var part = Parts[i];
            var kind = Blocks.All[part.Block];
            var held = new HashSet<Vector3I>();
            foreach (char c in kind.Held)
                held.Add(Turn(Way(c switch { 'F' => Dir.Forward, 'B' => Dir.Backward, 'L' => Dir.Left, 'R' => Dir.Right, 'U' => Dir.Up, _ => Dir.Down }), part.Forward, part.Up));
            sides.Add(held);
            var mine = new List<Vector3I>();
            foreach (var b in kind.Boxes)
                for (int x = b[0]; x <= b[3]; x++)
                    for (int y = b[1]; y <= b[4]; y++)
                        for (int z = b[2]; z <= b[5]; z++)
                        {
                            var c = part.At + Turn(new Vector3I(x, y, z), part.Forward, part.Up);
                            mine.Add(c);
                            owner[c] = i;
                        }
            cells.Add(mine);
        }
        var root = new int[Parts.Count];
        for (int i = 0; i < root.Length; i++) root[i] = i;
        int Find(int a) { while (root[a] != a) a = root[a] = root[root[a]]; return a; }
        Vector3I[] ways = [new(1, 0, 0), new(0, 1, 0), new(0, 0, 1)];
        for (int i = 0; i < Parts.Count; i++)
            foreach (var c in cells[i])
                foreach (var w in ways)
                    if (owner.TryGetValue(c + w, out int o) && o != i && sides[i].Contains(w) && sides[o].Contains(-w))
                        root[Find(i)] = Find(o);
        var size = new Dictionary<int, int>();
        for (int i = 0; i < root.Length; i++) size[Find(i)] = size.GetValueOrDefault(Find(i)) + 1;
        int main = -1, most = 0;
        foreach (var (k, n) in size) if (n > most) (main, most) = (k, n);
        var loose = new List<Part>();
        for (int i = 0; i < root.Length; i++) if (Find(i) != main) loose.Add(Parts[i]);
        return loose;
    }

    /// <summary>Puts a block so that the low corner of all it fills, turned, is at that cell. Returns where its own
    /// middle came to be.</summary>
    public Vector3I Put(string block, int x, int y, int z, Dir forward = Dir.Forward, Dir up = Dir.Up, float build = 1, string tag = "")
    {
        var kind = Blocks.All[block];
        var cells = new List<Vector3I>();
        Vector3I low = new(int.MaxValue, int.MaxValue, int.MaxValue), first = default;
        bool any = false;
        foreach (var b in kind.Boxes)
            for (int cx = b[0]; cx <= b[3]; cx++)
                for (int cy = b[1]; cy <= b[4]; cy++)
                    for (int cz = b[2]; cz <= b[5]; cz++)
                    {
                        var c = Turn(new Vector3I(cx, cy, cz), forward, up);
                        cells.Add(c);
                        low = Vector3I.Min(low, c);
                        if (!any) (first, any) = (c, true);
                    }
        var at = new Vector3I(x, y, z) - low;
        if (cells.Any(c => _filled.Contains(c + at)))
        {
            Clashes.Add($"{block} at {x},{y},{z}");
            return at;
        }
        foreach (var c in cells)
            _filled.Add(c + at);
        Parts.Add(new Part(block, at, forward, up, build, tag, first + at));
        if (tag == "foundation")
            (LowX, LowZ, HighX, HighZ) = (Math.Min(LowX, x), Math.Min(LowZ, z), Math.Max(HighX, x + 9), Math.Max(HighZ, z + 9));
        return at;
    }

    /// <summary>Whether a cell is filled.</summary>
    public bool Filled(int x, int y, int z) => _filled.Contains(new Vector3I(x, y, z));

    /// <summary>A run of wall along x at the row z, ten cells high from y: its pieces one after the other from x on.
    /// "W" a wall panel (10 cells), "G" a window (10), "D:tag" a sliding door (10; two cells thick - its second
    /// row is z + 1, or z - 1 with thick -1), "P" a pillar (1 cell) or "P4" four of them, "_" nothing (10), ".3"
    /// nothing (3 cells).</summary>
    public void Row(int x, int y, int z, string what, int thick = 1) => Run(x, y, z, what, thick, false);

    /// <summary>The same along z at the column x (a door's second column is x + 1, or x - 1 with thick -1).</summary>
    public void Col(int x, int y, int z, string what, int thick = 1) => Run(x, y, z, what, thick, true);

    private void Run(int x, int y, int z, string what, int thick, bool alongZ)
    {
        var way = alongZ ? Dir.Right : Dir.Forward;
        foreach (var piece in what.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            int step = 10;
            switch (piece[0])
            {
                case 'W': Put("InteriorWallFlat250", x, y, z, way); break;
                case 'G': Put("WindowFlat250", x, y, z, way); break;
                case 'D':
                    Put("SlidingDoorNarrow250", alongZ && thick < 0 ? x - 1 : x, y, !alongZ && thick < 0 ? z - 1 : z, way, tag: piece.Length > 2 ? piece[2..] : "");
                    break;
                case 'P':
                    step = piece.Length > 1 ? int.Parse(piece[1..]) : 1;
                    for (int i = 0; i < step; i++)
                        Put("InteriorWallPillarFlat250", alongZ ? x : x + i, y, alongZ ? z + i : z, way);
                    break;
                case '.': step = int.Parse(piece[1..]); break;
                case '_': break;
                default: throw new ArgumentException($"a run of wall has no piece '{piece}'");
            }
            if (alongZ) z += step; else x += step;
        }
    }

    /// <summary>Floor or roof panels (10 by 10 cells, one thick) over the tiles i0..i1 by k0..k1 at the layer y:
    /// tile (i, k) is the cells 10 i .. 10 i + 9 by 10 k .. 10 k + 9. skip: tiles left out.</summary>
    public void Deck(int i0, int i1, int k0, int k1, int y, Func<int, int, bool>? skip = null, string block = "DeckPanel250", string tag = "")
    {
        for (int i = i0; i <= i1; i++)
            for (int k = k0; k <= k1; k++)
                if (skip == null || !skip(i, k))
                    Put(block, 10 * i, y, 10 * k, tag: tag);
    }

    /// <summary>The middle of a cell, in metres of the grid.</summary>
    public static Vector3D Metres(double x, double y, double z) => new(x * .25, y * .25, z * .25);

    /// <summary>Where the ground falls away under the floor a foundation block gets more of its kind under it, two at
    /// the most. ground: how high the ground is under a place (x, z in metres of the grid), in metres of the grid.</summary>
    public int Prop(Func<double, double, double> ground)
    {
        int added = 0;
        foreach (var p in Parts.Where(p => p.Tag == "foundation").ToList())
        {
            double under = ground(p.At.X * .25 + .125, p.At.Z * .25 + .125);
            for (int n = 1; n <= 2 && under < (p.At.Y - 4 - 10 * (n - 1)) * .25 - .4; n++, added++)
                Put("ArmorCubeLight250", p.At.X - 4, p.At.Y - 4 - 10 * n, p.At.Z - 4, tag: "prop");
        }
        return added;
    }
}

/// <summary>A room animals are kept in: the cells of its inside (x, z from..to; its floor is the top of layer 0),
/// how high it is inside, which animal and how many. Hostile: they go for whoever comes in. Clear: metres at its
/// far (high x) end they keep out of.</summary>
public sealed record PenPlan(string Name, Species Kind, int Count, int X0, int X1, int Z0, int Z1, int High, bool Hostile = false, double Clear = 0);

/// <summary>A button that switches doors on again: the tags of the button, of its timer, of a second timer that the
/// first one starts (a door that has just been switched on opens a moment later, not in the same instant) and of
/// the doors, and what button and timers are called.</summary>
public sealed record Release(string Button, string Timer, string Opener, string[] Doors, string Name);

/// <summary>
/// A flat-topped rise of rock for a station to stand on, in the station's own directions (right = forward x up).
/// Its top is a rectangle around <see cref="Top"/> (half sizes along right and along forward); from the rectangle's
/// edge the rock falls away, <see cref="Rise"/> for every <see cref="Run"/>, in <see cref="Steps"/> layers. Plain
/// numbers: the game side (Game\ServerSide.cs) fills the rock in, box by box.
/// </summary>
public sealed record Mesa(Vector3D Top, Vector3 Forward, Vector3 Up, double HalfX, double HalfZ, double Rise, double Run, int Steps)
{
    public Vector3D Right => Vector3D.Cross(Forward, Up);

    /// <summary>How far the rise's rock stands above a point (of the ground as it was): 0 or less - it does not.</summary>
    public double Over(Vector3D at)
    {
        var d = at - Top;
        double x = Math.Abs(Vector3D.Dot(d, Right)) - HalfX, z = Math.Abs(Vector3D.Dot(d, (Vector3D)Forward)) - HalfZ;
        double outside = Math.Max(0, Math.Max(x, z));
        if (outside > Steps * Run)
            return 0;
        // (Layers of half a metre are less than the rock can show: it lies as a slope, half a layer under the line.)
        return -(outside > 0 ? outside * Rise / Run + Rise / 2 : 0) - Vector3D.Dot(d, (Vector3D)Up);
    }

    /// <summary>The boxes of rock it is made of: the middle of each and its half sizes (right, up, forward). First
    /// the top, in tiles; then layer by layer the strip each layer adds round the one above. No box is longer than
    /// 17 m (a long thin box lying askew in the planet's own grid costs the game far more than its size), boxes
    /// lap over each other by a metre (no seam), and all reach down to the same depth, under the lowest layer.</summary>
    public IEnumerable<(Vector3D Middle, Vector3D Half)> Boxes()
    {
        const double tile = 16, lap = 1, under = 1.5;
        Vector3D r = Right, f = Forward, u = Up;
        var all = new List<(Vector3D, Vector3D)>();
        void Slab(double x0, double x1, double z0, double z1, double top, double deep)
        {
            int nx = Math.Max(1, (int)Math.Ceiling((x1 - x0) / tile)), nz = Math.Max(1, (int)Math.Ceiling((z1 - z0) / tile));
            double sx = (x1 - x0) / nx, sz = (z1 - z0) / nz;
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    double ax = x0 + i * sx - (i > 0 ? lap : 0), bx = x0 + (i + 1) * sx, az = z0 + j * sz - (j > 0 ? lap : 0), bz = z0 + (j + 1) * sz;
                    all.Add((Top + r * ((ax + bx) / 2) + f * ((az + bz) / 2) - u * (top + deep / 2), new Vector3D((bx - ax) / 2, deep / 2, (bz - az) / 2)));
                }
        }
        double bottom = Steps * Rise + 2;
        Slab(-HalfX, HalfX, -HalfZ, HalfZ, 0, bottom);
        for (int k = 1; k <= Steps; k++)
        {
            // (Each strip reaches a little under the layer above it, which is higher there anyway.)
            double x = HalfX + k * Run, z = HalfZ + k * Run, inX = x - Run - under, inZ = z - Run - under, top = k * Rise, deep = bottom - top;
            Slab(-x, x, inZ, z, top, deep);
            Slab(-x, x, -z, -inZ, top, deep);
            Slab(inX, x, -inZ, inZ, top, deep);
            Slab(-x, -inX, -inZ, inZ, top, deep);
        }
        return all;
    }
}

/// <summary>The stations of the contract.</summary>
public static class Stations
{
    public const string Medkit = "3042ad6b-e888-4ee0-9e04-bf7cf77afd4a", SuitPower = "20e40fb1-92ba-47d5-9e15-4cc4353aa6c9", Oxygen = "3a8f0ff6-2c90-47d8-8915-752dbde5dbd5";
    public const string FirstName = "Research Station KR-1";
    /// <summary>The plan of the first station, counted up with every change that is worth putting it up anew for (a
    /// saved game's station of an earlier plan is renewed): 1 the first, 2 timers for its buttons and rock under it,
    /// 3 the landing pad of 20 m by 20 m, 4 a button and a timer of its own for every entry of the screen.</summary>
    public const int FirstPlan = 4;
    public const string DeskName = "Side Contracts Terminal";

    /// <summary>The Side Contracts terminal: one block (Art\blockdefs.py), a grid of its own that stands still. Its
    /// grid's own middle is the block's; the block fills 1 m across, 1.75 m up and 0.5 m front to back about
    /// <see cref="DeskMiddle"/>, and its screen looks the grid's forward way.</summary>
    public static Plan Desk()
    {
        var p = new Plan { Name = DeskName };
        p.Put("KemikDesk", -1, -3, 0, tag: "desk");
        return p;
    }

    /// <summary>The middle of the terminal's foot, from its grid's own middle (metres: right, up, back).</summary>
    public static readonly Vector3D DeskMiddle = new(.125, -.875, .125);

    /// <summary>
    /// The first: a field laboratory, "heavily damaged". A hall of five bays by three (12.5 m by 7.5 m) on a slab of
    /// armour, a walkway to a landing pad of 20 m by 20 m with beacons at its corners, along its edges and at the
    /// walkway's mouth, a mast. The north wall is breached and a
    /// third of the roof is gone; the way in is the missing west wall, off the walkway. Inside: the dissection table
    /// in the middle (two tables back to back, the specimen on them), the screen on the south wall between the
    /// lockers, under it a button for each of its entries and their timers, the container in the north-west corner (the datapads are in it and in two of the lockers), the battery in the
    /// north-east one.
    /// </summary>
    public static Plan First()
    {
        var p = new Plan { Name = FirstName };
        // The slab: the hall, the walkway, the pad, and the foot of the mast.
        for (int i = 0; i < 5; i++) for (int k = 0; k < 3; k++) p.Put("ArmorCubeLight250", 10 * i - 4, -9, 10 * k - 4, tag: "foundation");
        for (int i = -2; i < 0; i++) p.Put("ArmorCubeLight250", 10 * i - 4, -9, 6, tag: "foundation");
        // (The pad: eight blocks by eight, its middle in line with the walkway's.)
        for (int i = -10; i < -2; i++) for (int k = 0; k < 8; k++) p.Put("ArmorCubeLight250", 10 * i - 4, -9, 10 * k - 29, tag: "foundation");
        p.Put("ArmorCubeLight250", -14, -9, -4, tag: "foundation");
        // The north and south walls stand on a skirt outside the slab, the west and east ones on the slab: no two meet in a cell.
        for (int i = 0; i < 5; i++)
        {
            p.Put("ArmorSlab25Light", 10 * i - 4, -9, -5);
            p.Put("ArmorSlab25Light", 10 * i - 4, -9, 26);
            p.Put("InteriorWallFlat250", 10 * i - 4, 1, 26, build: i == 4 ? .5f : 1);
        }
        p.Put("InteriorWallFlat250", -4, 1, -5, build: .6f);
        p.Put("WindowFlat250", 6, 1, -5);
        p.Put("WindowFlat250", 16, 1, -5, build: .45f);
        p.Put("InteriorWallFlatHalf250", 26, 1, -5, build: .35f);      // the breach: what is left of that wall
        p.Put("InteriorWallFlat250", 36, 1, -5);
        p.Put("InteriorWallFlat250", -4, 1, -4, Dir.Right);            // west: the middle bay is the way in
        p.Put("InteriorWallFlat250", -4, 1, 16, Dir.Right);
        for (int k = 0; k < 3; k++) p.Put("InteriorWallFlat250", 45, 1, 10 * k - 4, Dir.Right, build: k == 1 ? .4f : 1);
        // The roof, with three panels gone and two hanging on.
        for (int i = 0; i < 5; i++)
            for (int k = 0; k < 3; k++)
                if ((i, k) is not ((3, 0) or (2, 1) or (4, 2)))
                    p.Put("DeckPanel250", 10 * i - 4, 11, 10 * k - 4, build: (i, k) is (3, 1) ? .3f : (i, k) is (0, 2) ? .5f : 1);
        // South wall, all of it facing into the hall: lockers, the screen and its buttons, lockers.
        p.Put("Locker200", -2, 1, 23, tag: "locker1");
        p.Put("Locker200", 3, 1, 23, tag: "locker2");
        p.Put("Locker200", 35, 1, 23, tag: "locker3");
        p.Put("Locker200", 40, 1, 23, tag: "locker4");
        p.Put("LCDWide300", 14, 4, 25, tag: "screen");
        // One button for every entry of the screen, in a row under it, and under each button its timer: the button
        // triggers the timer, and the timer's own actions put that entry on the screen (Game\Works.cs sets them up;
        // from then on it is the game's blocks alone that work it). Whoever reads the screen looks the grid's
        // backward way, so the grid's right is their left: the first entry's button is the left one to them.
        for (int i = 0; i < Lore.Pages.Length; i++)
        {
            p.Put("Button25", 25 - 2 * i, 3, 25, tag: $"page{i}");
            p.Put("Timer50", 24 - 2 * i, 1, 24, tag: $"timer{i}");
        }
        p.Put("InteriorLight50", 19, 10, 25);
        p.Put("CircuitBreaker", 9, 6, 25);
        // The dissection table, and what stands on it.
        p.Put("Table250", 16, 1, 10);
        p.Put("Table250", 16, 1, 13, Dir.Backward);
        p.Put("Laptop", 16, 5, 10);
        p.Put("TubeRack", 24, 5, 10);
        p.Put("TubeRack", 17, 5, 15);
        p.Put("Laptop", 23, 5, 14, Dir.Backward);
        // North wall: the container, crates, a sink under the windows, the battery.
        p.Put("CargoContainer150", -3, 1, -4, tag: "cargo");
        p.Put("Crate100", 4, 1, -4);
        p.Put("Sink100", 10, 1, -4, Dir.Backward);
        p.Put("Battery250", 35, 1, -4, Dir.Backward, tag: "battery");
        p.Put("Bed200", 37, 1, 8);
        p.Put("TrashBin", 33, 1, 14);
        p.Put("FireExtinguisher", -3, 4, 18, Dir.Right);
        // Lights under what is left of the roof.
        foreach (var (i, k) in new[] { (0, 0), (1, 1), (2, 2), (4, 1) })
            p.Put("LightPanel150", 10 * i - 2, 10, 10 * k - 2, Dir.Down, Dir.Forward);
        // Outside: beacons pointing up - at the four corners of the pad, half way along three of its edges, and one
        // at each side of the walkway's mouth; a last stand of cover walls on the walkway; barrels and crates; the mast.
        foreach (var (x, z) in new[] { (-104, -29), (-27, -29), (-104, 49), (-27, 49), (-66, -29), (-66, 49), (-104, 10), (-27, 3), (-27, 17) })
            p.Put("Spotlight50", x, 1, z, Dir.Up, Dir.Backward);
        p.Put("HalfCoverWall125", -16, 1, 6, Dir.Right);
        p.Put("HalfCoverWall125", -16, 1, 11, Dir.Right, build: .4f);
        p.Put("HalfCoverWall125", -9, 1, 13);
        p.Put("Barrel125", -32, 1, 44);
        p.Put("Barrel125", -36, 1, 45, build: .5f);
        p.Put("Crate100", -41, 1, 47);
        p.Put("Crate100", -24, 1, 6, build: .3f);
        p.Put("Crate100", 26, 1, 2, build: .4f);
        p.Put("Truss250", -14, 1, -4);
        p.Put("Truss250", -14, 11, -4);
        p.Put("Truss250", -14, 21, -4, build: .5f);
        p.Put("Antenna150", -14, 31, 0, build: .4f);       // (a truss is a frame: its rim carries)
        // What the lockers and the container hold.
        p.Stocks.AddRange(
        [
            // (The three datapads are not in one place: the container by the door, and a locker at each end of the south wall.)
            new("locker1", Medkit, 4), new("locker1", Oxygen, 4), new("locker1", "Pad3", 1),
            new("locker2", SuitPower, 4), new("locker2", "Trap", 4),
            new("locker3", "Containment", 2), new("locker3", "Trap", 2),
            new("locker4", Medkit, 2), new("locker4", Oxygen, 2), new("locker4", SuitPower, 2), new("locker4", "Pad2", 1),
            new("cargo", "Pad1", 1),
        ]);
        // On the tables' top (its upper face), in their middle.
        p.Spots["specimen"] = new Vector3D(20.5 * .25, 4 * .25 + .125, 12.5 * .25);
        return p;
    }

    public const string SecondName = "Containment Centre KC-2";
    /// <summary>The plan of the second station, counted up as the first one's is.</summary>
    public const int SecondPlan = 1;
    public const string RocketLauncher = "081f7c14-9d34-4552-9fae-27600e9311eb", Rocket = "248b2687-a9c6-4806-8c55-d0fe4ba65784";

    /// <summary>
    /// The second: the containment centre, in good repair. 57 m long and 28 m wide on two storeys, with a hall of
    /// 30 m by 28 m and 8 m high at its far end; a landing pad of 20 m by 20 m before its door. All of it stands on
    /// tiles of 2.5 m (tile i, k: the cells 10 i .. 10 i + 9 by 10 k .. 10 k + 9; x runs from the door to the hall,
    /// z across). Layers: the floor's top is 0, the lower storey 1..10, the upper floor 11, the upper storey 12..21,
    /// the roof 22; the hall goes on to 32 under a roof at 33.
    ///
    /// Down the middle runs the spine, 7 m wide (z 1..28): the airlock (x 1..18), the lobby with the stairs
    /// (20..99), the Tricheliped run across its whole width (101..148) - the only way on -, the east hall with the
    /// second stairs (150..228), and the door to the Windmare hall. Above it a gallery, from the windows over the
    /// main door to the run; above the run the atmospheric control room, from which the run's doors are released
    /// and the run is purged; beyond it a second gallery, with a window into the hall and the hall door's release.
    /// To the north (z -40..-1) and the south (z 30..69) of the spine, behind glass on both storeys, the animals'
    /// rooms, two storeys high: the Glimmerwing aviary, the Skrillhop hall and the Vorathorn grove to the north, the
    /// Tricheliped hatchery to the south. Between them narrow lock chambers (x 60..69, 150..159), entered from
    /// the spine, whose inner doors are shut and switched off until the button beside them is pressed. The
    /// laboratory with an office over it, the armoury with quarters over it, the power room with the records over
    /// it and the store with the medical bay over it fill the rest.
    /// Walls never share a cell: rows along x (z = -41, 0, 29, 70) own their whole line, columns along z stand
    /// between them; where a wall is two storeys high the floor between the storeys - or, outside, a ledge of the
    /// same panels - closes the one layer between its two panels.
    /// </summary>
    public static Plan Second()
    {
        var p = new Plan { Name = SecondName };
        const int L = 1, U = 12, T = 23;
        const Dir East = Dir.Right, West = Dir.Left, South = Dir.Backward;
        static string W(int n) => string.Join(' ', Enumerable.Repeat("W", n));
        static string G(int n) => string.Join(' ', Enumerable.Repeat("G", n));

        // ---- the ground: a slab under all of it with a walk of 2.25 m along its long sides; the walkway; the pad
        p.Deck(0, 35, -5, 7, -9, block: "ArmorCubeLight250", tag: "foundation");
        p.Deck(-4, -1, 1, 2, -9, block: "ArmorCubeLight250", tag: "foundation");
        p.Deck(-12, -5, -2, 5, -9, block: "ArmorCubeLight250", tag: "foundation");

        // ---- the outer rows, north and south; the hall's three outer walls and its wall above the roofs
        foreach (int y in new[] { L, U })
        {
            p.Row(0, y, -41, W(23));
            p.Row(0, y, 70, W(23));
        }
        foreach (int y in new[] { L, U, T })
        {
            p.Row(230, y, -41, W(12) + " P");
            p.Row(230, y, 70, W(12) + " P");
            p.Col(350, y, -40, W(11));
        }
        p.Col(229, T, -40, W(11));

        // ---- the spine's north row: the power room's door, glass on the aviary, the lock, glass on the Skrillhop
        // hall, the run's wall, the second lock, glass on the grove
        p.Row(0, L, 0, $"P D:power P9 {G(4)} D:lock_north_1 G G W {W(5)} D:lock_north_2 {G(6)} W");
        p.Row(0, U, 0, $"P D:records P9 {G(4)} W {G(3)} {G(5)} W {G(6)} W");
        // ---- and its south row: the store, the laboratory, the lock, glass on the hatchery, the armoury
        p.Row(0, L, 29, "P D:stores P9", -1);
        p.Row(20, L, 29, "G D:lab G G");
        p.Row(60, L, 29, "D:lock_south", -1);
        p.Row(70, L, 29, $"{G(3)} {W(5)} W");
        p.Row(160, L, 29, "W W D:armoury W W W");
        p.Row(220, L, 29, "W");
        p.Row(0, U, 29, "P D:medbay P9", -1);
        p.Row(20, U, 29, "W D:office W W");
        p.Row(60, U, 29, $"W {G(3)} {G(5)} W");
        p.Row(160, U, 29, "W W D:quarters W W W");
        p.Row(220, U, 29, "W");

        // ---- the columns. The west front with the way in; the airlock's inner wall
        foreach (int y in new[] { L, U })
            foreach (int x in new[] { 0, 19 })
            {
                p.Col(x, y, -40, W(4));
                p.Col(x, y, 30, W(4));
            }
        p.Col(0, L, 1, "W D:entrance P8");
        p.Col(0, U, 1, "P4 G G P4");
        p.Col(19, L, 1, "W D:inner P8", -1);
        // The walls of the lock chambers and of the rooms beside them; four of them have an inner door.
        foreach (int x in new[] { 60, 69, 150, 159, 220, 229 })
        {
            p.Col(x, L, -40, x == 60 ? "W D:aviary W W" : x == 69 ? "W W D:skrillhops W" : x == 159 ? "W D:grove W W" : W(4), x == 60 ? -1 : 1);
            p.Col(x, L, 30, x == 69 ? "W D:hatchery W W" : W(4));
            p.Col(x, U, -40, W(4));
            p.Col(x, U, 30, W(4));
        }
        // The run: a door and a window at each end, not in line; over it the control room, entered from the gallery.
        p.Col(100, L, 1, "P4 D:run_west G P4", -1);
        p.Col(100, U, 1, "P4 D:control W P4", -1);
        p.Col(149, L, 1, "P4 G D:run_east P4");
        p.Col(149, U, 1, "P4 W W P4");
        // The hall's door; over it the gallery looks into the hall through glass.
        p.Col(229, L, 1, "P9 D:hall P9", -1);
        p.Col(229, U, 1, "P4 G G P4");

        // ---- floors between the storeys (none over the animals' rooms, none where the stairs come up), ledges, roofs
        p.Deck(0, 22, 0, 2, 11, (i, k) => k == 1 && i is 4 or 5 or 17 or 18);
        p.Deck(0, 1, -4, -1, 11);
        p.Deck(0, 5, 3, 6, 11);
        p.Deck(16, 21, 3, 6, 11);
        foreach (int i in new[] { 6, 15, 22 })
        {
            p.Deck(i, i, -4, -1, 11);
            p.Deck(i, i, 3, 6, 11);
        }
        p.Deck(0, 35, -5, -5, 11);
        p.Deck(0, 35, 7, 7, 11);
        p.Deck(35, 35, -4, 6, 11);
        p.Deck(0, 22, -5, 7, 22);
        p.Deck(23, 35, -5, -5, 22);
        p.Deck(23, 35, 7, 7, 22);
        p.Deck(35, 35, -4, 6, 22);
        p.Deck(23, 35, -5, 7, 33);

        // ---- the stairs (up towards the hall), a rail round each stair well
        foreach (int x in new[] { 40, 170 })
        {
            p.Put("Stairs500", x, L, 10, West);
            p.Put("Handrail250", x, U, 9, East);
            p.Put("Handrail250", x + 10, U, 9, East);
            p.Put("Handrail250", x, U, 20, East);
            p.Put("Handrail250", x + 10, U, 20, East);
            p.Put("Handrail250", x - 1, U, 10);
        }

        // ---- the airlock: the survival kit, lockers
        p.Put("SurvivalKit250", 12, L, 3, tag: "kit");
        p.Put("Locker200", 11, L, 26, tag: "locker_a1");
        p.Put("Locker200", 15, L, 26, tag: "locker_a2");
        // ---- the power room and the store
        p.Put("Battery250", 2, L, -39, South, tag: "battery");
        p.Put("Battery250", 2, L, -28, South, tag: "battery");
        p.Put("OxygenTank150", 12, L, -39);
        p.Put("CircuitBreaker", 14, 5, -1);      // (looking north into the room: its back, where it is held, to the wall)
        p.Put("CargoContainer250", 2, L, 58, tag: "cargo_store");
        p.Put("Crate100", 13, L, 64);
        p.Put("Crate100", 13, L, 60);
        p.Put("Barrel125", 14, L, 52);
        p.Put("Barrel125", 14, L, 47);
        // ---- the lobby
        p.Put("LCDFlat250", 20, L, 1, East, tag: "sign_lobby");
        p.Put("LCDFlat250", 90, L, 1, South, tag: "sign_run");
        p.Put("TrashBin", 20, L, 26);
        p.Put("FireExtinguisher", 20, 4, 23, East);
        // ---- the control room over the run: three buttons on its far wall, each on its timer, and what they do
        p.Put("LCDWide300", 148, 16, 6, West, tag: "sign_control");
        foreach (var (name, z) in new[] { ("run", 10), ("oxygen", 13), ("vacuum", 16) })
        {
            p.Put("Button25", 148, 14, z, West, tag: "button_" + name);
            p.Put("Timer50", 147, U, z, tag: "timer_" + name);
        }
        p.Put("Timer50", 145, U, 10, tag: "opener_run");
        p.Put("Table250", 120, U, 12);
        p.Put("Laptop", 121, 16, 12);
        p.Put("Laptop", 126, 16, 12);
        p.Put("CargoContainer150", 102, U, 21, tag: "cargo_control");
        // ---- the east hall, and the gallery over it with the hall door's button
        p.Put("LCDFlat250", 218, L, 28, tag: "sign_hall");
        p.Put("Button25", 228, 14, 3, West, tag: "button_hall");
        p.Put("Timer50", 227, U, 2, tag: "timer_hall");
        p.Put("Timer50", 225, U, 2, tag: "opener_hall");
        // ---- the lock chambers: beside each inner door its button, on the floor its timer
        p.Put("Button25", 61, 4, -33, East, tag: "button_aviary");
        p.Put("Timer50", 61, L, -36, tag: "timer_aviary");
        p.Put("Timer50", 63, L, -36, tag: "opener_aviary");
        p.Put("Button25", 68, 4, -9, West, tag: "button_skrillhops");
        p.Put("Timer50", 67, L, -8, tag: "timer_skrillhops");
        p.Put("Timer50", 65, L, -8, tag: "opener_skrillhops");
        p.Put("Button25", 68, 4, 38, West, tag: "button_hatchery");
        p.Put("Timer50", 67, L, 36, tag: "timer_hatchery");
        p.Put("Timer50", 65, L, 36, tag: "opener_hatchery");
        p.Put("Button25", 158, 4, -19, West, tag: "button_grove");
        p.Put("Timer50", 157, L, -18, tag: "timer_grove");
        p.Put("Timer50", 155, L, -18, tag: "opener_grove");
        // ---- over the power room the records room, over the store the medical bay
        p.Put("Table250", 6, U, -24);
        p.Put("Laptop", 7, 16, -24);
        p.Put("Locker200", 2, U, -40, South, tag: "locker_records");
        p.Put("Locker200", 7, U, -40, South, tag: "locker_records2");
        p.Put("Bed200", 2, U, 62);
        p.Put("Bed200", 2, U, 50);
        p.Put("Locker200", 12, U, 67, tag: "locker_med");
        p.Put("Sink100", 14, U, 30, South);
        // ---- the laboratory, the office over it
        p.Put("Table250", 40, L, 45);
        p.Put("Table250", 40, L, 48, South);
        p.Put("Laptop", 40, 5, 45);
        p.Put("TubeRack", 48, 5, 45);
        p.Put("TubeRack", 41, 5, 50);
        p.Put("Laptop", 47, 5, 49, South);
        p.Put("Sink100", 22, L, 30, South);
        p.Put("Locker200", 22, L, 67, tag: "locker_lab1");
        p.Put("Locker200", 27, L, 67, tag: "locker_lab2");
        p.Put("CargoContainer150", 52, L, 62, tag: "cargo_lab");
        p.Put("Table250", 42, U, 50);
        p.Put("Laptop", 43, 16, 50);
        p.Put("Locker200", 22, U, 67, tag: "locker_office");
        p.Put("Bed200", 50, U, 62);
        // ---- the armoury, the quarters over it
        for (int i = 0; i < 4; i++)
            p.Put("Locker200", 162 + 5 * i, L, 67, tag: $"locker_arms{i + 1}");
        p.Put("CargoContainer250", 205, L, 58, tag: "cargo_arms");
        p.Put("Crate100", 196, L, 66);
        p.Put("Crate100", 162, L, 32);
        for (int i = 0; i < 4; i++)
            p.Put("Bed200", 162 + 12 * i, U, 62);
        p.Put("Locker200", 212, U, 67, tag: "locker_quarters1");
        p.Put("Locker200", 217, U, 62, West, tag: "locker_quarters2");
        p.Put("Table250", 196, U, 42);
        p.Put("CoffeeMaker", 197, 16, 42);
        // ---- in each animals' room, high on its far wall, a board with its name
        p.Put("LCDWide500", 30, U, -40, South, tag: "sign_aviary");
        p.Put("LCDWide500", 100, U, -40, South, tag: "sign_skrillhops");
        p.Put("LCDWide500", 180, U, -40, South, tag: "sign_grove");
        p.Put("LCDWide500", 100, U, 69, tag: "sign_hatchery");

        // ---- lights: under every second tile of the spine on both storeys, in every room, in the hall
        for (int i = 2; i <= 22; i += 2)
        {
            p.Put("LightPanel150", 10 * i + 2, 10, 2, Dir.Down, Dir.Forward);
            p.Put("LightPanel150", 10 * i + 2, 10, 22, Dir.Down, Dir.Forward);
            p.Put("LightPanel150", 10 * i + 2, 21, 12, Dir.Down, Dir.Forward);
            p.Put("LightPanel150", 10 * i + 2, 21, -22, Dir.Down, Dir.Forward);
            p.Put("LightPanel150", 10 * i + 2, 21, 48, Dir.Down, Dir.Forward);
        }
        foreach (var (x, z) in new[] { (8, 12), (8, -12), (8, 48), (32, 48), (52, 48), (172, 48), (202, 48), (62, -22), (62, 48), (152, -22) })
            p.Put("LightPanel150", x, 10, z, Dir.Down, Dir.Forward);
        foreach (int z in new[] { 12, -12, 48 })
            p.Put("LightPanel150", 8, 21, z, Dir.Down, Dir.Forward);
        for (int i = 24; i <= 34; i += 2)
            for (int k = -4; k <= 6; k += 2)
                p.Put("LightPanel150", 10 * i + 2, 32, 10 * k + 2, Dir.Down, Dir.Forward);
        // ---- outside: beacons at the pad's corners and half way along its edges, and at the walkway's mouth
        foreach (var (x, z) in new[] { (-120, -20), (-42, -20), (-120, 58), (-42, 58), (-81, -20), (-81, 58), (-120, 19), (-42, 8), (-42, 30) })
            p.Put("Spotlight50", x, L, z, Dir.Up, South);

        // ---- the animals' rooms
        p.Pens.AddRange(
        [
            new("the Glimmerwing aviary", Species.Glimmerwing, 8, 20, 59, -40, -1, 21),
            new("the Skrillhop hall", Species.Skrillhop, 4, 70, 149, -40, -1, 21),
            new("the Vorathorn grove", Species.Vorathorn, 5, 160, 219, -40, -1, 21),
            new("the Tricheliped hatchery", Species.Tricheliped, 16, 70, 149, 30, 69, 21, true),
            new(RunName, Species.Tricheliped, 12, 101, 148, 1, 28, 10, true),
            new("the Windmare hall", Species.Windmare, 24, 230, 349, -40, 69, 32, false, 6),
        ]);
        // ---- what is shut and switched off, and the buttons that switch it on again
        p.Locked.AddRange(["run_west", "run_east", "hall", "aviary", "skrillhops", "hatchery", "grove"]);
        p.Releases.AddRange(
        [
            new("button_run", "timer_run", "opener_run", ["run_west", "run_east"], "Release the run's doors"),
            new("button_hall", "timer_hall", "opener_hall", ["hall"], "Release the Windmare hall's door"),
            new("button_aviary", "timer_aviary", "opener_aviary", ["aviary"], "Release the aviary's door"),
            new("button_skrillhops", "timer_skrillhops", "opener_skrillhops", ["skrillhops"], "Release the Skrillhop hall's door"),
            new("button_hatchery", "timer_hatchery", "opener_hatchery", ["hatchery"], "Release the hatchery's door"),
            new("button_grove", "timer_grove", "opener_grove", ["grove"], "Release the grove's door"),
        ]);
        foreach (var (tag, name) in new[]
                 {
                     ("entrance", "Main door"), ("inner", "Airlock, inner door"), ("power", "Power room"), ("stores", "Store"), ("lab", "Laboratory"), ("office", "Office"),
                     ("armoury", "Armoury"), ("quarters", "Quarters"), ("records", "Records"), ("medbay", "Medical bay"), ("control", "Atmospheric control"), ("lock_north_1", "North lock 1"), ("lock_north_2", "North lock 2"),
                     ("lock_south", "South lock"), ("run_west", "Tricheliped run, west door"), ("run_east", "Tricheliped run, east door"), ("hall", "Windmare hall"),
                     ("aviary", "Glimmerwing aviary"), ("skrillhops", "Skrillhop hall"), ("hatchery", "Tricheliped hatchery"), ("grove", "Vorathorn grove"),
                     ("button_oxygen", PurgeOxygen), ("timer_oxygen", PurgeOxygen), ("button_vacuum", PurgeVacuum), ("timer_vacuum", PurgeVacuum),
                 })
            p.Names[tag] = name;
        foreach (var (tag, text, font) in Lore.Signs)
            p.Signs[tag] = (text, font);

        // ---- what the lockers and containers hold
        p.Stocks.AddRange(
        [
            new("locker_a1", Medkit, 4), new("locker_a1", Oxygen, 4), new("locker_a1", SuitPower, 4),
            new("locker_a2", "Trap", 4), new("locker_a2", Medkit, 2),
            new("cargo_store", "Containment", 2), new("cargo_store", Oxygen, 6), new("cargo_store", SuitPower, 6),
            new("locker_lab1", "Trap", 4), new("locker_lab1", "Pad8", 1),
            new("locker_lab2", Medkit, 3), new("locker_lab2", "Containment", 1),
            new("cargo_lab", "Pad4", 1), new("cargo_lab", "Trap", 2),
            new("locker_office", "Pad6", 1), new("locker_office", SuitPower, 2),
            new("cargo_control", Medkit, 2), new("cargo_control", Oxygen, 2),
            new("locker_arms1", RocketLauncher, 1), new("locker_arms1", Rocket, 4),
            new("locker_arms2", RocketLauncher, 1), new("locker_arms2", Rocket, 4),
            new("locker_arms3", RocketLauncher, 1), new("locker_arms3", Rocket, 4),
            new("locker_arms4", Medkit, 4), new("locker_arms4", SuitPower, 4),
            new("cargo_arms", "Saddle", 2), new("cargo_arms", Rocket, 8), new("cargo_arms", Oxygen, 4),
            new("locker_quarters1", "Pad5", 1), new("locker_quarters1", Medkit, 2),
            new("locker_quarters2", Oxygen, 2), new("locker_quarters2", SuitPower, 2),
            new("locker_records", SuitPower, 3), new("locker_records2", Oxygen, 3),
            new("locker_med", Medkit, 6),
        ]);
        // Before the main door, on the walkway: where the objective's marker is, and where arriving counts.
        p.Spots["entrance"] = Plan.Metres(-8, 6, 15.5);
        p.Spots["hall"] = Plan.Metres(240, 6, 15);
        return p;
    }

    public const string RunName = "the Tricheliped run", PurgeOxygen = "Purge the run: flood with oxygen", PurgeVacuum = "Purge the run: vent to vacuum";
}
