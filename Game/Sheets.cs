using System.Reflection;
using Avalonia.Threading;
using Keen.Game2.Client.UI.InGame;
using Keen.Game2.Client.UI.Library.Dialogs.TwoOptionsDialog;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.Extensions;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Components;
using Keen.VRage.Library.Localization;
using SE2Core;

namespace SE2AnimalsOfKemik.Game;

/// <summary>
/// What the Side Contracts terminal shows (<see cref="Sheet"/>): the game's own dialog with two buttons
/// (SharedUIComponent.ShowDialog with a TwoOptionsDialogViewModel, as the game's "overwrite this save?" is), its
/// texts given to the game under keys of the plugin. A button that asks something of the contract puts that on
/// <see cref="Board.Deeds"/>. Client side.
/// </summary>
internal static class Sheets
{
    private static IDisposable? _open;
    private static bool _said, _failed;
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static void Declare(Feature f)
    {
        f.Need("SessionInGameUISessionComponent.ShowDialog", () => typeof(SessionInGameUISessionComponent).GetMethod("ShowDialog", Any) != null);
        f.Need("TwoOptionsDialogDefinition: Title, Content, ConfirmOption, CancelOption", () => Parts.All(name => Setter(name) != null));
    }

    private static readonly string[] Parts = ["Title", "Content", "ConfirmOption", "CancelOption"];

    /// <summary>(A setter that is private to a base class is only found on that class.)</summary>
    private static MethodInfo? Setter(string name) =>
        typeof(TwoOptionsDialogDefinition).GetProperty(name, Any) is { DeclaringType: { } owner } ? owner.GetProperty(name, Any)?.GetSetMethod(true) : null;

    /// <summary>The newest sheet that waits is shown (one at a time: one that is still open is closed for it).</summary>
    public static void Show(Session client)
    {
        Sheet? last = null;
        while (Board.Sheets.TryDequeue(out var next))
            last = next;
        if (last is not { } sheet || _failed)
            return;
        if (client.Get<InGameUI>() is not SessionInGameUISessionComponent ui)
        {
            Fail("the game's screens are not where they were");
            return;
        }
        // (The game's screens are made on its UI thread; where this is not that thread, it is handed over.)
        if (Dispatcher.UIThread.CheckAccess())
            Open(ui, sheet, "at once");
        else
            Dispatcher.UIThread.Post(() => Hooks.Desk.Run(() => Open(ui, sheet, "handed to the UI thread")));
    }

    private static void Open(SessionInGameUISessionComponent ui, Sheet sheet, string how)
    {
        try
        {
            Close();
            var dialog = new TwoOptionsDialogViewModel(Define(sheet))
            {
                ConfirmAction = () => Picked(sheet.OnConfirm),
                CancelAction = () => Picked(sheet.OnCancel),
                EscapeAction = () => Picked(null),
            };
            _open = ui.ShowDialog(dialog);
            if (!_said)
                Log.Write($"The Side Contracts terminal shows its first dialog ({how}): \"{sheet.Title}\", buttons \"{sheet.Confirm}\" and \"{sheet.Cancel}\".");
            _said = true;
        }
        catch (Exception e)
        {
            Fail($"{e.GetType().Name}: {e.Message}");
        }
    }

    private static void Fail(string why)
    {
        _failed = true;
        Log.Write($"The Side Contracts terminal's dialog can't be shown ({why}): the contract is accepted with {PluginKeys.Label("use", "Keyboard::Numpad6")} while standing at the terminal instead.");
        Board.Notes.Enqueue($"{Lore.Title}. {Lore.Description} Press {PluginKeys.Label("use", "Keyboard::Numpad6")} here to accept.");
        Board.DeskPlain = true;
    }

    /// <summary>A button was pressed (or Escape): the dialog goes, and what the button asks is passed on.</summary>
    private static void Picked(Ask? ask)
    {
        Close();
        if (ask is { } what)
            Board.Deeds.Enqueue(what);
    }

    private static void Close()
    {
        var open = _open;
        _open = null;
        try { open?.Dispose(); } catch (Exception) { }
    }

    /// <summary>The world is left.</summary>
    public static void Clear() => Close();

    private static LocKey Key(string kind, string text)
    {
        // (A key for every text: the game keeps the first text it was given under a key.)
        uint hash = 2166136261;
        foreach (char c in text)
            hash = (hash ^ c) * 16777619;
        return LocKey.FromString(Gear.Text($"AnimalsOfKemik_Sheet{kind}{hash:x8}", text));
    }

    /// <summary>The dialog as the game wants it described: a definition, made here and not from a file.</summary>
    private static TwoOptionsDialogDefinition Define(Sheet sheet)
    {
        // (The game's texts take {names} to fill in: there are none, and braces would be taken for them.)
        string body = sheet.Text.Replace('{', '(').Replace('}', ')');
        var definition = new TwoOptionsDialogDefinition();
        foreach (var (name, key) in new[] { ("Title", Key("T", sheet.Title)), ("Content", Key("C", body)), ("ConfirmOption", Key("B", sheet.Confirm)), ("CancelOption", Key("B", sheet.Cancel)) })
            Setter(name)!.Invoke(definition, [key]);
        return definition;
    }
}
