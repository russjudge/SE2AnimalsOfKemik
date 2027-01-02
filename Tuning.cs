using System.Text.Json;
using System.Text.Json.Nodes;

namespace SE2AnimalsOfKemik;

/// <summary>Numbers to play with while the game runs: tuning.json beside the DLL, read again when it changes.</summary>
public sealed record Tuning
{
    /// <summary>Animals also appear on planets other than Kemik (for testing).</summary>
    public bool AnyPlanet { get; init; }
    /// <summary>How far above the ground the player may be for animals to appear, and how far away they are removed.</summary>
    public double MaxAltitude { get; init; } = 300;
    public double GoneBeyond { get; init; } = 600;
    public double SoundVolume { get; init; } = 2.5;
    public double MusicVolume { get; init; } = .7;

    // Tricheliped
    /// <summary>They come as a pack of so many; once the pack is dead or gone, none come for so many minutes.</summary>
    public int TrichelipedPackMin { get; init; } = 2;
    public int TrichelipedPackMax { get; init; } = 4;
    public double TrichelipedBreakMinutes { get; init; } = 15;
    public double TrichelipedWalk { get; init; } = 1.2;
    public double TrichelipedDig { get; init; } = 9;
    public double TrichelipedDamage { get; init; } = 35;
    /// <summary>Metres its leap covers as recorded; it leaps from this far or nearer.</summary>
    public double TrichelipedLeap { get; init; } = 5.25;

    // Vorathorn
    public double VorathornMinutes { get; init; } = 5;
    public double VorathornSpawnRadius { get; init; } = 50;
    public double VorathornReach { get; init; } = 15;
    /// <summary>How long the vine takes to pull its catch in, what that costs the catch, and how long the catch is then left alone by all of them.</summary>
    public double VorathornPullSeconds { get; init; } = 1.6;
    public double VorathornDamage { get; init; } = 60;
    public double VorathornGraceSeconds { get; init; } = 4;
    public double VorathornHealth { get; init; } = 600;
    public double VorathornJoinSeconds { get; init; } = 45;
    public int VorathornMost { get; init; } = 30;
    /// <summary>A new one comes up this far (m) from one that is there already.</summary>
    public double VorathornSpreadMin { get; init; } = 5;
    public double VorathornSpreadMax { get; init; } = 14;
    public double VorathornRelocateRadius { get; init; } = 30;
    /// <summary>How much faster than recorded (20 s) it grows the first time, and each time it moves.</summary>
    public double VorathornSproutRate { get; init; } = 1;
    public double VorathornResproutRate { get; init; } = 4;

    // Windmare
    public int WindmareHerd { get; init; } = 40;
    /// <summary>The herd of the contract's ride.</summary>
    public int WindmareStampedeHerd { get; init; } = 150;
    /// <summary>Chance that a herd is about, looked at every few minutes.</summary>
    public double WindmareChance { get; init; } = .35;
    public double WindmareTopSpeed { get; init; } = 40;
    /// <summary>A saddled Windmare follows the player on foot within this many metres; further off it waits.</summary>
    public double WindmareFollowRange { get; init; } = 120;
    public double WindmareStampedeMinutes { get; init; } = 20;
    public double WindmareBite { get; init; } = 100;
    public double WindmareHealth { get; init; } = 300;
    /// <summary>Ridden into another Windmare faster than this (m/s), the rider is thrown (0: never).</summary>
    public double WindmareThrowSpeed { get; init; } = 14;
    /// <summary>The mount jumps what is low enough and goes round the rest (false: it only stops in front of it).</summary>
    public bool WindmareJump { get; init; } = true;
    /// <summary>Coming down faster than this (m/s; 16 is a fall of 13 m) throws the rider and hurts both.</summary>
    public double WindmareFallThrow { get; init; } = 16;
    /// <summary>How far the mount turns for each count the mouse moves sideways, in radians (0: the mouse doesn't steer).</summary>
    public double RideMouse { get; init; } = .0008;
    /// <summary>The camera behind the rider (third person): metres behind, metres above the seat's block it looks at,
    /// and how steeply it looks down (degrees, negative: from above; read when the rider gets on).</summary>
    public double RideCameraBack { get; init; } = 7;
    public double RideCameraHeight { get; init; } = 1.15;
    public double RideCameraPitch { get; init; } = -5;
    /// <summary>Seen through the rider's own eyes the mount carries its head so much (m) higher, so that it is in
    /// view and not under it. 0: as it is.</summary>
    public double RideHeadLift { get; init; } = .7;
    /// <summary>The rider leans forward by so many degrees (the seat stays where it is): what is seen through their
    /// eyes is turned down by as much, onto the mount's neck and head. 0: upright.</summary>
    public double RideLean { get; init; } = 12;

