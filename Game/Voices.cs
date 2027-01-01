using System.Reflection;
using System.Runtime.InteropServices;
using FMOD;
using Keen.VRage.Library.Mathematics;
using SE2Core;

namespace SE2AnimalsOfKemik.Game;

/// <summary>
/// Plays our own sound files through the game's sound engine (FMOD), at the game's master volume. How loud and from which
/// side is worked out here from the camera. Client thread only.
/// </summary>
internal static class Voices
{
    /// <summary>What one animal or thing is saying: it goes along with it, and a lasting sound comes back when it is near again.</summary>
    private sealed class Voice
    {
        public string Name = "";
        public int Serial = -1;
        public bool Loops, Done;
        public Channel Channel;
        public bool Playing;
        public Vector3D At;
        public double Loud;
    }

    private static PropertyInfo? _instance;
    private static FieldInfo? _core, _options;
    private static nint _made;
    private static readonly Dictionary<string, Sound> Sounds = new();
    private static readonly Dictionary<int, Voice> Own = new();
    private static readonly List<(Channel Channel, Vector3D At, double Loud)> Once = new();
    private static readonly Random Chance = new();
    private static Channel _music;
    private static Sound _song;
    private static bool _failed, _hasMusic;
    private static int _playing;

    /// <summary>The game's audio (for its own jingles), if it was found.</summary>
    internal static object? Manager => _instance?.GetValue(null);

