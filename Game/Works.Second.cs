using System.Collections.Concurrent;
using Keen.Game2.Simulation.GameSystems.Toolbars;
using Keen.Game2.Simulation.GameSystems.Toolbars.Actions;
using Keen.Game2.Simulation.StreamedUI.Terminal.ControlPanel.BlockDetails;
using Keen.Game2.Simulation.WorldObjects.CubeBlocks;
using Keen.Game2.Simulation.WorldObjects.CubeBlocks.Doors;
using Keen.Game2.Simulation.WorldObjects.CubeBlocks.Lcd;
using Keen.Game2.Simulation.WorldObjects.CubeBlocks.Toolbar;
using Keen.Game2.Simulation.WorldObjects.CubeGrids;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Render;
using Keen.VRage.DCS.Components;
using Keen.VRage.Library.Localization;
using Keen.VRage.Library.Mathematics;
using SE2Core;

namespace SE2AnimalsOfKemik.Game;

/// <summary>The containment centre's own logic, set up once as the game's blocks have it: doors that are shut and
/// switched off (nobody opens those by hand), a button beside each that triggers a timer, and the timer's actions
/// switch the doors on again and start a second timer, which a second later opens them (a door that has just been
/// switched on is not working yet in that same instant, and a door that is not working does not open). The run's two purge buttons trigger timers too; those two the plugin
/// listens to, for what they do to the air the game has no block yet.</summary>
internal sealed partial class Works
{
    /// <summary>Which of the second station's timers the contract listens to have fired (told on whatever thread the game does).</summary>
    private readonly ConcurrentQueue<string> _fired2 = new();
    private int _wire2Tries;
    private static readonly string[] Purges = ["oxygen", "vacuum"];

    internal static System.Reflection.PropertyInfo? SwitchedOn => BlockToolbarServerComponent.TryGetDetailModelProperty(typeof(PowerableBlockDetailModel), "Enabled");
    /// <summary>(Restart: the countdown from its beginning, whatever was left of an earlier one.)</summary>
    internal static System.Reflection.MethodInfo? TimerStart => BlockToolbarServerComponent.TryGetDetailModelButton(typeof(TimerBlockDetailModel), "Restart")
        ?? BlockToolbarServerComponent.TryGetDetailModelButton(typeof(TimerBlockDetailModel), "Start");
    internal static System.Reflection.MethodInfo? DoorOpen => BlockToolbarServerComponent.TryGetDetailModelButton(typeof(DoorBlockDetailModel), "Open");

    public string? Fired(int site) => site == 2 && _fired2.TryDequeue(out var what) ? what : null;

