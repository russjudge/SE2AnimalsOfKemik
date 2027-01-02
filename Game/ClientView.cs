using System.Diagnostics;
using Keen.VRage.Library.Utils;
using Keen.VRage.Library.Definitions;
using Keen.Game2.Client.GameSystems.PlayerControl;
using Keen.Game2.Simulation.WorldObjects.Characters;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.Library.Filesystem;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Library.Memory;
using Keen.VRage.Render.Contracts;
using Keen.VRage.Render.Data;
using Keen.VRage.Render.EngineComponents;
using SE2Core;

namespace SE2AnimalsOfKemik.Game;

/// <summary>Draws and moves what the server's animals and things do, and lets them be heard. Client thread only.</summary>
internal static class ClientView
{
    private sealed class Look
    {
        public required Rig Rig;
        public required string Model;
        public RootEntity Root;
        public ModelEntity Body, Saddle;
        /// <summary>The game's highlight on the saddle, while the player aims at it.</summary>
        public IDisposable? Glow;
        /// <summary>How much higher it carries its head now (the mount, seen by its rider).</summary>
        public float Lift;
        public Vector3D At, Last, Velocity;
        public Vector3 Up, Facing;
        public Rig.Clip? Now, Before;
        public float Time, TimeBefore, Mix = 1, Stretch = 1, StretchBefore = 1;
        public int Serial = -1;
        public bool Seen;
        /// <summary>Dead and down: how far what stuck up has sunk (0 to 1).</summary>
        public float Sag;
        public float[] Pose = [];
    }

    private static readonly Dictionary<int, Look> Looks = new();
    private static readonly Dictionary<string, Rig> Rigs = new();
    private static readonly Stopwatch Clock = Stopwatch.StartNew();
    private static Session? _client;
    private static ClientPlayersSessionComponent? _players;
    private static double _last, _last0, _since, _slowest, _step;
    private static int _frames;
    private static bool _exiting, _said;
    private static int _errors;
    /// <summary>Set by the keys: how the rider steers.</summary>
    public static volatile float Forward, Turn;
    /// <summary>How far the mouse has gone sideways while riding, in radians of turning. Written by the keys' thread only.</summary>
    public static volatile float Swing;
    /// <summary>The rider only looks about: the mount doesn't follow the view.</summary>
    public static volatile bool FreeLook;

    public static void Tick(Session client)
    {
        if (_exiting || _errors >= 10)
            return;
        try
        {
            if (!Board.Notes.IsEmpty)
                Notes.Show(client);
            if (!Board.Sheets.IsEmpty)
                Hooks.Desk.Run(() => Sheets.Show(client));
            Hooks.SideContracts.Run(SideTab.Tick);
            Board.DeskTab = Hooks.SideContracts.On && !SideTab.Broken;
            if (!ReferenceEquals(client, _client))
            {
                Leave();
                _client = client;
                _players = client.SessionComponents.Components.OfType<ClientPlayersSessionComponent>().FirstOrDefault();
            }
            double now = Clock.Elapsed.TotalSeconds;
            float dt = (float)Math.Clamp(now - _last, 0, .1);
            (_last, _step) = (now, dt);
            Hooks.Camera.Run(RideCamera.Tick);
            var camera = See();
            // (No prompt while the player has no body to look from: on the death screen the aim is a stale one.)
            Prompt.Show(client, Hooks.Hands.On && !Board.Riding && Board.Player != null ? Aimed() ?? (Board.Offer ? "accept" : null) : null);
            if (Hooks.Marker.On)
                Marks.Tick(client, now);
            if (!_pinned && Content.Ready && Content.Pads)
                Pin();
            Draw(dt, camera, now);
            // How the game keeps up with what is drawn: the answer to "how big can a herd be".
            (_frames, _slowest) = (_frames + 1, Math.Max(_slowest, now - _last0));
            _last0 = now;
            if (now - _since > 30)
            {
                if (Looks.Count > 0 && _frames > 1)
                    Log.Write($"{Looks.Count} models drawn ({string.Join(", ", Looks.Values.GroupBy(l => l.Model).Select(g => $"{g.Count()} {g.Key}"))}): {_frames / (now - _since):0} frames a second, slowest frame {_slowest * 1000:0} ms.");
                (_since, _frames, _slowest) = (now, 0, 0);
            }
            if (camera is not { } c)
                return;
            while (Board.Events.TryDequeue(out var e))
                Hooks.Sounds.Run(() => Voices.Play(e.Sound, e.At, e.Loud, c.Position, c.Orientation));
            Hooks.Sounds.Run(() => Voices.Update(c.Position, c.Orientation));
        }
        catch (Exception e)
        {
            Log.Write($"Drawing the animals failed: {e}");
            if (++_errors == 10)
            {
                Leave();
                Log.Write("Too many errors: animals are no longer drawn.");
            }
        }
    }

