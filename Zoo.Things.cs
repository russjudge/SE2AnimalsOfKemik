using Keen.VRage.Library.Mathematics;

namespace SE2AnimalsOfKemik;

public sealed partial class Zoo
{
    // ------------------------------------------------------------------ what the player asks for

    private void Obey(Order o)
    {
        if (_view is not { } view) return;
        var up = UpAt(view.At);
        var look = Level((Vector3D)view.Look, up);
        if (look.Length() < .5) look = Any(up);
        switch (o.What)
        {
            case Ask.Clear:
                Clear();
                _skyAfter = Now + 30; // the Leviathan too, for half a minute
                log("All animals and things removed.");
                break;
            case Ask.Roam:
                Roam = !Roam;
                log(Roam ? "Animals now roam Kemik by themselves." : "Animals no longer appear by themselves.");
                Board.Events.Enqueue(new Event(Roam ? "trap_dock" : "hatch_close", view.At, 1));
                break;
            case Ask.Summon:
                var kind = (Species)(_next++ % 6);
                switch (kind)
                {
                    case Species.Tricheliped: Burrowed(OnGround(view.At + look * 25)); break;
                    case Species.Vorathorn: Grove(OnGround(view.At + look * 30)); break;
                    case Species.Windmare: Mares(OnGround(view.At + look * 60), Tuning.WindmareHerd); break;
                    case Species.Skrillhop: Flock(OnGround(view.At + look * 40)); break;
                    case Species.Glimmerwing: for (int i = 0; i < 3; i++) Dragonfly(Around(OnGround(view.At + look * 15), 1, 8)); break;
                    case Species.Leviathan:
                        if (Beasts.FirstOrDefault(b => b.Kind == Species.Leviathan) is { } l) { if (l.State == "cruise") Dive(l); }
                        else Sky();
                        break;
                }
                log($"Summoned: {kind}.");
                break;
            case Ask.Breach:
                Breach(Beasts.FirstOrDefault(b => b.Kind == Species.Leviathan) ?? Sky(), view);
                break;
            case Ask.Dive:
                if (Beasts.FirstOrDefault(b => b.Kind == Species.Leviathan) is { State: "cruise" } lev) Dive(lev);
                break;
            case Ask.ThrowTrap:
                // Where these are items, the key hands some out instead (they are thrown from the hand).
                if (world.Give("Trap"))
                {
                    world.Give("Trap"); world.Give("Trap");
                    Board.Notes.Enqueue("Three animal traps are in your inventory. Take one in the hand like a grenade.");
                    log("Test key: three animal traps into the inventory.");
                    break;
                }
                // (The model rests as its movement ends, its field up: a trap that has caught nothing shows the start of it.)
                var t = new Thing(++_ids, "Trap") { At = view.Eyes + (Vector3D)view.Look * .6, Up = up, Facing = look, State = "fly", Clip = "activate", Rate = 0 };
                t.Vel = (Vector3D)view.Look * 13 + up * 3;
                Things.Add(t);
                break;
            case Ask.PlaceContainment:
                if (world.Give("Containment"))
                {
                    world.Give("Saddle");
                    Board.Notes.Enqueue("An animal containment and a Windmare saddle are in your inventory. Each is taken in the hands like a tool.");
                    log("Test key: a containment and a saddle into the inventory.");
                    break;
                }
                // (The model rests with its hatch open, the end of that movement: a new one is shut, the start of it.)
                Things.Add(new Thing(++_ids, "Containment") { At = OnGround(view.At + look * 2.8), Up = up, Facing = -look, State = "closed", Clip = "open_hatch", Rate = 0 });
                Say("thud", view.At + look * 2.8, .8);
                break;
            case Ask.Saddle:
                Beast? mare = null;
                double near = 6;
                foreach (var b in Beasts)
                    if (b.Kind == Species.Windmare && !b.Saddled && !b.Dead && Vector3D.Distance(b.At, view.At) is var d && d < near) (mare, near) = (b, d);
                if (mare == null)
                {
                    // (Asked with the saddle in the hands: said. Asked with the key for what is near: not.)
                    if (o.Id == 1) Board.Notes.Enqueue("No Windmare within reach to put the saddle on.");
                    break;
                }
                PutSaddleOn(mare);
                break;
            case Ask.Use:
                Use(view, up, look);
                break;
            case Ask.UseAimed:
                // The game's own key for using things, on what the player aims at (and only if that is still so).
                if (o.Id <= -900000) UseElsewhere?.Invoke(o.Id);
                else if (Aimed(view) is { } aimed && IdOf(aimed.On!) == o.Id) Do(aimed, view, look);
                break;
            case Ask.Drop:
                // The key that empties the hands: what is carried before the player is put down.
                if (Carried != null) PutDown(view, look);
                break;
            case Ask.Unsaddle: Unsaddle(view, o.Id); break;
            case Ask.Dismount: Dismount(); break;
            case Ask.Mount:
                // The player sat down in a saddle with the game's own key.
                if (Mount == null && Beasts.FirstOrDefault(b => b.Id == o.Id) is { Saddled: true, Dead: false } into) GetOn(into, "Mounted (sat down in the saddle).");
                break;
            case Ask.Hitch: Hitch(view); break;
        }
    }

    /// <summary>A saddle from the inventory (where saddles are items) goes onto this Windmare.</summary>
    private void PutSaddleOn(Beast mare)
    {
        if (!world.Take("Saddle"))
        {
            Board.Notes.Enqueue("You need a Windmare Saddle in your inventory (made in a Gear Forge).");
            return;
        }
        mare.Saddled = true;
        mare.Herd?.Members.Remove(mare);
        mare.Herd = null;
        mare.State = "";
        Say("trap_dock", mare.Middle, 1);
        log("A Windmare is saddled.");
        // The saddle is on the Windmare now, not in the hands.
        if (world.Holds("Saddle")) Board.Unhand = true;
    }

    // ------------------------------------------------------------------ what a saved game keeps

    private static string N(double v, string f = "0.#") => v.ToString(f, System.Globalization.CultureInfo.InvariantCulture);
    private static string P(Vector3D v, string f = "0.#") => $"{N(v.X, f)},{N(v.Y, f)},{N(v.Z, f)}";

