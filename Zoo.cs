using Keen.VRage.Library.Mathematics;

namespace SE2AnimalsOfKemik;

public sealed class Herd
{
    public readonly List<Beast> Members = new();
    public Vector3D Centre, Heading;
    public string Mode = "graze";
    public double Until, NextJoin, Speed, Leave;
    public bool Turning;
}

public sealed class Beast(int id, Species kind)
{
    public readonly int Id = id;
    public readonly Species Kind = kind;
    public Vector3D At, Up, Facing, Goal, Vel;
    public string State = "", Clip = "rest", Sound = "";
    public int Serial, Hits;
    public double ClipAt, Rate = 1, Age0, Loud, Stretch = 1, Until, Next, Speed, Health, Height, Slot, SlotFar;
    public bool Snap, Hidden, Saddled, Dead, Done, Flag, Hitched;
    /// <summary>A Skrillhop that a trap's field has touched: its shriek is the soft one from then on.</summary>
    public bool Hushed;
    /// <summary>The slope it stands on (zero: straight up), how sharply it turns, and where it is tied.</summary>
    public Vector3D Tilt, Post;
    /// <summary>Something built is in its way: which way that wall faces, and in which tick it last met it.</summary>
    public Vector3D Wall;
    public int WallTick = -1000;
    /// <summary>The built thing it met, and - while it goes round it - which way round (1 / -1) and until when it keeps to that.</summary>
    public Yard WallOf;
    public int Round;
    public double RoundUntil;
    /// <summary>A saddled one that stands inside something built (its rider got off there): the tick it was last seen so. It waits.</summary>
    public int Penned = -1000;
    /// <summary>How far below the planet's own surface it stands (on the floor of a hole), and how fast it is falling
    /// there. Where it is, is At less this: all it does it does as if on the surface above.</summary>
    public double Sunk, Drop, Pit;
    /// <summary>Where it really is.</summary>
    public Vector3D Feet => At - Up * Sunk;
    public double Bend;
    /// <summary>Dead: how far it has keeled over, in radians (negative: to its left).</summary>
    public double Fall;
    public object? Target;
    public Herd? Herd;
    /// <summary>The one that has caught or claimed it (a trap, a containment, a bird, a mount).</summary>
    public object? Keeper;
    /// <summary>The room of a station it is kept in (Zoo.Pens.cs): it never leaves it.</summary>
    public Pen? Pen;
    public Vector3D Middle => At - Up * Sunk + Up * (Kind switch { Species.Tricheliped => .3, Species.Vorathorn => 2, Species.Windmare => 1.5, Species.Skrillhop => 2.4, _ => 0 });
    public double Radius => Kind switch { Species.Tricheliped => .6, Species.Vorathorn => 1.1, Species.Windmare => 1.5, Species.Skrillhop => 1.4, Species.Glimmerwing => .6, _ => 0 };
}

/// <summary>A trap or a containment vessel.</summary>
public sealed class Thing(int id, string model)
{
    public readonly int Id = id;
    public readonly string Model = model;
    public Vector3D At, Up, Facing, Vel;
    /// <summary>Thrown: where it flies, a point for every tick from PathAt on, and whether the last one is on something.</summary>
    public Vector3D[]? Path;
    public double PathAt;
    public bool Lands;
    public string State = "idle", Clip = "rest", Sound = "";
    public int Serial;
    public double ClipAt, Rate = 1, Age0, Loud, Until;
    public bool Open, Gone;
    /// <summary>A trap that sprang at what it can't hold (a Skrillhop): its field drops again, with nothing in it.</summary>
    public bool Empty;
    public Beast? Captive;
}

/// <summary>Every animal and thing of Kemik, moved one tick (1/60 s) at a time. Knows nothing of the game but ISurroundings.</summary>
public sealed partial class Zoo(ISurroundings world, int seed, Action<string> log)
{
    public const double Dt = 1 / 60.0;
    public readonly List<Beast> Beasts = new();
    public readonly List<Thing> Things = new();
    public Tuning Tuning = new();
    /// <summary>The animals live on Kemik by themselves (the contract is done, or the test key said so).</summary>
    public bool Roam;
    /// <summary>Mounts can't be hurt (while the contract runs).</summary>
    public bool MountsImmortal;
    public double Now { get; private set; }
    public Beast? Mount { get; private set; }
    public Thing? Carried { get; private set; }