    /// <summary>Tells the server's side where the player is and looks, and returns the camera.</summary>
    private static WorldTransform? See()
    {
        var player = _players?.LocalPlayerController;
        var body = player?.GetTopObservableEntity();
        var eye = player?.CameraSystem?.RenderCameraEntity;
        if (body?.CompositionData == null || eye?.CompositionData == null)
        {
            Board.Player = null;
            return null;
        }
        if (Board.Unhand)
        {
            // Something is carried before the player from now on: what is in their hands is put away.
            Board.Unhand = false;
            Hooks.Items.Run(() => Gear.Unhand(body));
        }
        var camera = eye.Data.GetWorldTransform();
        Board.Player = new PlayerView(body.Data.GetWorldTransform().Position, camera.Position, Vector3.Transform(Vector3.Forward, camera.Orientation), body.TryGet<CharacterComponent>() != null, Forward, Turn, !FreeLook, Swing);
        return camera;
    }

    private static readonly IReadOnlyList<Shown> Nothing = Array.Empty<Shown>();
    /// <summary>What the prompt by the crosshair is for. (Not the Windmare's "stay" while the game's own prompt is on its saddle.)</summary>
    private static string? Aimed() => Board.Aimed is { } a && !(a.What is "stay" or "follow" && Glow.Hovered != 0) ? a.What : null;

    private static bool _pinned;
    private static Keen.VRage.Render.Contracts.ResourcePin _pin;

    /// <summary>The pictures of the station's screen are asked for whole. (A picture nothing asks for is kept at its
    /// smallest, blurred to a blob - the game asks for its own screen pictures in the same way.)</summary>
    private static void Pin()
    {
        _pinned = true;
        try
        {
            var handles = Content.Pictures.Select(g => (ResourceHandle<Keen.VRage.Core.Render.TextureAsset>)new ResourceHandle(in g)).ToArray();
            if (handles.Length == 0)
                return;
            _pin = RenderEngineComponent.Instance.RenderContracts.CreateTextureResourcePin(handles.ToBuffer(), Keen.VRage.Render.Contracts.ResourcePinType.IgnoreQuality,
                Keen.VRage.Render.Contracts.TextureResourcePinDimension.Texture2D, "KemikScreenPictures");
            Log.Write($"{handles.Length} pictures for the station's screen are kept whole.");
        }
        catch (Exception e)
        {
            Log.Write($"The screen's pictures can't be kept whole ({e.GetType().Name}: {e.Message}): they may be blurred.");
        }
    }

    private static void Draw(float dt, WorldTransform? camera, double now)
    {
        var animals = Board.Things;
        // The relays' lights are the client's own: they stand where the client's blocks are.
        var lights = Nothing;
        if (Content.Ready && Hooks.RelayLive.On)
            Hooks.RelayLive.Run(() => lights = Relays.Lights(now));
        // And what the contract shows stands where it is put, as they do.
        if (Board.Props is { Count: > 0 } props)
            lights = lights.Count == 0 ? props : [.. lights, .. props];
        if (!Content.Ready || animals.Count == 0 && lights.Count == 0 && Looks.Count == 0)
            return;
        int count = animals.Count + lights.Count;
        foreach (var l in Looks.Values)
            l.Seen = false;
        _eye = camera?.Position;
        int made = 0;
        for (int i = 0; i < count; i++)
        {
            var s = i < animals.Count ? animals[i] : lights[i - animals.Count];
            if (!Looks.TryGetValue(s.Id, out var l))
            {
                if (made++ >= 3)
                    continue; // a herd appears over a few frames
                l = Make(s);
                Looks[s.Id] = l;
            }
            l.Seen = true;
            if (i >= animals.Count)
                (l.At, l.Up, l.Facing) = (s.At, s.Up, s.Facing);   // (a block is where it is: nothing to smooth)
            else
                Follow(l, s, dt);
            Animate(l, s, dt);
            Show(l, s);
            if (camera is { } c)
            {
                var (id, sound, serial, loops, at, loud) = (s.Id, s.Sound, s.Serial, l.Now!.Loops || s.Rate == 0, l.At, s.Loud);
                Hooks.Sounds.Run(() => Voices.Say(id, sound, serial, loops, at, loud, c.Position, c.Orientation));
            }
        }
        List<int>? gone = null;
        foreach (var (id, l) in Looks)
            if (!l.Seen)
                (gone ??= new()).Add(id);
        if (gone != null)
            foreach (int id in gone)
            {
                Remove(Looks[id]);
                Looks.Remove(id);
                Hooks.Sounds.Run(() => Voices.Forget(id));
            }
    }

