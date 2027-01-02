using System.Collections.Concurrent;
using Keen.Game2.Simulation.GameSystems.Toolbars;
using Keen.Game2.Simulation.GameSystems.Toolbars.Actions;
using Keen.Game2.Simulation.StreamedUI.Terminal.ControlPanel.BlockDetails;
using Keen.Game2.Simulation.Utils;
using Keen.Game2.Simulation.WorldObjects.CubeBlocks.Toolbar;
using Keen.Game2.Simulation.WorldObjects.CubeBlocks.Lcd;
using Keen.Game2.Simulation.WorldObjects.CubeBlocks.ResourceDistribution.Resources;
using Keen.Game2.Simulation.WorldObjects.CubeGrids;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.Core.Game.Definitions;
using Keen.VRage.Core.Game.Extensions;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.Core.Render;
using Keen.VRage.DCS.Components;
using Keen.VRage.DCS.ObjectBuilders;
using Keen.VRage.Library.Definitions;
using Keen.VRage.Library.Localization;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Library.Utils;
using Keen.VRage.Physics.Data;
using SE2Core;

namespace SE2AnimalsOfKemik.Game;

/// <summary>
/// Puts up the stations of the contract: a <see cref="Plan"/> becomes one grid of the game's own blocks that stands
/// still, with things in its lockers and words on its screen. The grid is saved with the world as any grid is; after
/// loading it is found again by its name. Server thread only.
/// </summary>
internal sealed class Works(Session server)
{
    private readonly Dictionary<int, Entity> _standing = new();
    private readonly Dictionary<int, Plan> _plans = new();
    private bool _saidScreen;
    /// <summary>What did not go into its locker at once: tried again a few times (a grid's blocks may not be there
    /// to be found in the tick it is made).</summary>
    private (Entity Grid, Plan Plan, List<Stock> Left, int Tries, int At)? _filling;
    private int _tick;

    public void Tick()
    {
        _tick++;
        if (_tick % 120 == 61 && _standing.Count > 0)
            foreach (int site in _standing.Keys.ToArray())
                NamePieces(site);
        if (_filling is not { } f || _tick < f.At)
            return;
        _filling = null;
        if (f.Grid.CompositionData != null)
            Fill(f.Grid, f.Plan, f.Left, f.Tries);
        else
            Log.Write($"\"{f.Plan.Name}\" is gone before its lockers were filled.");
    }

    /// <summary>Site 0 is the Side Contracts terminal at Dustspire Junction; 1 the research station.</summary>
    private static string Name(int site) => site == 0 ? Stations.DeskName : site == 1 ? Stations.FirstName : "Kemik station " + site;
    private Plan PlanOf(int site) => _plans.TryGetValue(site, out var p) ? p : _plans[site] = site == 0 ? Stations.Desk() : Stations.First();

    /// <summary>A grid of that name is the plugin's own: a station or its wreckage, the terminal, a Windmare's box,
    /// the box that keeps the saved game's line.</summary>
    public static bool Ours(string name) =>
        name == Stations.DeskName || name.StartsWith(Stations.FirstName, StringComparison.Ordinal) || name.StartsWith("Kemik station ", StringComparison.Ordinal)
        || name is Bodies.SaddleName or Bodies.BodyName or Bodies.VesselName || name.StartsWith(Bodies.KeepName, StringComparison.Ordinal);

    private static Base6Directions.Direction Way(Dir d) => d switch
    {
        Dir.Forward => Base6Directions.Direction.Forward, Dir.Backward => Base6Directions.Direction.Backward, Dir.Left => Base6Directions.Direction.Left,
        Dir.Right => Base6Directions.Direction.Right, Dir.Up => Base6Directions.Direction.Up, _ => Base6Directions.Direction.Down,
    };

    /// <summary>What a piece that was broken off a station is called.</summary>
    private static string WreckName(int site) => Name(site) + " (wreckage)";

    /// <summary>Every grid in the world that bears the station's name, or the name of its wreckage: the station, and
    /// whatever was broken off it. (A piece that splits off a grid is a copy of it with fewer blocks - it keeps the
    /// name, and the game's mark "came from a split" is not in saved games: so pieces are renamed, see
    /// <see cref="Tick"/>.)</summary>
    private List<(Entity Grid, bool Piece)> Named(int site)
    {
        var found = new List<(Entity, bool)>();
        string name = Name(site), wreck = WreckName(site);
        foreach (var e in server.GetEntitiesOfType<CubeGridComponent>())
            if (e.CompositionData != null && e.TryGet<CubeGridComponent>() is { } g && g.DisplayName.RawText is { } called && (called == name || called == wreck))
                found.Add((e, called == wreck || g.SpawnedFromSplit));
        return found;
    }

