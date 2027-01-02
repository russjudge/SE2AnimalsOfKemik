using Keen.VRage.Library.Mathematics;

namespace SE2AnimalsOfKemik;

public sealed partial class Zoo
{
    // ------------------------------------------------------------------ Tricheliped

    /// <summary>The loudest thing it can hear through the ground from where it is.</summary>
    private (Vector3D At, Person? Who)? Heard(Beast b)
    {
        (Vector3D, Person?)? best = null;
        double loudest = 0;
        foreach (var p in _people)
        {
            if (!p.Alive || !p.OnFoot) continue;
            double d = Vector3D.Distance(p.Feet, b.At), l = p.Noise - d;
            if (l > loudest) (best, loudest) = ((p.Feet, p), l);
        }
        foreach (var n in _noise)
        {
            double l = n.Radius - Vector3D.Distance(n.At, b.At);
            if (l > loudest) (best, loudest) = ((n.At, null), l);
        }
        return best;
    }

    private Person? Prey(Beast b, double within)
    {
        Person? best = null;
        foreach (var p in _people)
            if (p.Alive && p.OnFoot && Vector3D.Distance(p.Feet, b.Feet) is var d && d < within)
                (best, within) = (p, d);
        return best;
    }

    private void Tricheliped(Beast b)
    {
        var t = Tuning;
        if (b.State == "dead")
        {
            if (Now > b.Until) b.Done = true;
            return;
        }
        if (!b.Hidden && (_tick + b.Id) % 30 == 0 && world.AirAt(b.Middle) != Air.Kemik)
        {
            Kill(b); // oxygen and vacuum are both the end of it
            return;
        }
        switch (b.State)
        {
            case "under":
                if ((_tick + b.Id) % 15 == 0 && !b.Flag && Heard(b) is { } heard)
                    (b.Goal, b.Target) = (heard.At, heard.Who);
                var way = Level(b.Goal - b.At, b.Up);
                double left = Flat(b.Goal, b.At, b.Up);
                if (left > 1.5)
                {
                    b.Facing = way;
                    Walk(b, t.TrichelipedDig);
                }
                else if (b.Target != null || _r.NextDouble() < .002)
                {
                    // Up where the last sound came from.
                    (b.State, b.Hidden, b.Until) = ("rise", false, Now + 1);
                    if (b.Target is Person p) b.Facing = Level(p.Feet - b.At, b.Up) is var f && f.Length() > .5 ? f : b.Facing;
                    Play(b, "burrow", "tri_burrow", 1, -2, 2);
                }
                else if (_r.NextDouble() < .01)
                    b.Goal = Around(b.At, 10, 40);
                break;
            case "rise":
                if (Now > b.Until)
                {
                    (b.State, b.Until, b.Next) = ("walk", Now + Rnd(12, 20), Now + .4);
                    Play(b, "scuttle", "tri_scuttle", 1);
                }
                break;
            case "walk":
                var prey = Prey(b, 14);
                if (prey != null)
                {
                    b.Until = Math.Max(b.Until, Now + 6);
                    double d = Flat(prey.Feet, b.At, b.Up);
                    Turn(b, prey.Feet - b.At, 2.5);
                    if (d < t.TrichelipedLeap * 1.25 && Now > b.Next && Vector3D.Dot(b.Facing, Level(prey.Feet - b.At, b.Up)) > .9)
                    {
                        // It lands where the prey will be.
                        var land = prey.Feet + prey.Velocity * .7;
                        double far = Math.Clamp(Flat(land, b.At, b.Up), 2, t.TrichelipedLeap * 1.4);
                        b.Facing = Level(land - b.At, b.Up) is var f && f.Length() > .5 ? f : b.Facing;
                        (b.State, b.Until, b.Target, b.Slot) = ("leap", Now + 1.1, prey, far);
                        b.Goal = b.At + b.Facing * far;
                        Play(b, "leaping_attack", "tri_leap", 1.2, 1, 0, false, far / t.TrichelipedLeap);
                    }
                    else
                        Walk(b, d > 1 ? t.TrichelipedWalk : 0);
                }
                else if (Now > b.Until)
                    Dig(b, false);
                else
                {
                    if (_r.NextDouble() < .01) b.Goal = Around(b.At, 3, 10);
                    Turn(b, b.Goal - b.At, 1.5);
                    Walk(b, Flat(b.Goal, b.At, b.Up) > 1 ? t.TrichelipedWalk : 0);
                }
                b.Rate = b.Speed > .05 ? 1 : .15;
                break;
            case "leap":
                if (Now < b.Until) break;
                // Touchdown: it is now where its leap took it.
                b.At = OnGround(b.Goal);
                b.Up = UpAt(b.At);
                Say("tri_touchdown", b.At, 1.2);
                if (b.Target is Person victim && victim.Alive && Vector3D.Distance(victim.Feet, b.Feet) < 1.6)
                {
                    world.Hurt(victim, t.TrichelipedDamage, victim.Middle, (Vector3)b.Facing);
                    (b.State, b.Until, b.Flag) = ("landed", Now + .6, true);
                    Play(b, "scuttle", "tri_scuttle", 1, .3, 0, true);
                }
                else
                {
                    (b.State, b.Until) = ("landed", Now + .9);
                    b.Flag = false;
                    Play(b, "missed_attack_recovery", "tri_recover", 1, 1, 0, true);
                }
                break;
            case "landed":
                if (Now < b.Until) break;
                if (b.Flag && b.Target is Person dead && !dead.Alive)
                    Dig(b, true); // it has killed: down and away
                else
                {
                    (b.State, b.Until, b.Next, b.Flag) = ("walk", Now + Rnd(10, 16), Now + 1.5, false);
                    Play(b, "scuttle", "tri_scuttle", 1, 1, 0, true);
                }
                break;
            case "dig":
                if (Now < b.Until) break;
                if (b.Flag) { b.Done = true; break; }
                (b.State, b.Hidden, b.Target, b.Goal) = ("under", true, null, Around(b.At, 10, 40));
                break;
            case "room": // kept in a sealed room: it can't dig; it waits and attacks whoever comes in
                if (Prey(b, b.SlotFar) is { } guest) { b.State = "walk"; b.Until = double.MaxValue; b.Target = guest; }
                break;
        }
    }