    // Skrillhop
    public int SkrillhopHerds { get; init; } = 1;
    /// <summary>A flock stays about so long, then hops off; the next one comes about so long after that.</summary>
    public double SkrillhopStayMinutes { get; init; } = 5;
    public double SkrillhopMinutes { get; init; } = 6;
    public int SkrillhopFlockMin { get; init; } = 2;
    public int SkrillhopFlockMax { get; init; } = 4;
    public double SkrillhopSpeed { get; init; } = 2.2;

    // Glimmerwing
    public int Glimmerwings { get; init; } = 5;
    public double GlimmerwingSpeed { get; init; } = 5;

    // Leviathan
    public double LeviathanSpeed { get; init; } = 70;
    /// <summary>The farthest it flies from the player: it is anywhere within this, overhead too.</summary>
    public double LeviathanDistance { get; init; } = 3000;
    public double LeviathanAltitude { get; init; } = 900;
    public double LeviathanDiveMinutes { get; init; } = 12;
    public double LeviathanTunnelRadius { get; init; } = 28;
    /// <summary>The test run (Control + summon key): how far in front of the player it comes up.</summary>
    public double LeviathanBreachDistance { get; init; } = 150;

    /// <summary>Where the rider's seat is, from the saddle: metres up and forward.</summary>
    public double SeatUp { get; init; } = .75;
    public double SeatForward { get; init; } = .2;
    /// <summary>To the rider's right (the stock seat puts the rider a little right of its middle).</summary>
    public double SeatRight { get; init; } = -.125;
    /// <summary>How many Windmares near the player are solid at once (0: none), and within how many metres (saddled ones: twice that).</summary>
    public int Bodies { get; init; } = 10;
    public double BodyRange { get; init; } = 30;

    // Trap
    public double TrapSeconds { get; init; } = 120;
    public double TrapReach { get; init; } = 3;
    /// <summary>A trap that springs at a Skrillhop softens the shriek of every Skrillhop within so many metres of it.</summary>
    public double SkrillhopHushReach { get; init; } = 50;

    public static volatile Tuning Current = new();
    private static DateTime _read;

