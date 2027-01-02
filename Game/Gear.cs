using System.Reflection;
using Keen.Game2.Simulation.WorldObjects.Characters;
using Keen.Game2.Simulation.WorldObjects.Items;
using Keen.Game2.Simulation.WorldObjects.Throwables;
using Keen.Game2.Simulation.WorldObjects.Tools;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.DCS.Components;
using Keen.VRage.Library.Definitions;
using Keen.VRage.Library.Localization;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Library.Memory;
using Keen.VRage.Library.Utils;
using Keen.VRage.Physics;
using Keen.VRage.Physics.Data;
using SE2Core;

namespace SE2AnimalsOfKemik.Game;

/// <summary>
/// Trap, containment and saddle as items of the game (their definitions: Art\itemdefs.py). Trap and containment are
/// held and thrown as the game's frag grenade is - its own hand tool, its own line to where it lands. What the game
/// would throw is not made, though: at the moment of the throw the plugin takes the path the game predicts and hands
/// it to the animals' side, whose own trap flies along it (with its field up) and whose own containment unfolds where
/// it ends. The item itself the game takes from the inventory as it does a grenade.
/// </summary>
internal static class Gear
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static FieldInfo? _definition, _tool, _physics;
    private static bool _said, _named;

    /// <summary>The texts behind the items' names (English; the other languages come with the contract).</summary>
    private static readonly (string Key, string Text)[] Names =
    [
        ("AnimalsOfKemik_Trap", "Animal Trap"),
        ("AnimalsOfKemik_TrapDesc", "Thrown like a grenade. Its field takes hold of a small animal that comes close and keeps it for two minutes. Carry the full trap to a containment vessel."),
        ("AnimalsOfKemik_Containment", "Animal Containment"),
        ("AnimalsOfKemik_ContainmentDesc", "A folded containment vessel. Thrown, it unfolds a few steps ahead of you. An animal docked into it stays unharmed for as long as the hatch is shut."),
        ("AnimalsOfKemik_Saddle", "Windmare Saddle"),
        ("AnimalsOfKemik_SaddleDesc", "Put it on a Windmare, and the Windmare is yours to ride."),
    ];

    /// <summary>The items exist in this world and the throw is the plugin's.</summary>
    public static bool Real => Hooks.Items.On && Content.Items;

    public static void Declare(Feature f)
    {
        f.Prefix(typeof(ThrowableToolComponent), "SpawnThrown", typeof(Gear), nameof(Thrown));
        f.Prefix(typeof(ThrowableToolComponent), "Release", typeof(Gear), nameof(Released));
        _definition = f.NeedField(typeof(ThrowableToolComponent), "_definition");
        _tool = f.NeedField(typeof(ThrowableToolComponent), "_tool");
        _physics = f.NeedField(typeof(ThrowableToolComponent), "_physics");
        f.Need("file Content\\Kemik\\items.txt", () => File.Exists(Path.Combine(Content.Folder, "items.txt")));
    }

    /// <summary>The player has a tool in the hands, or is taking one out (server side).</summary>
    public static bool Holding(Entity? player) =>
        player?.CompositionData != null && player.TryGet<ToolsComponent>() is { } tools && (tools.CurrentTool != null || tools.IsEquipInProgress);

    /// <summary>The tool in the player's hands is this item of the plugin (server side).</summary>
    public static bool Holds(Entity? player, string name) =>
        Real && player?.CompositionData != null && player.TryGet<ToolsComponent>()?.CurrentToolItem is { } held && Item(name) is { } item && held.Guid == item.Guid;

    /// <summary>What the game's own key for empty hands does (client side, for the player's own body).</summary>
    public static void Unhand(Entity body)
    {
        if (body.TryGet<ToolsComponent>() is { } tools)
            _ = tools.RequestDequipTool();
    }

    /// <summary>The hand lets go. False (nothing is thrown, and the item stays in the inventory) only for the plugin's
    /// own trap and containment where the animals' side isn't running: away from Kemik they would be lost.</summary>
    private static bool Released(ThrowableToolComponent __instance)
    {
        if (_definition!.GetValue(__instance) is not ThrowableToolDefinition throwing)
            return true;
        if (throwing.Guid == Content.SaddleThrow)
        {
            // The saddle is never thrown: the button puts it on the Windmare before the player (which takes it from
            // the inventory, and so from the hands).
            if (Board.Live)
                Board.Orders.Enqueue(new Order(Ask.Saddle, 1));
            else
                Board.Notes.Enqueue("There is no Windmare here to put the saddle on.");
            return false;
        }
        if (Board.Live || throwing.Guid != Content.TrapThrow && throwing.Guid != Content.VesselThrow)
            return true;
        Board.Notes.Enqueue(throwing.Guid == Content.TrapThrow ? "The animal trap only works on the ground of Kemik." : "The animal containment only unfolds on the ground of Kemik.");
        return false;
    }

    /// <summary>The game is about to make the thing that flies. False (that is skipped) only for the plugin's own trap
    /// and containment: they fly and land on the animals' side.</summary>
    private static bool Thrown(ThrowableToolComponent __instance, WorldTransform origin, Vector3 gravity)
    {
        if (_definition!.GetValue(__instance) is not ThrowableToolDefinition throwing)
            return true;
        string? what = throwing.Guid == Content.TrapThrow ? "Trap" : throwing.Guid == Content.VesselThrow ? "Containment" : null;
        if (what == null || (_tool!.GetValue(__instance) as ToolComponent)?.Holder is not { } holder || _physics!.GetValue(__instance) is not IPhysics physics)
            return true;
        // The game's own prediction, the one its line is drawn from. (It adds how far the thrower goes before the hand
        // lets go; here it has let go.)
        holder.Data.TryGet<RigidBodyData>(out var body);
        origin.Position -= (Vector3D)(body.LinearVelocity * (float)throwing.ReleaseDelay.TotalSeconds);
        using Buffer<Vector3D> points = default;
        var hit = ThrowTrajectory.Predict(throwing, holder, origin, gravity, physics, TimeSpan.FromSeconds(8), false, points);
        if (points.Count == 0)
            return true;
        Board.Throws.Enqueue(new Throw(what, points.ReadOnlyData.ToArray(), hit.HasValue));
        if (!_said)
        {
            _said = true;
            Log.Write($"The first {(what == "Trap" ? "trap" : "containment")} is thrown: {points.Count} steps of the game's own path, {(hit.HasValue ? "to where it lands" : "with nothing in its way")}.");
        }
        return false;
    }

    private static ItemDefinition? Item(string name)
    {
        var id = name switch { "Trap" => Content.TrapItem, "Containment" => Content.VesselItem, "Saddle" => Content.SaddleItem, _ => Guid.Empty };
        return Singleton<DefinitionManager>.Instance.TryGetDefinition<ItemDefinition>(id, out var item) ? item : null;
    }

    /// <summary>A character has several inventories (the tool slots are one of their own, with a filter on what goes
    /// in): all of them, in the game's order.</summary>
    private static List<InventoryComponent> Bags(Entity player)
    {
        var bags = new List<InventoryComponent>();
        foreach (var c in player.Components)
            if (c is InventoryComponent bag)
                bags.Add(bag);
        return bags;
    }

    /// <summary>One such item into the player's inventory: the first of their inventories that takes it. Server thread.
    /// False: not given (no room, or items aren't real here).</summary>
    public static bool Give(Entity? player, string name)
    {
        if (!Real || player?.CompositionData == null || Item(name) is not { } item)
            return false;
        foreach (var bag in Bags(player))
            if (bag.AddItemByDef(item, null, FixedPoint.One, false) > FixedPoint.Zero)
                return true;
        return false;
    }

    /// <summary>One such item out of the player's inventory, whichever of their inventories it is in. Server thread.
    /// False: they have none. (The item is found by its id, and taken out as the kind the inventory itself holds: the
    /// game counts by the definition's instance.)</summary>
    public static bool Take(Entity? player, string name)
    {
        if (player?.CompositionData == null || Item(name) is not { } item)
            return false;
        var bags = Bags(player);
        for (int i = 0; i < bags.Count; i++)
        {
            ItemDefinition? held = null;
            foreach (var stack in bags[i].Items)
                if (stack.Definition != null && stack.Definition.Guid == item.Guid && stack.Amount >= FixedPoint.One)
                {
                    held = stack.Definition;
                    break;
                }
            if (held == null)
                continue;
            bags[i].RemoveItemByDef(held, FixedPoint.One);
            if (!_takenSaid)
            {
                _takenSaid = true;
                Log.Write($"The first {name} is taken out of the player's inventory {i + 1} of {bags.Count}{(ReferenceEquals(held, item) ? "" : " (held there as another instance of its definition)")}.");
            }
            return true;
        }
        if (!_noneSaid)
        {
            _noneSaid = true;
            Log.Write($"No {name} in the player's {bags.Count} inventories (they hold {string.Join(" / ", bags.Select(b => $"{b.Items.Length} kinds"))}).");
        }
        return false;
    }

    private static bool _noneSaid, _takenSaid;

    /// <summary>Puts the items' names into the game's texts (once, when a world with the items loads). Without it the
    /// items still work: they are named by their keys.</summary>
    public static void Texts()
    {
        if (_named)
            return;
        _named = true;
        foreach (var (key, text) in Names)
            Text(key, text);
    }

    private static bool _worded;

    /// <summary>The words of the contract's datapads, under the keys their definitions name.</summary>
    public static void Words()
    {
        if (_worded)
            return;
        _worded = true;
        foreach (var (key, text) in Lore.Texts())
            Text(key, text);
    }

    /// <summary>An item by what a station's plan calls it: one of the plugin's three by name, a datapad by its id, or
    /// a stock item by its GUID.</summary>
    public static ItemDefinition? Named(string what)
    {
        if (Item(what) is { } own)
            return own;
        string id = Lore.Pads.FirstOrDefault(p => p.Id == what)?.Guid ?? what;
        return Guid.TryParse(id, out var guid) && Singleton<DefinitionManager>.Instance.TryGetDefinition<ItemDefinition>(guid, out var item) ? item : null;
    }

    /// <summary>The inventories of a block (or of anything else).</summary>
    public static List<InventoryComponent> Stores(Entity holder) => Bags(holder);

    private static Dictionary<StringId, ContentText>? _texts;
    private static bool _noTexts;

    /// <summary>Gives the game a text under a key (its base language: every language falls back to it).</summary>
    /// <returns>The key.</returns>
    public static string Text(string key, string text)
    {
        if (_noTexts)
            return key;
        try
        {
            if (_texts == null)
            {
                var source = typeof(TextManager).GetProperty("TextSource", Any)?.GetValue(Singleton<TextManager>.Instance);
                _texts = source?.GetType().GetField("_baseLanguageStrings", Any)?.GetValue(source) as Dictionary<StringId, ContentText>;
            }
            if (_texts == null)
            {
                _noTexts = true;
                Log.Write("The plugin's texts couldn't be given to the game: they show as their keys (AnimalsOfKemik_Trap, ...).");
                return key;
            }
            var id = StringId.Get(key);
            lock (_texts)
                if (!_texts.ContainsKey(id))
                    _texts[id] = new ContentText { Text = text, ContentId = StringId.Get("AnimalsOfKemik") };
        }
        catch (Exception e)
        {
            _noTexts = true;
            Log.Write($"The plugin's texts couldn't be given to the game ({e.Message}): they show as their keys.");
        }
        return key;
    }
}
