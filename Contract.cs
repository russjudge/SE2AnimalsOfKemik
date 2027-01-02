using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Keen.VRage.Library.Mathematics;

namespace SE2AnimalsOfKemik;

/// <summary>What the contract needs of the game (Game\Mission.cs).</summary>
public interface IMission
{
    /// <summary>Where the contract terminal of Dustspire Junction is, while that station is in the world.</summary>
    Vector3D? Terminal { get; }
    /// <summary>Kemik is at hand: its ground can be asked.</summary>
    bool Kemik { get; }
    Vector3D Centre { get; }
    bool Ground(Vector3D at, out Vector3D point);
    /// <summary>Where that station's grid stands (its own middle, which way its forward and its up point), if it is in the world.</summary>
    (Vector3D At, Vector3 Forward, Vector3 Up)? Standing(int site);
    bool Raise(int site, Plan plan, Vector3D at, Vector3 forward, Vector3 up);
    void Raze(int site);
    /// <summary>The station's screen: this text and that animal's picture (null: none). False: not yet (no screen found).</summary>
    bool Screen(int site, string text, string? picture);
    /// <summary>A datapad of the first station has been opened since this was last asked.</summary>
    bool Read();
    /// <summary>One of the station's timers that the contract listens to has fired since this was last asked: what
    /// it is called in the station's plan (its tag without "timer_"). Null: none.</summary>
    string? Fired(int site);
    /// <summary>The screen's buttons and timers are set up as the game's own blocks have them (a button triggers its
    /// timer, the timer's actions put its entry on the screen). 1: done. 0: not yet. -2: it can't be.</summary>
    int Wire(int site);
    /// <summary>Rock is raised into that shape for a station to stand on - a part of it with every asking, until
    /// it says so. 0: still at it. 1: done, the rock is there. -1: it can't be, or the rock is not there afterwards.</summary>
    int Shape(Mesa mesa);
    /// <summary>Where the Side Contracts terminal stands, if it does: the middle of its foot, which way its screen
    /// looks, and its up.</summary>
    (Vector3D At, Vector3 Forward, Vector3 Up)? Desk { get; }
    /// <summary>Something that is not the plugin's - a ship, a rover, a base - is within so many metres of a place.</summary>
    bool Busy(Vector3D at, double within);
}

/// <summary>What the player is sent to: the words of the objective and where its marker is.</summary>
public sealed record Goal(string Text, Vector3D At);

/// <summary>
/// The contract "Animal Research Station", as far as it is built: offered at the Side Contracts terminal of Dustspire
/// Junction (using it shows what the contract is and how far it has come, and takes "accept" and "abandon"); accepted, the first
/// station is put on Kemik 20 km or more from there and marked ("Investigate research station"); with one of its
/// datapads read the next place is marked, 10 km or more further on ("Investigate containment center"). Plain code:
/// it asks the game through <see cref="IMission"/>, is told the time, and writes itself into one line for the save.
/// </summary>
public sealed class Contract(IMission world, Action<string> log)
{
    /// <summary>0: offered at Dustspire Junction. 1: accepted - investigate the research station. 2: a datapad was
    /// read - investigate the containment centre.</summary>
    public int Stage { get; private set; }
    /// <summary>Where it was accepted (the terminal, or the player with the test key): the stations are away from here.</summary>
    public Vector3D? Origin { get; private set; }
    public Vector3D? Site1 { get; private set; }
    public Vector3D? Site2 { get; private set; }

    public const int Specimen = -900010, DeskId = -900020;
    /// <summary>Which plan the research station was put up by (<see cref="Stations.FirstPlan"/>).</summary>
    private int _planVersion;
    private bool _saidStale, _saidBusy;
    private double _staleChecked = -100;
    private (Vector3D At, Vector3 Forward, Vector3 Up)? _pose;
    private bool _screened, _told, _arrived, _failed;
    /// <summary>The screen's buttons and timers: 1 set up, under 0 they can't be, 0 not known yet.</summary>
    private int _wired;
    private double _wiredAt = -100;
    /// <summary>The research station was put up once (it is not put up again if the player takes it apart).</summary>
    public bool Built { get; private set; }
    /// <summary>The rise of rock the research station stands on (0: none - on the ground as it was, propped).</summary>
    private int _steps;
    /// <summary>That rise: the animals' ground is as high as it there.</summary>
    public Mesa? Rise { get; private set; }
    /// <summary>Rises of this session whose station was taken down or moved (the test keys): their rock stays.</summary>
    private readonly List<Mesa> _left = new();
    private const double MesaMargin = 4, MesaHeight = 2, MesaRise = .5, MesaRun = 1;
    private Lay? _job;
    private bool _sampling, _riseAsked;

    // ---- the second station, the containment centre: as the first one's, each with a 2
    private (Vector3D At, Vector3 Forward, Vector3 Up)? _pose2;
    /// <summary>The containment centre was put up once.</summary>
    public bool Built2 { get; private set; }
    private int _steps2, _wired2, _plan2Version;
    private double _wired2At = -100, _checked2 = -100;
    public Mesa? Rise2 { get; private set; }
    private Lay? _job2;
    private bool _failed2, _rise2Asked, _inHall;
    private Plan? _plan2;
    private List<Pen>? _pens;
    /// <summary>What is in the Tricheliped run: Kemik's own air, or what it was purged with.</summary>
    public Air RunAir { get; private set; }
    /// <summary>A station as long as this one stands on uneven ground more often: its rise may be twice as high.</summary>
    private const int MaxSteps2 = 60;