    private void Dig(Beast b, bool forGood)
    {
        if (b.Until == double.MaxValue) return; // on a floor it can't
        (b.State, b.Until, b.Flag) = ("dig", Now + 2, forGood);
        Play(b, "burrow", "tri_burrow", 1);
    }

    // ------------------------------------------------------------------ Vorathorn

    /// <summary>Who is within its reach: a person, or any animal that is not its own kind. Never one that another of them is
    /// after, nor one that has just been let go.</summary>
    private object? Victim(Beast b, out Vector3D at)
    {
        object? best = null;
        double near = b.SlotFar > 0 ? b.SlotFar : Tuning.VorathornReach;
        at = default;
        bool Free(object who)
        {
            if (_grace.TryGetValue(who, out double until) && Now < until) return false;
            foreach (var o in Beasts)
                if (o.Kind == Species.Vorathorn && !ReferenceEquals(o, b) && o.State is "grab" or "pull" && ReferenceEquals(o.Target, who)) return false;
            return true;
        }
        // (One that is kept in a room: only the player, and only in its room.)
        foreach (var p in _people)
            if (p.Alive && (b.Pen == null || p.IsPlayer && b.Pen.Holds(p.Feet)) && Vector3D.Distance(p.Feet, b.At) is var d && d < near && Free(p))
                (best, near, at) = (p, d, p.Middle);
        foreach (var o in Beasts)
            if (b.Pen == null && o.Pen == null && o.Kind is not (Species.Vorathorn or Species.Leviathan) && !o.Hidden && !o.Dead && o.Keeper == null && !(o.Saddled && MountsImmortal) && !ReferenceEquals(o, Mount) && Vector3D.Distance(o.Feet, b.At) is var d && d < near && Free(o))
                (best, near, at) = (o, d, o.Middle);
        return best;
    }

    /// <summary>How far the recorded vine reaches from the trunk, and how long its recorded drawing-in takes.</summary>
    private const double VineReach = 15.07, VineSeconds = .95;

    /// <summary>Where it pulls the player to, while it does.</summary>
    private Vector3D? Vorathorn(Beast b)
    {
        var t = Tuning;
        switch (b.State)
        {
            case "sprout":
                if (Now > b.Until) { b.State = "idle"; b.Next = Now + 1; Play(b, "idle", "vor_idle", .6); }
                break;
            case "idle":
                if (Now > b.Next && (_tick + b.Id) % 6 == 0 && Victim(b, out var where) is { } v)
                {
                    (b.State, b.Target, b.Until) = ("grab", v, Now + .9);
                    b.Facing = Level(where - b.At, b.Up) is var f && f.Length() > .5 ? f : b.Facing;
                    // The vine is recorded 15 m long; it is made as long as its prey is far.
                    Play(b, "attack_extend", "vor_attack", 1.5, 1, 0, false, Math.Clamp(Flat(where, b.At, b.Up) / VineReach, .2, 3));
                }
                break;
            case "grab":
                if (Now < b.Until) break;
                // The vine has it (if it is still within reach): in it comes.
                var caught = b.Target switch { Person p when p.Alive => p.Feet, Beast o when !o.Dead && !o.Hidden => o.At, _ => (Vector3D?)null };
                if (caught is not { } from || Vector3D.Distance(from, b.At) > (b.SlotFar > 0 ? b.SlotFar : t.VorathornReach) + 3)
                {
                    (b.State, b.Until, b.Next) = ("retract", Now + 1.1, Now + 2);
                    Play(b, "miss_retract", "vor_retract", 1);
                    break;
                }
                (b.State, b.Until, b.Goal) = ("pull", Now + t.VorathornPullSeconds, from);
                b.Facing = Level(from - b.At, b.Up) is var aim && aim.Length() > .5 ? aim : b.Facing;
                // The vine comes back in with its catch: the recorded drawing-in, as slow as the pull is.
                Play(b, "miss_retract", "vor_retract", 1, VineSeconds / t.VorathornPullSeconds, 0, false, Math.Clamp(Flat(from, b.At, b.Up) / VineReach, .2, 3));
                Say("squelch", from, 1);
                break;
            case "pull":
                double k = 1 - Math.Clamp((b.Until - Now) / t.VorathornPullSeconds, 0, 1);
                // The catch stays at the vine's tip (which draws in like this) until it is at the trunk.
                double far = Flat(b.Goal, b.At, b.Up), tip = Math.Max(2.2, far * (1 - k * k * (3 - 2 * k)));
                var at = b.At + Level(b.Goal - b.At, b.Up) * Math.Min(tip, far) + b.Up * (Vector3D.Dot(b.Goal - b.At, b.Up) * (1 - k) + .3 * k);
                double bite = t.VorathornDamage * 6 * Dt / t.VorathornPullSeconds;
                Vector3D? drag = null;
                if (b.Target is Person who && who.Alive)
                {
                    if (_tick % 6 == 0) world.Hurt(who, bite, who.Middle, (Vector3)(-b.Facing));
                    if (who.IsPlayer) drag = at;
                }
                else if (b.Target is Beast prey && !prey.Dead)
                {
                    prey.At = OnGround(at);
                    if (_tick % 6 == 0) { prey.Health -= bite; if (prey.Health <= 0 || prey.Kind is Species.Tricheliped or Species.Glimmerwing) Kill(prey); }
                }
                if (Now > b.Until || b.Target is Person { Alive: false } || b.Target is Beast { Dead: true })
                {
                    // Let go; whoever it was has a few seconds before any of them tries again.
                    if (b.Target != null) _grace[b.Target] = Now + t.VorathornGraceSeconds;
                    (b.State, b.Next, b.Target) = ("idle", Now + t.VorathornGraceSeconds, null);
                    Play(b, "idle", "vor_idle", .6);
                }
                return drag;
            case "retract":
                if (Now > b.Until) { b.State = "idle"; Play(b, "idle", "vor_idle", .6); }
                break;
            case "ungrow":
                if (Now < b.Until) break;
                if (b.Flag) { b.Done = true; break; }
                (b.State, b.Hidden, b.Until) = ("gone", true, Now + 1.5);
                break;
            case "gone":
                if (Now < b.Until) break;
                if (b.Health <= 0) { b.Done = true; break; }
                // Up again somewhere near the one that hurt it.
                var centre = b.Target switch { Person p => p.Feet, Beast o => o.At, _ => _view?.At ?? b.At };
                if (b.SlotFar <= 0) b.At = Firm(centre, 8, t.VorathornRelocateRadius);
                b.Up = UpAt(b.At);
                b.Target = null;
                Sprout(b, t.VorathornResproutRate);
                break;
        }
        return null;
    }