    /// <summary>Pieces broken off a station get the wreckage's name, so that a saved game still tells them from the
    /// station (and the game lets them fall: only the station itself is kept from its test for ground under it).</summary>
    private void NamePieces(int site)
    {
        int renamed = 0;
        string name = Name(site);
        foreach (var (grid, piece) in Named(site))
            if (piece && grid.TryGet<CubeGridComponent>() is { } g && g.DisplayName.RawText == name)
            {
                g.DisplayName = new LocalizableText(WreckName(site));
                renamed++;
            }
        if (renamed > 0)
            Log.Write($"{renamed} piece(s) broken off \"{name}\": named \"{WreckName(site)}\".");
    }

    /// <summary>The station's grid, if it is in the world (this run's, or one a saved game brought). Not a piece that
    /// was broken off it.</summary>
    public Entity? Find(int site)
    {
        if (_standing.TryGetValue(site, out var known))
        {
            if (known.CompositionData != null)
                return known;
            _standing.Remove(site);
        }
        var all = Named(site);
        var whole = all.Where(x => !x.Piece).Select(x => x.Grid).ToList();
        if (whole.Count > 0)
        {
            // More than one: a saved game of a version that did not rename pieces. The one with the screen in its
            // place is taken for the station.
            var screen = PlanOf(site).Parts.FirstOrDefault(p => p.Tag == "screen");
            var pick = whole.Count == 1 || screen.Block == null ? whole[0]
                : whole.FirstOrDefault(g => g.Get<CubeGridComponent>().GetBlock(screen.Cell)?.TryGet<LcdMultiPanelComponent>() != null) ?? whole[0];
            Log.Write($"\"{Name(site)}\" stands in this world{(all.Count > 1 ? $" ({all.Count - 1} more grid(s) of that name or its wreckage's)" : "")}.");
            return _standing[site] = pick;
        }
        if (all.Count > 0 && !_saidPieces)
        {
            _saidPieces = true;
            Log.Write($"Of \"{Name(site)}\" only {all.Count} broken-off piece(s) are in this world: the station itself is gone.");
        }
        return null;
    }
    private bool _saidPieces;

    public (Vector3D At, Vector3 Forward, Vector3 Up)? Standing(int site)
    {
        if (Find(site) is not { } grid)
            return null;
        var pose = grid.Data.GetWorldTransform();
        return (pose.Position, Vector3.Transform(Vector3.Forward, pose.Orientation), Vector3.Transform(Vector3.Up, pose.Orientation));
    }

    public bool Raise(int site, Plan plan, Vector3D at, Vector3 forward, Vector3 up)
    {
        try
        {
            var builder = new GridBuilder(server);
            var missing = new List<string>();
            foreach (var part in plan.Parts)
            {
                if (!Singleton<DefinitionManager>.Instance.TryGetDefinition<PrefabDefinition>(Guid.Parse(Blocks.All[part.Block].Prefab), out var prefab))
                {
                    if (!missing.Contains(part.Block)) missing.Add(part.Block);
                    continue;
                }
                var block = prefab.Get();
                // A battery that was left charged.
                if (part.Tag == "battery")
                {
                    if (block.TryGetOB<ResourceContainerComponent, ResourceContainerObjectBuilder>() is { } cell)
                        cell.CurrentChargeLevel = FixedPoint.One;
                    else
                        Log.Write("The station's battery can't be charged beforehand (its charge is not where it was): it starts as the game makes it.");
                }
                int i = builder.AddBlock(part.At, new IntegerOrientation(Way(part.Forward), Way(part.Up)), block);
                if (part.Build < 1)
                    builder.SetBuildProgress(i, part.Build);
            }
            if (missing.Count > 0)
                Log.Write($"\"{plan.Name}\" is built without {string.Join(", ", missing)}: this game build no longer has those blocks.");
            builder.SetName(new LocalizableText(plan.Name));
            builder.SetMotionType(BodyArgs.Motion.Static);
            var root = builder.CompileObjectBuilder();
            root.OB<WorldTransformComponent, WorldTransformComponentObjectBuilder>().Transform = new WorldTransform(at, Rig.Facing(forward, up));
            var grid = server.Get<IEntitySpawner>().SpawnEntity(root);
            (_standing[site], _plans[site]) = (grid, plan);
            Fill(grid, plan, plan.Stocks, 0);
            return true;
        }
        catch (Exception e)
        {
            Log.Write($"\"{plan.Name}\" can't be put up: {e}");
            return false;
        }
    }

    /// <summary>What the lockers and containers hold.</summary>
    private void Fill(Entity grid, Plan plan, List<Stock> stocks, int tries)
    {
        var blocks = grid.Get<CubeGridComponent>();
        var said = new List<string>();
        var left = new List<Stock>();
        foreach (var stock in stocks)
        {
            int given = 0;
            var part = plan.Parts.FirstOrDefault(p => p.Tag == stock.Tag);
            if (part.Block != null && blocks.GetBlock(part.Cell) is { } holder && Gear.Named(stock.Item) is { } item)
                foreach (var bag in Gear.Stores(holder))
                {
                    while (given < stock.Count && bag.AddItemByDef(item, null, FixedPoint.One, false) > FixedPoint.Zero)
                        given++;
                    if (given >= stock.Count)
                        break;
                }
            if (given < stock.Count)
            {
                said.Add($"{given} of {stock.Count} {(stock.Item.Length > 20 ? stock.Item[..8] : stock.Item)} into {stock.Tag}");
                left.Add(stock with { Count = stock.Count - given });
            }
        }
        if (left.Count > 0 && tries < 5)
        {
            _filling = (grid, plan, left, tries + 1, _tick + 30);
            return;
        }
        Log.Write(said.Count == 0 ? $"\"{plan.Name}\": its lockers and its container are filled{(tries > 0 ? $" (at try {tries + 1})" : "")}." : $"\"{plan.Name}\": not everything fitted or was found - {string.Join("; ", said)}.");
    }

    /// <summary>The timers' firing, as the game tells it (on whatever thread it does): +1 next page, -1 the one before.</summary>
    private readonly ConcurrentQueue<int> _pressed = new();
    private readonly HashSet<Entity> _heard = new();
    private int _wireTries;

    /// <summary>The method a toolbar tile runs on a timer to trigger it now (the timer's own "Trigger" button).</summary>
    internal static System.Reflection.MethodInfo? TimerTrigger => typeof(TimerBlockDetailModel).GetMethod("Trigger", Type.EmptyTypes);

    /// <summary>+1 or -1 for each time a timer of the screen has fired since; 0: none.</summary>
    public int Pressed() => _pressed.TryDequeue(out int which) ? which : 0;

    /// <summary>The screen's two buttons: each gets the action "trigger now" of a timer of its own on its one tile -
    /// so the game's own key for using a button works it - and the timer's firing is listened for. 1: done. 0: not
    /// yet (its blocks are not there to be found). -1: this station has no timers (an older version put it up). -2: it
    /// can't be done in this game build.</summary>
    public int Wire(int site)
    {
        if (!Hooks.Buttons.On)
            return -2;
        if (Find(site) is not { } grid)
            return 0;
        try
        {
            var plan = PlanOf(site);
            var blocks = grid.Get<CubeGridComponent>();
            var pairs = new List<(Entity Button, Entity Timer, int Which)>();
            foreach (var (button, timer, which) in new[] { ("next", "timer_next", 1), ("prev", "timer_prev", -1) })
            {
                var b = plan.Parts.FirstOrDefault(p => p.Tag == button);
                var t = plan.Parts.FirstOrDefault(p => p.Tag == timer);
                if (b.Block == null || t.Block == null)
                    return -2;
                if (blocks.GetBlock(b.Cell) is not { } bb || blocks.GetBlock(t.Cell) is not { } tb || tb.TryGet<TimerBlockServerComponent>() == null
                    || BlockToolbarServerComponent.TryGetAt(bb, 0) == null)
                {
                    if (++_wireTries <= 4)
                        return 0;
                    // The first plan (no timers; its one button where "next" is now, nothing where "previous" is):
                    // that one is renewed. Anything else - blocks ground off, shot off - is left as the player has it.
                    var parts = plan.Parts;
                    Entity? At(string tag) => parts.FirstOrDefault(p => p.Tag == tag) is { Block: not null } part ? blocks.GetBlock(part.Cell) : null;
                    bool first = At("timer_next") == null && At("timer_prev") == null && At("prev") == null && At("next") is { } old && BlockToolbarServerComponent.TryGetAt(old, 0) != null;
                    Log.Write(first ? $"\"{plan.Name}\" is of the first plan: no timers for its buttons." : $"\"{plan.Name}\": a button or its timer is missing; the buttons that are left are worked by looking at them and the key for using things.");
                    return first ? -1 : -2;
                }
                pairs.Add((bb, tb, which));
            }
            if (TimerTrigger is not { } trigger)
                return -2;
            foreach (var (button, timer, which) in pairs)
            {
                BlockToolbarServerComponent.TryGetAt(button, 0)!.TrySetTile(new ToolbarSelection(0, 0), timer, new DetailModelButtonToolbarAction(trigger));
                if (_heard.Add(timer))
                    TimerBlockServerComponent.OnActivatedSignal.Subscribe(timer, (_, _) => _pressed.Enqueue(which));
            }
            Log.Write($"\"{plan.Name}\": each of the screen's two buttons triggers its timer, and the timers turn the screen's pages.");
            return 1;
        }
        catch (Exception e)
        {
            Log.Write($"The screen's buttons can't be wired to their timers ({e.GetType().Name}: {e.Message}): they are worked by looking at them and the key for using things.");
            return -2;
        }
    }

    /// <summary>The station and every piece broken off it are taken out of the world.</summary>
    public void Raze(int site)
    {
        _wireTries = 0;
        _saidPieces = false;
        if (_filling is { } f && _standing.TryGetValue(site, out var mine) && ReferenceEquals(f.Grid, mine))
            _filling = null;
        var all = Named(site);
        foreach (var (grid, _) in all)
            server.MarkEntityForClose(grid);
        if (all.Count > 0)
            Log.Write($"\"{Name(site)}\" is taken down{(all.Count > 1 ? $" ({all.Count} grids of that name: the station and what was broken off it)" : "")}.");
        _standing.Remove(site);
    }

    /// <summary>The station's screen shows this: words, and an animal's picture where there is one.</summary>
    public bool Screen(int site, string text, string? picture)
    {
        var plan = PlanOf(site);
        var part = plan.Parts.FirstOrDefault(p => p.Tag == "screen");
        if (Find(site) is not { } grid || part.Block == null || grid.Get<CubeGridComponent>().GetBlock(part.Cell)?.TryGet<LcdMultiPanelComponent>() is not { SurfaceCount: > 0 } lcd)
            return false;
        if (lcd.GetSurfaceState(0).Content != LcdPanelContent.TextAndImage)
        {
            lcd.SetSurfaceContent(0, LcdPanelContent.TextAndImage);
            lcd.SetSurfaceFontSize(0, Lore.ScreenFont);
            lcd.SetSurfacePadding(0, Lore.ScreenPadding);
            // (The pictures are as wide as the screen; on another screen they are fitted, not stretched.)
            lcd.SetSurfacePreserveAspectRatio(0, true);
            lcd.SetSurfaceTextColor(0, new ColorSRGB((byte)150, (byte)230, (byte)215, (byte)255));
            lcd.SetSurfaceBackgroundColor(0, new ColorSRGB((byte)4, (byte)10, (byte)12, (byte)255));
            lcd.SetSurfaceHorizontalAlignment(0, HorizontalAlignment.Left);
            lcd.SetSurfaceVerticalAlignment(0, VerticalAlignment.Top);
        }
        Guid? shown = picture != null ? Content.Picture(picture) : null;
        if (shown is { } guid)
        {
            var handle = new ResourceHandle(in guid);
            lcd.SetSurfaceImages(0, [(ResourceHandle<TextureAsset>)handle]);
        }
        else
            lcd.SetSurfaceImages(0, []);
        lcd.SetSurfaceText(0, text);
        if (!_saidScreen)
        {
            _saidScreen = true;
            Log.Write($"The station's screen is written on (font {lcd.GetSurfaceState(0).FontSize}, {(shown != null ? "with a picture" : "no picture")}).");
        }
        return true;
    }
}
