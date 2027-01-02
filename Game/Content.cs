using System.Reflection;
using HarmonyLib;
using Keen.Game2.Simulation.StreamedUI.Categories;
using Keen.VRage.Core.EngineComponents;
using Keen.VRage.Core.Render.Materials.Templates;
using Keen.VRage.Library.Definitions;
using Keen.VRage.Library.Filesystem;
using Keen.VRage.Library.Filesystem.StorageManagers;
using Keen.VRage.Library.Utils;
using SE2Core;

namespace SE2AnimalsOfKemik.Game;

/// <summary>
/// The models, textures and materials. No game file is touched: they sit in Content\Animals beside this DLL and
/// are merged into the list of world definitions when the game asks for it.
/// </summary>
internal static class Content
{
    private const string WorldSet = "World", Mount = "se2animalsofkemik";

    /// <summary>One line of manifest.txt, blocks.txt or items.txt. Kind: material, glass, file, kind, the GUID of the
    /// stock definition this one is a copy of, "like" + the GUID of a stock definition of the same kind (this one is its
    /// own), or "override" + the GUID of the stock definition this one changes.</summary>
    private readonly record struct Entry(Guid Id, string File, string Kind, bool Item = false, bool Relay = false, bool Pad = false, bool Desk = false)
    {
        public bool Material => Kind is "material" or "glass";
        public Guid? Parent => Guid.TryParse(Kind, out var g) ? g : null;
        public Guid? Like => Named("like ");
        public Guid? Changes => Named("override ");
        /// <summary>The stock definition this one needs the game to have.</summary>
        public Guid? Stock => Parent ?? Like ?? Changes;
        public bool Block => !Item && !Relay && !Pad && !Desk && (Kind == "kind" || Parent != null);
        /// <summary>A definition of the block the player builds (relay.txt): all but its files and its material.</summary>
        public bool RelayPart => Relay && Kind != "file" && !Material;
        /// <summary>A definition of the Side Contracts terminal (desk.txt), likewise.</summary>
        public bool DeskPart => Desk && Kind != "file" && !Material;
        private Guid? Named(string word) => Kind.StartsWith(word) && Guid.TryParse(Kind.AsSpan(word.Length), out var g) ? g : null;
    }

    /// <summary>The plugin's own blocks (Art/blockdefs.py): the seat a saddled Windmare carries, and the same box without a way in.</summary>
    public static readonly Guid SaddlePrefab = new("b3e51f70-6a2c-4c1d-8e0f-5d94a7c30102"), BodyPrefab = new("b3e51f70-6a2c-4c1d-8e0f-5d94a7c30202"),
        SaddleBlock = new("b3e51f70-6a2c-4c1d-8e0f-5d94a7c30107"), BodyBlock = new("b3e51f70-6a2c-4c1d-8e0f-5d94a7c30207"),
        VesselPrefab = new("b3e51f70-6a2c-4c1d-8e0f-5d94a7c30302"), VesselBlock = new("b3e51f70-6a2c-4c1d-8e0f-5d94a7c30307");
    /// <summary>The three items (Art/itemdefs.py), and the two throws.</summary>
    public static readonly Guid TrapItem = new("b3e51f70-6a2c-4c1d-8e0f-5d94a7c50101"), VesselItem = new("b3e51f70-6a2c-4c1d-8e0f-5d94a7c50201"), SaddleItem = new("b3e51f70-6a2c-4c1d-8e0f-5d94a7c50301"),
        TrapThrow = new("b3e51f70-6a2c-4c1d-8e0f-5d94a7c50110"), VesselThrow = new("b3e51f70-6a2c-4c1d-8e0f-5d94a7c50210"), SaddleThrow = new("b3e51f70-6a2c-4c1d-8e0f-5d94a7c50310");
    /// <summary>The Synapsis Inhibitor Relay, a block the player builds (Art/blockdefs.py): its block definition and its two compositions.</summary>
    public static readonly Guid RelayBlock = new("b3e51f70-6a2c-4c1d-8e0f-5d94a7c30408"), RelayServer = new("b3e51f70-6a2c-4c1d-8e0f-5d94a7c30406"), RelayClient = new("b3e51f70-6a2c-4c1d-8e0f-5d94a7c30407");
    /// <summary>The Side Contracts terminal, a block the plugin puts up itself (Art/blockdefs.py): its block definition and its server prefab.</summary>
    public static readonly Guid DeskBlock = new("b3e51f70-6a2c-4c1d-8e0f-5d94a7c30507"), DeskPrefab = new("b3e51f70-6a2c-4c1d-8e0f-5d94a7c30503");
    /// <summary>The world that is loading or loaded has the Side Contracts terminal.</summary>
    public static volatile bool Desk;
    /// <summary>The world that is loading or loaded has those blocks.</summary>
    public static volatile bool Blocks;
    /// <summary>The world that is loading or loaded has the relay block.</summary>
    public static volatile bool Relay;
    /// <summary>The contract's datapads are items of this world.</summary>
    public static volatile bool Pads;
    /// <summary>The world that is loading or loaded has the items.</summary>
    public static volatile bool Items;

