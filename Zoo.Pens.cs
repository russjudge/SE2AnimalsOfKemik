using Keen.VRage.Library.Mathematics;

namespace SE2AnimalsOfKemik;

/// <summary>
/// A room of a station that animals are kept in, as it stands in the world: the middle of its floor, which way its
/// three sides point, half its length (X) and half its width (Z), how high it is inside. Its animals never leave it
/// and never go into the ground. Hostile: they go for whoever comes in. Clear: metres at its far (+X) end they
/// keep out of. Air: what is in the room - anything but Kemik's own is the end of a Tricheliped.
/// </summary>
public sealed class Pen(string name, Species kind, int count, Vector3D floor, Vector3D x, Vector3D up, Vector3D z, double halfX, double halfZ, double high, bool hostile = false, double clear = 0)
{
    public readonly string Name = name;
    public readonly Species Kind = kind;
    public readonly int Count = count;
    public readonly Vector3D Floor = floor, X = x, Up = up, Z = z;
    public readonly double HalfX = halfX, HalfZ = halfZ, High = high, Clear = clear;
    public readonly bool Hostile = hostile;
    public Air Air = Air.Kemik;
    /// <summary>How many of them are alive and still the room's own (not caught, not saddled).</summary>
    public int Left = count;
    /// <summary>They are in the world (the player is near).</summary>
    public bool Stocked;
    public readonly List<Beast> Members = new();

    public (double X, double Y, double Z) Local(Vector3D at)
    {
        var d = at - Floor;
        return (Vector3D.Dot(d, X), Vector3D.Dot(d, Up), Vector3D.Dot(d, Z));
    }

    /// <summary>Someone or something is in the room (with margin: so far inside its walls, or - negative - outside).</summary>
    public bool Holds(Vector3D at, double margin = 0)
    {
        var (lx, ly, lz) = Local(at);
        return Math.Abs(lx) < HalfX - margin && Math.Abs(lz) < HalfZ - margin && ly > -.6 && ly < High + .3;
    }

    public Vector3D At(double lx, double lz, double height = 0) => Floor + X * lx + Z * lz + Up * height;

    /// <summary>The place in the room nearest to that one: on its floor (or so high above it), so far from its walls.</summary>
    public Vector3D Clamp(Vector3D at, double margin, double? height = 0)
    {
        var (lx, ly, lz) = Local(at);
        double farX = Math.Max(0, HalfX - margin), farZ = Math.Max(0, HalfZ - margin);
        return At(Math.Clamp(lx, -farX, Math.Max(-farX, farX - Clear)), Math.Clamp(lz, -farZ, farZ), height ?? Math.Clamp(ly, .4, Math.Max(.4, High - .6)));
    }
}

public sealed partial class Zoo
{
    private IReadOnlyList<Pen> _pens = [];
    private const double PenNear = 260, PenFar = 340;
    private int _saidPens;

    public IReadOnlyList<Pen> Pens => _pens;

    /// <summary>The rooms animals are kept in, as the contract's stations have them (null: none). Their animals come
    /// when the player is near and go when the player is far; who has died stays dead until the world is loaded again.</summary>
    public void Enclose(IReadOnlyList<Pen>? pens)
    {
        if (ReferenceEquals(pens, _pens) || pens == null && _pens.Count == 0) return;
        foreach (var old in _pens) Empty(old);
        _pens = pens ?? [];
    }

    private void Empty(Pen pen)
    {
        foreach (var m in pen.Members)
            if (ReferenceEquals(m.Pen, pen)) { m.Pen = null; m.Done = true; }
        pen.Members.Clear();
        pen.Stocked = false;
    }

    /// <summary>An animal is no longer the room's (caught in a trap, saddled): from now on it is as any of its kind.</summary>
    private void Unpen(Beast b)
    {
        if (b.Pen is not { } pen) return;
        pen.Members.Remove(b);
        pen.Left = Math.Max(0, pen.Left - 1);
        b.Pen = null;
        if (b.Kind == Species.Windmare && b.Health <= 0) b.Health = Tuning.WindmareHealth;
        log($"A {b.Kind} of {pen.Name} is {(b.Saddled ? "saddled" : "caught")}: it is no longer kept there ({pen.Left} left).");
    }

    /// <summary>The rooms are filled when the player comes near and emptied when the player is far.</summary>
    private void Tend()
    {
        if (_pens.Count == 0 || _view == null || _tick % 30 != 7) return;
        foreach (var pen in _pens)
        {
            double far = Vector3D.Distance(pen.Floor, _view.At);
            if (!pen.Stocked && far < PenNear) Stock(pen);
            else if (pen.Stocked && far > PenFar)
            {
                pen.Left = pen.Members.Count(m => !m.Dead && ReferenceEquals(m.Pen, pen));
                Empty(pen);
            }
        }
    }