    /// <summary>The first number that can't be (with the range it may be in), or null.</summary>
    private static (string Name, string Why)? Wrong(Tuning t)
    {
        const double any = double.MaxValue;
        (string Name, double Is, double From, double To)[] all =
        [
            ("MaxAltitude", t.MaxAltitude, 1, any), ("GoneBeyond", t.GoneBeyond, 100, any), ("SoundVolume", t.SoundVolume, 0, any),
            ("TrichelipedPackMin", t.TrichelipedPackMin, 0, 40), ("TrichelipedPackMax", t.TrichelipedPackMax, t.TrichelipedPackMin, 40), ("TrichelipedBreakMinutes", t.TrichelipedBreakMinutes, 0, any),
            ("WindmareHerd", t.WindmareHerd, 1, 150), ("WindmareStampedeHerd", t.WindmareStampedeHerd, 1, 300), ("WindmareStampedeMinutes", t.WindmareStampedeMinutes, .1, any),
            ("WindmareHealth", t.WindmareHealth, 1, any), ("WindmareFollowRange", t.WindmareFollowRange, 10, any), ("WindmareThrowSpeed", t.WindmareThrowSpeed, 0, any), ("WindmareFallThrow", t.WindmareFallThrow, .1, any),
            ("LeviathanBreachDistance", t.LeviathanBreachDistance, 0, 2000), ("LeviathanDistance", t.LeviathanDistance, 500, 20000), ("LeviathanAltitude", t.LeviathanAltitude, 200, 5000), ("LeviathanSpeed", t.LeviathanSpeed, .1, any),
            ("SkrillhopHerds", t.SkrillhopHerds, 0, 6), ("SkrillhopFlockMin", t.SkrillhopFlockMin, 1, 20), ("SkrillhopFlockMax", t.SkrillhopFlockMax, t.SkrillhopFlockMin, 20), ("SkrillhopMinutes", t.SkrillhopMinutes, 0, any), ("SkrillhopHushReach", t.SkrillhopHushReach, 0, any), ("SkrillhopStayMinutes", t.SkrillhopStayMinutes, .1, any),
            ("Glimmerwings", t.Glimmerwings, 0, 40),
            ("VorathornMost", t.VorathornMost, 1, 60), ("VorathornSpreadMin", t.VorathornSpreadMin, 2, any), ("VorathornSpreadMax", t.VorathornSpreadMax, t.VorathornSpreadMin, any),
            ("VorathornSproutRate", t.VorathornSproutRate, .01, any), ("VorathornResproutRate", t.VorathornResproutRate, .01, any), ("VorathornPullSeconds", t.VorathornPullSeconds, .2, any),
            ("RideMouse", t.RideMouse, 0, .05), ("RideCameraBack", t.RideCameraBack, 1, 60), ("RideCameraHeight", t.RideCameraHeight, -3, 10), ("RideCameraPitch", t.RideCameraPitch, -85, 75),
            ("RideHeadLift", t.RideHeadLift, 0, 3), ("RideLean", t.RideLean, 0, 40),
            ("TrapSeconds", t.TrapSeconds, .1, any),
        ];
        foreach (var (name, value, from, to) in all)
            if (!(value >= from && value <= to)) // (not a number fails too)
                return (name, $"{name} is {value:0.####}, but has to be {(to == any ? $"{from:0.####} or more" : $"from {from:0.####} to {to:0.####}")}");
        return null;
    }

    /// <summary>What to log, if the file changed.</summary>
    public static string? Refresh(string file)
    {
        try
        {
            var at = File.Exists(file) ? File.GetLastWriteTimeUtc(file) : default;
            if (at == _read)
                return null;
            _read = at;
            if (at == default)
            {
                Current = new Tuning();
                return "tuning.json is gone; back to the built-in numbers.";
            }
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
            string text = File.ReadAllText(file);
            var t = JsonSerializer.Deserialize<Tuning>(text, options) ?? new Tuning();
            // A number that can't be: that one is left out (the built-in one counts), the rest of the file is used.
            List<string>? left = null;
            for (int i = 0; i < 12 && Wrong(t) is var (name, why); i++)
            {
                var all = JsonNode.Parse(text, null, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }) as JsonObject;
                string? Key(string? called) => called == null ? null : all?.Select(p => p.Key).FirstOrDefault(k => string.Equals(k, called, StringComparison.OrdinalIgnoreCase));
                // (A most that is under its least, and only the least is in the file: then the least is the one.)
                string? key = Key(name) ?? Key(name switch { "TrichelipedPackMax" => "TrichelipedPackMin", "SkrillhopFlockMax" => "SkrillhopFlockMin", "VorathornSpreadMax" => "VorathornSpreadMin", _ => null });
                if (all == null || key == null)
                    return $"tuning.json: {why}; keeping the previous numbers (all of them).";
                all.Remove(key);
                text = all.ToJsonString();
                t = JsonSerializer.Deserialize<Tuning>(text, options) ?? new Tuning();
                (left ??= []).Add(why);
            }
            if (Wrong(t) is var (_, still))
                return $"tuning.json: {still}; keeping the previous numbers (all of them).";
            Current = t;
            if (left != null)
                return $"tuning.json: {string.Join("; ", left)}. Left out (the built-in number counts instead), the rest is used. Tuning: {t}";
            return $"Tuning: {t}";
        }
        // (ArgumentException: a name written twice, found when a number is taken out.)
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            return $"tuning.json can't be read, keeping the previous numbers: {e.Message}";
        }
    }
}
