using System.Text.Json;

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
    public double RideHeadLift { get; init; } = .45;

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

    public static volatile Tuning Current = new();
    private static DateTime _read;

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
            var t = JsonSerializer.Deserialize<Tuning>(File.ReadAllText(file), new JsonSerializerOptions { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }) ?? new Tuning();
            if (!(t.MaxAltitude > 0 && t.GoneBeyond > 100 && t.SoundVolume >= 0 && t.TrichelipedPackMin >= 0 && t.TrichelipedPackMax >= t.TrichelipedPackMin && t.TrichelipedPackMax <= 40 && t.TrichelipedBreakMinutes >= 0 && t.WindmareFallThrow > 0 && t.WindmareHerd is >= 1 and <= 150 && t.WindmareStampedeHerd is >= 1 and <= 300 && t.LeviathanBreachDistance is >= 0 and <= 2000 && t.SkrillhopHerds is >= 0 and <= 6
                  && t.Glimmerwings is >= 0 and <= 40 && t.VorathornMost is >= 1 and <= 60 && t.VorathornSpreadMin >= 2 && t.VorathornSpreadMax >= t.VorathornSpreadMin && t.SkrillhopMinutes >= 0 && t.SkrillhopStayMinutes > 0 && t.WindmareStampedeMinutes > 0 && t.RideHeadLift is >= 0 and <= 1 && t.WindmareHealth > 0 && t.WindmareThrowSpeed >= 0 && t.RideMouse is >= 0 and <= .05 && t.RideCameraBack is >= 1 and <= 60 && t.RideCameraHeight is >= -3 and <= 10 && t.RideCameraPitch is >= -85 and <= 75 && t.LeviathanDistance is >= 500 and <= 20000 && t.LeviathanAltitude is >= 200 and <= 5000 && t.LeviathanSpeed > 0 && t.TrapSeconds > 0 && t.VorathornSproutRate > 0 && t.VorathornResproutRate > 0 && t.VorathornPullSeconds > .2 && t.SkrillhopFlockMin >= 1 && t.SkrillhopFlockMax >= t.SkrillhopFlockMin && t.SkrillhopFlockMax <= 20))
                return "tuning.json holds a number that makes no sense; keeping the previous ones.";
            Current = t;
            return $"Tuning: {t}";
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            return $"tuning.json can't be read, keeping the previous numbers: {e.Message}";
        }
    }
}
