using Keen.VRage.Library.Mathematics;

namespace SE2AnimalsOfKemik;

public sealed class Herd
{
    public readonly List<Beast> Members = new();
    public Vector3D Centre, Heading;
    public string Mode = "graze";
    public double Until, NextJoin, Speed;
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
    /// <summary>The slope it stands on (zero: straight up), how sharply it turns, and where it is tied.</summary>
    public Vector3D Tilt, Post;
    public double Bend;
    /// <summary>Dead: how far it has keeled over, in radians (negative: to its left).</summary>
    public double Fall;
    public object? Target;
    public Herd? Herd;
    /// <summary>The one that has caught or claimed it (a trap, a containment, a bird, a mount).</summary>
    public object? Keeper;
    public Vector3D Middle => At + Up * (Kind switch { Species.Tricheliped => .3, Species.Vorathorn => 2, Species.Windmare => 1.5, Species.Skrillhop => 2.4, _ => 0 });
    public double Radius => Kind switch { Species.Tricheliped => .6, Species.Vorathorn => 1.1, Species.Windmare => 1.5, Species.Skrillhop => 1.4, Species.Glimmerwing => .6, _ => 0 };
}

/// <summary>A trap or a containment vessel.</summary>
public sealed class Thing(int id, string model)
{
    public readonly int Id = id;
    public readonly string Model = model;
    public Vector3D At, Up, Facing, Vel;
    public string State = "idle", Clip = "rest", Sound = "";
    public int Serial;
    public double ClipAt, Rate = 1, Age0, Loud, Until;
    public bool Open, Gone;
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
    private double _nextGrove, _nextMares = 20, _nextDive, _mountSpeed, _skyAfter, _nextPack = 90;
    private bool _pack;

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

    /// <summary>Where a Windmare's hoof stands: one that wears a saddle stands on the ground as it is now.</summary>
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

    private void Walk(Beast b, double speed)
    {
        b.Speed = speed;
        if (ReferenceEquals(b, Mount)) { Stride(b, speed); return; }
        if (speed <= 0)
        {
            // Left in the air (its rider got off in a jump): down it comes.
            if (b.Saddled && (_tick + b.Id) % 20 == 0 && Floor(b.At, b.Up, 60) is { } under && Vector3D.Dot(b.At - under, b.Up) > .5) b.At = under;
            return;
        }
        var next = b.At + b.Facing * (speed * Dt);
        if (b.Saddled && Floor(next, b.Up, 60) is { } floor)
        {
            // It doesn't climb a wall, and it stays down in a tunnel.
            if (Vector3D.Dot(floor - next, b.Up) > 1.3) { b.Speed = 0; return; }
            b.At = floor;
        }
        else if (b.Saddled && Plain(b, next) == null) { b.Speed = 0; return; } // into a tunnel's wall
        else
            b.At = OnGround(next);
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
        Mount = null;
        Carried = null;
        Board.Riding = false;
        Board.Seat = null;
        Board.Drag = null;
        _grace.Clear();
        Board.Hint = null;
    }

    // ------------------------------------------------------------------ one tick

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
        if (_tick % 2 == 0) Spread();
        for (int i = 0; i < Beasts.Count; i++)
        {
            var b = Beasts[i];
            if (b.Keeper is Thing)
                continue; // in a trap or a vessel: that moves it
            if (b.State == "dead" && b.Kind != Species.Tricheliped)
            {
                Lies(b);
                continue;
            }
            switch (b.Kind)
            {
                case Species.Tricheliped: Tricheliped(b); break;
                case Species.Vorathorn: drag = Vorathorn(b) ?? drag; break;
                case Species.Windmare: Windmare(b); break;
                case Species.Skrillhop: Skrillhop(b); break;
                case Species.Glimmerwing: Glimmerwing(b); break;
                case Species.Leviathan: Leviathan(b); break;
            }
        }
        Board.Drag = drag is { } d ? Tuple.Create(d) : null;
        foreach (var h in Beasts.Where(b => b.Herd != null).Select(b => b.Herd!).Distinct().ToList())
            Lead(h);
        foreach (var t in Things)
            Move(t);
        Things.RemoveAll(t => t.Gone);
        double far = Tuning.GoneBeyond;
        Beasts.RemoveAll(b =>
        {
            bool gone = b.Done || b.Kind != Species.Leviathan && !b.Saddled && b.Keeper == null && Vector3D.Distance(b.At, view.At) > far;
            if (gone) { Release(b); b.Herd?.Members.Remove(b); if (ReferenceEquals(b, Mount)) Dismount(); }
            return gone;
        });
        if (_tick % 10 == 0)
            Board.Hint = Hint();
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
            var at = b.Dead && b.Kind == Species.Tricheliped ? b.At + b.Up * .45 : b.At;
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
                if (!aStays) a.At = OnGround(a.At - push * (bStays ? 2 : 1));
                if (!bStays) b.At = OnGround(b.At + push * (aStays ? 2 : 1));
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
                if (b.Health <= 0) { Say("bird_shriek", b.Middle, 1); Kill(b); }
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

    private int Count(Species kind) => Beasts.Count(b => b.Kind == kind && !b.Dead);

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
            var den = Around(at, 60, 140);
            int pack = _r.Next(Math.Max(1, Tuning.TrichelipedPackMin), Tuning.TrichelipedPackMax + 1);
            for (int i = 0; i < pack; i++)
                Burrowed(Around(den, 2, 14));
        }
        else if (crabs > 0)
            _pack = true; // summoned ones count as a pack too
        if (Count(Species.Vorathorn) == 0 && Now > _nextGrove)
        {
            _nextGrove = Now + Tuning.VorathornMinutes * 60 * Rnd(.6, 1.4);
            Grove(Around(at, 22, Tuning.VorathornSpawnRadius));
        }
        int birds = Beasts.Where(b => b.Kind == Species.Skrillhop && b.Herd != null).Select(b => b.Herd).Distinct().Count();
        if (birds < Tuning.SkrillhopHerds && _r.NextDouble() < .1)
            Flock(Around(at, 80, 250));
        if (Count(Species.Glimmerwing) < Tuning.Glimmerwings && _r.NextDouble() < .2)
            Dragonfly(Around(at, 30, 120));
        if (Now > _nextMares)
        {
            _nextMares = Now + Rnd(180, 420);
            if (!Beasts.Any(b => b.Kind == Species.Windmare && !b.Saddled) && _r.NextDouble() < Tuning.WindmareChance)
                Mares(Around(at, 200, 350), Tuning.WindmareHerd);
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
            var b = Add(Species.Skrillhop, Around(at, 3, 12), h);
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
            var b = Add(Species.Windmare, Around(at, 3, 8 + count * 1.2), h);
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