    /// <summary>(The relay's lights move as the whole relay does: the one file.)</summary>
    private static Rig RigOf(string model) => Rigs.TryGetValue(model, out var r) ? r : Rigs[model] = Rig.Read(Path.Combine(Content.Folder, (model == "RelayLights" ? "Relay" : model == "DeskLights" ? "Desk" : model) + ".anim"));

    private static ModelEntity Model(string name, RootEntity root)
    {
        Guid model = Content.Model(name);
        return RenderEngineComponent.Instance.RenderContracts.CreateModelEntity("Kemik " + name, new ResourceHandle(in model), RelativeTransform.Identity, root, RenderFlags.Visible);
    }

    private static Look Make(in Shown s)
    {
        var rig = RigOf(s.Model);
        var l = new Look { Rig = rig, Model = s.Model, At = s.At, Last = s.At, Up = s.Up, Facing = s.Facing, Pose = new float[rig.Bones.Length * 10] };
        var pose = new WorldTransform(s.At, Rig.Facing(s.Facing, s.Up));
        l.Root = RenderEngineComponent.Instance.RenderContracts.CreateRootEntity("Kemik " + s.Model, in pose);
        l.Body = Model(s.Model, l.Root);
        if (!_said)
        {
            _said = true;
            Log.Write($"First model drawn: {s.Model}, {rig.Bones.Length} bones.");
        }
        return l;
    }

    /// <summary>The server ticks at its own pace; between its reports the animal keeps moving as it did.</summary>
    private static void Follow(Look l, in Shown s, float dt)
    {
        if (dt <= 0)
            return;
        bool jump = s.Snap && s.Serial != l.Serial;
        var velocity = (s.At - l.Last) / dt;
        l.Last = s.At;
        if (jump)
        {
            (l.At, l.Velocity, l.Up, l.Facing) = (s.At, new Vector3D(0, 0, 0), s.Up, s.Facing);
            return;
        }
        if (velocity.Length() < 120)
            l.Velocity += (velocity - l.Velocity) * Math.Min(1, dt * 8);
        l.At += l.Velocity * dt;
        var off = s.At - l.At;
        l.At = off.Length() > 12 ? s.At : l.At + off * (1 - Math.Exp(-14 * dt));
        float k = 1 - MathF.Exp(-10 * dt);
        l.Up = Vector3.Normalize(l.Up + (s.Up - l.Up) * k);
        var facing = l.Facing + (s.Facing - l.Facing) * k;
        l.Facing = facing.Length() < .05f ? s.Facing : Vector3.Normalize(facing);
    }

