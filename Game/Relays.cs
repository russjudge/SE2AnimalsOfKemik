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
/// The Synapsis Inhibitor Relay, a block the player builds (Art\blockdefs.py; decorative). The game draws it and lets
/// it be built; here it is only made free to build in survival, and the ones that have power hum. The hum is the
/// plugin's own sound, played where each relay of the client's world is.
/// </summary>
internal static class Relays
{
    private static readonly object Gate = new();
    private static readonly Dictionary<PowerableBlockComponent, int> OnClient = new();
    private static volatile KeyValuePair<PowerableBlockComponent, int>[] _client = [];
    private static readonly System.Collections.Concurrent.ConcurrentQueue<int> Gone = new();
    private static FieldInfo? _side;
    private static int _next = 2_000_000;   // the ids of their voices: clear of the animals' and the things'
    private static bool _said;

    public static void Declare(Feature f)
    {
        _side = f.NeedField(typeof(PowerableBlockComponent), "_serverInfoProvider");
        f.Postfix(typeof(PowerableBlockComponent), "OnAddedToScene", typeof(Relays), nameof(Added));
        f.Prefix(typeof(PowerableBlockComponent), "OnBeforeRemovedFromScene", typeof(Relays), nameof(Removed));
    }

    /// <summary>(A feature of its own: the block stays free to build should the sounds stop working.)</summary>
    public static void DeclareUnlock(Feature f) =>
        f.Postfix("Keen.Game2.Simulation.GameSystems.Progression.ProgressionSessionComponent", "IsBlockUnlocked", typeof(Relays), nameof(Unlocked));

    /// <summary>Every powered block of the client and the server passes here, so these two only compare a GUID.</summary>
    private static void Added(PowerableBlockComponent __instance)
    {
        if (__instance.Definition?.Guid != Content.RelayBlock || _side!.GetValue(__instance) is ServerInfoProvider { IsServer: true })
            return;
        lock (Gate)
        {
            OnClient[__instance] = Interlocked.Increment(ref _next);
            _client = [.. OnClient];
        }
    }

    private static void Removed(PowerableBlockComponent __instance)
    {
        if (__instance.Definition?.Guid != Content.RelayBlock)
            return;
        lock (Gate)
            if (OnClient.Remove(__instance, out int id))
            {
                _client = [.. OnClient];
                Gone.Enqueue(id);
            }
    }

    /// <summary>In survival the block needs no research. (Until the contract locks it: then this asks the contract.)</summary>
    private static void Unlocked(EntityCompositeDefinition block, ref bool __result)
    {
        if (!__result && block != null && (block.Guid == Content.RelayServer || block.Guid == Content.RelayClient))
            __result = true;
    }

    /// <summary>Every frame of the client: each relay that is switched on and has power hums where it stands.</summary>
    public static void Hum(Vector3D ear, Quaternion head)
    {
        while (Gone.TryDequeue(out int id))
            Voices.Forget(id);
        foreach (var (block, id) in _client)
        {
            var e = block.Entity;
            if (e?.CompositionData == null)
            {
                // gone with its world, without a word
                lock (Gate)
                    if (OnClient.Remove(block))
                        _client = [.. OnClient];
                Voices.Forget(id);
                continue;
            }
            bool on = block.Enabled && block.Supplied;
            // (the block's own place is near the foot of the cabinet: the hum comes from a metre up)
            var pose = e.Data.GetWorldTransform();
            var at = pose.Position + Vector3D.Transform(new Vector3D(.125, .4, .125), pose.Orientation);
            Voices.Say(id, on ? "relay_hum" : "", 1, true, at, .45, ear, head);
            if (on && !_said)
            {
                _said = true;
                Log.Write("A Synapsis Inhibitor Relay has power: it hums.");
            }
        }
    }
}