    private readonly Random _r = new(seed);
    private readonly List<(Vector3D At, double Radius, double When)> _noise = new();
    private List<Person> _people = new();
    private Person? _player;
    private PlayerView? _view;
    private int _ids, _tick, _next;
    private readonly Dictionary<object, double> _grace = new();
    private Vector3D _drop;
    private double _dropUntil;
    private double _nextGrove, _nextMares = 20, _nextDive, _mountSpeed, _skyAfter, _nextPack = 90, _nextFlock = 40;
    private bool _pack;
    private int _falls;

    // ------------------------------------------------------------------ small tools

    private Vector3D UpAt(Vector3D at) => Vector3D.Normalize(at - world.PlanetCentre);
    private static Vector3D Level(Vector3D v, Vector3D up)
    {
        var l = v - up * Vector3D.Dot(v, up);
        double n = l.Length();
        return n < 1e-6 ? new Vector3D(0, 0, 0) : l / n;
    }
    private Vector3D Any(Vector3D up)
    {
        var x = Vector3D.Normalize(Vector3D.Cross(up, Math.Abs(up.Y) < .9 ? new Vector3D(0, 1, 0) : new Vector3D(1, 0, 0)));
        var z = Vector3D.Cross(x, up);
        double a = _r.NextDouble() * Math.PI * 2;
        return x * Math.Cos(a) + z * Math.Sin(a);
    }
    private double Rnd(double a, double b) => a + _r.NextDouble() * (b - a);
    private Vector3D OnGround(Vector3D at) => world.Ground(at, out var p) ? p : at;
    private Vector3D Around(Vector3D centre, double from, double to) => OnGround(centre + Any(UpAt(centre)) * Rnd(from, to));
    private static double Flat(Vector3D a, Vector3D b, Vector3D up) { var d = a - b; return (d - up * Vector3D.Dot(d, up)).Length(); }

    private void Play(Beast b, string clip, string sound = "", double loud = 1, double rate = 1, double age = 0, bool snap = false, double stretch = 1)
    {
        (b.Clip, b.Sound, b.Loud, b.Rate, b.Age0, b.Snap, b.Stretch, b.ClipAt) = (clip, sound, loud, rate, age, snap, stretch, Now);
        b.Serial++;
    }
    private void Keep(Beast b, string clip, string sound = "", double loud = 1, double rate = 1)
    {
        if (b.Clip != clip) Play(b, clip, sound, loud, rate);
        else b.Rate = rate;
    }
    private void Play(Thing t, string clip, string sound = "", double loud = 1, double rate = 1, double age = 0)
    {
        (t.Clip, t.Sound, t.Loud, t.Rate, t.Age0, t.ClipAt) = (clip, sound, loud, rate, age, Now);
        t.Serial++;
    }
    private void Say(string sound, Vector3D at, double loud = 1) => Board.Events.Enqueue(new Event(sound, at, loud));
    private void Noise(Vector3D at, double radius) => _noise.Add((at, radius, Now));

    private void Turn(Beast b, Vector3D want, double rate)
    {
        want = Level(want, b.Up);
        if (want.Length() < .5) return;
        double cos = Math.Clamp(Vector3D.Dot(b.Facing, want), -1, 1), angle = Math.Acos(cos), step = rate * Dt;
        if (angle <= step) { b.Facing = want; return; }
        var side = Vector3D.Cross(b.Up, b.Facing);
        double sign = Vector3D.Dot(side, want) >= 0 ? 1 : -1;
        b.Facing = Vector3D.Normalize(b.Facing * Math.Cos(step) + side * (Math.Sin(step) * sign));
    }

    /// <summary>The ground as it is now under a place (a tunnel's floor, a rock's top, a deck): looked for from 1.6 m above
    /// it down to so far below. Null: nothing solid is known there.</summary>
    private Vector3D? Floor(Vector3D at, Vector3D up, double below)
    {
        if (world.Solid(at + up * 1.6, -up, 1.6 + below) is not { } hit) return null;
        return at + up * (1.6 - hit.Far);
    }