    private static readonly object Gate = new();
    private static Entry[] _entries = [];
    private static MethodBase? _fileHandle;
    private static PropertyInfo? _nativeFiles;
    private static FieldInfo? _mountedLists, _locatorList;

    public static string Folder => Path.Combine(Path.GetDirectoryName(typeof(Content).Assembly.Location) ?? AppContext.BaseDirectory, "Content", "Kemik");
    /// <summary>The world that is loading or loaded has our materials.</summary>
    public static volatile bool Ready;

    public static bool Has(string name) => _entries.Any(e => e.File == name + ".vrm");
    public static Guid Model(string name) => _entries.First(e => e.File == name + ".vrm").Id;
    /// <summary>An animal's picture for a screen (Art\pictures.ps1), if there is one.</summary>
    public static Guid[] Pictures => _entries.Where(e => e.File.EndsWith("Pic.dds", StringComparison.Ordinal)).Select(e => e.Id).ToArray();
    /// <summary>A file of the plugin's by its name, if it is there.</summary>
    public static Guid? Named(string name) => _entries.FirstOrDefault(e => e.File == name) is { File: not null } e ? e.Id : null;
    public static Guid? Picture(string name) => _entries.FirstOrDefault(e => e.File == name + "Pic.dds") is { File: not null } e ? e.Id : null;

    public static void Declare(Feature f)
    {
        f.Postfix(typeof(ProjectBasedDefinitionSetManagerComponent), "GetDefinitionLocator", typeof(Content), nameof(LocatorPostfix));
        _mountedLists = f.NeedField(typeof(ProjectBasedDefinitionSetManagerComponent), "_mountedLists");
        _fileHandle = f.NeedMethod(typeof(FileHandle), "CreateNormalizedFileHandle", new[] { typeof(RootPath), typeof(string) });
        _nativeFiles = f.NeedProperty("Keen.VRage.Library.Filesystem.NativeFileSystem", "Instance");
        _locatorList = typeof(DefinitionListLocator).GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).FirstOrDefault(x => x.FieldType == typeof(DefinitionList));
        f.Need("the list inside DefinitionListLocator", () => _locatorList != null);

