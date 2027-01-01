using System;
using Keen.Game2.Client.UI.HUD.Interaction;
using Keen.Game2.Client.UI.InGame;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.Extensions;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Components;
using SE2Core;

namespace SE2AnimalsOfKemik.Game;

/// <summary>
/// The game's own prompt by the crosshair ("F  Open the hatch") for the trap or containment the player aims at: the
/// containment's hatch and the rest of it do different things, and only the prompt says which is aimed at.
/// </summary>
internal static class Prompt
{
    private static IDisposable? _shown;
    private static string? _what;
    private static bool _failed, _said;
    private static readonly string Key = PluginKeys.Label("interact", "Keyboard::F");

    /// <summary>what: "pickup", "dock", "open", "close", "fold", "carry", "saddle" - or null for no prompt.</summary>
    public static void Show(Session client, string? what)
    {
        if (what == _what || _failed)
            return;
        try
        {
            _shown?.Dispose();
            (_shown, _what) = (null, what);
            var (title, text) = what switch
            {
                "pickup" => ("Animal Trap", "Pick up"),
                "dock" => ("Animal Containment", "Move the animal in"),
                "open" => ("Animal Containment", "Open the hatch"),
                "close" => ("Animal Containment", "Close the hatch"),
                "fold" => ("Animal Containment", "Fold up and take along"),
                "carry" => ("Animal Containment", "Carry (an animal is inside)"),
                "saddle" => ("Windmare", "Put the saddle on"),
                _ => ("", ""),
            };
            if (text.Length == 0)
                return;
            _shown = client.Get<InGameUI>().CreateInteractionHint($"[{Key}] {text}", out InteractionHintScreenViewModel hint);
            hint.Title = title;
            if (!_said)
                Log.Write($"First prompt by the crosshair: {title}, [{Key}] {text}.");
            _said = true;
        }
        catch (Exception e)
        {
            _failed = true;
            Log.Write($"No prompt by the crosshair ({e.GetType().Name}: {e.Message}): the trap and containment only light up.");
        }
    }

    /// <summary>The world is left.</summary>
    public static void Clear()
    {
        try { _shown?.Dispose(); } catch (Exception) { }
        (_shown, _what) = (null, null);
    }
}