    /// <summary>Where a Windmare's hoof stands: one that wears a saddle stands on the ground as the game's physics has it.</summary>
    private Vector3D Foot(Beast b, Vector3D at)
    {
        if (!b.Saddled) return OnGround(at);
        if (Floor(at, b.Up, 8) is { } floor) return floor;
        return Plain(b, at) ?? at - b.Up * Vector3D.Dot(at - b.At, b.Up);
    }

    /// <summary>The planet's own surface at a place - unless the animal is well below it (in a tunnel: the place is
    /// inside the rock then, and the surface above is not where it stands).</summary>
    private Vector3D? Plain(Beast b, Vector3D at)
    {
        var ground = OnGround(at);
        return Vector3D.Dot(ground - b.At, b.Up) > 2.5 ? null : ground;
    }

    /// <summary>The floor beside an animal for someone to stand on, at its own level if nothing is known there.</summary>
    private Vector3D Beside(Beast b, Vector3D at) =>
        Floor(at + b.Up * .5, b.Up, 6) ?? Plain(b, at) ?? at - b.Up * Vector3D.Dot(at - b.At, b.Up);

    /// <summary>How deep the ground is gone at a place on the surface; where that isn't known, what is given.</summary>
    private double PitAt(Vector3D surface, double unknown = 0) => world.Pit(surface) is var pit && double.IsNaN(pit) ? unknown : pit;

    /// <summary>A saddled Windmare that isn't ridden: it is where it really is (as the mount is), on the ground as the
    /// game's physics has it - a tunnel's floor, a deck - so that it can follow its rider there.</summary>
    private void Tread(Beast b, double speed)
    {
        if (speed <= 0)
        {
            // Left in the air (its rider got off in a jump): down it comes.
            if ((_tick + b.Id) % 20 == 0 && Floor(b.At, b.Up, 60) is { } under && Vector3D.Dot(b.At - under, b.Up) > .5) b.At = under;
            return;
        }
        var next = b.At + b.Facing * (speed * Dt);
        if (Floor(next, b.Up, 60) is { } floor)
        {
            // It doesn't climb a wall, and it stays down in a tunnel.
            if (Vector3D.Dot(floor - next, b.Up) > 1.3) { b.Speed = 0; return; }
            b.At = floor;
        }
        else if (Plain(b, next) is { } plain) b.At = plain;
        else { b.Speed = 0; return; } // into a tunnel's wall
        b.Up = UpAt(b.At);
        b.Facing = Level(b.Facing, b.Up);
    }

    /// <summary>One step that way, if the ground goes on there: not over the edge of a hole, and not up its wall.</summary>
    private bool Pace(Beast b, Vector3D way, double step)
    {
        var next = OnGround(b.At + way * step);
        // (A body's length further on, so that it stops short of the edge and not on it.)
        double pit = Math.Max(PitAt(next, b.Sunk), PitAt(OnGround(b.At + way * (step + 1.4)), b.Sunk));
        if (Math.Abs(pit - b.Sunk) > 2.2) return false;
        b.At = next;
        return true;
    }

    /// <summary>Pushed aside by another - but not over an edge.</summary>
    private void Shove(Beast b, Vector3D to)
    {
        if (b.Saddled || Math.Abs(PitAt(to, b.Sunk) - b.Sunk) <= 2.2) b.At = to;
    }

    /// <summary>The ground may be gone under an animal (the Leviathan's tunnels): it goes down a slope of it on its feet,
    /// and falls where there is nothing; a long fall hurts or kills.</summary>
    private void Settle(Beast b)
    {
        if (b.Keeper != null) { (b.Sunk, b.Drop) = (0, 0); return; } // caught: it is where its trap is
        if (b.Saddled)
        {
            // One with a saddle is where it really is, from the moment it gets it.
            if (b.Sunk != 0) (b.At, b.Sunk) = (b.Feet, 0);
            b.Drop = 0;
            return;
        }
        if ((_tick + b.Id) % 2 == 0) b.Pit = PitAt(OnGround(b.At), b.Pit);
        double pit = b.Pit;
        if (b.Hidden) { (b.Sunk, b.Drop) = (pit, 0); return; } // under the ground it is wherever the ground is
        if (pit > b.Sunk + .02)
        {
            if (b.Drop == 0 && pit - b.Sunk < 1.5) { b.Sunk = Math.Min(pit, b.Sunk + 5 * Dt); return; } // down a step
            b.Drop += 9.8 * Dt;
            b.Sunk = Math.Min(pit, b.Sunk + b.Drop * Dt);
            if (b.Sunk < pit) return;
            double hard = b.Drop;
            b.Drop = 0;
            Say("thud", b.Feet, Math.Min(2, .4 + hard / 12));
            if (hard > 14 && !b.Dead)
            {
                if (_falls++ < 5) log($"A {b.Kind} fell {pit:0} m into a hole.");
                Damage(b, b.Kind == Species.Tricheliped ? 100 : (hard - 14) * 25, null);
            }
            return;
        }
        b.Drop = 0;
        if (pit < b.Sunk) b.Sunk = Math.Max(pit, b.Sunk - 5 * Dt); // up a slope of it
    }