    private static void Animate(Look l, in Shown s, float dt)
    {
        var rig = l.Rig;
        var clip = rig.Get(s.Clip);
        if (s.Serial != l.Serial || !ReferenceEquals(clip, l.Now))
        {
            bool blend = l.Now != null && !s.Snap;
            if (blend)
                (l.Before, l.TimeBefore, l.StretchBefore, l.Mix) = (l.Now, l.Time, l.Stretch, 0);
            else
                (l.Before, l.Mix) = (null, 1);
            (l.Now, l.Time, l.Serial, l.Stretch) = (clip, s.Age, s.Serial, s.Stretch);
        }
        else
        {
            l.Time += dt * s.Rate;
            // The server's clock is the one that counts.
            float off = s.Age - l.Time;
            l.Time = MathF.Abs(off) > .3f ? s.Age : l.Time + off * Math.Min(1, dt * 4);
        }
        l.Mix = Math.Min(1, l.Mix + dt / .2f);
        if (l.Mix < 1 && l.Before != null)
        {
            float ease = l.Mix * l.Mix * (3 - 2 * l.Mix);
            rig.Sample(l.Before, l.TimeBefore, 1, l.Pose, l.StretchBefore);
            rig.Sample(clip, l.Time, ease, l.Pose, l.Stretch);
        }
        else
            rig.Sample(clip, l.Time, 1, l.Pose, l.Stretch);
    }

    private static void Show(Look l, in Shown s)
    {
        var pose = new WorldTransform(l.At, Rig.Facing(l.Facing, l.Up));
        l.Root.UpdateTransform(in pose);
        int n = l.Rig.Bones.Length;
        // The renderer takes the buffer over and gives it back to the pool itself.
        var bones = Keen.VRage.Library.Memory.Buffer.CreateCleared<Matrix>(n, Allocator.Pool);
        if (l.Model == "Windmare" && MathF.Abs(s.Bend) > .02f)
            Bend(l, s.Bend);
        if (l.Model == "Windmare")
            Carriage(l);
        if (l.Model == "Vorathorn" && MathF.Abs(l.Stretch - 1) > .01f && l.Now?.Name is "attack_extend" or "miss_retract")
            Reach(l);
        if (s.Fall != 0)
            Fell(l, s.Fall);
        else
            l.Sag = 0;
        // The Leviathan's clips were recorded for level flight: they pitch all of it (86 degrees nose down with the wings
        // folded). Here it goes where its path points, so that pitch is taken out again.
        int attitude = l.Model == "Leviathan" ? l.Rig.Bone("Flight Attitude") : -1;
        if (attitude >= 0)
        {
            var level = Matrix.Invert(Rig.Whole(l.Pose, attitude)); // it sits in the model's middle and only turns
            level.Translation = Vector3.Zero;
            for (int i = 0; i < n; i++)
                bones[i] = Rig.Whole(l.Pose, i) * level;
        }
        else
            for (int i = 0; i < n; i++)
                bones[i] = Rig.Whole(l.Pose, i);
        l.Body.SetBoneTransformations(bones);
        if (s.Saddled != l.Saddle.IsValid)
        {
            if (s.Saddled && Content.Has("Saddle"))
                l.Saddle = Model("Saddle", l.Root);
            else if (l.Saddle.IsValid)
            {
                Unlit(l);
                l.Saddle.Dispose();
                l.Saddle = default;
            }
        }
        // A trap or a containment the player aims at and may use lights up whole, as the game lights up what can be
        // used - and so does a Windmare, for a player with a saddle in the hands; a Windmare's saddle does when the
        // game lights up its seat.
        bool aimed = Hooks.Hands.On && Board.Aimed?.Id == s.Id && l.Body.IsValid;
        bool lit = aimed || l.Saddle.IsValid && Glow.Hovered == s.Id && Hooks.Saddle.On;
        if (lit && l.Glow == null)
        {
            l.Glow = RenderEngineComponent.Instance.RenderContracts.GetMeshEffectSystem().CreateHighlight(aimed ? l.Body : l.Saddle, new HighlightProperties(Glow.Color, Glow.Strobe));
            if (aimed && !_aimSaid)
            {
                _aimSaid = true;
                Log.Write($"A {s.Model.ToLowerInvariant()} lights up when you aim at it.");
            }
        }
        else if (!lit)
            Unlit(l);
        if (!l.Saddle.IsValid)
            return;
        // The saddle sits where the model's own seat is, and goes along with the back.
        var saddle = RigOf("Saddle");
        int socket = l.Rig.Bone("RiderSocket");
        var carried = socket < 0 ? Matrix.Identity : Matrix.CreateTranslation(-l.Rig.Heads[socket]) * Rig.Whole(l.Pose, socket);
        var parts = Keen.VRage.Library.Memory.Buffer.CreateCleared<Matrix>(saddle.Bones.Length, Allocator.Pool);
        for (int i = 0; i < saddle.Bones.Length; i++)
            parts[i] = Matrix.CreateTranslation(saddle.Heads[i]) * carried;
        l.Saddle.SetBoneTransformations(parts);
    }

