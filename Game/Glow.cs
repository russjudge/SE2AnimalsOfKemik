using System.Reflection;
using Keen.Game2.Client.GameSystems.Interaction;
using Keen.Game2.Simulation.WorldObjects.CubeBlocks;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.Core.Game.Extensions;
using Keen.VRage.Library.Mathematics;
using SE2Core;

namespace SE2AnimalsOfKemik.Game;

/// <summary>
/// The saddle lights up when the player may get on. The seat itself is a box that is never drawn, so the game's own
/// highlight of it shows nothing: when the game starts that highlight (the player aims at the place to get in), the
/// saddle the plugin draws on that Windmare gets the same glow, and loses it when the game ends its own. Client thread.
/// </summary>
internal static class Glow
{
    private static FieldInfo? _definition;
    /// <summary>The Windmare whose saddle the player aims at (0: none), and how the game's highlight looks.</summary>
    public static volatile int Hovered;
    public static ColorSRGB Color = new() { PackedValue = 1370462294 };
    public static float Strobe = 2;
    private static bool _said;

    public static void Declare(Feature f)
    {
        f.Postfix(typeof(UseAction), "OnHover", typeof(Glow), nameof(Hover));
        _definition = f.NeedField(typeof(UseAction), "_definition");
    }

    private static void Hover(UseAction __instance, ref IDisposable? __result)
    {
        var entity = __instance.Entity;
        if (entity?.CompositionData == null || entity.TryGet<CubeBlockComponent>()?.Definition.Guid != Content.SaddleBlock)
            return;
        // Which Windmare's seat it is: the one whose seat is where this block is.
        var at = (entity.GetTopLevelParent() ?? entity).Data.GetWorldTransform().Position;
        int id = 0;
        double near = 4;
        foreach (var s in Board.Solids)
            if (s.Saddled && Vector3D.Distance(s.Seat, at) is var d && d < near)
                (id, near) = (s.Id, d);
        if (id == 0)
            return;
        if ((_definition?.GetValue(__instance) as UseActionDefinition)?.HighlightEffect is { } look)
            (Color, Strobe) = (look.Color, look.StrobePeriod);
        Hovered = id;
        __result = new Off(__result, id);
        if (!_said)
        {
            _said = true;
            Log.Write("The saddle lights up when you aim at it.");
        }
    }

    /// <summary>What the game disposes of when the player looks away: its own highlight, and with it ours.</summary>
    private sealed class Off(IDisposable? inner, int id) : IDisposable
    {
        public void Dispose()
        {
            inner?.Dispose();
            if (Hovered == id)
                Hovered = 0;
        }
    }
}