    public static void Declare(Feature f)
    {
        var manager = typeof(FMOD.System).Assembly.GetType("Keen.VRage.Audio.AudioManager");
        _instance = manager?.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy);
        f.Need("AudioManager.Instance", () => _instance != null);
        _core = f.NeedField("Keen.VRage.Audio.AudioManager", "_coreSystem");
        _options = f.NeedField("Keen.VRage.Audio.AudioManager", "_audioOptionsPart");
    }

    private static double Reach(double loud) => Math.Min(3500, 70 * loud + 20);
    private static double Volume(double loud, double d) => Math.Min(1, loud) / (1 + Math.Pow(d / (9 * Math.Max(loud, .2)), 1.6));

    private static FMOD.System? Engine(out float volume)
    {
        volume = 1;
        if (_instance!.GetValue(null) is not { } manager || _core!.GetValue(manager) is not FMOD.System system || system.handle == 0)
            return null;
        if (_options!.GetValue(manager) is { } options && Bind.ReadAs<float>(options, "MasterBusVolume") is var v and >= 0 and <= 1)
            volume = v;
        if (system.handle != _made)
        {
            // The game started its sound engine anew: what was made in the old one is gone with it.
            Sounds.Clear();
            Once.Clear();
            foreach (var o in Own.Values)
                o.Playing = false;
            _playing = 0;
            _hasMusic = false;
            _made = system.handle;
            Load(system);
        }
        return system;
    }

    private static bool Start(FMOD.System system, string name, bool loops, out Channel channel)
    {
        channel = default;
        if (_failed || _playing + Once.Count > 44 || !Sounds.TryGetValue(name, out var sound) || system.playSound(sound, default, true, out channel) != RESULT.OK)
            return false;
        channel.setMode(loops ? MODE.LOOP_NORMAL : MODE.LOOP_OFF);
        channel.setPitch((float)(.95 + Chance.NextDouble() * .1));
        if (loops && sound.getLength(out uint length, TIMEUNIT.MS) == RESULT.OK && length > 0)
            channel.setPosition((uint)Chance.Next((int)length), TIMEUNIT.MS); // a herd doesn't step as one
        return true;
    }

    /// <summary>Something that happens once, somewhere.</summary>
    public static void Play(string name, Vector3D at, double loud, Vector3D ear, Quaternion head)
    {
        if (Vector3D.Distance(at, ear) > Reach(loud) || Engine(out float master) is not { } system || !Start(system, name, false, out var channel))
            return;
        Place(channel, at, loud, ear, head, master);
        channel.setPaused(false);
        Once.Add((channel, at, loud));
    }

    /// <summary>Every frame for every animal and thing: what it says now (serial changes when it says something new).</summary>
    public static void Say(int who, string name, int serial, bool loops, Vector3D at, double loud, Vector3D ear, Quaternion head)
    {
        if (!Own.TryGetValue(who, out var v))
        {
            if (name == "")
                return;
            Own[who] = v = new Voice();
        }
        if (Engine(out float master) is not { } system)
            return;
        if (v.Serial != serial || v.Name != name)
        {
            Stop(v);
            (v.Name, v.Serial, v.Loops, v.Done) = (name, serial, loops, name == "");
        }
        (v.At, v.Loud) = (at, loud);
        bool near = Vector3D.Distance(at, ear) < Reach(loud);
        if (v.Playing)
        {
            if (!near || v.Channel.isPlaying(out bool on) != RESULT.OK || !on)
            {
                Stop(v);
                v.Done = !v.Loops;
            }
            else
                Place(v.Channel, at, loud, ear, head, master);
        }
        else if (!v.Done && near)
        {
            if (Start(system, name, loops, out v.Channel))
            {
                Place(v.Channel, at, loud, ear, head, master);
                v.Channel.setPaused(false);
                v.Playing = true;
                _playing++;
            }
            else if (!loops)
                v.Done = true;
        }
        else if (!near && !v.Loops)
            v.Done = true; // it was said out of earshot
    }

    private static void Stop(Voice v)
    {
        if (!v.Playing)
            return;
        v.Channel.stop();
        v.Playing = false;
        _playing--;
    }

    public static void Forget(int who)
    {
        if (!Own.Remove(who, out var v) || !v.Playing)
            return;
        if (Engine(out _) != null && v.Playing)
            Stop(v);
    }

    public static void Update(Vector3D ear, Quaternion head)
    {
        if (Once.Count == 0 && !_hasMusic || Engine(out float master) is null)
            return;
        for (int i = Once.Count - 1; i >= 0; i--)
        {
            var (channel, at, loud) = Once[i];
            if (channel.isPlaying(out bool on) != RESULT.OK || !on)
                Once.RemoveAt(i);
            else
                Place(channel, at, loud, ear, head, master);
        }
        if (_hasMusic)
        {
            if (_music.isPlaying(out bool on) != RESULT.OK || !on)
                EndMusic();
            else
                _music.setVolume(master * (float)Math.Min(1, Tuning.Current.MusicVolume));
        }
    }

    private static void Place(Channel channel, Vector3D at, double loud, Vector3D ear, Quaternion head, float master)
    {
        var way = at - ear;
        double d = way.Length(), volume = Volume(loud, d);
        var right = Vector3.Transform(Vector3.Right, head);
        double side = d < .5 ? 0 : Vector3D.Dot(way / d, (Vector3D)right) * Math.Min(1, d / 3);
        channel.setVolume((float)Math.Min(volume * master * Tuning.Current.SoundVolume, 1.5));
        channel.setPan((float)(side * .85));
        channel.setLowPassGain((float)Math.Clamp(1.15 - d / (260 * Math.Max(1, loud / 3)), .25, 1)); // far away sounds dull
    }

    /// <summary>A song from Content\Kemik\Sounds (music_*.mp3), once. Another one ends the one that plays.</summary>
    public static bool Music(string name)
    {
        if (Engine(out float master) is not { } system)
            return false;
        EndMusic();
        var file = Path.Combine(Content.Folder, "Sounds", name + ".mp3");
        if (!File.Exists(file) || system.createSound(file, MODE.CREATESTREAM | MODE._2D | MODE.LOOP_OFF, out _song) != RESULT.OK)
        {
            Log.Write($"Music '{name}' can't be played.");
            return false;
        }
        if (system.playSound(_song, default, true, out _music) != RESULT.OK)
        {
            _song.release();
            return false;
        }
        _music.setVolume(master * (float)Math.Min(1, Tuning.Current.MusicVolume));
        _music.setPaused(false);
        _hasMusic = true;
        Log.Write($"Music: {name}.");
        return true;
    }

    public static bool MusicPlays => _hasMusic;

    public static void EndMusic()
    {
        if (!_hasMusic)
            return;
        _hasMusic = false;
        _music.stop();
        _song.release();
    }

    private static void Load(FMOD.System system)
    {
        var folder = Path.Combine(Content.Folder, "Sounds");
        if (!Directory.Exists(folder))
        {
            _failed = true;
            Log.Write("No sounds: Content\\Kemik\\Sounds is missing.");
            return;
        }
        RESULT last = RESULT.OK;
        // Recordings, as .wav or .mp3 (the songs, music_*.mp3, are played from their files instead).
        foreach (var file in Directory.GetFiles(folder).Where(f => f.EndsWith(".wav", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) && !Path.GetFileName(f).StartsWith("music_", StringComparison.OrdinalIgnoreCase))
                     // of two with one name the .mp3 is the one that counts (a build folder may still hold the .wav it replaced)
                     .OrderBy(f => f.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase)))
        {
            var data = File.ReadAllBytes(file);
            var info = new CREATESOUNDEXINFO { cbsize = Marshal.SizeOf<CREATESOUNDEXINFO>(), length = (uint)data.Length };
            var result = system.createSound(data, MODE.OPENMEMORY | MODE.CREATESAMPLE | MODE._2D | MODE.LOOP_OFF, ref info, out var sound);
            if (result == RESULT.OK)
            {
                if (Sounds.Remove(Path.GetFileNameWithoutExtension(file), out var old))
                    old.release();
                Sounds[Path.GetFileNameWithoutExtension(file)] = sound;
            }
            else
                last = result;
        }
        _failed = Sounds.Count == 0;
        Log.Write($"{Sounds.Count} sounds loaded{(last == RESULT.OK ? "" : $", some failed: {last}")}.");
    }

    public static void Quiet()
    {
        if (_instance != null && Engine(out _) != null)
        {
            foreach (var p in Once)
                p.Channel.stop();
            foreach (var v in Own.Values)
                Stop(v);
            EndMusic();
        }
        Once.Clear();
        Own.Clear();
        _playing = 0;
    }

    /// <summary>The game is about to quit.</summary>
    public static void Exit()
    {
        Quiet();
        if (_instance != null && Engine(out _) != null)
            foreach (var s in Sounds.Values)
                s.release();
        Sounds.Clear();
        _failed = true;
    }
}