    private static readonly string[] NeckBones = ["Neck.01", "Neck.02", "Neck.03", "Neck.04", "Head", "Jaw"], TailBones = ["Tail.01", "Tail.02", "Tail.03", "Tail.04", "Tail.05", "Tail.06", "Tail.07", "Tail.08"];

    /// <summary>Turning, it looks into the turn and its tail swings out: no such movement was recorded, so the neck and the
    /// tail are bent here, each bone a little more than the one before.</summary>
    /// <summary>Where the camera is, this frame.</summary>
    private static Vector3D? _eye;
    private static bool _aimSaid;
    private static bool _sightSaid;
    private static float _sightFor;

    /// <summary>Seen through the rider's own eyes, the mount's head is under the view: the rider sits above it and the
    /// game's view is not as tall as a person's. So the mount then carries its neck steeper and its head higher.</summary>
    private static void Carriage(Look l)
    {
        float want = 0;
        // (The rider's own mount, and the camera in their head: not the view from behind.)
        bool own = Board.Riding && Board.Seat is { } seat && _eye is { } eye && Vector3D.DistanceSquared(seat.Item1, l.At) < 4 && Vector3D.DistanceSquared(seat.Item1, eye) < 9;
        if (own)
            want = (float)Tuning.Current.RideHeadLift;
        l.Lift += (want - l.Lift) * Math.Min(1, (float)(_step * 4));
        if (!Board.Riding)
            (_sightSaid, _sightFor) = (false, 0);
        else if (own)
            _sightFor += (float)_step;
        int first = l.Rig.Bone("Neck.01"), head = l.Rig.Bone("Head");
        if (first < 0 || head < 0)
            return;
        // Once a ride, in numbers: where the eyes are, and how far under their level the mount's head is.
        // (Two seconds in: seated, leaning, the head where it will be.)
        if (own && !_sightSaid && _sightFor > 2 && MathF.Abs(want - l.Lift) < .01f)
        {
            _sightSaid = true;
            var d = _eye!.Value - l.At;
            double high = Vector3D.Dot(d, (Vector3D)l.Up), ahead = Vector3D.Dot(d, (Vector3D)l.Facing);
            double headHigh = l.Pose[head * 10 + 1] + l.Lift, headAhead = -l.Pose[head * 10 + 2];
            double under = Math.Atan2(high - headHigh, Math.Max(.05, headAhead - ahead)) * 180 / Math.PI;
            Log.Write($"Through the rider's eyes: they are {high:0.00} m up and {ahead:0.00} m ahead of the Windmare's feet; its head ({headHigh:0.00} m up, {headAhead:0.00} m ahead, carried {l.Lift:0.00} m higher) is {under:0} degrees under their level, and the rider leans {Tuning.Current.RideLean:0.#} degrees forward (tuning.json: RideLean, RideHeadLift).");
        }
        if (l.Lift < .005f)
            return;
        // The further along the neck, the more: the head by all of it.
        float from = l.Pose[first * 10 + 2], length = Math.Max(.3f, from - l.Pose[head * 10 + 2]);
        foreach (var name in NeckBones)
            if (l.Rig.Bone(name) is var b and >= 0)
                l.Pose[b * 10 + 1] += l.Lift * Math.Clamp((from - l.Pose[b * 10 + 2]) / length, 0, 1.15f);
    }

    private static void Bend(Look l, float turn)
    {
        float angle = Math.Clamp(turn * .35f, -.6f, .6f);
        Curl(l, NeckBones, angle, 4);
        Curl(l, TailBones, -angle * 1.3f, 8);
    }

    /// <summary>The vine is as long as its prey is far: every piece of it that much further out from where it starts.</summary>
    private static void Reach(Look l)
    {
        var rig = l.Rig;
        int root = rig.Bone("Vine_Base");
        if (root < 0)
            return;
        float from = l.Pose[root * 10 + 2];
        for (int i = 0; i < rig.Bones.Length; i++)
            if (rig.Bones[i].StartsWith("Vine_", StringComparison.Ordinal))
                l.Pose[i * 10 + 2] = from + (l.Pose[i * 10 + 2] - from) * l.Stretch;
    }