    /// <summary>The rooms of the containment centre that animals are kept in, once it stands (else null).</summary>
    public IReadOnlyList<Pen>? Pens => _pens;

    /// <summary>The ground as it is now: where rock was raised for a station, a point of the planet's own ground is
    /// lifted onto that rock.</summary>
    public Vector3D Lift(Vector3D ground)
    {
        if (_sampling || Rise == null && Rise2 == null && _left.Count == 0)
            return ground;
        (double Most, Mesa? Of) best = (0, null);
        if (Rise is { } rise && rise.Over(ground) is > 0 and var over)
            best = (over, rise);
        if (Rise2 is { } rise2 && rise2.Over(ground) is var over2 && over2 > best.Most)
            best = (over2, rise2);
        foreach (var old in _left)
            if (old.Over(ground) is var o && o > best.Most)
                best = (o, old);
        return best.Of is { } m ? ground + (Vector3D)m.Up * best.Most : ground;
    }

    /// <summary>The station is gone from its rise (taken down, moved): the rock stays and is still known.</summary>
    private void Leave()
    {
        if (Rise != null && !_left.Contains(Rise))
            _left.Add(Rise);
        (Rise, _steps, _job, _riseAsked) = (null, 0, null, false);
    }

    /// <summary>The same for the containment centre; its animals go with it.</summary>
    private void Leave2()
    {
        if (Rise2 != null && !_left.Contains(Rise2))
            _left.Add(Rise2);
        (Rise2, _steps2, _job2, _rise2Asked, _pens, _pose2) = (null, 0, null, false, null, null);
    }
    private double _now, _checked = -100, _asked = -100;
    private readonly List<Shown> _props = new();

    /// <summary>Changes when there is something new to write down.</summary>
    public int Mark => Stage * 256 + (Origin != null ? 1 : 0) + (Site1 != null ? 2 : 0) + (Site2 != null ? 4 : 0) + (Built ? 8 : 0) + (Built2 ? 16 : 0) + 32 * (int)RunAir;

    private static string P(Vector3D? v) => v is { } p ? string.Create(CultureInfo.InvariantCulture, $"{p.X:0.#},{p.Y:0.#},{p.Z:0.#}") : "";

    /// <summary>For the saved game: "" while nothing has happened.</summary>
    /// <summary>(From the containment centre on, four parts more: it is built, its rise, its plan, its run's air.)</summary>
    public string Keep() => Stage == 0 ? "" : $"k{Stage};{P(Origin)};{P(Site1)};{P(Site2)};{(Built ? 1 : 0)};{_steps};{_planVersion}"
        + (Built2 ? $";1;{_steps2};{_plan2Version};{(int)RunAir}" : "");

    public void Restore(string part)
    {
        try
        {
            var bits = part[1..].Split(';');
            Vector3D? V(int i)
            {
                if (bits.Length <= i || bits[i].Length == 0) return null;
                var n = bits[i].Split(',').Select(x => double.Parse(x, CultureInfo.InvariantCulture)).ToArray();
                return new Vector3D(n[0], n[1], n[2]);
            }
            (Stage, Origin, Site1, Site2) = (Math.Clamp(int.Parse(bits[0], CultureInfo.InvariantCulture), 0, 2), V(1), V(2), V(3));
            // (A line of five parts is of the version before the stations stood on raised rock: what that one built is
            // taken down and put up anew - on a fresh accept it took a broken-off piece for the station.)
            Built = bits.Length > 5 && bits[4] == "1";
            _steps = bits.Length > 5 ? Math.Clamp(int.Parse(bits[5], CultureInfo.InvariantCulture), 0, MaxSteps) : 0;
            // (A line of six parts is of the plan with the small landing pad.)
            _planVersion = bits.Length > 6 ? int.Parse(bits[6], CultureInfo.InvariantCulture) : 2;
            Built2 = bits.Length > 10 && bits[7] == "1";
            _steps2 = Built2 ? Math.Clamp(int.Parse(bits[8], CultureInfo.InvariantCulture), 0, MaxSteps2) : 0;
            _plan2Version = Built2 ? int.Parse(bits[9], CultureInfo.InvariantCulture) : 0;
            RunAir = Built2 ? (Air)Math.Clamp(int.Parse(bits[10], CultureInfo.InvariantCulture), 0, 2) : Air.Kemik;
            (_saidStale, _saidBusy, _staleChecked) = (false, false, -100);
            (_pose, _screened, _told, Rise, _job, _riseAsked) = (null, false, true, null, null, false);
            (_pose2, _checked2, _wired2, _wired2At, Rise2, _job2, _rise2Asked, _pens, _failed2, _inHall, _arrived) = (null, -100, 0, -100, null, null, false, null, false, false, false);
            _left.Clear();
            if (bits.Length == 5 && bits[4] == "1")
                log("The saved game is of the version before the stations stood on raised rock: the research station is taken down and put up anew.");
            log($"From the saved game: the contract \"{Lore.Title}\" is at step {Stage} ({(Stage == 1 ? Lore.Goal1 : Lore.Goal2)}).");
        }
        catch (Exception e) when (e is FormatException or IndexOutOfRangeException or ArgumentException or OverflowException)
        {
            log($"The saved game's line of the contract can't be read ('{part}'): the contract is as new.");
        }
    }

    /// <summary>The world is gone: nothing is remembered of where things stand in it.</summary>
    public void Forget()
    {
        (_pose, _screened, _checked, _arrived, _wired, _wiredAt, Rise, _job, _riseAsked) = (null, false, -100, false, 0, -100, null, null, false);
        (_pose2, _checked2, _wired2, _wired2At, Rise2, _job2, _rise2Asked, _pens, _inHall) = (null, -100, 0, -100, null, null, false, null, false);
        _left.Clear();
    }