    /// <summary>A place like Around gives, with ground under it.</summary>
    private Vector3D Firm(Vector3D centre, double from, double to)
    {
        var at = Around(centre, from, to);
        for (int i = 0; i < 8 && PitAt(at) > 1; i++) at = Around(centre, from, to);
        return at;
    }

    private void Walk(Beast b, double speed)
    {
        b.Speed = speed;
        if (ReferenceEquals(b, Mount)) { Stride(b, speed); return; }
        if (b.Saddled) { Tread(b, speed); return; }
        if (speed <= 0) return;
        double step = speed * Dt;
        if (!Pace(b, b.Facing, step))
        {
            // An edge or a wall in a hole: along it, one way or the other.
            var side = Vector3D.Cross(b.Up, b.Facing) * (b.Id % 2 == 0 ? 1 : -1);
            if (!Pace(b, Vector3D.Normalize(b.Facing * .3 + side), step) && !Pace(b, Vector3D.Normalize(b.Facing * .3 - side), step)) { b.Speed = 0; return; }
        }
        b.Up = UpAt(b.At);
        b.Facing = Level(b.Facing, b.Up);
    }

    private Beast Add(Species kind, Vector3D at, Herd? herd = null)
    {
        var b = new Beast(++_ids, kind) { At = at, Herd = herd };
        b.Up = UpAt(at);
        b.Facing = Any(b.Up);
        herd?.Members.Add(b);
        Beasts.Add(b);
        return b;
    }

    public void Clear()
    {
        Beasts.Clear();
        Things.Clear();
        foreach (var pen in _pens)
        {
            // (Who has died stays dead.)
            if (pen.Stocked) pen.Left = pen.Members.Count(m => !m.Dead && !m.Done && ReferenceEquals(m.Pen, pen));
            pen.Members.Clear();
            pen.Stocked = false;
        }
        Mount = null;
        Carried = null;
        Board.Riding = false;
        Board.Seat = null;
        Board.Drag = null;
        _grace.Clear();
        Board.Hint = null;
        Board.Aimed = null;
    }

    // ------------------------------------------------------------------ one tick

    /// <summary>Things that are not the animals' to aim at and use (a station's buttons): the contract's.</summary>
    public Func<PlayerView, Aim?>? AimElsewhere;
    public Action<int>? UseElsewhere;