    /// <summary>Dead: all of it turns over onto its side about the line it stood on, and once it is down what still sticks
    /// up sinks to the ground, so that it lies limp instead of stiff. (Called once a frame.)</summary>
    private static void Fell(Look l, float fall)
    {
        // Half as wide as its body is: that much above the ground its middle lies.
        float half = l.Model switch { "Windmare" => .55f, "Skrillhop" => .5f, _ => .12f };
        float down = MathF.Abs(fall) > 1.45f ? 1 : 0;
        l.Sag += (down - l.Sag) * Math.Min(1, (float)(_step * 2.5));
        float lift = half * MathF.Abs(MathF.Sin(fall)) + (l.Model == "Glimmerwing" ? .07f * (1 - MathF.Cos(fall)) : 0), top = half * 1.3f;
        var turn = new Quaternion(0, 0, MathF.Sin(fall / 2), MathF.Cos(fall / 2));
        for (int o = 0; o < l.Pose.Length; o += 10)
        {
            var at = Rig.Turn(turn, new Vector3(l.Pose[o], l.Pose[o + 1], l.Pose[o + 2]));
            at.Y += lift;
            if (at.Y > top)
                at.Y = top + (at.Y - top) * (1 - .85f * l.Sag);
            var q = turn * new Quaternion(l.Pose[o + 3], l.Pose[o + 4], l.Pose[o + 5], l.Pose[o + 6]);
            (l.Pose[o], l.Pose[o + 1], l.Pose[o + 2], l.Pose[o + 3], l.Pose[o + 4], l.Pose[o + 5], l.Pose[o + 6]) = (at.X, at.Y, at.Z, q.X, q.Y, q.Z, q.W);
        }
    }

    private static void Curl(Look l, string[] chain, float angle, int steps)
    {
        int first = l.Rig.Bone(chain[0]);
        if (first < 0)
            return;
        var pivot = new Vector3(l.Pose[first * 10], l.Pose[first * 10 + 1], l.Pose[first * 10 + 2]);
        for (int k = 0; k < chain.Length; k++)
        {
            int b = l.Rig.Bone(chain[k]);
            if (b < 0)
                continue;
            float a = angle * Math.Min(k + 1, steps) / steps;
            var turn = new Quaternion(0, MathF.Sin(a / 2), 0, MathF.Cos(a / 2));
            int o = b * 10;
            var at = pivot + Rig.Turn(turn, new Vector3(l.Pose[o], l.Pose[o + 1], l.Pose[o + 2]) - pivot);
            var q = turn * new Quaternion(l.Pose[o + 3], l.Pose[o + 4], l.Pose[o + 5], l.Pose[o + 6]);
            (l.Pose[o], l.Pose[o + 1], l.Pose[o + 2], l.Pose[o + 3], l.Pose[o + 4], l.Pose[o + 5], l.Pose[o + 6]) = (at.X, at.Y, at.Z, q.X, q.Y, q.Z, q.W);
        }
    }

    private static void Unlit(Look l)
    {
        l.Glow?.Dispose();
        l.Glow = null;
    }

    private static void Remove(Look l)
    {
        Unlit(l);
        if (l.Saddle.IsValid)
            l.Saddle.Dispose();
        if (l.Body.IsValid)
            l.Body.Dispose();
        if (l.Root.IsValid)
            l.Root.Dispose();
    }

    public static void Leave()
    {
        foreach (var l in Looks.Values)
            Remove(l);
        Looks.Clear();
        Prompt.Clear();
        Sheets.Clear();
        SideTab.Clear();
        Marks.Clear();
        if (_pinned)
        {
            try { _pin.Dispose(); } catch (Exception) { }
            (_pinned, _pin) = (false, default);
        }
        Hooks.Sounds.Run(Voices.Quiet);
        _client = null;
        _players = null;
        Board.Player = null;
        RideCamera.Leave();
        Glow.Hovered = 0;
    }

    /// <summary>The game is about to quit: the renderer still listens now, soon it doesn't. Nothing is made after this.</summary>
    public static void Exit()
    {
        _exiting = true;
        Leave();
        Hooks.Sounds.Run(Voices.Exit);
    }
}