    /// <summary>Every tick of the server. view: the player, if there is one to look from.</summary>
    public void Step(PlayerView? view, double dt)
    {
        _now += dt;
        _props.Clear();
        Board.Offer = false;
        List();
        StandIn();
        if (view == null)
            return;
        if (Stage == 0)
        {
            // Offered at the Side Contracts terminal (see Aim and Use). Where that one does not stand: to a player
            // on foot at the station's own contract terminal, with the plugin's key.
            // (And at the Side Contracts terminal itself where its dialog can't be shown.)
            Board.Offer = view.OnFoot && (world.Desk is { } desk ? Board.DeskPlain && Vector3D.Distance(desk.At, view.At) < 6
                : world.Terminal is { } t && Vector3D.Distance(t, view.At) < 6);
            Board.Goal = null;
            world.Read();   // (what was read before the contract does not count)
            return;
        }
        // A datapad of the station, opened anywhere (asked every tick: an old answer must not wait for a later step).
        bool read = world.Read();
        if (Stage == 1 && read)
        {
            Stage = 2;
            Board.Notes.Enqueue("[done]");
            Board.Notes.Enqueue("[goal]" + Lore.Goal2);
            log($"A datapad of the research station was read: the next objective is \"{Lore.Goal2}\".");
        }
        if (Site1 == null && world.Kemik)
            Site1 = Pick(Origin ?? view.At, Origin ?? view.At, 21000, "the research station");
        if (Stage == 2 && Site2 == null && Site1 is { } one && world.Kemik)
            Site2 = Pick(one, Origin ?? one, 11000, "the containment centre", true);
        // (The containment centre's marker is before its main door once it stands.)
        var goal = Stage == 1 ? Site1 is { } s1 ? new Goal(Lore.Goal1, s1 + Up(s1) * 6) : null
            : _pose2 is { } p2 ? new Goal(Lore.Goal2, Place(p2, Plan2.Spots["entrance"])) : Site2 is { } s2 ? new Goal(Lore.Goal2, s2 + Up(s2) * 6) : null;
        if (_untracked)
            goal = null;
        if (goal != Board.Goal)
            Board.Goal = goal;
        Second(view);
        if (Site1 is not { } site || !world.Kemik)
            return;
        double far = Vector3D.Distance(site, view.At);
        // The station is put up as soon as its place is known - it is there to be seen from far off - and found
        // again after loading. (The ground's height is the planet's own figure, the same at any distance.)
        // A saved game's station of an earlier plan is put up anew - not under the player's feet, nor under a ship.
        if (Built && _planVersion < Stations.FirstPlan && _job == null)
        {
            if (far > 300)
            {
                // (Whether something stands there is asked every few seconds, not every tick.)
                if (_now - _staleChecked > 3 && !Waits(site))
                {
                    log("The research station is of an earlier plan (a smaller landing pad): it is taken down and put up anew.");
                    world.Raze(1);
                    Leave();
                    (_pose, _screened, _checked, Built, _wired, _wiredAt) = (null, false, -100, false, 0, -100);
                }
            }
            else if (!_saidStale)
            {
                _saidStale = true;
                log("The research station is of an earlier plan: it is put up anew once the player and whatever they came in are away from it.");
                Board.Notes.Enqueue("This research station is of an earlier plan. It is rebuilt, with its larger landing pad, once you and your ship are away from it.");
            }
        }
        if (_job is { } job)
        {
            // The rock under it is raised a part with every tick; the station goes up when it is all there.
            int shaped = world.Shape(job.Mesa);
            if (shaped != 0)
                Finish(job, shaped > 0);
        }
        else if (_pose == null && _now - _checked > 2)
        {
            _checked = _now;
            if (!Built && !_failed)
            {
                // Not put up in this run of the contract: whatever bears its name is left from an earlier run (a
                // wreck, pieces of one) and is cleared away first.
                world.Raze(1);
                Build(site);
            }
            else
                _pose = world.Standing(1);
        }
        // A saved game's station stands on its rise: that is worked out again from its place (the planet's own
        // ground is the same every time), whether the station still stands or not.
        if (Built && _steps > 0 && Rise == null && !_riseAsked)
        {
            _riseAsked = true;
            Rise = Layout(site, Stations.First()) is { } lay ? lay.Mesa with { Steps = _steps } : null;
        }
        if (_pose is not { } pose)
            return;
        // The screen's buttons and timers: set up once the station's blocks are there.
        if (_wired == 0 && far < 300 && _now - _wiredAt > 1)
        {
            _wiredAt = _now;
            _wired = world.Wire(1);
        }
        if (far < 300)
        {
            if (!_screened && _now - _asked > 1)
            {
                _asked = _now;
                // (Its first entry, each time the world is loaded. Turning to the others is the station's own
                // buttons and timers, with no code of the plugin.)
                _screened = world.Screen(1, Lore.Screen(0), Lore.Pages[0].Picture);
            }
            // The specimen on the dissection table: a Tricheliped, dead, on its side.
            var plan = _plan ??= Stations.First();
            _props.Add(new Shown(Specimen, "Tricheliped", Place(pose, plan.Spots["specimen"]), pose.Up, -pose.Forward, "scuttle", 1, 0, 0, true, 1, "", 0, false, 0, MathF.PI / 2));
        }
    }

    private Plan? _plan;
    private Plan Plan2 => _plan2 ??= Stations.Second();