    /// <summary>The ground is gone from under a Vorathorn: it goes under and comes up where there is some.</summary>
    private void Uproot(Beast b)
    {
        if (b.Pit < 1.5 || b.State != "idle") return;
        b.Target = b; // it comes up again near where it was
        b.State = "ungrow";
        Play(b, "ungrow", "vor_ungrow", 1, 2);
        b.Until = Now + 4;
    }

    private void Thicken(Herd h)
    {
        // Left alone, a grove grows: one more every so often, a few metres from another.
        if (Now < h.NextJoin || h.Members.Count == 0) return;
        h.NextJoin = Now + Tuning.VorathornJoinSeconds;
        bool watched = _view != null && h.Members.Any(m => Vector3D.Distance(m.At, _view.At) < Tuning.VorathornReach + 5);
        if (watched || h.Members.Count >= Tuning.VorathornMost || h.Members.Any(m => m.State != "idle")) return;
        var by = h.Members[_r.Next(h.Members.Count)];
        // Not on top of another.
        var at = Firm(by.At, Tuning.VorathornSpreadMin, Tuning.VorathornSpreadMax);
        for (int i = 0; i < 6 && h.Members.Any(m => Vector3D.Distance(m.At, at) < Tuning.VorathornSpreadMin * .8); i++)
            at = Firm(by.At, Tuning.VorathornSpreadMin, Tuning.VorathornSpreadMax);
        Sprout(Add(Species.Vorathorn, at, h), Tuning.VorathornSproutRate);
    }

    // ------------------------------------------------------------------ herds

    private void Lead(Herd h)
    {
        if (h.Members.Count == 0) return;
        var kind = h.Members[0].Kind;
        if (kind == Species.Vorathorn) { Thicken(h); return; }
        var up = UpAt(h.Centre);
        if (kind == Species.Skrillhop)
        {
            if (h.Mode == "leave")
            {
                // It has been here long enough: off it hops, away from the player, and is gone once it is far.
                if (_view != null && Vector3D.Distance(h.Centre, _view.At) > 280)
                    foreach (var m in h.Members)
                        if (m.Keeper == null && !m.Dead) m.Done = true;
            }
            else if (Roam && h.Leave > 0 && Now > h.Leave && h.Mode != "flee")
            {
                h.Mode = "leave";
                h.Heading = _view != null && Level(h.Centre - _view.At, up) is var off && off.Length() > .5 ? off : Any(up);
            }
            else if (Now > h.Until)
            {
                h.Mode = h.Mode == "graze" ? "wander" : "graze";
                h.Until = Now + Rnd(20, 60);
                h.Heading = Any(up);
            }
            if (h.Mode != "graze" && !Skirts(h, 10))
                h.Centre = OnGround(h.Centre + h.Heading * ((h.Mode is "flee" or "leave" ? 2.5 : .8) * Dt));
            return;
        }
        // Windmares
        if (Now > h.Until)
        {
            if (h.Mode == "stampede" || _r.NextDouble() < .6) { h.Mode = "graze"; h.Until = Now + Rnd(40, 120); }
            else { h.Mode = "wander"; h.Until = Now + Rnd(30, 80); h.Heading = Any(up); h.Speed = 1.5; }
        }
        else if (h.Mode != "stampede" && _r.NextDouble() < Dt / (Tuning.WindmareStampedeMinutes * 60))
            Stampede(h, Any(up)); // for no reason at all
        if (h.Mode == "graze") return;
        if (h.Mode == "stampede" && _view != null)
        {
            // Around the player, never over them.
            var to = _view.At - h.Centre;
            double ahead = Vector3D.Dot(to, h.Heading), side = Vector3D.Dot(to, Vector3D.Cross(up, h.Heading));
            if (ahead is > 0 and < 120 && Math.Abs(side) < 35)
                h.Heading = Level(h.Heading - Vector3D.Cross(up, h.Heading) * (Math.Sign(side == 0 ? 1 : side) * 1.2 * Dt), up);
        }
        if (Skirts(h, Math.Max(14, h.Speed * 1.5))) return;
        h.Centre = OnGround(h.Centre + h.Heading * (h.Speed * Dt));
        h.Heading = Level(h.Heading, UpAt(h.Centre));
    }

    /// <summary>A hole ahead of where the herd is going: it turns until the way is free. True while it turns.</summary>
    private bool Skirts(Herd h, double ahead)
    {
        if ((_tick & 3) != 0) return h.Turning;
        var up = UpAt(h.Centre);
        h.Turning = PitAt(OnGround(h.Centre + h.Heading * ahead)) > 2.2 || PitAt(OnGround(h.Centre + h.Heading * (ahead * .5))) > 2.2;
        if (h.Turning)
        {
            double a = (h.Members.Count > 0 && h.Members[0].Id % 2 == 0 ? 1 : -1) * 2.0 * 4 * Dt;
            var side = Vector3D.Cross(up, h.Heading);
            h.Heading = Level(h.Heading * Math.Cos(a) + side * Math.Sin(a), up);
        }
        return h.Turning;
    }

    public void Stampede(Herd h, Vector3D away, double seconds = 0, double speed = 0)
    {
        var up = UpAt(h.Centre);
        h.Mode = "stampede";
        h.Heading = Level(away, up) is var l && l.Length() > .5 ? l : Any(up);
        h.Speed = speed > 0 ? speed : Rnd(22, Tuning.WindmareTopSpeed * .8);
        h.Until = Now + (seconds > 0 ? seconds : Rnd(12, 24));
    }

    // ------------------------------------------------------------------ Windmare

    /// <summary>The ground speed at which each recorded gait's hooves don't slide (measured from the recordings).</summary>
    private static readonly (string Clip, double Speed)[] Gaits = [("walk", .54), ("trot", 1.25), ("gallop", 7.6)]; // the gallop as lengthened by Art\stride.py