    private void Stock(Pen pen)
    {
        pen.Stocked = true;
        for (int i = 0; i < pen.Left; i++)
        {
            double margin = pen.Kind switch { Species.Windmare => 2.2, Species.Skrillhop => 2, Species.Vorathorn => 2, _ => .8 };
            // Vorathorns stand in a row down the room, a little to one side and the other; the rest anywhere.
            var at = pen.Kind == Species.Vorathorn
                ? pen.At(-pen.HalfX + (i + .5) * 2 * pen.HalfX / pen.Left, (i % 2 == 0 ? -.3 : .3) * pen.HalfZ)
                : pen.Clamp(pen.At(Rnd(-pen.HalfX, pen.HalfX), Rnd(-pen.HalfZ, pen.HalfZ)), margin);
            var b = Add(pen.Kind, at);
            (b.Pen, b.Up) = (pen, pen.Up);
            b.Facing = Level(pen.X * Rnd(-1, 1) + pen.Z * Rnd(-1, 1), pen.Up) is var f && f.Length() > .5 ? f : pen.X;
            pen.Members.Add(b);
            switch (pen.Kind)
            {
                case Species.Tricheliped:
                    (b.State, b.Goal, b.Next) = ("room", at, Now + Rnd(0, 3));
                    Play(b, "scuttle", "tri_scuttle", .5, .15);
                    break;
                case Species.Vorathorn:
                    // Fully grown, and it stays where it is.
                    (b.State, b.Health, b.SlotFar, b.Next) = ("idle", Tuning.VorathornHealth, Tuning.VorathornReach, Now + 1);
                    Play(b, "idle", "vor_idle", .6, 1, Rnd(0, 3));
                    break;
                case Species.Windmare:
                    (b.State, b.Health, b.Goal, b.Next) = ("", Tuning.WindmareHealth, at, Now + Rnd(0, 10));
                    Play(b, "idle", "mare_idle", .5, 1, Rnd(0, 3));
                    break;
                case Species.Skrillhop:
                    (b.State, b.Health, b.Until) = ("rest", 80, Now + Rnd(1, 8));
                    Play(b, "rest");
                    break;
                case Species.Glimmerwing:
                    (b.State, b.Health, b.Goal, b.Height, b.Next) = ("fly", 10, at, Rnd(.8, pen.High - 1), Now + Rnd(0, 4));
                    b.At = at + pen.Up * b.Height;
                    Play(b, "forward_flight", "fly_forward_flight", .6);
                    break;
            }
        }
        if (_saidPens++ < 12)
            log($"{pen.Left} {pen.Kind}{(pen.Left == 1 ? "" : "s")} are in {pen.Name} ({pen.HalfX * 2:0.#} m by {pen.HalfZ * 2:0.#} m, {pen.High:0.#} m high).");
    }

    /// <summary>The player, if in that room and alive.</summary>
    private Person? Guest(Pen pen) => _player is { Alive: true } p && pen.Holds(p.Feet) ? p : null;

    /// <summary>One tick of an animal that is kept in a room. Where it pulls the player to, if it does.</summary>
    private Vector3D? Caged(Beast b, Pen pen)
    {
        (b.Up, b.Sunk, b.Drop) = (pen.Up, 0, 0);
        // (Whatever else has moved it - others of its kind pushing - it is on the room's floor, inside its walls.)
        if (b.Kind is Species.Windmare or Species.Skrillhop) b.At = pen.Clamp(b.At, 2);
        else if (b.Kind == Species.Tricheliped && b.State != "roomleap") b.At = pen.Clamp(b.At, .5);
        if (b.State == "dead")
        {
            LiesIn(b, pen);
            return null;
        }
        switch (b.Kind)
        {
            case Species.Tricheliped:
                CagedTricheliped(b, pen);
                break;
            case Species.Vorathorn:
                // As in the open, but only the player in its room is its prey (see Victim), and it never moves.
                return Vorathorn(b);
            case Species.Windmare:
                if (Now > b.Next || b.Speed > 0 && Flat(b.Goal, b.At, pen.Up) < 1)
                {
                    // It stands about for a while, then walks somewhere else in the hall.
                    bool stand = b.Speed > 0 || _r.NextDouble() < .4;
                    b.Next = Now + (stand ? Rnd(4, 14) : Rnd(6, 16));
                    b.Goal = stand ? b.At : pen.Clamp(pen.At(Rnd(-pen.HalfX, pen.HalfX), Rnd(-pen.HalfZ, pen.HalfZ)), 2.2);
                }
                double left = Flat(b.Goal, b.At, pen.Up);
                if (left > 1) Turn(b, b.Goal - b.At, 1.2);
                Step(b, pen, left > 1 ? 1.1 : 0, 2.2);
                if (b.Speed < .1) Keep(b, "idle", "mare_idle", .5);
                else Keep(b, "walk", "mare_walk", 1.2, Math.Clamp(b.Speed / Gaits[0].Speed, .45, 2.8));
                break;
            case Species.Skrillhop:
                CagedSkrillhop(b, pen);
                break;
            case Species.Glimmerwing:
                CagedGlimmerwing(b, pen);
                break;
        }
        return null;
    }