    /// <summary>The containment centre: put up as soon as its place is known, found again after loading; its
    /// buttons and timers set up; its animals' rooms told to the animals; its run purged when one of the two timers
    /// for that fires; and the player's coming noted.</summary>
    private void Second(PlayerView view)
    {
        if (Stage < 2 || Site2 is not { } site)
        {
            _pens = null;
            return;
        }
        // (Away from Kemik nothing is done - and nothing forgotten: who has died in the rooms stays dead.)
        if (!world.Kemik)
            return;
        double far = Vector3D.Distance(site, view.At);
        // (One rise of rock at a time: the first station's comes first.)
        if (_job2 is { } job)
        {
            if (_job == null && world.Shape(job.Mesa) is var shaped && shaped != 0)
                Finish2(job, shaped > 0);
        }
        else if (_pose2 == null && _now - _checked2 > 2)
        {
            _checked2 = _now;
            if (!Built2 && !_failed2)
            {
                world.Raze(2);
                Build2(site);
            }
            else
                _pose2 = world.Standing(2);
        }
        if (Built2 && _steps2 > 0 && Rise2 == null && !_rise2Asked)
        {
            _rise2Asked = true;
            Rise2 = Layout(site, Stations.Second(), MaxSteps2) is { } lay ? lay.Mesa with { Steps = _steps2 } : null;
        }
        if (_pose2 is not { } pose)
        {
            _pens = null;
            return;
        }
        if (_wired2 == 0 && far < 400 && _now - _wired2At > 1)
        {
            _wired2At = _now;
            _wired2 = world.Wire(2);
        }
        if (_pens == null)
        {
            _pens = PensOf(Plan2, pose);
            if (RunAir != Air.Kemik && _pens.Find(q => q.Name == Stations.RunName) is { } purged)
                (purged.Air, purged.Left) = (RunAir, 0);
        }
        // The run's two purge timers (the station's own buttons trigger them): no Tricheliped lives in what comes.
        if (world.Fired(2) is { } what && what is "oxygen" or "vacuum" && _pens.Find(q => q.Name == Stations.RunName) is { } run)
        {
            var air = what == "oxygen" ? Air.Oxygen : Air.Vacuum;
            int alive = run.Members.Count(m => !m.Dead);
            if (run.Air != air)
            {
                (run.Air, RunAir) = (air, air);
                log($"The timer \"{(air == Air.Oxygen ? Stations.PurgeOxygen : Stations.PurgeVacuum)}\" fired: {Stations.RunName} is {(air == Air.Oxygen ? "flooded with oxygen" : "vented to vacuum")}; {alive} Tricheliped(s) in it will not live.");
                Board.Notes.Enqueue(air == Air.Oxygen ? "The run is flooded with oxygen." : "The run is vented to vacuum.");
            }
        }
        if (!view.OnFoot)
            return;
        if (!_arrived && Vector3D.Distance(Place(pose, Plan2.Spots["entrance"]), view.At) < 14)
        {
            _arrived = true;
            log("The player is at the containment centre's main door.");
            Board.Notes.Enqueue($"{Stations.SecondName}. Its specimens are still contained - find out what happened here.");
        }
        if (!_inHall && _pens.Find(q => q.Kind == Species.Windmare) is { } hall && hall.Holds(view.At, 1))
        {
            _inHall = true;
            log("The player is in the Windmare hall: the contract goes on from here in the next version.");
            Board.Notes.Enqueue("The Windmare hall. The contract goes on from here in the next version: the way out for the herd, the saddle and the ride.");
        }
    }

    /// <summary>The rooms of a station's plan as they stand in the world.</summary>
    private static List<Pen> PensOf(Plan plan, (Vector3D At, Vector3 Forward, Vector3 Up) pose)
    {
        Vector3D f = pose.Forward, u = pose.Up, r = Vector3D.Cross(f, u);
        return plan.Pens.Select(q =>
        {
            // (Its floor is the upper face of layer 0: an eighth of a metre above that layer's middle.)
            var mid = (Plan.Metres(q.X0, 0, q.Z0) + Plan.Metres(q.X1, 0, q.Z1)) * .5 + new Vector3D(0, .125, 0);
            return new Pen(q.Name, q.Kind, q.Count, Place(pose, mid), r, u, -f, (q.X1 - q.X0 + 1) * .125, (q.Z1 - q.Z0 + 1) * .125, q.High * .25, q.Hostile, q.Clear);
        }).ToList();
    }

    private void Build2(Vector3D site)
    {
        Leave2();
        if (Layout(site, Stations.Second(), MaxSteps2) is not { } lay)
        {
            _failed2 = true;
            log("The containment centre can't be put up: no ground under it.");
            return;
        }
        _job2 = lay;
    }