    /// <summary>Runs or walks the way it faces and shows the gait for it.</summary>
    private void Gait(Beast b, double speed)
    {
        Walk(b, speed);
        if (b.Dead) return; // a landing can kill it
        bool aloft = _aloft && ReferenceEquals(b, Mount);
        if (!aloft && (_tick + b.Id) % 3 == 0 && (_view == null || Vector3D.DistanceSquared(b.At, _view.At) < 250 * 250)) Slope(b);
        if (speed < .1) { Keep(b, "idle", "mare_idle", .5); return; }
        // The steps keep pace with the ground as far as legs can: beyond two and a half times the recorded pace they can't.
        var g = speed < (b.Clip == "walk" ? 1.05 : .9) ? Gaits[0] : speed < (b.Clip == "gallop" ? 2.8 : 3.4) ? Gaits[1] : Gaits[2];
        Keep(b, g.Clip, "mare_" + g.Clip, g.Clip == "gallop" ? 2 : 1.2, Math.Clamp(speed / g.Speed, .45, g.Clip == "gallop" ? 3.2 : 2.8));
        if (g.Clip == "gallop" && _tick % 30 == 0) Noise(b.At, 40);
    }

    /// <summary>It is long: it stands on the ground under its front and its back, not on the point under its middle.</summary>
    private void Slope(Beast b)
    {
        var right = Vector3D.Cross(b.Facing, b.Up);
        Vector3D f = Foot(b, b.At + b.Facing * 1.7), r = Foot(b, b.At - b.Facing * 1.3), e = Foot(b, b.At + right * .7), w = Foot(b, b.At - right * .7);
        var n = Vector3D.Cross(e - w, r - f);
        if (n.Length() < 1e-6) return;
        n = Vector3D.Normalize(n);
        if (Vector3D.Dot(n, b.Up) < 0) n = -n;
        if (Vector3D.Dot(n, b.Up) < .6) n = Vector3D.Normalize(n + b.Up); // not up a cliff
        b.Tilt = b.Tilt.LengthSquared() < .5 ? n : Vector3D.Normalize(b.Tilt + (n - b.Tilt) * .2);
        // Its middle at the height the four places give it, so that no hoof is under the ground.
        double high = (Vector3D.Dot(f - b.At, b.Up) * 1.3 + Vector3D.Dot(r - b.At, b.Up) * 1.7) / 3;
        if (high > 0) b.At += b.Up * Math.Min(high, 1.5);
    }

    /// <summary>Goes to a place; true when it is there. Keeps off the player's toes.</summary>
    private bool GoTo(Beast b, Vector3D goal, double top, double near = 1)
    {
        double d = Flat(goal, b.At, b.Up);
        if (d < near) { Gait(b, 0); return true; }
        var way = goal - b.At;
        if (b.WallTick >= _tick - 2)
        {
            // Something built is in the way (KeepOut). Where it is going is inside it: along the wall to the nearest
            // place, and there it waits. Beyond it: round it, one way, until nothing is between them any more.
            var to = Level(way, b.Up);
            double into = Vector3D.Dot(to, b.Wall);
            if (into < -.05)
            {
                var along = to - b.Wall * into;
                var round = Vector3D.Cross(b.Up, b.Wall);
                bool rounding = b.RoundUntil > Now;
                if (!rounding && along.Length() < .45)
                {
                    if (InYard(b.WallOf, goal, b.Up, 3))
                    {
                        Turn(b, to, 3);
                        Gait(b, 0);
                        return false;
                    }
                    (b.Round, rounding) = (Vector3D.Dot(round, to) >= 0 ? 1 : -1, true);
                }
                if (rounding)
                {
                    b.RoundUntil = Now + 2.5;
                    // (A little away from the wall: it does not rub along it.)
                    way = round * b.Round + b.Wall * .15;
                    d = Math.Max(d, near + 8);
                }
                else
                    way = along;
            }
        }
        if (_view != null && !ReferenceEquals(b, Mount) && Flat(_view.At, b.At, b.Up) < 3.5 && Vector3D.Dot(Level(_view.At - b.At, b.Up), Level(way, b.Up)) > .2)
            way = Vector3D.Cross(b.Up, _view.At - b.At); // round the player
        double speed = Math.Min(top, Math.Max(1.2, (d - near) * 1.5));
        Turn(b, way, speed > 9 ? 1.6 : 3);
        Gait(b, Vector3D.Dot(b.Facing, Level(way, b.Up)) > .3 ? speed : Math.Min(speed, 1.2));
        return false;
    }

    private void Act(Beast b, string state, string clip, double seconds, double loud = 1.5)
    {
        (b.State, b.Until, b.Flag, b.Speed) = (state, Now + seconds, false, 0);
        Play(b, clip, "mare_" + clip, loud);
    }

    private void Windmare(Beast b)
    {
        var before = b.Facing;
        WindmareDoes(b);
        // How sharply it turns: its neck and tail show it.
        double turned = Math.Asin(Math.Clamp(Vector3D.Dot(Vector3D.Cross(before, b.Facing), b.Up), -1, 1)) / Dt;
        b.Bend += (Math.Clamp(turned, -2, 2) - b.Bend) * Math.Min(1, 5 * Dt);
    }