    public void Step(List<Person> people, PlayerView view, bool near)
    {
        Now += Dt;
        _tick++;
        _people = people;
        _view = view;
        _player = people.FirstOrDefault(p => p.IsPlayer);
        _noise.RemoveAll(n => Now - n.When > 2);
        if (Mount != null && _player is not { Alive: true }) Dismount();
        while (Board.Gunfire.TryDequeue(out var shot))
            Noise(shot, 120);
        while (Board.Orders.TryDequeue(out var o))
            Obey(o);
        while (Board.Throws.TryDequeue(out var thrown))
            Thrown(thrown);
        while (Board.Shots.TryDequeue(out var s))
            Shoot(s);
        while (Board.Blasts.TryDequeue(out var blast))
            foreach (var b in Beasts)
                if (!b.Hidden && Vector3D.Distance(b.Middle, blast.At) < blast.Radius + b.Radius)
                    Damage(b, blast.Damage, null);
        if (Roam && near && _tick % 60 == 0)
            Populate();
        // The Leviathan is there wherever on Kemik the player is, high up as well, and at once after a game is loaded.
        if (Roam && _tick % 30 == 1 && Now >= _skyAfter && Count(Species.Leviathan) == 0)
            Sky();
        Vector3D? drag = Now < _dropUntil ? _drop : null;
        Tend();
        if (_tick % 2 == 0) Spread();
        for (int i = 0; i < Beasts.Count; i++)
        {
            var b = Beasts[i];
            if (b.Keeper is Thing)
            {
                if (b.Pen != null) Unpen(b);
                continue; // in a trap or a vessel: that moves it
            }
            if (b.Pen is { } pen)
            {
                // Kept in a room of a station: it does what its kind does there, and stays there.
                if (b.Saddled) Unpen(b);
                else
                {
                    drag = Caged(b, pen) ?? drag;
                    continue;
                }
            }
            if (b.Kind is Species.Tricheliped or Species.Windmare or Species.Skrillhop or Species.Vorathorn) Settle(b);
            if (b.State == "dead" && b.Kind != Species.Tricheliped)
            {
                Lies(b);
                continue;
            }
            switch (b.Kind)
            {
                case Species.Tricheliped: Tricheliped(b); break;
                case Species.Vorathorn: Uproot(b); drag = Vorathorn(b) ?? drag; break;
                case Species.Windmare: Windmare(b); break;
                case Species.Skrillhop: Skrillhop(b); break;
                case Species.Glimmerwing: Glimmerwing(b); break;
                case Species.Leviathan: Leviathan(b); break;
            }
            if (b.Kind is Species.Windmare or Species.Skrillhop && !b.Dead && !ReferenceEquals(b, Mount)) KeepOut(b);
        }
        Board.Drag = drag is { } d ? Tuple.Create(d) : null;
        foreach (var h in Beasts.Where(b => b.Herd != null).Select(b => b.Herd!).Distinct().ToList())
            Lead(h);
        foreach (var t in Things)
            Move(t);
        Things.RemoveAll(t => t.Gone);
        Hands(view);
        double far = Tuning.GoneBeyond;
        Beasts.RemoveAll(b =>
        {
            bool gone = b.Done || b.Kind != Species.Leviathan && !b.Saddled && b.Keeper == null && b.Pen == null && Vector3D.Distance(b.At, view.At) > far;
            if (gone) { Release(b); b.Herd?.Members.Remove(b); b.Pen?.Members.Remove(b); if (ReferenceEquals(b, Mount)) Dismount(); }
            return gone;
        });
        if (_tick % 10 == 0)
            Board.Hint = Hint();
        // (Every tick, and only a new one when it changes: the client compares it.)
        _saddleInHand = Mount == null && Carried == null && view.OnFoot && world.Holds("Saddle");
        var aim = (Things.Count > 0 || _saddleInHand || Beasts.Exists(b => b.Saddled)) && Aimed(view) is { } a ? new Aim(IdOf(a.On!), a.What) : null;
        aim ??= AimElsewhere?.Invoke(view);
        if (aim != Board.Aimed)
            Board.Aimed = aim;
        Board.Riding = Mount != null;
        Board.Solids = SolidNow(view);
    }

    public IReadOnlyList<Shown> Snapshot()
    {
        var list = new List<Shown>(Beasts.Count + Things.Count);
        foreach (var b in Beasts)
        {
            if (b.Hidden) continue;
            var up = b.Dead && b.Kind == Species.Tricheliped ? -b.Up : b.Tilt.LengthSquared() > .5 ? b.Tilt : b.Up;
            bool quiet = b.Keeper is Thing; // caught: not a sound
            var at = b.Dead && b.Kind == Species.Tricheliped ? b.Feet + b.Up * .45 : b.Feet;
            list.Add(new Shown(b.Id, b.Kind.ToString(), at, (Vector3)up, (Vector3)b.Facing, b.Clip, b.Serial, (float)(b.Age0 + (Now - b.ClipAt) * b.Rate), (float)b.Rate, b.Snap, (float)b.Stretch, quiet ? "" : b.Sound, (float)b.Loud, b.Saddled, (float)b.Bend, (float)b.Fall));
        }
        foreach (var t in Things)
            list.Add(new Shown(-t.Id, t.Model, t.At, (Vector3)t.Up, (Vector3)t.Facing, t.Clip, t.Serial, (float)(t.Age0 + (Now - t.ClipAt) * t.Rate), (float)t.Rate, false, 1, t.Sound, (float)t.Loud, false));
        return list;
    }