    private void Finish2(Lay lay, bool shaped)
    {
        _job2 = null;
        var plan = lay.Plan;
        var pose = shaped ? lay.Pose : lay.Plain;
        int props = 0;
        if (!shaped)
        {
            double lift = lay.Top + .1 - .125;
            props = plan.Prop((x, z) =>
            {
                int cx = plan.LowX + (int)Math.Round((x * 4 - plan.LowX) / 5.0) * 5, cz = plan.LowZ + (int)Math.Round((z * 4 - plan.LowZ) / 5.0) * 5;
                return (lay.Heights.TryGetValue((cx, cz), out double h) ? h : lay.Top) - lift;
            });
        }
        if (plan.Clashes.Count > 0)
            log($"The containment centre's plan has blocks in each other's place, left out: {string.Join("; ", plan.Clashes.Take(20))}");
        if (world.Raise(2, plan, pose.At, pose.Forward, pose.Up))
        {
            var mesa = shaped ? lay.Mesa : null;
            (_pose2, Built2, _wired2, _wired2At, Rise2, _steps2, _rise2Asked, _plan2Version, _pens, RunAir) = (pose, true, 0, _now, mesa, mesa?.Steps ?? 0, true, Stations.SecondPlan, null, Air.Kemik);
            log(mesa != null
                ? $"The containment centre is put up: {plan.Parts.Count} blocks on a rise of rock made for it - its top {mesa.HalfX * 2:0} m by {mesa.HalfZ * 2:0} m, {MesaHeight:0.0} m above the highest ground under it and {lay.High + MesaHeight - lay.Low:0.0} m above the lowest around, its sides {mesa.Steps * MesaRun:0} m wide."
                : $"The containment centre is put up on the ground as it is: {plan.Parts.Count} blocks ({props} of them props under the floor), the ground under it {lay.Top - lay.Heights.Values.Min():0.0} m from highest to lowest.");
        }
        else
            _failed2 = true;
    }

    /// <summary>What the client is to draw for the contract, besides the station itself.</summary>
    public IReadOnlyList<Shown> Props => _props;

    private Vector3D Up(Vector3D at) => Vector3D.Normalize(at - world.Centre);

    private static Vector3D Place((Vector3D At, Vector3 Forward, Vector3 Up) pose, Vector3D local)
    {
        Vector3D f = pose.Forward, u = pose.Up, r = Vector3D.Cross(f, u);
        return pose.At + r * local.X + u * local.Y - f * local.Z;
    }

    /// <summary>Something that is not the plugin's stands at the old station (asked every few seconds, said once).</summary>
    private bool Waits(Vector3D site)
    {
        _staleChecked = _now;
        if (!world.Busy(site, 80))
            return false;
        if (!_saidBusy)
            log("The research station is of an earlier plan, and something that is not the plugin's stands at it (a ship, a rover, a base): it is put up anew when that is away.");
        _saidBusy = true;
        return true;
    }

    /// <summary>The player, on foot, looks at the Side Contracts terminal from up close.</summary>
    private bool AtDesk(PlayerView view)
    {
        if (!view.OnFoot || world.Desk is not { } desk || Vector3D.Distance(desk.At, view.Eyes) > 6)
            return false;
        // (It is 0.7 m wide and 1.5 m high: three places up its middle, each with half a metre around it.)
        foreach (double up in new[] { .4, .85, 1.3 })
        {
            var to = desk.At + (Vector3D)desk.Up * up - view.Eyes;
            double along = Vector3D.Dot(to, view.Look);
            if (along is > .2 and < 3.5 && (to - (Vector3D)view.Look * along).Length() < .5)
                return true;
        }
        return false;
    }

    /// <summary>What of the contract's the player looks at from up close - the Side Contracts terminal - or null.
    /// (The station's buttons are the game's own to point at and to work; and so is the terminal where the game's
    /// own terminal screen has the "Side Contracts" tab.)</summary>
    public Aim? Aim(PlayerView view) => AtDesk(view) ? Board.DeskTab ? Quiet : Plain : null;

    /// <summary>(With the tab there, the game's own hint is on the terminal's display: the plugin shows none of its
    /// own, but its key still counts - see <see cref="Use"/>.)</summary>
    private static readonly Aim Plain = new(DeskId, "desk"), Quiet = new(DeskId, "desk-quiet");
    private double _deskKey = -1;
    private int _deskOpens;
    private bool _saidStoodIn;

    /// <summary>The contract's objective is not marked (the "Side Contracts" tab's own button for that).</summary>
    private bool _untracked;

    /// <summary>The contract as the "Side Contracts" tab of the game's terminal lists it: put among the listings
    /// whenever it has changed.</summary>
    private void List()
    {
        var goal = Stage == 1 ? Site1 : Site2;
        double? far = Stage > 0 && goal is { } g && world.Desk is { } desk ? Vector3D.Distance(g, desk.At) : null;
        var mine = new Listing(Lore.Number, Lore.Title, Lore.Listed(Stage, far is { } f ? Math.Round(f / 100) * 100 : null), Lore.Place, Lore.Giver, Lore.Credits,
            Stage == 0 ? Standing.Available : Standing.Active, Stage > 0 && !_untracked);
        var all = Board.Listings;
        int at = Array.FindIndex(all, l => l.Id == mine.Id);
        if (at >= 0 && all[at] == mine)
            return;
        var next = at >= 0 ? (Listing[])all.Clone() : [.. all, mine];
        if (at >= 0)
            next[at] = mine;
        Board.Listings = next;
    }

    /// <summary>What was asked for in the "Side Contracts" tab.</summary>
    public void Side(SideOrder order, PlayerView view)
    {
        if (order.Contract != Lore.Number)
            return;
        switch (order.What)
        {
            case SideAsk.Accept:
                Order(Ask.ContractAccept, view);
                break;
            case SideAsk.Abandon:
                Order(Ask.ContractAbandon, view);
                break;
            case SideAsk.Track when Stage >= 1:
                _untracked = !_untracked;
                log($"The contract's objective is {(_untracked ? "no longer marked" : "marked again")} (asked for in the Side Contracts tab).");
                break;
        }
    }