    private void WindmareDoes(Beast b)
    {
        if (b.State is "stomp" or "crunch" or "bite")
        {
            double into = Now - b.ClipAt;
            if (!b.Flag && b.State == "stomp" && into > .6) { b.Flag = true; Noise(b.At, 60); }
            if (!b.Flag && b.State == "crunch" && into > .73)
            {
                b.Flag = true;
                if (b.Target is Beast crab && !crab.Dead && Vector3D.Distance(crab.At, b.At) < 5) { crab.Dead = true; crab.Done = true; }
            }
            if (!b.Flag && b.State == "bite" && into > .53)
            {
                b.Flag = true;
                if (b.Target is Person foe && foe.Alive && Vector3D.Distance(foe.Feet, b.At) < 6)
                {
                    world.Hurt(foe, Tuning.WindmareBite, foe.Middle, (Vector3)b.Facing);
                    Say("mare_horn_contact_optional", foe.Middle, 1.5);
                }
            }
            if (Now > b.Until) { b.State = ""; b.Next = Now + 1.5; }
            return;
        }
        if (ReferenceEquals(b, Mount)) { Ride(b); return; }
        if (b.Saddled) { Guard(b); return; }
        if (b.Herd is not { } h) { Gait(b, 0); return; }
        var up = UpAt(h.Centre);
        var x = Vector3D.Normalize(Vector3D.Cross(up, Math.Abs(up.Y) < .9 ? new Vector3D(0, 1, 0) : new Vector3D(1, 0, 0)));
        var slot = h.Centre + (x * Math.Cos(b.Slot) + Vector3D.Cross(x, up) * Math.Sin(b.Slot)) * b.SlotFar;
        if (h.Mode == "graze")
        {
            // Mostly it stands; now and then it strolls to another spot of its own.
            if (Now > b.Next) { b.Next = Now + Rnd(8, 30); b.Slot = _r.NextDouble() * Math.PI * 2; b.Goal = slot; b.Flag = true; }
            if (b.Flag && GoTo(b, b.Goal, .8, 1.5)) b.Flag = false;
            else if (!b.Flag) Gait(b, 0);
        }
        else
        {
            double top = h.Mode == "stampede" ? Tuning.WindmareTopSpeed : 6;
            double behind = Vector3D.Dot(slot - b.At, h.Heading);
            if (GoTo(b, slot + h.Heading * (h.Speed * .8), Math.Min(top, h.Speed * (behind > 0 ? 1.25 : .8) + 1), .5))
                Turn(b, h.Heading, 2);
        }
    }

    /// <summary>The walking animals keep out of what is built (<see cref="ISurroundings.Yards"/>, each a box, with
    /// room to spare round it): one that has stepped in is put back to the edge - so it slides along it - and one
    /// that is well inside walks out the nearest way. A saddled one that stands inside the box itself (its rider
    /// got off in a hangar) does not walk out through the walls: it waits there. Checked at the height of its
    /// chest: what stands or flies above it is not in its way.</summary>
    private void KeepOut(Beast b)
    {
        var yards = world.Yards;
        if (yards.Count == 0 || b.State is "held" or "caught") return;
        double margin = b.Kind == Species.Windmare ? 2.6 : 1.6;
        var chest = b.Feet + b.Up * 1.2;
        foreach (var y in yards)
        {
            var d = chest - y.Centre;
            (double Deep, Vector3D Out)? best = null;
            bool inside = true, within = true;
            foreach (var (axis, half) in new[] { (y.X, y.Half.X), (y.Y, y.Half.Y), (y.Z, y.Half.Z) })
            {
                // A side that faces up or down is its roof or floor: a metre of room there, and no way out.
                bool level = Math.Abs(Vector3D.Dot(axis, b.Up)) < .7;
                double at = Vector3D.Dot(d, axis), deep = half + (level ? margin : 1) - Math.Abs(at);
                // (Half a metre outside still counts as being at it: one that waits there knows why.)
                if (deep <= (level ? -.5 : 0)) { inside = false; break; }
                if (!level) continue;
                if (deep <= margin) within = false;
                var n = Level(at >= 0 ? axis : -axis, b.Up);
                if (best == null || deep < best.Value.Deep) best = (deep, n);
            }
            if (!inside || best is not { } side) continue;
            (b.Wall, b.WallTick, b.WallOf) = (side.Out, _tick, y);
            if (within && b.Saddled) b.Penned = _tick;
            if (side.Deep <= 0) continue;   // only near it: another may be nearer still
            if (within && b.Saddled) return;
            // A step's depth is put right at once; from deeper in it walks out.
            double step = side.Deep < 1 ? side.Deep : Math.Min(side.Deep, 5 * Dt);
            b.At = Foot(b, b.At + side.Out * step);
            b.Up = UpAt(b.At);
            if (side.Deep >= 1 && b.State == "")
            {
                b.Facing = Level(side.Out, b.Up) is var f && f.Length() > .5 ? f : b.Facing;
                if (b.Kind == Species.Windmare) Keep(b, "walk", "mare_walk", 1, 1);
            }
            if (b.Speed > 4) b.Speed = 4;
            return;
        }
    }

    /// <summary>A place is inside that built thing's box (with so much room round it), whatever its height.</summary>
    private static bool InYard(Yard y, Vector3D at, Vector3D up, double room)
    {
        var d = at - y.Centre;
        foreach (var (axis, half) in new[] { (y.X, y.Half.X), (y.Y, y.Half.Y), (y.Z, y.Half.Z) })
            if (Math.Abs(Vector3D.Dot(axis, up)) < .7 && Math.Abs(Vector3D.Dot(d, axis)) > half + room)
                return false;
        return true;
    }

    private bool _toldFollow, _toldWait;