    /// <summary>Windmares keep out of each other.</summary>
    private void Spread()
    {
        const double apart = 3.2;
        for (int i = 0; i < Beasts.Count; i++)
        {
            var a = Beasts[i];
            if (a.Kind != Species.Windmare || a.Dead) continue;
            for (int j = i + 1; j < Beasts.Count; j++)
            {
                var b = Beasts[j];
                if (b.Kind != Species.Windmare || b.Dead) continue;
                var d = b.At - a.At;
                if (Math.Abs(d.X) > apart || Math.Abs(d.Y) > apart || Math.Abs(d.Z) > apart) continue;
                var flat = d - a.Up * Vector3D.Dot(d, a.Up);
                double far = flat.Length();
                if (far >= apart) continue;
                var push = (far < .05 ? Any(a.Up) : flat / far) * ((apart - far) * .12);
                // The one that is ridden, tied or busy stays; the other gives way.
                bool aStays = ReferenceEquals(a, Mount) || a.Hitched || a.State != "", bStays = ReferenceEquals(b, Mount) || b.Hitched || b.State != "";
                if (!aStays) Shove(a, OnGround(a.At - push * (bStays ? 2 : 1)));
                if (!bStays) Shove(b, OnGround(b.At + push * (aStays ? 2 : 1)));
            }
        }
    }

    // ------------------------------------------------------------------ being hurt

    private void Shoot(Shot s)
    {
        Beast? hit = null;
        double best = s.Length;
        foreach (var b in Beasts)
        {
            if (b.Hidden || b.Dead || b.Kind == Species.Leviathan) continue;
            for (int k = 0; k < (b.Kind == Species.Vorathorn ? 2 : 1); k++)
            {
                var c = b.Middle + b.Up * (k * 1.6) - s.From;
                double along = Vector3D.Dot(c, (Vector3D)s.Way);
                if (along < 0 || along > best) continue;
                if ((c - (Vector3D)s.Way * along).Length() < b.Radius)
                    (hit, best) = (b, along);
            }
        }
        if (hit != null)
        {
            Say("hit", hit.Middle, .5);
            Damage(hit, s.Damage, s.Shooter);
        }
    }

    public void Damage(Beast b, double damage, object? by)
    {
        if (b.Dead || damage <= 0) return;
        switch (b.Kind)
        {
            case Species.Tricheliped:
                if (++b.Hits >= 2 || damage >= 40) Kill(b);
                break;
            case Species.Vorathorn:
                b.Health -= damage;
                // One that is kept in a room stays up until it is dead: it has nowhere to go.
                if (b.Pen != null && b.Health > 0) break;
                if (b.State is "ungrow" or "gone") { b.Flag |= b.Health <= 0; break; }
                b.Target = by ?? b.Target;
                b.Flag = b.Health <= 0; // the last time it goes under
                b.State = "ungrow";
                Play(b, "ungrow", "vor_ungrow", 1, 2);
                b.Until = Now + 4;
                break;
            case Species.Windmare:
                if (MountsImmortal) break;
                b.Health -= damage;
                if (b.Herd is { } h && h.Mode != "stampede") Stampede(h, b.At - (_view?.At ?? b.At));
                if (b.Health <= 0) { Say("thud", b.At, 1); Kill(b); }
                break;
            case Species.Skrillhop:
                b.Health -= damage;
                if (b.Herd != null) { b.Herd.Mode = "flee"; b.Herd.Until = Now + 12; b.Herd.Heading = Level(b.At - (_view?.At ?? b.At), b.Up) is var away && away.Length() > .5 ? away : Any(b.Up); }
                if (b.Health <= 0) { Say(b.Hushed ? "bird_unshriek" : "bird_shriek", b.Middle, 1); Kill(b); }
                break;
            case Species.Glimmerwing:
                Say("thud", b.At, .4);
                Kill(b);
                break;
        }
    }

    /// <summary>What it had caught or claimed is its own again.</summary>
    private void Release(Beast keeper)
    {
        foreach (var o in Beasts)
            if (ReferenceEquals(o.Keeper, keeper))
            {
                o.Keeper = null;
                if (o.State == "held") { o.State = "walk"; o.Until = Now + 10; }
            }
    }