    /// <summary>The key for using things, on one of the contract's own.</summary>
    public void Use(int id)
    {
        if (id != DeskId)
            return;
        if (!Board.DeskTab)
            Open();
        else if (_deskKey < 0)
            // The game's own key is to open its terminal screen on the "Side Contracts" tab. Should that not come
            // (the key pressed beside the display's window, or a game build that no longer takes the window), the
            // contract's own dialog stands in a moment later: the terminal is never without an answer.
            (_deskKey, _deskOpens) = (_now, Board.DeskOpens);
    }

    /// <summary>The key was pressed at the terminal a moment ago: has the game's screen come?</summary>
    private void StandIn()
    {
        if (_deskKey < 0 || _now - _deskKey < .6)
            return;
        _deskKey = -1;
        if (Board.DeskOpens != _deskOpens)
            return;
        if (!_saidStoodIn)
            log("The key was pressed at the Side Contracts terminal and the game's terminal screen did not open: the contract's own dialog is shown instead.");
        _saidStoodIn = true;
        Open();
    }

    /// <summary>The Side Contracts terminal is used: what the contract is and how far it has come, to read as
    /// often as wanted; with it the way to accept it or, once accepted, to abandon it.</summary>
    private void Open()
    {
        if (Stage == 0)
        {
            Board.Sheets.Enqueue(new Sheet(Lore.Desk, Lore.Sheet(0, null), "Accept", "Close", Ask.ContractAccept, null));
            return;
        }
        var goal = Stage == 1 ? Site1 : Site2;
        double? far = goal is { } g && world.Desk is { } desk ? Vector3D.Distance(g, desk.At) : null;
        Board.Sheets.Enqueue(new Sheet(Lore.Desk, Lore.Sheet(Stage, far), "Close", "Abandon", null, Ask.ContractAbandonAsk));
    }

    /// <summary>The contract is as new: nothing accepted, the research station gone.</summary>
    private void Reset()
    {
        (Stage, Origin, Site1, Site2, _arrived, Built, _untracked) = (0, null, null, null, false, false, false);
        world.Raze(1);
        Leave();
        (_pose, _screened, _failed, _wired, _wiredAt) = (null, false, false, 0, -100);
        world.Raze(2);
        Leave2();
        (Built2, _failed2, _wired2, _wired2At, _checked2, _inHall, RunAir) = (false, false, 0, -100, -100, false, Air.Kemik);
    }

    /// <summary>The keys. Accept: at the terminal (or, "test", from anywhere). Next: the test key - the next step
    /// without doing what it asks. Near: the test key that puts the station of the current step 300 m ahead.</summary>
    public void Order(Ask what, PlayerView view)
    {
        switch (what)
        {
            case Ask.ContractAccept when Stage == 0 && (Board.Offer || world.Desk is { } desk && Vector3D.Distance(desk.At, view.At) < 12):
                Accept(world.Desk?.At ?? world.Terminal ?? view.At);
                break;
            case Ask.ContractAbandonAsk when Stage >= 1:
                Board.Sheets.Enqueue(new Sheet("Abandon the contract?", $"{Lore.Title}\n\nWhat was put up for it is taken down, and what you have done in it is lost. The contract is offered here again.", "Keep it", "Abandon", null, Ask.ContractAbandon));
                break;
            case Ask.ContractAbandon when Stage >= 1:
                log($"The contract \"{Lore.Title}\" is abandoned at step {Stage}.");
                Reset();
                Board.Notes.Enqueue($"Contract abandoned: {Lore.Title}.");
                break;
            case Ask.ContractNext when Stage == 0:
                log("Test key: the contract is accepted from where the player is.");
                Accept(world.Desk?.At ?? world.Terminal ?? view.At);
                break;
            case Ask.ContractNext when Stage == 1:
                log("Test key: as if a datapad had been read.");
                Stage = 2;
                Board.Notes.Enqueue("[done]");
                Board.Notes.Enqueue("[goal]" + Lore.Goal2);
                break;
            case Ask.ContractNext:
                log("Test key: the contract is as new again, its stations taken down.");
                Reset();
                Board.Notes.Enqueue($"Contract \"{Lore.Title}\": reset.");
                break;
            case Ask.ContractNear when Stage >= 1 && world.Kemik:
                // For testing: no 20 km to fly. The station is taken down and put up 300 m ahead of the player.
                var up = Up(view.At);
                var ahead = Vector3D.Normalize((Vector3D)view.Look - up * Vector3D.Dot(view.Look, up));
                // (The containment centre is 120 m long: its middle is put further off, its pad towards the player or not.)
                if (Fit(view.At + ahead * (Stage == 1 ? 300 : 380), 150, out var near, out _, Stage == 2))
                {
                    if (Stage == 1)
                    {
                        world.Raze(1);
                        Leave();
                        (Site1, _pose, _screened, _checked, _failed, Built, _wired, _wiredAt) = (near, null, false, _now, false, false, 0, -100);
                    }
                    else
                    {
                        world.Raze(2);
                        Leave2();
                        (Site2, _arrived, Built2, _failed2, _wired2, _wired2At, _checked2, _inHall, RunAir) = (near, false, false, false, 0, -100, _now, false, Air.Kemik);
                    }
                    log($"Test key: the objective of step {Stage} is now {(Stage == 1 ? 300 : 380)} m ahead of the player.");
                    Board.Notes.Enqueue($"Test: the objective is now {(Stage == 1 ? 300 : 380)} m ahead of you.");
                }
                break;
        }
    }