    /// <summary>Saddled: it stays by the player and looks after them - while they are on foot and not far. One that
    /// was told to stay, stays; one whose rider flies or drives off waits where it is until they are back.</summary>
    private void Guard(Beast b)
    {
        if (_player is not { } me || b.Hitched || b.Penned >= _tick - 2) { b.Flag = false; Gait(b, 0); return; }
        if (_view is not { OnFoot: true } || Flat(me.Feet, b.At, b.Up) > Tuning.WindmareFollowRange)
        {
            if (!_toldWait && Now > 5)
            {
                _toldWait = true;
                Board.Notes.Enqueue("Your Windmare waits where it is until you are back on foot near it.");
            }
            b.Flag = false;
            Gait(b, 0);
            return;
        }
        double top = Tuning.WindmareTopSpeed;
        // Hostile people first.
        Person? foe = null;
        double near = 35;
        foreach (var p in _people)
            if (p.Hostile && p.Alive && Vector3D.Distance(p.Feet, me.Feet) is var d && d < near) (foe, near) = (p, d);
        if (foe != null)
        {
            if (GoTo(b, foe.Feet, top * .6, 4) && Now > b.Next)
            {
                b.Facing = Level(foe.Feet - b.At, b.Up) is var f && f.Length() > .5 ? f : b.Facing;
                b.Target = foe;
                Act(b, "bite", "horn_first_lunge_bite", 1.13);
            }
            return;
        }
        // Trichelipeds: called up with a stomp, then crushed.
        Beast? crab = null;
        near = 35;
        foreach (var o in Beasts)
            if (o.Kind == Species.Tricheliped && !o.Dead && o.Keeper == null && o.Pen == null && o.State != "room" && Vector3D.Distance(o.At, me.Feet) is var d && d < near) (crab, near) = (o, d);
        if (crab != null)
        {
            if (crab.Hidden)
            {
                var stand = me.Feet + Level(crab.At - me.Feet, b.Up) * 6;
                if (GoTo(b, stand, top * .5, 2) && Now > b.Next) Act(b, "stomp", "front_hoof_stomp", 1.23);
            }
            else if (GoTo(b, crab.At, top * .5, 2.6) && Now > b.Next && crab.State is not ("leap" or "rise"))
            {
                b.Facing = Level(crab.At - b.At, b.Up) is var f && f.Length() > .5 ? f : b.Facing;
                (b.Target, crab.Keeper) = (crab, b);
                crab.State = "held";
                Act(b, "crunch", "ground_grab_lift_crunch", 1.73, 2);
            }
            return;
        }
        // A Vorathorn: between it and the player, and that is all.
        Beast? tree = null;
        near = Tuning.VorathornReach + 14;
        foreach (var o in Beasts)
            if (o.Kind == Species.Vorathorn && !o.Hidden && Vector3D.Distance(o.At, me.Feet) is var d && d < near) (tree, near) = (o, d);
        if (tree != null)
        {
            var toTree = Level(tree.At - me.Feet, b.Up);
            if (GoTo(b, me.Feet + toTree * 3.2, top * .6, 1)) Turn(b, Vector3D.Cross(b.Up, toTree), 3);
            return;
        }
        double far = Flat(me.Feet, b.At, b.Up);
        if (far > 9 || b.Flag)
        {
            b.Flag = !GoTo(b, me.Feet, far > 40 ? top : far > 18 ? 12 : 4.5, 5);
            return;
        }
        Gait(b, 0);
    }

    // ------------------------------------------------------------------ Skrillhop

    private void Skrillhop(Beast b)
    {
        var h = b.Herd;
        switch (b.State)
        {
            case "rest":
                Keep(b, "rest");
                if ((_tick + b.Id) % 20 == 0)
                {
                    // A Tricheliped under its feet is a meal.
                    foreach (var o in Beasts)
                        if (o.Kind == Species.Tricheliped && !o.Dead && o.Keeper == null && o.State is "under" or "walk" or "rise" && Vector3D.Distance(o.At, b.At) < (o.Hidden ? 12 : 18))
                        {
                            (b.Target, o.Keeper, b.State) = (o, b, "stalk");
                            break;
                        }
                }
                if (b.State != "rest" || Now < b.Until) break;
                if (_r.NextDouble() < .12) { b.State = "shriek"; b.Until = Now + 1.6; Play(b, "shriek", b.Hushed ? "bird_unshriek" : "bird_shriek", 2.5); Noise(b.At, 35); break; }
                var centre = h?.Centre ?? b.At;
                b.Goal = h?.Mode is "flee" or "leave" ? centre + h.Heading * 30 : Around(centre, 2, 16);
                b.State = "hop";
                break;
            case "shriek":
                if (Now > b.Until) { b.State = "rest"; b.Until = Now + Rnd(2, 8); }
                break;
            case "stalk":
            case "hop":
                if (b.State == "stalk")
                {
                    if (b.Target is not Beast { Dead: false } crab) { b.State = "rest"; break; }
                    b.Goal = crab.At;
                    if (crab.Hidden && crab.State == "under") crab.Goal = crab.At; // it has been found: it stays put
                }
                double d = Flat(b.Goal, b.At, b.Up);
                if (d < (b.State == "stalk" ? 2.2 : 1.5))
                {
                    if (b.State == "stalk" && b.Target is Beast meal)
                    {
                        b.Facing = Level(meal.At - b.At, b.Up) is var f && f.Length() > .5 ? f : b.Facing;
                        (b.State, b.Until, b.Flag) = ("eat", Now + 4.2, false);
                        Play(b, "burrow_and_eat", "bird_burrow_and_eat", 1.5);
                    }
                    else { b.State = "rest"; b.Until = Now + Rnd(2, 9); }
                    break;
                }
                if (b.Clip != "hop_loop") Play(b, "hop_loop");
                // One hop is one turn of the clip; it is in the air for its middle part.
                double phase = (Now - b.ClipAt) / 1.2 % 1;
                if (phase < .23) Turn(b, b.Goal - b.At, 4);
                bool air = phase is > .23 and < .67;
                Walk(b, air ? Tuning.SkrillhopSpeed / .44 * (h?.Mode is "flee" or "leave" ? 1.5 : 1) : 0);
                if (!air && b.Flag) { Noise(b.At, 25); Say("bird_hop", b.At, 1.2); } // the landing can be heard, underground too
                b.Flag = air;
                break;
            case "eat":
                if (!b.Flag && Now - b.ClipAt > .74)
                {
                    b.Flag = true;
                    if (b.Target is Beast eaten) { eaten.Dead = true; eaten.Done = true; }
                }
                if (Now > b.Until) { b.State = "rest"; b.Until = Now + Rnd(3, 8); b.Target = null; }
                break;
        }
    }

    // ------------------------------------------------------------------ Glimmerwing