    /// <summary>What is to be there again when a saved game is loaded, as one short line: whether animals roam, the
    /// saddled Windmares (where, which way they face, where they are tied) and the containment vessels that stand
    /// (where, how, open or shut, what is inside). Empty: nothing. Read back by <see cref="Restore"/>.</summary>
    public string Keep()
    {
        var parts = new List<string>();
        foreach (var b in Beasts)
            if (b.Kind == Species.Windmare && b.Saddled && !b.Dead && !b.Done && parts.Count < 12)
                parts.Add($"m{P(b.At)},{P(b.Facing, "0.##")},{(b.Hitched ? P(b.Post) : "")}");
        // (A containment that is carried is written down as standing where it is: on the ground under it.)
        foreach (var t in Things)
            if (t.Model == "Containment" && !t.Gone && parts.Count < 24)
                parts.Add($"c{P(ReferenceEquals(t, Carried) ? Floor(t.At, UpAt(t.At)) : t.At)},{P(t.Facing, "0.##")},{(t.Open ? 1 : 0)},{(t.Captive is { Dead: false } inside ? inside.Kind.ToString() : "")}");
        return parts.Count == 0 && !Roam ? "" : $"1|{(Roam ? "r1" : "r0")}|{string.Join("|", parts)}".TrimEnd('|');
    }

    /// <summary>Changes when something is saddled or unsaddled, set down or taken up, caught or let go: then what is
    /// kept is written down at once, not at the next turn.</summary>
    public int KeepMark => (Roam ? 1 : 0) + 2 * Beasts.Count(b => b.Kind == Species.Windmare && b.Saddled && !b.Dead) + 64 * Things.Count(t => t.Model == "Containment" && !t.Gone)
        + 4096 * Things.Count(t => t.Model == "Containment" && t.Captive != null) + 262144 * Things.Count(t => t.Model == "Containment" && t.Open) + (Carried != null ? 16777216 : 0)
        + 33554432 * Beasts.Count(b => b.Hitched);

    /// <summary>Puts back what <see cref="Keep"/> wrote down. What can't be read is left out.</summary>
    public void Restore(string kept)
    {
        var parts = kept.Split('|');
        if (parts.Length < 2 || parts[0] != "1") return;
        int mares = 0, vessels = 0;
        foreach (var part in parts.Skip(1))
            try
            {
                if (part is "r1" or "r0") { Roam = part == "r1"; continue; }
                var f = part[1..].Split(',');
                double D(int i) => double.Parse(f[i], System.Globalization.CultureInfo.InvariantCulture);
                Vector3D at = new(D(0), D(1), D(2)), way = new(D(3), D(4), D(5));
                var up = UpAt(at);
                way = Level(way, up);
                way = way.Length() < .5 ? Any(up) : Vector3D.Normalize(way);
                if (part[0] == 'm')
                {
                    var b = Add(Species.Windmare, at);
                    (b.Saddled, b.Facing, b.State, b.Health) = (true, way, "", Tuning.WindmareHealth);
                    Play(b, "idle", "mare_idle", .5);
                    if (f.Length >= 9 && f[6] != "") (b.Hitched, b.Post) = (true, new Vector3D(D(6), D(7), D(8)));
                    mares++;
                }
                else if (part[0] == 'c')
                {
                    bool open = f[6] == "1";
                    // (The model rests with its hatch open, the end of that movement: a shut one shows the start of it.)
                    var v = new Thing(++_ids, "Containment") { At = at, Up = up, Facing = way, State = "closed", Open = open, Clip = open ? "rest" : "open_hatch", Rate = 0 };
                    Things.Add(v);
                    if (!open && f.Length > 7 && Enum.TryParse<Species>(f[7], out var kind) && kind is Species.Tricheliped or Species.Glimmerwing)
                    {
                        var inside = Add(kind, at);
                        (inside.State, inside.Keeper, v.Captive) = ("caught", v, inside);
                        Play(inside, kind == Species.Tricheliped ? "scuttle" : "forward_flight", "", 0, .25, 0, true);
                    }
                    vessels++;
                }
            }
            catch (Exception e) when (e is FormatException or IndexOutOfRangeException or OverflowException)
            {
                log($"A line of the saved game's animals can't be read ('{part}'): left out.");
            }
        if (mares + vessels > 0)
            log($"From the saved game: {mares} saddled Windmare{(mares == 1 ? "" : "s")}, {vessels} containment vessel{(vessels == 1 ? "" : "s")}{(Roam ? "; animals roam" : "")}.");
    }

    /// <summary>The player has a saddle in their hands (and nothing carried): Windmares can be aimed at.</summary>
    private bool _saddleInHand;

    /// <summary>How a thing or an animal that is aimed at is named to the client: as it is drawn (things below zero).</summary>
    private static int IdOf(object on) => on is Thing t ? -t.Id : ((Beast)on).Id;

    /// <summary>What the use key would do now: "pickup", "drop", "dock", "open", "close", or null. (Getting on and
    /// off a Windmare is the game's own: its key for sitting down, on the saddle, and for getting up.)</summary>
    private (string What, object? On)? Usable(PlayerView view)
    {
        if (Mount != null) return NoSeats ? ("dismount", Mount) : null;
        Thing? vessel = null;
        double near = 3.6;
        foreach (var t in Things)
            if (t.Model == "Containment" && !ReferenceEquals(t, Carried) && Vector3D.Distance(t.At, view.At) is var d && d < near) (vessel, near) = (t, d);
        if (Carried != null)
            return vessel is { Captive: null, Open: false } && Carried is { Model: "Trap", Captive: not null } ? ("dock", vessel) : ("drop", Carried);
        Thing? trap = null;
        double reach = 2.6;
        foreach (var t in Things)
            if (t.Model == "Trap" && t.State is "idle" or "hold" && Vector3D.Distance(t.At, view.At) is var d && d < reach) (trap, reach) = (t, d);
        if (trap != null) return ("pickup", trap);
        if (vessel != null) return (vessel.Open ? "close" : "open", vessel);
        // (Only where the game's seat on the Windmare could not be had: then this key gets you on and off.)
        if (NoSeats)
            foreach (var b in Beasts)
                if (b.Saddled && !b.Dead && Vector3D.Distance(b.At, view.At) < 4.5) return ("mount", b);
        return null;
    }

    /// <summary>The game's seats on the Windmares are not to be had (told by the game side): the use key mounts.</summary>
    public bool NoSeats;

    private string? Hint() => _view != null && Usable(_view) is { } u ? u.What : null;

    /// <summary>The trap or containment the player looks straight at, within reach, and what using it would do:
    /// "pickup", "dock", "open", "close", "fold" or "carry" - or, with a saddle in the hands, the Windmare they look at:
    /// "saddle". Null: none, or nothing to do with it (or the player rides).</summary>
    private (string What, object? On)? Aimed(PlayerView view)
    {
        if (Mount != null || !view.OnFoot) return null;
        Vector3D eyes = view.Eyes, look = Vector3D.Normalize((Vector3D)view.Look);
        Thing? hit = null;
        double near = Reach;
        bool door = false;
        foreach (var t in Things)
        {
            if (ReferenceEquals(t, Carried)) continue;
            if (t.Model == "Containment")
            {
                // Its hatch is one thing to aim at and the rest of it another. (Sizes: the model's own, Art\itemdefs;
                // ahead is where the hatch is. Open, the hatch stands out to the right of the opening.)
                double? body = Box(eyes, look, t, new Vector3D(.72, .75, .78), new Vector3D(0, .72, -.12));
                double? hatch = Box(eyes, look, t, new Vector3D(.70, .70, .24), new Vector3D(0, .76, .90));
                if (t.Open && Box(eyes, look, t, new Vector3D(.36, .68, .64), new Vector3D(.87, .76, 1.59)) is { } leaf && !(hatch < leaf)) hatch = leaf;
                if (hatch is { } h && h < near && !(body < h)) (hit, near, door) = (t, h, true);
                else if (body is { } bd && bd < near) (hit, near, door) = (t, bd, false);
            }
            else if (t.Model == "Trap" && t.State is "idle" or "hold")
            {
                // (One that holds an animal has its field about it, a metre across.)
                if (Ball(eyes, look, t.At + t.Up * (t.State == "hold" ? .5 : .15), t.State == "hold" ? .62 : .42) is { } d && d < near) (hit, near, door) = (t, d, false);
            }
        }
        if (_saddleInHand)
        {
            // The whole of a Windmare that has no saddle yet: head to the root of its tail (Windmare.json: 1.1 m
            // wide, 2.5 m high, its head 2.2 m before its feet).
            Beast? mare = null;
            foreach (var b in Beasts)
                if (b.Kind == Species.Windmare && !b.Saddled && !b.Dead && !b.Hidden && b.Keeper == null
                    && Box(eyes, look, b.At, b.Facing, b.Up, new Vector3D(.6, 1.25, 1.9), new Vector3D(0, 1.22, .3)) is { } d && d < near) (mare, near) = (b, d);
            if (mare != null) return ("saddle", mare);
        }
        else if (Carried == null)
        {
            // A saddled Windmare's head and neck, and its hindquarters: told to stay, or to follow again. (The
            // saddle between them is the game's: its own key sits you down there.)
            Beast? mare = null;
            foreach (var b in Beasts)
                if (b.Kind == Species.Windmare && b.Saddled && !b.Dead && !b.Hidden && b.Keeper == null && b.State == "")
                    foreach (var (half, middle) in new[] { (new Vector3D(.55, 1.25, .8), new Vector3D(0, 1.3, 1.5)), (new Vector3D(.55, .9, .45), new Vector3D(0, 1.1, -1.25)) })
                        if (Box(eyes, look, b.At, b.Facing, b.Up, half, middle) is { } d && d < near) (mare, near) = (b, d);
            if (mare != null) return (mare.Hitched ? "follow" : "stay", mare);
        }
        if (hit == null) return null;
        if (hit.Model == "Trap") return Carried == null ? ("pickup", hit) : null;
        // With a full trap in the hands, the whole of a shut and empty containment takes the animal.
        if (Carried is { Model: "Trap", Captive: not null } && hit is { Captive: null, Open: false }) return ("dock", hit);
        if (door) return (hit.Open ? "close" : "open", hit);
        // The rest of it: taken along. Empty, it folds up into the inventory; with an animal in it, it is carried.
        if (Carried != null) return null;
        return (hit.Captive == null && world.Items ? "fold" : "carry", hit);
    }

    /// <summary>How far the player reaches with the game's key for using things, from their eyes, in metres.</summary>
    private const double Reach = 5;

    /// <summary>How far along a line of sight a ball is met (null: not).</summary>
    private static double? Ball(Vector3D from, Vector3D way, Vector3D centre, double radius)
    {
        var to = centre - from;
        double along = Vector3D.Dot(to, way), off = to.LengthSquared() - along * along;
        if (along < 0 || off > radius * radius) return null;
        return Math.Max(0, along - Math.Sqrt(radius * radius - off));
    }

    /// <summary>How far along a line of sight a thing's box is met (null: not). half: half its width, height and
    /// length; middle: the box's middle from the thing's own place, to its right, up and ahead.</summary>
    private static double? Box(Vector3D from, Vector3D way, Thing t, Vector3D half, Vector3D middle) => Box(from, way, t.At, t.Facing, t.Up, half, middle);

    private static double? Box(Vector3D from, Vector3D way, Vector3D at, Vector3D facing, Vector3D over, Vector3D half, Vector3D middle)
    {
        Vector3D ahead = Vector3D.Normalize(facing), up = Vector3D.Normalize(over), right = Vector3D.Normalize(Vector3D.Cross(ahead, up));
        var rel = from - (at + right * middle.X + up * middle.Y + ahead * middle.Z);
        double enter = 0, leave = double.MaxValue;
        foreach (var (axis, size) in new[] { (right, half.X), (up, half.Y), (ahead, half.Z) })
        {
            double p = Vector3D.Dot(rel, axis), v = Vector3D.Dot(way, axis);
            if (Math.Abs(v) < 1e-9)
            {
                if (Math.Abs(p) > size) return null;
                continue;
            }
            double a = (-size - p) / v, b = (size - p) / v;
            if (a > b) (a, b) = (b, a);
            (enter, leave) = (Math.Max(enter, a), Math.Min(leave, b));
            if (enter > leave) return null;
        }
        return enter;
    }

    private void GetOn(Beast b, string said)
    {
        Mount = b;
        b.State = "";
        b.Hitched = false;
        (_mountSpeed, _turnOwed, _swingKnown, _aloft, _rise, _dodge) = (0, 0, false, false, 0, 0);
        log(said);
    }

    /// <summary>The Windmares that are solid this tick: the ridden one, the saddled ones about, and the nearest others
    /// that go slowly (a herd in full flight stays without bodies, so that it can't run the player down).</summary>
    private Solid[] SolidNow(PlayerView? view)
    {
        // While riding only the mount is solid: the boxes of two Windmares that run into each other are two grids
        // crashing to the game (what the rider meets is seen to in Collides).
        if (view == null) return [];
        if (Tuning.Bodies <= 0 || Mount != null) return [.. Mount is { } m ? [Shape(m)] : Array.Empty<Solid>(), .. Vessels(view)];
        var near = new List<(double D, Beast B)>();
        foreach (var b in Beasts)
        {
            if (b.Kind != Species.Windmare || b.Dead || b.Hidden || b.Keeper != null) continue;
            double d = Vector3D.Distance(b.At, view.At);
            bool ridden = ReferenceEquals(b, Mount);
            // (A wild one that has met something built has no box for a while: nothing of it can push at a wall.)
            if (ridden || d < Tuning.BodyRange * (b.Saddled ? 2 : 1) && (b.Saddled || b.Speed < 9 && b.WallTick < _tick - 120)) near.Add((ridden ? -1 : b.Saddled ? d * .25 : d, b));
        }
        near.Sort((a, b) => a.D.CompareTo(b.D));
        var list = new Solid[Math.Min(near.Count, Tuning.Bodies)];
        for (int i = 0; i < list.Length; i++) list[i] = Shape(near[i].B);
        return [.. list, .. Vessels(view)];
    }

    /// <summary>The containment vessels near the player, as boxes: the middle of the box is 0.6 m over the vessel's
    /// feet and 0.24 m before its middle (Art\blocks.py: the box is not even about the block's own middle).</summary>
    private IEnumerable<Solid> Vessels(PlayerView view) =>
        Things.Where(t => t.Model == "Containment" && !t.Gone && !ReferenceEquals(t, Carried) && Vector3D.Distance(t.At, view.At) < 60)
            .Select(t => new Solid(-t.Id, t.At + t.Up * .5975 + t.Facing * .2385, (Vector3)t.Up, (Vector3)t.Facing, false, false, true));

    private Solid Shape(Beast b) => new(b.Id, SeatOf(b), (Vector3)(b.Tilt.LengthSquared() > .5 ? b.Tilt : b.Up), (Vector3)b.Facing, b.Saddled, ReferenceEquals(b, Mount));

    private void Use(PlayerView view, Vector3D up, Vector3D look)
    {
        if (Usable(view) is { } u) Do(u, view, look);
    }

    private void Do((string What, object? On) u, PlayerView view, Vector3D look)
    {
        switch (u.What)
        {
            case "dismount": Dismount(); break;
            case "mount":
                GetOn((Beast)u.On!, "Mounted.");
                break;
            case "pickup":
                // An empty trap goes back into the inventory, where it is an item; one that holds an animal is carried.
                if (u.On is Thing { State: "idle" } empty && world.Give("Trap"))
                {
                    empty.Gone = true;
                    Say("trap_dock", empty.At, .6);
                    break;
                }
                Carried = (Thing)u.On!;
                Carried.State = Carried.State == "hold" ? "carried-full" : "carried";
                Say("trap_dock", Carried.At, .6);
                Taken();
                break;
            case "saddle":
                PutSaddleOn((Beast)u.On!);
                break;
            case "stay" or "follow":
                Stay((Beast)u.On!, u.What == "stay");
                break;
            case "fold":
                // An empty containment folds up and goes back into the inventory.
                var folded = (Thing)u.On!;
                if (!world.Give("Containment"))
                {
                    Board.Notes.Enqueue("No room in your inventory for the containment.");
                    break;
                }
                folded.Gone = true;
                Say("hatch_close", folded.At, 1);
                log("A containment vessel is folded up and taken along.");
                break;
            case "carry":
                // One with an animal in it can't be folded: it is carried before the player, hatch shut.
                Carried = (Thing)u.On!;
                Carried.State = "carried";
                Say("thud", Carried.At, .5);
                Taken();
                log(Carried.Captive is { } inside ? $"A containment vessel with a {inside.Kind} in it is carried." : "A containment vessel is carried.");
                break;
            case "drop":
                PutDown(view, look);
                break;
            case "dock":
                var vessel = (Thing)u.On!;
                var trap = Carried!;
                (vessel.Captive, trap.Captive) = (trap.Captive, null);
                vessel.Captive!.Keeper = vessel;
                Say("trap_dock", vessel.At, 1.5);
                Say("trap_transfer", vessel.At, 1.5);
                trap.At = OnGround(view.At + look * 1.2);
                Spend(trap);
                log($"A {vessel.Captive.Kind} is now in a containment vessel.");
                break;
            case "open":
            case "close":
                var v = (Thing)u.On!;
                v.Open = !v.Open;
                Play(v, "open_hatch", v.Open ? "hatch_open" : "hatch_close", 1.5, v.Open ? 1 : -1, v.Open ? 0 : 1.8);
                if (v.Open && v.Captive is { } freed)
                {
                    v.Captive = null;
                    Free(freed, OnGround(v.At + v.Facing * 2.6));
                }
                break;
        }
    }

    /// <summary>When what is carried was picked up, and whether the hands have been seen empty since.</summary>
    private bool _handsEmptied;
    private PlayerView? _stood;

    /// <summary>Something is carried before the player from now on: nothing else is in their hands.</summary>
    private void Taken()
    {
        (_handsEmptied, _stood) = (false, _view);
        Board.Unhand = true;
    }

    /// <summary>What is carried is put down before the player's feet (a containment: a few steps ahead, as when it is thrown).</summary>
    private void PutDown(PlayerView view, Vector3D look)
    {
        if (Carried is not { } t) return;
        Carried = null;
        if (t.Model == "Containment")
        {
            var up = UpAt(view.At);
            (t.At, t.State, t.Facing) = (Floor(view.At + look * 2.6, up), t.Open ? "open" : "closed", -look);
            t.Up = UpAt(t.At);
            Say("thud", t.At, .8);
            return;
        }
        t.At = OnGround(view.At + look * 1.2);
        t.State = t.Captive != null ? "hold" : "idle";
        t.Until = Math.Max(t.Until, Now + 1);
    }

    /// <summary>What is under a place: a floor, a rock, or the ground.</summary>
    private Vector3D Floor(Vector3D at, Vector3D up) => world.Solid(at + up * 1.5, -up, 40) is { } floor ? at + up * (1.5 - floor.Far) : OnGround(at);

    /// <summary>Each tick: with something carried, the hands are empty - a tool taken into them (or getting into a
    /// saddle or a seat) puts down what is carried.</summary>
    private void Hands(PlayerView? view)
    {
        Board.Carrying = Carried != null;
        if (Carried == null || view == null) return;
        // Put down where the player last stood: sitting down, their place is the seat's, and dead it is nowhere.
        bool afoot = view.OnFoot && Mount == null && _player is not { Alive: false };
        if (afoot) _stood = view;
        else view = _stood ?? view;
        bool holding = world.Holding;
        if (!holding) _handsEmptied = true;
        // (The tool that was in the hands when it was picked up takes a moment to be put away: only a tool taken up
        // after the hands were empty counts.)
        if (!afoot || holding && _handsEmptied)
        {
            var up = UpAt(view.At);
            var look = Level((Vector3D)view.Look, up);
            if (look.Length() < .5) look = Any(up);
            PutDown(view, Vector3D.Normalize(look));
        }
    }

    private void Free(Beast b, Vector3D at)
    {
        b.Keeper = null;
        b.At = b.Kind == Species.Glimmerwing ? at + UpAt(at) * 1.5 : at;
        b.Up = UpAt(at);
        if (b.Kind == Species.Tricheliped)
        {
            (b.State, b.Until, b.Next) = ("walk", Now + Rnd(10, 16), Now + 2);
            Play(b, "scuttle", "tri_scuttle", 1, 1, 0, true);
        }
        else
        {
            (b.State, b.Goal, b.Next) = ("fly", at, 0);
            Play(b, "forward_flight", "fly_forward_flight", .6, 1, 0, true);
        }
    }

    // ------------------------------------------------------------------ riding

    /// <summary>Where the rider is on its back: the saddle's own place on the model.</summary>
    private static Vector3D SeatOf(Beast b) { var up = b.Tilt.LengthSquared() > .5 ? b.Tilt : b.Up; return b.Feet + up * 1.0 + b.Facing * .45; }

    /// <summary>How far the mouse had gone when it was last looked at, and how much of that the mount has still to turn.</summary>
    private double _swing, _turnOwed;
    private bool _swingKnown;

    private void Ride(Beast b)
    {
        var view = _view!;
        double top = Tuning.WindmareTopSpeed, want = view.Forward > 0 ? top * view.Forward : view.Forward < 0 ? -2.5 : 0;
        _mountSpeed += Math.Clamp(want - _mountSpeed, -16 * Dt, (want < _mountSpeed ? 16 : 7) * Dt);
        // The mouse turns it, as far as the mouse goes to the side and as fast as it can turn; A and D turn it too.
        // While the rider only looks about (the free-look key) the mouse is the view's alone.
        double agile = 2.4 - 1.5 * Math.Min(1, Math.Abs(_mountSpeed) / top);
        double swung = _swingKnown ? view.Swing - _swing : 0;
        (_swing, _swingKnown) = (view.Swing, true);
        if (!view.Steer) _turnOwed = 0;
        else if (Math.Abs(swung) < 3) _turnOwed = Math.Clamp(_turnOwed + swung, -1, 1);
        double rate = agile * view.Turn * Dt;
        if (Math.Abs(_turnOwed) > 1e-5)
        {
            // Eased: a good part of what is left each moment, never faster than the keys turn it.
            double step = Math.Clamp(_turnOwed * 5 * Dt, -agile * Dt, agile * Dt);
            _turnOwed -= step;
            rate += step;
        }
        rate += Avoid(b, agile);
        // Its box is caught on something it went through: back to where the box is, and slowly.
        if (Board.Stuck is { } held && !_aloft)
        {
            var back = held.Item1 - b.Up * Vector3D.Dot(held.Item1, b.Up);
            b.At = Foot(b, b.At + back * .25);
            _mountSpeed = Math.Clamp(_mountSpeed, -1, 1.5);
        }
        if (Math.Abs(rate) > 1e-7)
        {
            var side = Vector3D.Cross(b.Up, b.Facing);
            b.Facing = Vector3D.Normalize(b.Facing * Math.Cos(rate) - side * Math.Sin(rate));
        }
        if (Collides(b)) return;
        if (_mountSpeed >= 0) Gait(b, _mountSpeed);
        else
        {
            Walk(b, _mountSpeed);
            Keep(b, "walk", "mare_walk", 1, 1);
        }
        if (Mount != null) Board.Seat = Tuple.Create(SeatOf(b), (Vector3)b.Up, (Vector3)b.Facing);
    }

    // ------------------------------------------------------------------ the mount and the ground as it is

    /// <summary>How fast the mount rises (falling: negative) while it is off the ground, and which way it goes round
    /// what is in its way (1: right, -1: left, 0: nothing in the way).</summary>
    private double _rise;
    private bool _aloft;
    private int _dodge;

    /// <summary>How far off something stands in the way (steep enough to be no slope). Null: the way is free.</summary>
    private double? Obstacle(Vector3D from, Vector3D way, double length, Vector3D up) =>
        world.Solid(from, way, length) is { } hit && Vector3D.Dot((Vector3D)hit.Normal, up) < .62 ? hit.Far : null;

    /// <summary>One step of the mount, on the ground as it is now: it drops where the ground is gone (a tunnel), stops at a
    /// wall, steps onto what is low, and comes down again.</summary>
    private void Stride(Beast b, double speed)
    {
        var up = b.Up;
        double step = speed * Dt;
        var next = b.At + b.Facing * step;
        var way = speed >= 0 ? b.Facing : -b.Facing;
        // Something at the height of its chest right in front: no further.
        // (Its shoulders too: a line from its middle alone finds doorways it does not fit through.)
        var side = Vector3D.Cross(way, up) * .55;
        double ahead = Math.Abs(step) + .5;
        bool wall = Math.Abs(step) > 1e-4 && (world.Solid(b.At + up * 1.6, way, ahead) != null || world.Solid(b.At + up * 1.6 + side, way, ahead) != null
            || world.Solid(b.At + up * 1.6 - side, way, ahead) != null);
        if (wall) { next = b.At; _mountSpeed = b.Speed = 0; }
        if (_aloft)
        {
            _rise = Math.Max(-55, _rise - 9.8 * Dt);
            next += up * (_rise * Dt);
            if (_rise <= 0 && Floor(next, up, 2) is { } land && Vector3D.Dot(next - land, up) <= .05)
            {
                double hard = -_rise;
                (next, _aloft, _rise) = (land, false, 0);
                Say("thud", land, Math.Min(2.5, .6 + hard / 10));
                if (hard > Tuning.WindmareFallThrow) Crash(b, hard);
                else if (hard > 9) _mountSpeed *= .5;
            }
            else if (_tick % 60 == 0 && world.Solid(next + up * 1.6, -up, 500) == null)
                (next, _aloft, _rise) = (OnGround(next), false, 0); // nothing below at all: back on the plain ground
        }
        else if (Floor(next, up, 4) is { } floor)
        {
            double high = Vector3D.Dot(floor - next, up);
            if (high > 1.3) { next = b.At; _mountSpeed = b.Speed = 0; }   // a ledge
            else if (high < -.8) (_aloft, _rise) = (true, 0);              // a drop
            else next = floor;
        }
        else if (world.Solid(next + up * 1.6, -up, 400) != null)
            (_aloft, _rise) = (true, 0); // the ground is gone under it (a tunnel): down it goes
        else if (Plain(b, next) is { } plain)
            next = plain; // nothing solid is known here: the plain ground
        else { next = b.At; _mountSpeed = b.Speed = 0; } // into a tunnel's wall
        b.At = next;
        b.Up = UpAt(next);
        b.Facing = Level(b.Facing, b.Up);
    }

    /// <summary>Came down too hard: the rider is off, and both are hurt.</summary>
    private void Crash(Beast b, double hard)
    {
        log($"The Windmare came down at {hard:0} m/s: the rider is thrown.");
        double over = hard - Tuning.WindmareFallThrow;
        if (_player is { } me) world.Hurt(me, Math.Min(70, 10 + over * 5), b.Middle, (Vector3)(-b.Up));
        Dismount();
        _mountSpeed = 0;
        Damage(b, 40 + over * 15, null);
    }

    /// <summary>What is in the mount's way: it jumps what is low, goes round what is not, and slows down before what it
    /// can do neither with. Returns how far it turns for that this tick.</summary>
    private double Avoid(Beast b, double agile)
    {
        double v = _mountSpeed;
        if (_aloft || v < 1.5) { _dodge = 0; return 0; }
        if (_tick % 2 != 0) return _dodge * agile * 1.4 * Dt;
        var up = b.Up;
        var ahead = Level(b.Facing, b.Tilt.LengthSquared() > .5 ? b.Tilt : up); // along the slope it stands on
        if (ahead.Length() < .5) ahead = b.Facing;
        double reach = Math.Clamp(v * .9, 6, 30);
        // As wide as it is: a line at its knees, and one at each shoulder.
        var left = Vector3D.Cross(up, ahead) * 1.2;
        Vector3D knee = b.At + up * .8, chest = b.At + up * 1.5;
        double? low = Obstacle(knee, ahead, reach, up), port = Obstacle(chest + left, ahead, reach, up), star = Obstacle(chest - left, ahead, reach, up);
        if (low == null && port == null && star == null) { _dodge = 0; return 0; }
        double far = Math.Min(low ?? reach, Math.Min(port ?? reach, star ?? reach));
        // Over it: it has to be lower than 2 m, and the mount fast enough to carry.
        double beyond = far + Math.Max(4, v * .5);
        if (Tuning.WindmareJump && v >= 6 && Obstacle(b.At + up * 2.1 + left, ahead, beyond, up) == null && Obstacle(b.At + up * 2.1 - left, ahead, beyond, up) == null)
        {
            // (Uphill it has to rise as fast as the ground does, and then as much again as on the flat.)
            if (far <= v * .45 + 1) (_aloft, _rise) = (true, 6.9 + v * Math.Max(0, Vector3D.Dot(ahead, up)));
            _dodge = 0;
            return 0;
        }
        // Round it, to the side that is more open.
        if (_dodge == 0)
        {
            double Open(double right) => Obstacle(chest, Vector3D.Normalize(ahead * .82 - left * (.475 * right)), reach, up) ?? reach + 1;
            _dodge = Open(1) >= Open(-1) ? 1 : -1;
        }
        // Too near to get round at this pace: slower, and no closer than a length.
        if (far < v * v / 36 + 2.5)
            _mountSpeed = Math.Max(far < 2.5 ? 0 : 1.5, v - 36 * 2 * Dt);
        return _dodge * agile * 1.4 * Dt;
    }

    /// <summary>The mount runs by itself (the stampede of the contract): where to, and how fast.</summary>
    public void Carry(Beast b, Vector3D goal, double speed)
    {
        GoTo(b, goal, speed, 3);
        Board.Seat = Tuple.Create(SeatOf(b), (Vector3)b.Up, (Vector3)b.Facing);
    }

    /// <summary>Ridden into another Windmare: at a walk they shove past each other, at speed the rider is thrown.</summary>
    private bool Collides(Beast b)
    {
        if (_mountSpeed < 2) return false;
        foreach (var o in Beasts)
        {
            if (o.Kind != Species.Windmare || o.Dead || ReferenceEquals(o, b)) continue;
            var d = o.At - b.At;
            if (Math.Abs(d.X) > 3 || Math.Abs(d.Y) > 3 || Math.Abs(d.Z) > 3) continue;
            var flat = d - b.Up * Vector3D.Dot(d, b.Up);
            double far = flat.Length();
            if (far > 2 || far < 1e-3 || Vector3D.Dot(flat, b.Facing) < 0) continue;
            double closing = Vector3D.Dot(b.Facing * _mountSpeed - o.Facing * o.Speed, flat / far);
            if (Tuning.WindmareThrowSpeed > 0 && closing > Tuning.WindmareThrowSpeed)
            {
                var (ahead, side, speed) = (b.Facing, Vector3D.Cross(b.Facing, b.Up), _mountSpeed);
                Say("thud", b.Middle, 1.4);
                Say("hit", o.Middle, .8);
                log($"Thrown: the Windmare ran into another at {closing:0} m/s.");
                Dismount();
                // Off over its shoulder, the way it was going.
                (_drop, _dropUntil, _mountSpeed) = (Beside(b, b.Feet + ahead * Math.Min(5, speed * .2) - side * 1.8) + b.Up * .1, Now + .7, 0);
                (b.Speed, o.Speed) = (0, 0);
                return true;
            }
            if (closing > 1) _mountSpeed = Math.Max(2, _mountSpeed - 60 * Dt); // it won't run one down
        }
        return false;
    }

    public void Dismount()
    {
        if (Mount is { } b)
        {
            log("Dismounted.");
            if (!_toldFollow && b.Saddled && !b.Dead)
            {
                _toldFollow = true;
                Board.Notes.Enqueue("Your Windmare follows you while you are on foot. Look at its head and press the key for using things to tell it to stay.");
            }
            // Down on its left side, clear of it.
            _drop = Beside(b, b.At - Vector3D.Cross(b.Facing, b.Up) * 2.4) + b.Up * .1;
            _dropUntil = Now + .7;
        }
        Mount = null;
        Board.Seat = null;
    }

    private Beast? SaddledNear(PlayerView view, double within)
    {
        Beast? mare = null;
        foreach (var b in Beasts)
            if (b.Saddled && !b.Dead && Vector3D.Distance(b.At, view.At) is var d && d < within) (mare, within) = (b, d);
        return mare;
    }

    private void Unsaddle(PlayerView view, int id = 0)
    {
        // The one that was pointed at, else the nearest.
        if ((Beasts.FirstOrDefault(x => id != 0 && x.Id == id && x.Saddled && !x.Dead && Vector3D.Distance(x.At, view.At) < 8) ?? SaddledNear(view, 6)) is not { } b) return;
        // Back into the inventory, where saddles are items - and if there is no room for it there, it stays on.
        if (!world.Give("Saddle") && world.Items)
        {
            Board.Notes.Enqueue("No room in your inventory for the saddle: it stays on.");
            return;
        }
        if (ReferenceEquals(b, Mount)) Dismount();
        (b.Saddled, b.Hitched, b.State, b.Target) = (false, false, "", null);
        // Wild ones are on the planet's own surface, and so far under it as the hole they are in is deep.
        var ground = OnGround(b.At);
        (b.Sunk, b.Pit, b.At, b.Up) = (Math.Max(0, Vector3D.Dot(ground - b.At, UpAt(ground))), Math.Max(0, Vector3D.Dot(ground - b.At, UpAt(ground))), ground, UpAt(ground));
        // Wild again: back to a herd that is near, or on its own.
        Herd? herd = null;
        double near = 200;
        foreach (var o in Beasts)
            if (o.Kind == Species.Windmare && o.Herd is { } h && Vector3D.Distance(h.Centre, b.At) is var d && d < near) (herd, near) = (h, d);
        herd ??= new Herd { Centre = b.At, Heading = b.Facing, Until = Now + Rnd(30, 90) };
        (b.Herd, b.Slot, b.SlotFar, b.Next) = (herd, _r.NextDouble() * Math.PI * 2, Rnd(4, 10), Now + Rnd(2, 8));
        herd.Members.Add(b);
        Say("trap_dock", b.Middle, 1);
        log("The saddle is off: the Windmare is wild again.");
    }

    private void Hitch(PlayerView view)
    {
        if (SaddledNear(view, 8) is { } b) Stay(b, !b.Hitched);
    }

    /// <summary>A saddled Windmare is told to stay where it is (it needs nothing to be tied to), or to follow again.
    /// It is kept in saved games.</summary>
    private void Stay(Beast b, bool stay)
    {
        if (ReferenceEquals(b, Mount)) Dismount();
        (b.Hitched, b.Post, b.Flag) = (stay, b.At, false);
        if (stay) b.State = "";
        Play(b, "idle", "mare_idle", .9);
        Board.Notes.Enqueue(stay ? "The Windmare stays here." : "The Windmare follows you.");
        log(stay ? "The Windmare is told to stay: it stays here." : "The Windmare is told to follow: it follows again.");
    }

    // ------------------------------------------------------------------ trap and containment

    /// <summary>A trap or a containment has left the player's hand (they are items, thrown as a grenade is).</summary>
    private void Thrown(Throw thrown)
    {
        if (_view is not { } view || thrown.Path.Length == 0) return;
        var up = UpAt(view.At);
        var look = Level((Vector3D)view.Look, up);
        if (look.Length() < .5) look = Any(up);
        if (thrown.What == "Trap")
        {
            // Its field is up from the moment it is thrown: it takes the first animal it comes near, in the air or lying.
            var t = new Thing(++_ids, "Trap") { At = thrown.Path[0], Up = up, Facing = look, State = "fly", Path = thrown.Path, PathAt = Now, Lands = thrown.Lands };
            Play(t, "activate", "trap_activate", 1);
            Things.Add(t);
            return;
        }
        // The containment unfolds where its short throw ends - but never on the player's toes: at least 2.6 m ahead,
        // on whatever is under that place (a floor, the ground).
        var at = thrown.Path[^1];
        double ahead = Vector3D.Dot(at - view.At, look);
        if (ahead < 2.6) at += look * (2.6 - ahead);
        else if (thrown.Lands) at -= look * Math.Min(.4, ahead - 2.6); // clear of the wall it may have ended on
        at = Floor(at, up);
        // (The model rests with its hatch open, the end of that movement: a new one is shut, the start of it.)
        Things.Add(new Thing(++_ids, "Containment") { At = at, Up = UpAt(at), Facing = -look, State = "closed", Clip = "open_hatch", Rate = 0 });
        Say("thud", at, .8);
        log("A containment vessel is set down.");
    }

    /// <summary>Something is under this place for a thing to lie on: the ground, or a floor.</summary>
    private bool Rests(Vector3D at)
    {
        var up = UpAt(at);
        return world.Ground(at, out var g) && Math.Abs(Vector3D.Dot(at - g, up)) < .3 || world.Solid(at + up * .3, -up, .7) != null;
    }

    private static bool Catchable(Beast b) => !b.Dead && !b.Hidden && b.Keeper == null && b.Kind is Species.Tricheliped or Species.Glimmerwing && b.State is not ("leap" or "dig" or "rise");

    private void Move(Thing t)
    {
        if (t.Model == "Containment")
        {
            if (ReferenceEquals(t, Carried) && _view is { } bearer)
            {
                // Carried: before the player, clear of the ground, its hatch towards them.
                var up = UpAt(bearer.At);
                var ahead = Level((Vector3D)bearer.Look, up);
                ahead = ahead.Length() < .5 ? Any(up) : Vector3D.Normalize(ahead);
                (t.At, t.Up, t.Facing) = (bearer.At + ahead * 2.2 + up * .3, up, -ahead);
            }
            if (t.Captive is { } inside)
            {
                (inside.At, inside.Up, inside.Facing, inside.Hidden) = (t.At + t.Up * .3, t.Up, t.Facing, false);
                inside.Rate = .25;
                if (inside.Dead) { t.Captive = null; inside.Keeper = null; inside.Done = true; }
            }
            return;
        }
        var view = _view!;
        switch (t.State)
        {
            case "fly" when t.Path is { } path:
                // Thrown from the hand: along the path the game drew for the player, to where that ends.
                double step = (Now - t.PathAt) * 60;
                int i = (int)step;
                if (i < path.Length - 1)
                    t.At = Vector3D.Lerp(path[i], path[i + 1], step - i);
                else if (t.Lands && Rests(path[^1]))
                {
                    (t.At, t.State, t.Up, t.Path) = (path[^1], "idle", UpAt(path[^1]), null);
                    Say("thud", t.At, .5);
                }
                else if (t.Lands)
                {
                    // It ended on a wall, a trunk, the side of a ship: it drops from there, a hand's width clear of it.
                    var back = path.Length > 1 ? path[^2] - path[^1] : default;
                    (t.At, t.Vel, t.Path) = (path[^1] + (back.Length() > 1e-6 ? Vector3D.Normalize(back) * .15 : default), default, null);
                }
                else
                {
                    // Nothing was in its way for as long as the game looked ahead: it falls on from there.
                    (t.At, t.Vel, t.Path) = (path[^1], path.Length > 1 ? (path[^1] - path[^2]) * 60 : default, null);
                }
                Spring(t);
                break;
            case "fly":
                t.Vel -= UpAt(t.At) * (9.8 * Dt);
                // A floor that is not the planet's ground (a deck, a rock): it stays on that.
                if (t.Vel.Length() is var pace && pace > .5 && world.Solid(t.At, t.Vel / pace, pace * Dt + .03) is { } deck && Vector3D.Dot((Vector3D)deck.Normal, UpAt(t.At)) > .6)
                {
                    (t.At, t.State, t.Up, t.Vel) = (t.At + t.Vel / pace * deck.Far, "idle", UpAt(t.At), default);
                    Say("thud", t.At, .5);
                    break;
                }
                t.At += t.Vel * Dt;
                if (world.Ground(t.At, out var g) && Vector3D.Dot(t.At - g, UpAt(g)) <= .02)
                {
                    (t.At, t.State, t.Up) = (g, "idle", UpAt(g));
                    Say("thud", g, .5);
                }
                Spring(t);
                break;
            case "idle":
                if (Now > t.Until && (_tick + t.Id) % 6 == 0) Spring(t);
                break;
            case "spring":
                if (t.Captive is { Dead: true } lost) { lost.Keeper = null; lost.Done = true; t.Captive = null; Spend(t); break; }
                if (t.Captive is { } pulled)
                {
                    var want = t.At + t.Up * .55;
                    pulled.At += (want - pulled.At) * Math.Min(1, 3 * Dt);
                    pulled.Up = t.Up;
                }
                if (t.Empty && Now > t.Until)
                {
                    // It sprang at a Skrillhop: nothing for the field to hold.
                    Spend(t);
                    break;
                }
                if (Now > t.Until)
                {
                    (t.State, t.Until) = ("hold", Now + Tuning.TrapSeconds);
                    Play(t, "activate", "trap_hold", 1, 0, 2.6);
                }
                break;
            case "spent":
                if (Now > t.Until) t.Gone = true;
                break;
            case "hold":
            case "carried-full":
            case "carried":
                if (t.State != "hold")
                {
                    var up = UpAt(view.At);
                    t.At = view.Eyes + (Vector3D)view.Look * .9 - up * .45;
                    t.Up = up;
                }
                if (t.Captive is { } held)
                {
                    (held.At, held.Up, held.Rate) = (t.At + t.Up * (t.State == "hold" ? .55 : .1), t.Up, .3);
                    if (Now > t.Until || held.Dead)
                    {
                        // The field lets go.
                        t.Captive = null;
                        if (!held.Dead) Free(held, OnGround(t.At));
                        else { held.Keeper = null; held.Done = true; }
                        Say("hatch_open", t.At, 1);
                        if (t.State != "hold") t.At = OnGround(t.At);
                        Spend(t);
                    }
                }
                break;
        }
    }

    /// <summary>A trap catches once: its field drops, and it is gone.</summary>
    private void Spend(Thing t)
    {
        if (ReferenceEquals(t, Carried)) Carried = null;
        (t.State, t.Until) = ("spent", Now + .9);
        Play(t, "activate", "", 1, -3, 2.6);
    }

    private void Spring(Thing t)
    {
        foreach (var b in Beasts)
        {
            if (!Catchable(b) || Vector3D.Distance(b.Middle, t.At) > Tuning.TrapReach) continue;
            if (t.State == "fly") { t.State = "idle"; t.Path = null; t.At = OnGround(t.At); t.Up = UpAt(t.At); }
            (t.State, t.Captive, t.Until, b.Keeper) = ("spring", b, Now + 2.6, t);
            b.State = "caught";
            Play(t, "activate", "trap_activate", 2);
            log($"A trap caught a {b.Kind}.");
            return;
        }
        // A Skrillhop in the field: the trap springs at it as at any animal, and can't hold it - but the field does
        // something to it. From then on that Skrillhop, and every other within 50 m of the trap, shrieks softly.
        foreach (var b in Beasts)
        {
            if (b.Kind != Species.Skrillhop || b.Dead || b.Hidden || Vector3D.Distance(b.Middle, t.At) > Tuning.TrapReach + b.Radius) continue;
            if (t.State == "fly") { t.Path = null; t.At = OnGround(t.At); t.Up = UpAt(t.At); }
            (t.State, t.Captive, t.Until, t.Empty) = ("spring", null, Now + 2.6, true);
            Play(t, "activate", "trap_activate", 2);
            int hushed = 0;
            foreach (var o in Beasts)
                if (o.Kind == Species.Skrillhop && !o.Dead && !o.Hushed && Vector3D.Distance(o.At, t.At) <= Tuning.SkrillhopHushReach)
                {
                    o.Hushed = true;
                    hushed++;
                }
            // (The one that set it off answers at once, in its new voice.)
            if (b.State is "rest" or "hop")
            {
                (b.State, b.Until) = ("shriek", Now + 1.6);
                Play(b, "shriek", "bird_unshriek", 2.5);
            }
            log($"A trap sprang at a Skrillhop and could not hold it: {hushed} Skrillhop(s) within {Tuning.SkrillhopHushReach:0} m shriek softly from now on.");
            if (!_saidHush)
                Board.Notes.Enqueue("The trap can't hold a Skrillhop - but its field has done something to their voices.");
            _saidHush = true;
            return;
        }
    }

    private bool _saidHush;
}