    private void Accept(Vector3D from)
    {
        Leave();
        Leave2();
        (Stage, Origin, Site1, Site2, _arrived, _told, Built, Built2, _failed2, _inHall, RunAir) = (1, from, null, null, false, true, false, false, false, false, Air.Kemik);
        Board.Notes.Enqueue($"Contract accepted: {Lore.Title}. {Lore.Description}");
        Board.Notes.Enqueue("[goal]" + Lore.Goal1);
        log($"The contract \"{Lore.Title}\" is accepted at {P(from)}.");
    }

    /// <summary>A place on Kemik at least that far from "from" (over the ground), no nearer to "home" than "from" is,
    /// on ground as level as can be found.</summary>
    private Vector3D? Pick(Vector3D from, Vector3D home, double far, string what, bool wide = false)
    {
        var c = world.Centre;
        if (!world.Ground(from, out var foot))
            foot = from;
        double radius = Vector3D.Distance(foot, c);
        if (radius < 1000)
            return null;
        var o = Vector3D.Normalize(from - c);
        // Away from home where there is an "away" (the second place), else any way round.
        var awayWay = from - home - o * Vector3D.Dot(from - home, o);
        var t0 = awayWay.Length() > 100 ? Vector3D.Normalize(awayWay) : Vector3D.Normalize(Vector3D.Cross(o, Math.Abs(o.Y) < .9 ? Vector3D.Up : Vector3D.Right));
        var t1 = Vector3D.Cross(o, t0);
        (double Rough, Vector3D At)? best = null;
        double spread = awayWay.Length() > 100 ? Math.PI / 3 : Math.PI;
        for (int ring = 0; ring < 3; ring++)
            for (int b = 0; b < 12; b++)
            {
                double bearing = (b - 5.5) / 6 * spread, angle = (far + ring * 1500) / radius;
                var tangent = t0 * Math.Cos(bearing) + t1 * Math.Sin(bearing);
                var p = c + (o * Math.Cos(angle) + tangent * Math.Sin(angle)) * radius;
                if (!Fit(p, 0, out var g, out double rough, wide))
                    continue;
                if (best == null || rough < best.Value.Rough)
                    best = (rough, g);
            }
        if (best is not { } found)
        {
            if (!_told) return null;
            _told = false;
            log($"No ground found for {what}: tried again while Kemik is at hand.");
            return null;
        }
        log($"{what} is at {P(found.At)}: {Vector3D.Distance(found.At, from) / 1000:0.0} km from {(from == home ? "where the contract was accepted" : "the research station")}, the ground under it {found.Rough:0.0} m from highest to lowest.");
        return found.At;
    }

    private bool Fit(Vector3D near, double search, out Vector3D at) => Fit(near, search, out at, out _);

    /// <summary>The most level ground for a station's floor at a place (or, with search, within that many metres).
    /// wide: for the containment centre, which is 120 m long and 32 m wide.</summary>
    private bool Fit(Vector3D near, double search, out Vector3D at, out double rough, bool wide = false)
    {
        (at, rough) = (near, double.MaxValue);
        var up = Up(near);
        var east = Vector3D.Normalize(Vector3D.Cross(Math.Abs(up.Y) < .9 ? Vector3D.Up : Vector3D.Right, up));
        var north = Vector3D.Cross(up, east);
        for (int i = 0; i < (search > 0 ? 9 : 1); i++)
        {
            var p = near + east * ((i % 3 - 1) * search) + north * ((i / 3 - 1) * search);
            if (!world.Ground(p, out var g))
                continue;
            double lo = double.MaxValue, hi = double.MinValue;
            // (As far out as the station with its landing pad reaches: 24 m east and west, 15 m north and south -
            // the containment centre 66 m and 21 m.)
            for (int x = wide ? -6 : -4; x <= (wide ? 6 : 4); x++)
                for (int z = -3; z <= 3; z++)
                    if (world.Ground(g + east * (x * (wide ? 11.0 : 6.0)) + north * (z * (wide ? 7.0 : 5.0)), out var s))
                    {
                        double h = Vector3D.Dot(s - g, up);
                        (lo, hi) = (Math.Min(lo, h), Math.Max(hi, h));
                    }
            if (hi - lo < rough)
                (at, rough) = (g, hi - lo);
        }
        return rough < double.MaxValue;
    }

    private const int MaxSteps = 30;

    /// <summary>The rise under a station that stands like that (its grid's own middle is a corner of the hall, a
    /// hand above the rock's top).</summary>
    private static Mesa MesaUnder((Vector3D At, Vector3 Forward, Vector3 Up) pose, Plan plan, int steps)
    {
        Vector3D f = pose.Forward, u = pose.Up, r = Vector3D.Cross(f, u);
        double midX = (plan.LowX + plan.HighX) * .125, midZ = (plan.LowZ + plan.HighZ) * .125;
        var top = pose.At + r * midX - f * midZ - u * FloorOverRock;
        return new Mesa(top, pose.Forward, pose.Up, (plan.HighX + 1 - plan.LowX) * .125 + MesaMargin, (plan.HighZ + 1 - plan.LowZ) * .125 + MesaMargin, MesaRise, MesaRun, steps);
    }

    /// <summary>The grid's middle layer over the top of the rock it stands on: the floor's upper face (0.125 m above
    /// that layer) is 0.2 m above the rock, the slab under it is in the rock.</summary>
    private const double FloorOverRock = .2 - .125;

    /// <summary>How a station comes to stand at a place: on a rise (Pose, Mesa), or - where no rock can be raised -
    /// on the ground as it is (Plain, its foundation propped: Heights, Top).</summary>
    private sealed record Lay(Plan Plan, (Vector3D At, Vector3 Forward, Vector3 Up) Pose, Mesa Mesa, (Vector3D At, Vector3 Forward, Vector3 Up) Plain,
        Dictionary<(int, int), double> Heights, double Top, double High, double Low);

