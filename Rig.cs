using System.Text;
using Keen.VRage.Library.Mathematics;

namespace SE2AnimalsOfKemik;

/// <summary>
/// A model's bones and movements, as written by Art\kemik.py: for every frame each bone's place, turn and size in the
/// model's own space (x right, y up, -z forward). Bones have no parents here; each frame holds them whole.
/// </summary>
public sealed class Rig
{
    public sealed class Clip
    {
        public required string Name;
        public int Frames;
        public bool Loops;
        public float Fps;
        /// <summary>How far the first bone goes from the first frame to the last (a leap).</summary>
        public Vector3 Travel;
        /// <summary>Frames x bones x 10: place 3, turn 4, size 3.</summary>
        public required float[] Data;
        public float Seconds => Math.Max(Frames - 1, 1) / Fps;
    }

    public required string[] Bones { get; init; }
    public required Vector3[] Heads { get; init; }
    public Dictionary<string, Clip> Clips { get; } = new();

    public static Rig Read(string file)
    {
        using var f = new BinaryReader(File.OpenRead(file));
        if (Encoding.ASCII.GetString(f.ReadBytes(4)) != "KAN2")
            throw new InvalidDataException($"{Path.GetFileName(file)} is not a movement file.");
        int bones = f.ReadInt32(), clips = f.ReadInt32();
        if (bones is < 1 or > 255 || clips is < 1 or > 100)
            throw new InvalidDataException($"{Path.GetFileName(file)} is damaged.");
        string Text() => Encoding.UTF8.GetString(f.ReadBytes(f.ReadInt32()));
        var rig = new Rig { Bones = new string[bones], Heads = new Vector3[bones] };
        for (int i = 0; i < bones; i++)
        {
            rig.Bones[i] = Text();
            rig.Heads[i] = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
        }
        for (int c = 0; c < clips; c++)
        {
            var name = Text();
            int frames = f.ReadInt32();
            bool loops = f.ReadInt32() != 0;
            float fps = f.ReadSingle();
            f.ReadSingle();
            var travel = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
            var data = new float[frames * bones * 10];
            var bytes = f.ReadBytes(data.Length * 4);
            Buffer.BlockCopy(bytes, 0, data, 0, bytes.Length);
            rig.Clips[name] = new Clip { Name = name, Frames = frames, Loops = loops, Fps = fps, Travel = travel, Data = data };
        }
        return rig;
    }

    public int Bone(string name) => Array.IndexOf(Bones, name);

    /// <summary>The clip, or the pose the model rests in.</summary>
    public Clip Get(string name) => Clips.TryGetValue(name, out var c) ? c : Clips["rest"];

    /// <summary>The pose at a time in seconds, mixed into the one already there (weight 1 replaces it). out: bones x 10.
    /// stretch: how much further (or less far) than recorded a leap goes.</summary>
    public void Sample(Clip clip, float seconds, float weight, float[] pose, float stretch = 1)
    {
        float at = seconds * clip.Fps;
        int last = clip.Frames - 1;
        if (last < 1)
            at = 0;
        else if (clip.Loops)
            at = (at % last + last) % last;
        else
            at = Math.Clamp(at, 0, last);
        int a = (int)at, b = Math.Min(a + 1, last), n = Bones.Length;
        float k = at - a;
        var d = clip.Data;
        float dx = 0, dz = 0;
        if (stretch != 1)
        {
            // The first bone carries the whole body along: what it has gone so far is made longer or shorter for all.
            float x = d[a * n * 10] + (d[b * n * 10] - d[a * n * 10]) * k - d[0], z = d[a * n * 10 + 2] + (d[b * n * 10 + 2] - d[a * n * 10 + 2]) * k - d[2];
            (dx, dz) = (x * (stretch - 1), z * (stretch - 1));
        }
        Span<float> v = stackalloc float[10];
        for (int i = 0; i < n; i++)
        {
            int p = (a * n + i) * 10, q = (b * n + i) * 10, o = i * 10;
            // turns: the short way round
            float dot = d[p + 3] * d[q + 3] + d[p + 4] * d[q + 4] + d[p + 5] * d[q + 5] + d[p + 6] * d[q + 6], s = dot < 0 ? -k : k, r = 1 - k;
            for (int j = 0; j < 10; j++)
                v[j] = j is >= 3 and <= 6 ? d[p + j] * r + d[q + j] * s : d[p + j] + (d[q + j] - d[p + j]) * k;
            v[0] += dx;
            v[2] += dz;
            if (weight >= 1)
                v.CopyTo(pose.AsSpan(o, 10));
            else
            {
                float w = weight, u = 1 - w;
                float side = pose[o + 3] * v[3] + pose[o + 4] * v[4] + pose[o + 5] * v[5] + pose[o + 6] * v[6] < 0 ? -1 : 1;
                for (int j = 0; j < 10; j++)
                    pose[o + j] = j is >= 3 and <= 6 ? pose[o + j] * u + v[j] * w * side : pose[o + j] * u + v[j] * w;
            }
        }
    }

    /// <summary>A bone of a pose as a matrix (size, then turn, then place).</summary>
    public static Matrix Whole(float[] pose, int bone)
    {
        int o = bone * 10;
        var q = new Quaternion(pose[o + 3], pose[o + 4], pose[o + 5], pose[o + 6]);
        float l = q.Length();
        q = l < 1e-6f ? new Quaternion(0, 0, 0, 1) : new Quaternion(q.X / l, q.Y / l, q.Z / l, q.W / l);
        var m = Matrix.CreateScale(pose[o + 7], pose[o + 8], pose[o + 9]) * Matrix.CreateFromQuaternion(q);
        m.Translation = new Vector3(pose[o], pose[o + 1], pose[o + 2]);
        return m;
    }

    public static Vector3 Turn(Quaternion q, Vector3 v)
    {
        var u = new Vector3(q.X, q.Y, q.Z);
        var t = Vector3.Cross(u, v) * 2;
        return v + t * q.W + Vector3.Cross(u, t);
    }

    /// <summary>Forward is -z, up is y.</summary>
    public static Quaternion Facing(Vector3 forward, Vector3 up)
    {
        var x = Vector3.Cross(forward, up);
        if (x.Length() < 1e-3f)
            x = Vector3.Cross(MathF.Abs(up.X) < .9f ? Vector3.Right : Vector3.Up, up);
        x = Vector3.Normalize(x);
        var y = Vector3.Normalize(up);
        var z = Vector3.Cross(x, y);
        float t = x.X + y.Y + z.Z;
        Quaternion q;
        if (t > 0)
        {
            float s = MathF.Sqrt(t + 1) * 2;
            q = new Quaternion((y.Z - z.Y) / s, (z.X - x.Z) / s, (x.Y - y.X) / s, s / 4);
        }
        else if (x.X > y.Y && x.X > z.Z)
        {
            float s = MathF.Sqrt(1 + x.X - y.Y - z.Z) * 2;
            q = new Quaternion(s / 4, (y.X + x.Y) / s, (z.X + x.Z) / s, (y.Z - z.Y) / s);
        }
        else if (y.Y > z.Z)
        {
            float s = MathF.Sqrt(1 + y.Y - x.X - z.Z) * 2;
            q = new Quaternion((y.X + x.Y) / s, s / 4, (z.Y + y.Z) / s, (z.X - x.Z) / s);
        }
        else
        {
            float s = MathF.Sqrt(1 + z.Z - x.X - y.Y) * 2;
            q = new Quaternion((z.X + x.Z) / s, (z.Y + y.Z) / s, s / 4, (x.Y - y.X) / s);
        }
        return Quaternion.Normalize(q);
    }
}