    private void Glimmerwing(Beast b)
    {
        double top = Tuning.GlimmerwingSpeed;
        var up = UpAt(b.At);
        if (Now > b.Next)
        {
            // Somewhere else to be, not far from where it lives.
            b.Next = Now + Rnd(3, 9);
            var home = Vector3D.Distance(b.Goal, _view?.At ?? b.Goal) > 150 && _view != null ? _view.At : b.Goal;
            b.Goal = Around(home, 5, 45);
            b.Height = Rnd(1.5, 12);
            b.State = _r.NextDouble() < .25 ? "hover" : _r.NextDouble() < .3 ? "glide" : "fly";
        }
        var ground = OnGround(b.At);
        double high = Vector3D.Dot(b.At - ground, up);
        var target = b.Goal + up * b.Height;
        var to = target - b.At;
        double far = to.Length(), rise = Vector3D.Dot(to, up);
        var flat = Level(to, up);
        bool there = far < 2.5;
        if (there && b.State != "hover") b.State = "hover";
        double want = b.State == "hover" ? (there ? .2 : 1.2) : b.State == "glide" ? top * .7 : top;
        if (rise < -4 && !there) want = top * 1.8; // down it goes faster
        // Turn, and know which way it is turning.
        var before = b.Facing;
        if (flat.Length() > .5) Turn(b, flat, 1.3);
        double turned = Vector3D.Dot(Vector3D.Cross(up, before), b.Facing) / Dt;
        b.Speed += Math.Clamp(want - b.Speed, -3 * Dt, 2.5 * Dt);
        double climb = Math.Clamp(rise, -b.Speed * .8, 2.2);
        if (high < 1.2) climb = Math.Max(climb, 1.5);
        b.At += Level(b.Facing, up) * (b.Speed * Dt) + up * (climb * Dt);
        b.Up = UpAt(b.At);
        b.Facing = Level(b.Facing, b.Up);
        string clip = b.State == "hover" && b.Speed < 1.5 ? "hover"
            : climb < -3 ? "dive_flight"
            : Math.Abs(turned) > .45 ? (b.State == "glide" ? "glide_bank_" : "bank_") + (turned > 0 ? "left" : "right")
            : climb > 1.4 ? "climb_flight"
            : b.State == "glide" ? "glide_flight" : "forward_flight";
        if (clip != b.Clip && Now - b.ClipAt > .7 && Now > b.Until)
        {
            // The three recorded changes of flight, where they fit.
            string via = (b.Clip, clip) switch { ("hover", "glide_flight") => "hover_to_glide", ("glide_flight", "hover") => "glide_to_hover", ("dive_flight", "glide_flight") => "dive_to_glide", _ => "" };
            if (via != "") { Play(b, via, "fly_" + via, .6); b.Until = Now + (via == "dive_to_glide" ? 1 : 2); }
            else Play(b, clip, "fly_" + clip, .6);
        }
    }

    // ------------------------------------------------------------------ Leviathan

    private readonly List<Vector3D> _path = new();
    private double _along, _dug;

    public void Dive(Beast b)
    {
        // Down into the ground ahead, a long way under it, and up again.
        var up = UpAt(b.At);
        var ahead = Level(b.Facing, up);
        var entry = OnGround(b.At + ahead * 1400);
        var exit = OnGround(entry + ahead * 1100);
        var eu = UpAt(entry);
        _path.Clear();
        Vector3D p0 = b.At, p1 = entry + eu * 80 - ahead * 250, p2 = entry - eu * 260 + ahead * 350, p3 = exit - UpAt(exit) * 260 - ahead * 350, p4 = exit + UpAt(exit) * 150 + ahead * 300, p5 = exit + UpAt(exit) * Tuning.LeviathanAltitude + ahead * 2200;
        _backTo = null;
        Along(b, [p0, p1, p2, p3, p4, p5]);
        log("The Leviathan dives.");
    }

    /// <summary>For trying it out: it goes into the ground off to one side and comes up right in front of the player, on its way back to the sky.</summary>
    public void Breach(Beast b, PlayerView view)
    {
        var up = UpAt(view.At);
        var look = Level((Vector3D)view.Look, up);
        if (look.Length() < .5) look = Any(up);
        var side = Vector3D.Cross(look, up);
        // Its back is to the player, and with the wings folded that back is 45 m from its middle line.
        var exit = OnGround(view.At + look * (Tuning.LeviathanBreachDistance + LeviathanBack));
        var entry = OnGround(exit + side * 1300 + look * 300);
        Vector3D eu = UpAt(entry), xu = UpAt(exit);
        // It starts high, a kilometre beyond where it goes in. Deep under the ground it turns upwards, and then it rises
        // in a straight line longer than itself, so that all of it comes out of the one spot.
        _backTo = view.At;
        b.At = entry + side * 900 + eu * 650;
        b.Facing = -side;
        b.Up = eu;
        Along(b, [b.At, entry + side * 250 + eu * 90, entry - side * 350 - eu * 300, exit + side * 520 - xu * 700 - look * 40, exit + side * 70 - xu * 640, exit - xu * 380, exit + xu * 180, exit + xu * 560 + look * 30, exit + xu * 900 + look * 420, exit + xu * Tuning.LeviathanAltitude + look * 2600]);
        double way = 0;
        for (int i = 1; i < _path.Count && Vector3D.Distance(_path[i], exit) > 140; i++) way += Vector3D.Distance(_path[i - 1], _path[i]);
        log($"The Leviathan dives; it comes up with its back {Tuning.LeviathanBreachDistance:0} m in front of you in about {way / Tuning.LeviathanSpeed:0} seconds.");
    }

    private const double LeviathanBack = 45;

    private void Along(Beast b, Vector3D[] points)
    {
        _path.Clear();
        var knots = new List<Vector3D> { points[0] };
        knots.AddRange(points);
        knots.Add(points[^1]);
        for (int i = 1; i < knots.Count - 2; i++)
            for (int k = 0; k < 24; k++)
            {
                double t = k / 24.0, t2 = t * t, t3 = t2 * t;
                _path.Add((knots[i] * 2 + (knots[i + 1] - knots[i - 1]) * t + (knots[i - 1] * 2 - knots[i] * 5 + knots[i + 1] * 4 - knots[i + 2]) * t2 + (knots[i] * 3 - knots[i - 1] - knots[i + 1] * 3 + knots[i + 2]) * t3) * .5);
            }
        _path.Add(points[^1]);
        (_along, _dug, b.State, b.Flag, b.Hits) = (0, 0, "dive", false, 0);
        if (b.Clip != "fly") Play(b, "fly", "lev_fly", 22); // the wings stay out until it is nearly at the ground
    }