        var manifest = Path.Combine(Folder, "manifest.txt");
        f.Need("file Content\\Kemik\\manifest.txt", () => File.Exists(manifest));
        if (!File.Exists(manifest))
            return;
        // blocks.txt may be missing: then the animals have no bodies and the rider is carried, nothing else.
        // items.txt too: then trap, containment and saddle are not items, and the test keys make them as before.
        // relay.txt too: then there is no Synapsis Inhibitor Relay to build.
        // pads.txt too: then the contract's stations have no datapads and their screens no pictures.
        // desk.txt too: then there is no Side Contracts terminal, and the contract is accepted with the plugin's own key.
        string blocks = Path.Combine(Folder, "blocks.txt"), items = Path.Combine(Folder, "items.txt"), relay = Path.Combine(Folder, "relay.txt"), pads = Path.Combine(Folder, "pads.txt"), desk = Path.Combine(Folder, "desk.txt");
        _entries = Read(manifest, false).Concat(File.Exists(blocks) ? Read(blocks, false) : []).Concat(File.Exists(items) ? Read(items, true) : [])
            .Concat(File.Exists(relay) ? Read(relay, false).Select(e => e with { Relay = true }) : [])
            .Concat(File.Exists(pads) ? Read(pads, false).Select(e => e with { Pad = true }) : [])
            .Concat(File.Exists(desk) ? Read(desk, false).Select(e => e with { Desk = true }) : []).ToArray();
        // (One GUID for two things: the game would be handed the wrong one - a definition where a picture is asked
        // for stops it. The later of the two is left out, and said.)
        var twice = _entries.GroupBy(e => e.Id).Where(g => g.Count() > 1).ToList();
        foreach (var g in twice)
            Log.Write($"Content\\Kemik: {string.Join(" and ", g.Select(e => e.File))} have one GUID ({g.Key}); only {g.First().File} is used.");
        if (twice.Count > 0)
            _entries = _entries.GroupBy(e => e.Id).Select(g => g.First()).ToArray();
        foreach (var e in _entries)
            f.Need($"file Content\\Kemik\\{e.File}", () => File.Exists(Path.Combine(Folder, e.File)));
    }

    private static IEnumerable<Entry> Read(string file, bool item) =>
        File.ReadAllLines(file).Where(l => l.Length > 0 && l[0] != '#').Select(l => l.Split(" | ")).Select(p => new Entry(Guid.Parse(p[0].Trim()), p[1].Trim(), p[2].Trim(), item));

    /// <summary>Runs after every other plugin's patch and adds to their result, so that all their things stay.</summary>
    [HarmonyPriority(Priority.Last)]
    private static void LocatorPostfix(string setName, ProjectBasedDefinitionSetManagerComponent __instance, ref IDefinitionObjectBuilderLocator __result)
    {
        if (setName != WorldSet)
            return;
        var before = __result;
        __result = Hooks.Models.Run(() => { lock (Gate) return WithOurs(__instance, before); }, before);
    }

    private static IDefinitionObjectBuilderLocator WithOurs(ProjectBasedDefinitionSetManagerComponent manager, IDefinitionObjectBuilderLocator before)
    {
        var world = before is DefinitionListLocator l
            ? (DefinitionList)_locatorList!.GetValue(l)!
            : ((Dictionary<string, DefinitionList>)_mountedLists!.GetValue(manager)!)[WorldSet];
        var known = world.Definitions;
        var ours = _entries.Where(e => e.Material && !known.ContainsKey(e.Id)).ToList();
        // The blocks are copies of the stock seat's definitions. A bad entry would stop every world from loading, so if
        // one of those is gone from this build of the game the blocks are left out.
        var blocks = _entries.Where(e => e.Block).ToList();
        var gone = blocks.Where(e => e.Parent is { } p && !known.ContainsKey(p)).Select(e => e.Parent!.Value).Distinct().ToList();
        if (gone.Count > 0)
            Log.Write($"The Windmare's seat and body are left out: this game build no longer has {string.Join(", ", gone)}.");
        bool has = blocks.Count > 0 && known.ContainsKey(SaddlePrefab);
        if (gone.Count > 0 || has)
            blocks.Clear();
        // The same for the three items: all of them, or none.
        var items = _entries.Where(e => e.Item && e.Stock != null).ToList();
        var lost = items.Where(e => !known.ContainsKey(e.Stock!.Value)).Select(e => e.Stock!.Value).Distinct().ToList();
        if (lost.Count > 0)
            Log.Write($"Trap, containment and saddle are not items here (the test keys make them instead): this game build no longer has {string.Join(", ", lost)}.");
        bool hasItems = items.Count > 0 && known.ContainsKey(TrapItem);
        // (Without the plugin's own throw they would be things that can be made and thrown, and do nothing.)
        if (lost.Count > 0 || hasItems || !Hooks.Items.On)
            items.Clear();
        // And for the relay block.
        var relay = _entries.Where(e => e.RelayPart).ToList();
        var missing = relay.Where(e => e.Parent is { } p && !known.ContainsKey(p)).Select(e => e.Parent!.Value).Distinct().ToList();
        if (missing.Count > 0)
            Log.Write($"The Synapsis Inhibitor Relay is left out: this game build no longer has {string.Join(", ", missing)}.");
        bool hasRelay = relay.Count > 0 && known.ContainsKey(RelayBlock);
        if (missing.Count > 0 || hasRelay)
            relay.Clear();
        // And for the Side Contracts terminal.
        var desk = _entries.Where(e => e.DeskPart).ToList();
        var absent = desk.Where(e => e.Parent is { } p && !known.ContainsKey(p)).Select(e => e.Parent!.Value).Distinct().ToList();
        if (absent.Count > 0)
            Log.Write($"The Side Contracts terminal is left out: this game build no longer has {string.Join(", ", absent)}.");
        bool hasDesk = desk.Count > 0 && known.ContainsKey(DeskBlock);
        if (absent.Count > 0 || hasDesk)
            desk.Clear();
        // And for the contract's datapads: copies of the game's base datapad.
        var pads = _entries.Where(e => e.Pad && e.Parent != null).ToList();
        bool hasPads = pads.Count > 0 && known.ContainsKey(pads[0].Id);
        if (pads.Any(e => !known.ContainsKey(e.Parent!.Value)))
        {
            Log.Write("The contract's datapads are left out: this game build no longer has its base datapad.");
            pads.Clear();
        }
        else if (hasPads)
            pads.Clear();
        if (ours.Count == 0 && blocks.Count == 0 && items.Count == 0 && relay.Count == 0 && pads.Count == 0 && desk.Count == 0)
        {
            (Ready, Blocks, Items, Relay, Pads, Desk) = (true, has, hasItems, hasRelay, hasPads, hasDesk);
            if (Pads)
                Gear.Words();
            return before; // already in the list
        }
        RegisterFiles();
        var list = ours.Select(e => new DefinitionLoadingData(e.Id, e.Kind == "glass" ? typeof(PBRTransparentMaterialDefinition) : typeof(PBRMaterialDefinition))).ToList();
        var added = blocks.Concat(items).Concat(relay).Concat(pads).Concat(desk).ToList();
        list.AddRange(added.Where(e => e.Kind == "kind").Select(e => new DefinitionLoadingData(e.Id, typeof(BlockKindDefinition))));
        list.AddRange(added.Where(e => e.Kind == "group").Select(e => new DefinitionLoadingData(e.Id, typeof(BlockGroupDefinition))));
        list.AddRange(added.Where(e => e.Kind == "density").Select(e => new DefinitionLoadingData(e.Id, typeof(Keen.Game2.Simulation.WorldObjects.CubeBlocks.CubeBlockDensityDefinition))));
        list.AddRange(added.Where(e => e.Like != null).Select(e => new DefinitionLoadingData(e.Id, known[e.Like!.Value].Type)));
        // Each copy names the stock definition it is a copy of, each change the one it changes, and that one has to
        // list them.
        foreach (var family in added.Where(e => e.Parent != null || e.Changes != null).GroupBy(e => (e.Parent ?? e.Changes)!.Value))
        {
            var stock = known[family.Key];
            foreach (var e in family)
                list.Add(new DefinitionLoadingData(e.Id, stock.Type, e.Changes != null ? PartialDefinitionKind.Override : PartialDefinitionKind.Copy, stock.Guid));
            list.Add(new DefinitionLoadingData(stock.Guid, stock.Type, [.. family.Where(e => e.Changes != null).Select(e => e.Id)], [.. family.Where(e => e.Parent != null).Select(e => e.Id)],
                stock.PartialKind, stock.BaseGuid, stock.Flags));
        }
        var merged = world.MergeWith(new DefinitionList(list.ToArray()), out _);
        Log.Write($"{ours.Count} materials{(blocks.Count > 0 ? ", the Windmare's seat and body and the containment's" : "")}{(items.Count > 0 ? ", the three items (trap, containment, saddle) with their Gear Forge recipes" : "")}{(relay.Count > 0 ? ", the Synapsis Inhibitor Relay block" : "")}{(desk.Count > 0 ? ", the Side Contracts terminal" : "")}{(pads.Count > 0 ? $", {pads.Count} datapads of the contract" : "")} added to the world's definitions ({known.Count} -> {merged.Definitions.Count}).");
        (Ready, Blocks, Items, Relay, Pads, Desk) = (true, has || blocks.Count > 0, hasItems || items.Count > 0, hasRelay || relay.Count > 0, hasPads || pads.Count > 0, hasDesk || desk.Count > 0);
        if (Items)
            Gear.Texts();
        if (Pads)
            Gear.Words();
        return new DefinitionListLocator(merged);
    }

    /// <summary>Makes our folder readable through the game's own file system and names each file's GUID.</summary>
    private static void RegisterFiles()
    {
        var content = ContentStorageManager.Instance;
        var cache = Singleton<FileSystem>.Instance.ContentCache;
        if (!content.FileExists(Path.Combine(Mount, "manifest.txt")))
            content.MountPath(Mount, new LocalFileReader(Folder, (IFileReader)_nativeFiles!.GetValue(null)!), ignoreCaches: true);
        foreach (var e in _entries.Where(e => e.File != "-"))
        {
            Guid guid = e.Id;
            var handle = new ResourceHandle(in guid);
            if (!cache.TryTranslateResourceHandle(handle, out _))
                cache.SetMapping(handle, (FileHandle)_fileHandle!.Invoke(null, new object[] { RootPath.Content, Path.Combine(Mount, e.File) })!);
        }
    }
}