    private void Kill(Beast b)
    {
        b.Dead = true;
        Release(b);
        if (ReferenceEquals(b, Mount)) Dismount();
        if (b.Kind == Species.Tricheliped)
        {
            // It lies on its back for a while.
            b.Hidden = false;
            b.State = "dead";
            b.Until = Now + 40;
            Play(b, "rest");
        }
        else if (b.Kind is Species.Windmare or Species.Skrillhop or Species.Glimmerwing && b.Keeper is not Thing && !b.Hidden)
        {
            // It drops as it is, and lies there as long as a dead Tricheliped does.
            b.Herd?.Members.Remove(b);
            (b.Herd, b.Keeper, b.Target, b.State, b.Until, b.Next, b.Flag, b.Bend) = (null, null, null, "dead", Now + 40, Now, false, 0);
            b.Tilt = default;
            b.Slot = _r.NextDouble() < .5 ? -1 : 1; // the side it falls to
            b.Vel = b.Facing * Math.Min(b.Speed, 25);
            Play(b, b.Clip, "", 0, 0, b.Age0 + (Now - b.ClipAt) * b.Rate);
        }
        else
            b.Done = true;
    }

    /// <summary>Dead: it keels over where it is (or drops out of the air), lies there, and is gone after a while.</summary>
    private void Lies(Beast b)
    {
        if (Now > b.Until) { b.Done = true; return; }
        double since = Now - b.Next;
        if (b.Kind == Species.Glimmerwing)
        {
            if (b.Flag) return;
            // It tumbles down.
            b.Vel = b.Vel * (1 - .5 * Dt) - UpAt(b.At) * (9.8 * Dt);
            b.At += b.Vel * Dt;
            b.Fall = b.Slot * Math.Min(2.7, since * 6);
            if (world.Ground(b.At, out var g) && Vector3D.Dot(b.At - g, UpAt(g)) <= .05)
            {
                (b.At, b.Up, b.Flag, b.Fall) = (g, UpAt(g), true, b.Slot * 2.7);
                var flat = Level(b.Facing, b.Up);
                b.Facing = flat.Length() > .5 ? flat : Any(b.Up);
                Say("thud", g, .3);
            }
            return;
        }
        // What speed it had carries it on a little.
        double speed = b.Vel.Length();
        if (speed > .05)
        {
            var way = b.Vel / speed;
            speed = Math.Max(0, speed - 18 * Dt);
            b.At = OnGround(b.At + way * (speed * Dt));
            b.Up = UpAt(b.At);
            b.Vel = Level(way, b.Up) * speed;
            var ahead = Level(b.Facing, b.Up);
            if (ahead.Length() > .5) b.Facing = ahead;
        }
        if (b.Flag) return;
        double k = Math.Min(1, since / (b.Kind == Species.Skrillhop ? 1.1 : .85));
        b.Fall = b.Slot * (Math.PI / 2) * k * k;
        if (k >= 1)
        {
            b.Flag = true;
            Say("thud", b.At, b.Kind == Species.Windmare ? 1.4 : .9);
        }
    }

    // ------------------------------------------------------------------ who lives where

    /// <summary>(Those that live in the open: not the ones kept in a station's rooms.)</summary>
    private int Count(Species kind) => Beasts.Count(b => b.Kind == kind && !b.Dead && b.Pen == null);

