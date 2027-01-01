using Keen.Game2.Simulation.Utils;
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
        if (_filling is not { } f || _tick < f.At)
            return;
        _filling = null;
        if (f.Grid.CompositionData != null)
            Fill(f.Grid, f.Plan, f.Left, f.Tries);
    }

    private static string Name(int site) => site == 1 ? Stations.FirstName : "Kemik station " + site;
    private Plan PlanOf(int site) => _plans.TryGetValue(site, out var p) ? p : _plans[site] = Stations.First();

    private static Base6Directions.Direction Way(Dir d) => d switch
    {
        Dir.Forward => Base6Directions.Direction.Forward, Dir.Backward => Base6Directions.Direction.Backward, Dir.Left => Base6Directions.Direction.Left,
        Dir.Right => Base6Directions.Direction.Right, Dir.Up => Base6Directions.Direction.Up, _ => Base6Directions.Direction.Down,
    };

    /// <summary>The station's grid, if it is in the world (this run's, or one a saved game brought).</summary>
    public Entity? Find(int site)
    {
        if (_standing.TryGetValue(site, out var known))
        {
            if (known.CompositionData != null)
                return known;
            _standing.Remove(site);
        }
        string name = Name(site);
        foreach (var e in server.GetEntitiesOfType<CubeGridComponent>())
            if (e.TryGet<CubeGridComponent>() is { } g && g.DisplayName.RawText == name)
            {
                Log.Write($"\"{name}\" stands in this world.");
                return _standing[site] = e;
            }
        return null;
    }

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

    public void Raze(int site)
    {
        if (Find(site) is { } grid)
        {
            server.MarkEntityForClose(grid);
            Log.Write($"\"{Name(site)}\" is taken down.");
        }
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
