using System.Reflection;
using Keen.Game2.Simulation.GameSystems.EntityConfigurators;
using Keen.Game2.Simulation.WorldObjects.CubeBlocks;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.Core.Game.Extensions;
using Keen.VRage.DCS.Definitions;
using Keen.VRage.Library.Mathematics;
using SE2Core;

namespace SE2AnimalsOfKemik.Game;

/// <summary>
/// The Synapsis Inhibitor Relay, a block the player builds (Art\blockdefs.py; decorative). The game draws its cabinet
/// and lets it be built. Here it is made free to build in survival, and what moves of it - its lights and its screen,
/// a model of their own (Art\blocks.ps1) - is drawn over every relay of the client's world that is built far enough to
/// work: with power the lights chase and it hums, without they are off but for the standby light.
/// </summary>
internal static class Relays
{
    private sealed class Light
    {
        public int Id, Serial;
        /// <summary>Not a relay: the Side Contracts terminal, whose lights blink whether it has power or not.</summary>
        public bool Desk;
        public bool On;
        public double Since;
    }

    private static readonly object Gate = new();
    private static readonly Dictionary<PowerableBlockComponent, Light> OnClient = new();
    private static volatile KeyValuePair<PowerableBlockComponent, Light>[] _client = [];
    private static readonly List<Shown> Drawn = new();
    private static FieldInfo? _side;
    private static int _next = 2_000_000;   // their numbers as they are drawn and heard: clear of the animals' and the things'
    private static bool _said, _saidOn, _saidDesk;

    /// <summary>Where the model stands in the block: the middle of the floor of its box (Art\blocks.ps1).</summary>
    private static readonly Vector3D Foot = new(.125, -.875, .125);

    public static void Declare(Feature f)
    {
        _side = f.NeedField(typeof(PowerableBlockComponent), "_serverInfoProvider");
        f.Postfix(typeof(PowerableBlockComponent), "OnAddedToScene", typeof(Relays), nameof(Added));
        f.Prefix(typeof(PowerableBlockComponent), "OnBeforeRemovedFromScene", typeof(Relays), nameof(Removed));
    }

    /// <summary>(A feature of its own: the block stays free to build should drawing its lights stop working.)</summary>
    public static void DeclareUnlock(Feature f) =>
        f.Postfix("Keen.Game2.Simulation.GameSystems.Progression.ProgressionSessionComponent", "IsBlockUnlocked", typeof(Relays), nameof(Unlocked));

    /// <summary>Every powered block of the client and the server passes here, so these two only compare a GUID.</summary>
    private static void Added(PowerableBlockComponent __instance)
    {
        var kind = __instance.Definition?.Guid;
        if (kind != Content.RelayBlock && kind != Content.DeskBlock || _side!.GetValue(__instance) is ServerInfoProvider { IsServer: true })
            return;
        lock (Gate)
        {
            OnClient[__instance] = new Light { Id = Interlocked.Increment(ref _next), Desk = kind == Content.DeskBlock };
            _client = [.. OnClient];
        }
    }

    private static void Removed(PowerableBlockComponent __instance)
    {
        var kind = __instance.Definition?.Guid;
        if (kind != Content.RelayBlock && kind != Content.DeskBlock)
            return;
        lock (Gate)
            if (OnClient.Remove(__instance))
                _client = [.. OnClient];
    }

    /// <summary>In survival the block needs no research. (Until the contract locks it: then this asks the contract.)</summary>
    private static void Unlocked(EntityCompositeDefinition block, ref bool __result)
    {
        if (!__result && block != null && (block.Guid == Content.RelayServer || block.Guid == Content.RelayClient))
            __result = true;
    }

    /// <summary>Every frame of the client: what is to be drawn over the relays, and heard from them.</summary>
    public static IReadOnlyList<Shown> Lights(double now)
    {
        Drawn.Clear();
        bool relays = Content.Has("RelayLights"), desks = Content.Has("DeskLights");
        foreach (var (block, light) in _client)
        {
            var e = block.Entity;
            if (e?.CompositionData == null)
            {
                // gone with its world, without a word
                lock (Gate)
                    if (OnClient.Remove(block))
                        _client = [.. OnClient];
                continue;
            }
            if (!block.Functional || !(light.Desk ? desks : relays))
                continue;   // still being welded, or shot to pieces: the cabinet alone
            if (light.Desk)
            {
                // The Side Contracts terminal: the author's own lights, blinking in their own time (4.8 s round).
                if (light.Serial == 0)
                    (light.Serial, light.Since) = (1, now);
                var stand = e.Data.GetWorldTransform();
                var turn = stand.Orientation;
                Drawn.Add(new Shown(light.Id, "DeskLights", stand.Position + Vector3D.Transform(Foot, turn), Vector3.Transform(Vector3.Up, turn), Vector3.Transform(Vector3.Forward, turn),
                    "status_lights", light.Serial, (float)(now - light.Since), 1, true, 1, "", 0, false));
                if (!_saidDesk)
                    Log.Write("The Side Contracts terminal's lights are drawn over it: they blink.");
                _saidDesk = true;
                continue;
            }
            bool on = block.Enabled && block.Supplied;
            if (on != light.On || light.Serial == 0)
                (light.On, light.Serial, light.Since) = (on, light.Serial + 1, now);
            var pose = e.Data.GetWorldTransform();
            var q = pose.Orientation;
            Drawn.Add(new Shown(light.Id, "RelayLights", pose.Position + Vector3D.Transform(Foot, q), Vector3.Transform(Vector3.Up, q), Vector3.Transform(Vector3.Forward, q),
                on ? "activate" : "disabled", light.Serial, (float)(now - light.Since), 1, true, 1, on ? "relay_hum" : "", .45f, false));
            if (!_said || on && !_saidOn)
            {
                Log.Write(on ? "A Synapsis Inhibitor Relay has power: its lights chase and it hums." : "A Synapsis Inhibitor Relay without power: its lights are off.");
                (_said, _saidOn) = (true, _saidOn || on);
            }
        }
        return Drawn;
    }
}