    private void Populate()
    {
        var at = _view!.At;
        // Trichelipeds come as a pack. Once the pack is dead or gone the player is left alone for a good while.
        int crabs = Count(Species.Tricheliped);
        if (crabs == 0 && _pack)
            (_pack, _nextPack) = (false, Now + Tuning.TrichelipedBreakMinutes * 60 * Rnd(.9, 1.15));
        if (crabs == 0 && Now > _nextPack && Tuning.TrichelipedPackMax > 0)
        {
            _pack = true;
            var den = Firm(at, 60, 140);
            int pack = _r.Next(Math.Max(1, Tuning.TrichelipedPackMin), Tuning.TrichelipedPackMax + 1);
            for (int i = 0; i < pack; i++)
                Burrowed(Firm(den, 2, 14));
        }
        else if (crabs > 0)
            _pack = true; // summoned ones count as a pack too
        if (Count(Species.Vorathorn) == 0 && Now > _nextGrove)
        {
            _nextGrove = Now + Tuning.VorathornMinutes * 60 * Rnd(.6, 1.4);
            Grove(Firm(at, 22, Tuning.VorathornSpawnRadius));
        }
        // A flock now and then: it stays a while and hops off, and it is a while before the next.
        int birds = Beasts.Where(b => b.Kind == Species.Skrillhop && b.Herd != null && b.Herd.Mode != "leave").Select(b => b.Herd).Distinct().Count();
        if (birds < Tuning.SkrillhopHerds && Now > _nextFlock)
        {
            double stay = Tuning.SkrillhopStayMinutes * 60 * Rnd(.7, 1.4);
            Flock(Firm(at, 80, 250)).Leave = Now + stay;
            _nextFlock = Now + stay + Tuning.SkrillhopMinutes * 60 * Rnd(.6, 1.4);
        }
        if (Count(Species.Glimmerwing) < Tuning.Glimmerwings && _r.NextDouble() < .2)
            Dragonfly(Around(at, 30, 120));
        if (Now > _nextMares)
        {
            _nextMares = Now + Rnd(180, 420);
            if (!Beasts.Any(b => b.Kind == Species.Windmare && !b.Saddled) && _r.NextDouble() < Tuning.WindmareChance)
                Mares(Firm(at, 200, 350), Tuning.WindmareHerd);
        }
    }

    public Beast Burrowed(Vector3D at)
    {
        var b = Add(Species.Tricheliped, at);
        (b.State, b.Hidden, b.Goal) = ("under", true, Around(at, 10, 40));
        return b;
    }

    public Herd Grove(Vector3D at)
    {
        var h = new Herd { Centre = at, NextJoin = Now + Tuning.VorathornJoinSeconds };
        Sprout(Add(Species.Vorathorn, at, h), Tuning.VorathornSproutRate);
        return h;
    }

    private void Sprout(Beast b, double rate)
    {
        if (b.Health <= 0) b.Health = Tuning.VorathornHealth;
        (b.State, b.Hidden, b.Until) = ("sprout", false, Now + 20 / rate);
        Play(b, "sprout", "vor_sprout", 1, rate);
    }

    public Herd Flock(Vector3D at)
    {
        var h = new Herd { Centre = at, Until = Now + Rnd(20, 60), Heading = Any(UpAt(at)) };
        int n = _r.Next(Tuning.SkrillhopFlockMin, Tuning.SkrillhopFlockMax + 1);
        for (int i = 0; i < n; i++)
        {
            var b = Add(Species.Skrillhop, Firm(at, 3, 12), h);
            (b.State, b.Health, b.Until) = ("rest", 80, Now + Rnd(1, 6));
        }
        return h;
    }

    public Beast Dragonfly(Vector3D at)
    {
        var b = Add(Species.Glimmerwing, at);
        b.Height = Rnd(2, 8);
        b.At = at + b.Up * b.Height;
        (b.State, b.Goal, b.Health, b.Slot) = ("fly", at, 10, Rnd(0, 100));
        b.Vel = b.Facing * 2;
        Play(b, "forward_flight", "fly_forward_flight", .6);
        return b;
    }

    public Herd Mares(Vector3D at, int count)
    {
        var h = new Herd { Centre = at, Until = Now + Rnd(30, 90) };
        h.Heading = Any(UpAt(at));
        for (int i = 0; i < count; i++)
        {
            var b = Add(Species.Windmare, Firm(at, 3, 8 + count * 1.2), h);
            (b.Health, b.Slot, b.SlotFar, b.Next) = (Tuning.WindmareHealth, _r.NextDouble() * Math.PI * 2, Rnd(4, 8 + count * 1.5), Now + Rnd(0, 8));
            Play(b, "idle", "mare_idle", .5);
        }
        return h;
    }

    public Beast Sky()
    {
        var c = _view!.At;
        var up = UpAt(c);
        var b = Add(Species.Leviathan, c + Any(up) * (Tuning.LeviathanDistance * Rnd(.45, .8)) + up * Tuning.LeviathanAltitude);
        (b.State, b.Goal, b.Next, b.Height) = ("cruise", c, 0, Tuning.LeviathanAltitude);
        var to = Level(c - b.At, UpAt(b.At));
        if (to.Length() > .5) b.Facing = to;
        _nextDive = Now + Tuning.LeviathanDiveMinutes * 60 * Rnd(.5, 1.5);
        Play(b, "fly", "lev_fly", 22);
        return b;
    }
}