    /// <summary>One step the way it faces, on the room's floor and inside its walls.</summary>
    private void Step(Beast b, Pen pen, double speed, double margin)
    {
        b.Speed = speed;
        if (speed <= 0) return;
        b.At = pen.Clamp(b.At + b.Facing * (speed * Dt), margin);
        b.Facing = Level(b.Facing, pen.Up);
    }

    private void CagedTricheliped(Beast b, Pen pen)
    {
        var t = Tuning;
        // The air of the room (staggered, so that they die one after the other).
        if ((_tick + b.Id * 7) % 45 == 0 && pen.Air != Air.Kemik)
        {
            Kill(b);
            b.At = pen.Clamp(b.At, .5);
            return;
        }
        var guest = pen.Hostile ? Guest(pen) : null;
        switch (b.State)
        {
            case "roomleap":
                if (Now < b.Until) break;
                b.At = pen.Clamp(b.Goal, .6);
                Say("tri_touchdown", b.At, 1.2);
                if (b.Target is Person victim && victim.Alive && Vector3D.Distance(victim.Feet, b.At) < 1.6)
                {
                    world.Hurt(victim, t.TrichelipedDamage, victim.Middle, (Vector3)b.Facing);
                    (b.State, b.Until) = ("roomland", Now + .6);
                    Play(b, "scuttle", "tri_scuttle", 1, .3, 0, true);
                }
                else
                {
                    (b.State, b.Until) = ("roomland", Now + .9);
                    Play(b, "missed_attack_recovery", "tri_recover", 1, 1, 0, true);
                }
                break;
            case "roomland":
                if (Now < b.Until) break;
                (b.State, b.Next, b.Goal) = ("room", Now + 1.5, b.At);
                Play(b, "scuttle", "tri_scuttle", 1, 1, 0, true);
                break;
            default:
                if (guest != null)
                {
                    double d = Flat(guest.Feet, b.At, pen.Up);
                    Turn(b, guest.Feet - b.At, 2.5);
                    if (d < t.TrichelipedLeap * 1.25 && Now > b.Next && Vector3D.Dot(b.Facing, Level(guest.Feet - b.At, pen.Up)) > .9)
                    {
                        var land = pen.Clamp(guest.Feet + guest.Velocity * .7, .6);
                        double far = Math.Clamp(Flat(land, b.At, pen.Up), 2, t.TrichelipedLeap * 1.4);
                        b.Facing = Level(land - b.At, pen.Up) is var f && f.Length() > .5 ? f : b.Facing;
                        (b.State, b.Until, b.Target, b.Slot) = ("roomleap", Now + 1.1, guest, far);
                        b.Goal = b.At + b.Facing * far;
                        Play(b, "leaping_attack", "tri_leap", 1.2, 1, 0, false, far / t.TrichelipedLeap);
                        break;
                    }
                    Step(b, pen, d > 1 ? t.TrichelipedWalk : 0, .6);
                }
                else
                {
                    if (Now > b.Next) { b.Next = Now + Rnd(3, 12); b.Goal = pen.Clamp(pen.At(Rnd(-pen.HalfX, pen.HalfX), Rnd(-pen.HalfZ, pen.HalfZ)), .6); }
                    Turn(b, b.Goal - b.At, 1.5);
                    Step(b, pen, Flat(b.Goal, b.At, pen.Up) > 1 ? t.TrichelipedWalk * .6 : 0, .6);
                }
                if (b.Clip != "scuttle") Play(b, "scuttle", "tri_scuttle", .6);
                b.Rate = b.Speed > .05 ? 1 : .15;
                break;
        }
    }