    /// <summary>1: done (or found done in a saved game). 0: not yet. -2: it can't be.</summary>
    private int Wire2()
    {
        if (!Hooks.Buttons.On)
            return -2;
        if (Find(2) is not { } grid)
            return 0;
        try
        {
            var plan = PlanOf(2);
            var blocks = grid.Get<CubeGridComponent>();
            Entity? At(string tag) => plan.Parts.FirstOrDefault(p => p.Tag == tag) is { Block: not null } part ? blocks.GetBlock(part.Cell) : null;
            // (The two purge timers first, each for itself: whatever else of the station is gone, those still count.)
            foreach (string name in Purges)
                if (At("timer_" + name) is { } timer && timer.TryGet<TimerBlockServerComponent>() != null && _heard.Add(timer))
                    TimerBlockServerComponent.OnActivatedSignal.Subscribe(timer, (_, _) => _fired2.Enqueue(name));
            var pairs = plan.Releases.Select(r => (Button: r.Button, Timer: r.Timer)).Concat(Purges.Select(n => (Button: "button_" + n, Timer: "timer_" + n))).ToList();
            var missing = pairs.SelectMany(p => new[] { p.Button, p.Timer }).Concat(plan.Releases.Select(r => r.Opener)).Concat(plan.Locked)
                .Where(tag => At(tag) is not { } e || (tag.StartsWith("button_") || tag.StartsWith("timer_") || tag.StartsWith("opener_")) && BlockToolbarServerComponent.TryGetAt(e, 0) == null).ToList();
            if (missing.Count > 0)
            {
                if (++_wire2Tries <= 4)
                    return 0;
                Log.Write($"\"{plan.Name}\": {missing.Count} of its buttons, timers and locked doors are not there ({string.Join(", ", missing.Take(8))}); its doors stay as they are.");
                return -2;
            }
            if (TimerTrigger is not { } trigger || SwitchedOn is not { } on)
            {
                Log.Write($"\"{plan.Name}\": this game build's toolbars can't trigger a timer or switch a block on; its doors stay as they are.");
                return -2;
            }
            // A saved station has all of this already (and whatever the player made of it since is theirs).
            var first = new ToolbarSelection(0, 0);
            if (pairs.All(p => BlockToolbarServerComponent.TryGetAt(At(p.Button)!, 0)!.TryGetTile(first) is ToolbarActionTile))
            {
                Log.Write($"\"{plan.Name}\": its {pairs.Count} buttons and timers are set up as they were saved.");
                return 1;
            }
            foreach (var (tag, name) in plan.Names)
                if (At(tag)?.TryGet<FunctionalBlockComponent>() is { } named)
                    named.DisplayName = new LocalizableText(name);
            int signs = 0;
            foreach (var (tag, sign) in plan.Signs)
                if (At(tag)?.TryGet<LcdMultiPanelComponent>() is { SurfaceCount: > 0 } lcd)
                {
                    lcd.SetSurfaceContent(0, LcdPanelContent.TextAndImage);
                    lcd.SetSurfaceFontSize(0, sign.Font);
                    lcd.SetSurfacePadding(0, Lore.ScreenPadding);
                    lcd.SetSurfaceTextColor(0, new ColorSRGB((byte)150, (byte)230, (byte)215, (byte)255));
                    lcd.SetSurfaceBackgroundColor(0, new ColorSRGB((byte)4, (byte)10, (byte)12, (byte)255));
                    lcd.SetSurfaceHorizontalAlignment(0, HorizontalAlignment.Center);
                    lcd.SetSurfaceVerticalAlignment(0, VerticalAlignment.Center);
                    lcd.SetSurfaceImages(0, []);
                    lcd.SetSurfaceText(0, sign.Text);
                    signs++;
                }
            // Shut and switched off: a door that is off opens neither to the key nor to a toolbar.
            int locked = 0;
            foreach (string tag in plan.Locked)
                if (At(tag) is { } door)
                {
                    door.TryGet<DoorServerComponent>()?.ToggleOpenState(false);
                    if (door.TryGet<PowerableBlockComponent>() is { } power)
                    {
                        power.Enabled = false;
                        locked++;
                    }
                }
            var (open, start) = (DoorOpen, TimerStart);
            bool opens = open != null && start != null;
            int actions = 0, taken = 0;
            foreach (var r in plan.Releases)
            {
                Entity button = At(r.Button)!, timer = At(r.Timer)!, opener = At(r.Opener)!;
                if (timer.TryGet<FunctionalBlockComponent>() is { } t)
                    t.DisplayName = new LocalizableText(r.Name);
                if (opener.TryGet<FunctionalBlockComponent>() is { } o)
                    o.DisplayName = new LocalizableText(r.Name + ": open");
                if (button.TryGet<FunctionalBlockComponent>() is { } b)
                    b.DisplayName = new LocalizableText(r.Name);
                BlockToolbarServerComponent.TryGetAt(button, 0)!.TrySetTile(first, timer, new DetailModelButtonToolbarAction(trigger));
                var bar = BlockToolbarServerComponent.TryGetAt(timer, 0)!;
                int tile = 0;
                // The first timer switches every door on and starts the second; that one, a second later, opens them.
                foreach (string d in r.Doors)
                    bar.TrySetTile(new ToolbarSelection(0, tile++), At(d)!, new DetailModelSetToolbarAction(on, true));
                if (opens)
                    bar.TrySetTile(new ToolbarSelection(0, tile++), opener, new DetailModelButtonToolbarAction(start!));
                actions += tile;
                taken += Enumerable.Range(0, tile).Count(k => bar.TryGetTile(new ToolbarSelection(0, k)) is ToolbarActionTile);
                if (!opens || opener.TryGet<TimerBlockServerComponent>() is not { } wait)
                    continue;
                wait.Duration = TimeSpan.FromSeconds(1);
                var second = BlockToolbarServerComponent.TryGetAt(opener, 0)!;
                for (int k = 0; k < r.Doors.Length; k++)
                    second.TrySetTile(new ToolbarSelection(0, k), At(r.Doors[k])!, new DetailModelButtonToolbarAction(open!));
                actions += r.Doors.Length;
                taken += Enumerable.Range(0, r.Doors.Length).Count(k => second.TryGetTile(new ToolbarSelection(0, k)) is ToolbarActionTile);
            }
            foreach (string name in Purges)
                BlockToolbarServerComponent.TryGetAt(At("button_" + name)!, 0)!.TrySetTile(first, At("timer_" + name)!, new DetailModelButtonToolbarAction(trigger));
            Log.Write($"\"{plan.Name}\": {locked} of its {plan.Locked.Count} animal-room doors are shut and switched off; {plan.Releases.Count} buttons each trigger a timer whose own actions switch "
                + $"their doors on and starts a second timer that opens them a second later ({taken} of {actions} actions taken{(opens ? "" : "; this game build's toolbars can't open a door - the player opens it once it is on")}); "
                + $"the run's two purge buttons trigger timers the plugin listens to; {signs} of {plan.Signs.Count} screens are written on; {plan.Names.Count} blocks are named.");
            return 1;
        }
        catch (Exception e)
        {
            Log.Write($"The containment centre's doors, buttons and timers can't be set up ({e.GetType().Name}: {e.Message}): they stay as the game made them.");
            return -2;
        }
    }
}