    /// <summary>Works that out from the planet's own ground (not from rock raised since): the same every time.</summary>
    private Lay? Layout(Vector3D site, Plan plan, int maxSteps = MaxSteps)
    {
        _sampling = true;
        try
        {
            var up = Up(site);
            var east = Vector3D.Normalize(Vector3D.Cross(Math.Abs(up.Y) < .9 ? Vector3D.Up : Vector3D.Right, up));
            var forward = Vector3D.Cross(up, east);     // the grid's own right, forward x up, is east then
            // The site is the middle of the ground it stands on; the grid's own middle is a corner of the hall.
            double midX = (plan.LowX + plan.HighX) * .125, midZ = (plan.LowZ + plan.HighZ) * .125;
            Vector3D On(double x, double z) => site + east * (x - midX) - forward * (z - midZ);
            double top = double.MinValue;
            var heights = new Dictionary<(int, int), double>();
            for (int x = plan.LowX; x <= plan.HighX + 1; x += 5)
                for (int z = plan.LowZ; z <= plan.HighZ + 1; z += 5)
                    if (world.Ground(On(x * .25, z * .25), out var g))
                    {
                        double h = Vector3D.Dot(g - site, up);
                        heights[(x, z)] = h;
                        top = Math.Max(top, h);
                    }
            if (heights.Count == 0)
                return null;
            // The ground around it, as far as the rise's sides may reach: its highest under the top and the walk
            // around it, its lowest anywhere.
            double halfX = (plan.HighX + 1 - plan.LowX) * .125 + MesaMargin, halfZ = (plan.HighZ + 1 - plan.LowZ) * .125 + MesaMargin, reach = maxSteps * MesaRun;
            double high = top, low = heights.Values.Min();
            for (double x = -halfX - reach; x <= halfX + reach; x += 3)
                for (double z = -halfZ - reach; z <= halfZ + reach; z += 3)
                    if (world.Ground(site + east * x - forward * z, out var g))
                    {
                        double h = Vector3D.Dot(g - site, up);
                        low = Math.Min(low, h);
                        if (Math.Abs(x) <= halfX + 1.5 && Math.Abs(z) <= halfZ + 1.5)
                            high = Math.Max(high, h);
                    }
            double level = high + MesaHeight;
            int steps = Math.Clamp((int)Math.Ceiling((level - low) / MesaRise) + 1, 4, maxSteps);
            var pose = (At: On(0, 0) + up * (level + FloorOverRock), Forward: (Vector3)forward, Up: (Vector3)up);
            // (On the ground as it is: the floor's upper face, 0.125 m above the grid's middle layer, a hand above the highest ground.)
            var plain = (On(0, 0) + up * (top + .1 - .125), (Vector3)forward, (Vector3)up);
            return new Lay(plan, pose, MesaUnder(pose, plan, steps), plain, heights, top, high, low);
        }
        finally
        {
            _sampling = false;
        }
    }

    /// <summary>Begins putting the first station up: on a flat-topped rise of rock made for it - the top two metres
    /// above the highest ground under it, a walk of four metres around the station, the sides falling away to the
    /// ground. The rock is raised over the next ticks (<see cref="Step"/>), then the station is put on it.</summary>
    private void Build(Vector3D site)
    {
        Leave();
        if (Layout(site, Stations.First()) is not { } lay)
        {
            _failed = true;
            log("The research station can't be put up: no ground under it.");
            return;
        }
        _job = lay;
    }

    /// <summary>The rock is there (or can't be had - then on the ground as it is, its foundation propped where the
    /// ground falls away): the station is put up.</summary>
    private void Finish(Lay lay, bool shaped)
    {
        _job = null;
        var plan = lay.Plan;
        var pose = shaped ? lay.Pose : lay.Plain;
        int props = 0;
        if (!shaped)
        {
            double lift = lay.Top + .1 - .125;
            props = plan.Prop((x, z) =>
            {
                int cx = plan.LowX + (int)Math.Round((x * 4 - plan.LowX) / 5.0) * 5, cz = plan.LowZ + (int)Math.Round((z * 4 - plan.LowZ) / 5.0) * 5;
                return (lay.Heights.TryGetValue((cx, cz), out double h) ? h : lay.Top) - lift;
            });
        }
        if (plan.Clashes.Count > 0)
            log($"The research station's plan has blocks in each other's place, left out: {string.Join("; ", plan.Clashes)}");
        if (world.Raise(1, plan, pose.At, pose.Forward, pose.Up))
        {
            var mesa = shaped ? lay.Mesa : null;
            (_pose, _screened, Built, _wired, _wiredAt, Rise, _steps, _riseAsked) = (pose, false, true, 0, _now, mesa, mesa?.Steps ?? 0, true);
            _planVersion = Stations.FirstPlan;
            log(mesa != null
                ? $"The research station is put up: {plan.Parts.Count} blocks on a rise of rock made for it - its top {mesa.HalfX * 2:0} m by {mesa.HalfZ * 2:0} m, {MesaHeight:0.0} m above the highest ground under it and {lay.High + MesaHeight - lay.Low:0.0} m above the lowest around, its sides {mesa.Steps * MesaRun:0} m wide."
                : $"The research station is put up on the ground as it is: {plan.Parts.Count} blocks ({props} of them props under the floor), the ground under it {lay.Top - lay.Heights.Values.Min():0.0} m from highest to lowest.");
        }
        else
            _failed = true;
    }
}
