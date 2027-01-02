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
    /// <summary>Places the contract needs, in metres of the grid: "next", "prev" (the screen's buttons), "specimen".</summary>
    public readonly Dictionary<string, Vector3D> Spots = new();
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
    /// 3 the landing pad of 20 m by 20 m.</summary>
    public const int FirstPlan = 3;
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
    /// in the middle (two tables back to back, the specimen on them), the screen with its two buttons on the south
    /// wall between the lockers, the container in the north-west corner (the datapads are in it and in two of the lockers), the battery in the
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
        // The two buttons side by side, beside the screen; each is wired to a timer of its own, under the screen
        // (Game\Works.cs: the button triggers the timer, the timer turns the page). Whoever reads the screen looks
        // the grid's backward way, so the grid's right is their left: "previous" is the left one of the two to them.
        p.Put("Button25", 27, 6, 25, tag: "next");
        p.Put("Button25", 29, 6, 25, tag: "prev");
        p.Put("Timer50", 16, 1, 24, tag: "timer_next");
        p.Put("Timer50", 22, 1, 24, tag: "timer_prev");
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
        // (A button fills one cell, and that cell is not its own middle.)
        p.Spots["next"] = Plan.Metres(27, 6, 25);
        p.Spots["prev"] = Plan.Metres(29, 6, 25);
        // On the tables' top (its upper face), in their middle.
        p.Spots["specimen"] = new Vector3D(20.5 * .25, 4 * .25 + .125, 12.5 * .25);
        return p;
    }
}