    private void Leviathan(Beast b)
    {
        double v = Tuning.LeviathanSpeed;
        if (b.State == "cruise")
        {
            // Anywhere within sight of the player: over their head as well as far off. It flies from one place to the next.
            var c = _view?.At ?? b.Goal;
            var up = UpAt(c);
            double range = Tuning.LeviathanDistance, dist = Flat(b.At, c, up);
            if (dist > range * 2.5)
            {
                // The player is somewhere else all at once (a loaded game, a jump): so is the Leviathan.
                b.At = c + Any(up) * (range * .7) + up * Tuning.LeviathanAltitude;
                var home = Level(c - b.At, UpAt(b.At));
                if (home.Length() > .5) b.Facing = home;
                (dist, b.Next) = (range * .7, 0);
            }
            bool astray = dist > range * 1.05;
            if (Now > b.Next || Flat(b.At, b.Goal, up) < 350 || Flat(b.Goal, c, up) > range || astray && !b.Flag)
            {
                b.Goal = c + Any(up) * (astray ? range * Rnd(0, .5) : range * Math.Sqrt(_r.NextDouble()));
                b.Height = Tuning.LeviathanAltitude * Rnd(.55, 1.45);
                b.Next = Now + 240;
            }
            b.Flag = astray;
            var bu = UpAt(b.At);
            var way = Level(b.Goal - b.At, bu);
            if (way.Length() < .5) way = Level(b.Facing, bu);
            var ground = OnGround(b.At);
            double high = (b.At - ground).Length() * Math.Sign(Vector3D.Dot(b.At - ground, bu));
            way = Vector3D.Normalize(way + bu * Math.Clamp((b.Height - high) / 800, -.25, .25));
            var turned = b.Facing + (way - b.Facing) * (.5 * Dt);
            if (turned.Length() > 1e-3) b.Facing = Vector3D.Normalize(turned);
            b.At += b.Facing * (v * Dt);
            b.Up = Vector3D.Normalize(bu - b.Facing * Vector3D.Dot(bu, b.Facing));
            if (Now - b.ClipAt > 2.25 && b.Hits == 0) { b.Hits = 1; Say("lev_thump", b.At, 22); }
            if (Now - b.ClipAt > 8) { b.ClipAt += 8; b.Hits = 0; }
            if (Roam && Now > _nextDive && !astray)
            {
                _nextDive = Now + Tuning.LeviathanDiveMinutes * 60 * Rnd(.5, 1.5);
                Dive(b);
            }
            return;
        }
        // Along its path.
        int i = Math.Min((int)_along, _path.Count - 2);
        _along += v * Dt / Math.Max(Vector3D.Distance(_path[i], _path[i + 1]), 1);
        i = Math.Min((int)_along, _path.Count - 2);
        if (_along >= _path.Count - 1)
        {
            _backTo = null;
            b.State = "cruise";
            b.Hits = 0;
            Play(b, "fly", "lev_fly", 22);
            return;
        }
        double k = _along - i;
        var at = _path[i] + (_path[i + 1] - _path[i]) * k;
        var dir = Vector3D.Normalize(_path[i + 1] - _path[i]);
        b.Facing = Vector3D.Normalize(b.Facing + (dir - b.Facing) * (2 * Dt));
        var pu = UpAt(at);
        // Its back is to the sky. Going steeply up or down, its back is to the one it shows itself to (if there is one);
        // else it keeps the back it had.
        var back = pu - b.Facing * Vector3D.Dot(pu, b.Facing);
        if (back.Length() > 1e-3) back = Vector3D.Normalize(back);
        if (_backTo is { } eye && b.Hits >= 2)
        {
            var to = eye - at;
            to -= b.Facing * Vector3D.Dot(to, b.Facing);
            double w = Math.Clamp((Math.Abs(Vector3D.Dot(b.Facing, pu)) - .3) / .45, 0, 1);
            if (to.Length() > 1) back = back * (1 - w * w * (3 - 2 * w)) + Vector3D.Normalize(to) * (w * w * (3 - 2 * w));
        }
        if (back.Length() < .3) back = b.Up - b.Facing * Vector3D.Dot(b.Up, b.Facing);
        if (back.Length() > 1e-3)
        {
            // It rolls there; it doesn't flip.
            back = Vector3D.Normalize(back);
            if (Vector3D.Dot(back, b.Up) < -.9) back += Vector3D.Cross(b.Facing, b.Up) * .5; // right over: one way round
            var rolled = b.Up + (back - b.Up) * Math.Min(1, 1.2 * Dt);
            rolled -= b.Facing * Vector3D.Dot(rolled, b.Facing);
            if (rolled.Length() > 1e-3) b.Up = Vector3D.Normalize(rolled);
        }
        b.At = at;
        // The model's head is 138 m ahead of its middle, the end of its tail 315 m behind.
        Vector3D head = at + b.Facing * 138, tail = at - b.Facing * 315;
        bool headUnder = Under(head);
        switch (b.Hits)
        {
            case 0: // in the air, on its way down: the wings are folded by the time it meets the ground
                if (headUnder || Under(head + b.Facing * (v * 2.3))) { b.Hits = 1; Play(b, "dive", "lev_dive_air", 22); }
                break;
            case 1: // in it goes; the wings stay folded (the recording holds them so from 2 s to 4.5 s) and it rumbles
                if (headUnder) { b.Hits = 2; Say("lev_dive_rock", head, 25); Play(b, "dive", "lev_underground", 60, 0, Math.Clamp(Now - b.ClipAt, 2.2, 4.3)); }
                break;
            case 2: // its head is out again; the rest of it is not
                if (!headUnder) { b.Hits = 3; Say("lev_dive_rock", head, 25); }
                break;
            case 3: // all of it has left the ground: now the wings open
                if (headUnder) b.Hits = 2;
                else if (!Under(tail) && !Under(at) && !Under(at - b.Facing * 160)) { b.Hits = 4; Play(b, "dive", "lev_climb", 25, 1, 4.6); }
                break;
            case 4:
                if (Now - b.ClipAt > 1.4) { b.Hits = 5; (b.Clip, b.Rate, b.Age0, b.ClipAt) = ("climb", 1, 0, Now); } // the sound of its climb goes on
                break;
        }
        if (headUnder && (_dug += v * Dt) > Tuning.LeviathanTunnelRadius * .7)
        {
            _dug = 0;
            // The ground the player stands on stays.
            double room = _view is { } v0 ? Vector3D.Distance(head, v0.At) - 6 : double.MaxValue;
            if (room > 5) world.Dig(head, Math.Min(Tuning.LeviathanTunnelRadius, room));
        }
    }

    private bool Under(Vector3D p) => world.Ground(p, out var surface) && Vector3D.Dot(p - surface, UpAt(surface)) < 0;
    /// <summary>Whom it turns its back to while it goes steeply up or down (the breach).</summary>
    private Vector3D? _backTo;
}