    private void CagedSkrillhop(Beast b, Pen pen)
    {
        switch (b.State)
        {
            case "shriek":
                if (Now > b.Until) { b.State = "rest"; b.Until = Now + Rnd(3, 10); }
                break;
            case "hop":
                if (Flat(b.Goal, b.At, pen.Up) < 1.5) { b.State = "rest"; b.Until = Now + Rnd(3, 10); b.Speed = 0; break; }
                if (b.Clip != "hop_loop") Play(b, "hop_loop");
                // (One hop is one turn of the clip; it is in the air for its middle part - as in the open.)
                double phase = (Now - b.ClipAt) / 1.2 % 1;
                if (phase < .23) Turn(b, b.Goal - b.At, 4);
                bool air = phase is > .23 and < .67;
                Step(b, pen, air ? Tuning.SkrillhopSpeed / .44 : 0, 2);
                if (!air && b.Flag) Say("bird_hop", b.At, 1.2);
                b.Flag = air;
                break;
            default:
                Keep(b, "rest");
                if (Now < b.Until) break;
                if (_r.NextDouble() < .2) { b.State = "shriek"; b.Until = Now + 1.6; Play(b, "shriek", b.Hushed ? "bird_unshriek" : "bird_shriek", 2.5); break; }
                b.Goal = pen.Clamp(pen.At(Rnd(-pen.HalfX, pen.HalfX), Rnd(-pen.HalfZ, pen.HalfZ)), 2);
                (b.State, b.Flag) = ("hop", false);
                break;
        }
    }

    private void CagedGlimmerwing(Beast b, Pen pen)
    {
        var up = pen.Up;
        if (Now > b.Next)
        {
            b.Next = Now + Rnd(3, 8);
            b.Goal = pen.Clamp(pen.At(Rnd(-pen.HalfX, pen.HalfX), Rnd(-pen.HalfZ, pen.HalfZ)), 1.2);
            b.Height = Rnd(.8, Math.Max(1, pen.High - 1));
            b.State = _r.NextDouble() < .35 ? "hover" : "fly";
        }
        var to = b.Goal + up * b.Height - b.At;
        double far = to.Length(), rise = Vector3D.Dot(to, up);
        var flat = Level(to, up);
        bool there = far < 1.2;
        double want = there ? .2 : b.State == "hover" ? 1 : Math.Min(Tuning.GlimmerwingSpeed * .6, 3);
        var before = b.Facing;
        if (flat.Length() > .5) Turn(b, flat, 2.2);
        double turned = Vector3D.Dot(Vector3D.Cross(up, before), b.Facing) / Dt;
        b.Speed += Math.Clamp(want - b.Speed, -3 * Dt, 2.5 * Dt);
        double climb = Math.Clamp(rise, -1.5, 1.5);
        b.At = pen.Clamp(b.At + Level(b.Facing, up) * (b.Speed * Dt) + up * (climb * Dt), 1, null);
        b.Facing = Level(b.Facing, up);
        string clip = b.Speed < 1.2 ? "hover" : Math.Abs(turned) > .45 ? "bank_" + (turned > 0 ? "left" : "right") : climb > 1.2 ? "climb_flight" : "forward_flight";
        if (clip != b.Clip && Now - b.ClipAt > .7)
            Play(b, clip, "fly_" + clip, .6);
    }

    /// <summary>A dead one in a room: it drops to the room's floor, keels over and lies there for a while.</summary>
    private void LiesIn(Beast b, Pen pen)
    {
        if (Now > b.Until) { b.Done = true; return; }
        if (b.Kind == Species.Tricheliped) return;
        double since = Now - b.Next;
        if (b.Kind == Species.Glimmerwing)
        {
            if (b.Flag) return;
            b.Vel = b.Vel * (1 - .5 * Dt) - pen.Up * (9.8 * Dt);
            b.At = pen.Clamp(b.At + b.Vel * Dt, .5, null);
            b.Fall = b.Slot * Math.Min(2.7, since * 6);
            if (pen.Local(b.At).Y <= .45)
            {
                (b.At, b.Flag, b.Fall) = (pen.Clamp(b.At, .5), true, b.Slot * 2.7);
                Say("thud", b.At, .3);
            }
            return;
        }
        b.Vel = default;
        b.At = pen.Clamp(b.At, .5);
        if (b.Flag) return;
        double k = Math.Min(1, since / (b.Kind == Species.Skrillhop ? 1.1 : .85));
        b.Fall = b.Slot * (Math.PI / 2) * k * k;
        if (k >= 1)
        {
            b.Flag = true;
            Say("thud", b.At, b.Kind == Species.Windmare ? 1.4 : .9);
        }
    }
}
