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

    /// <summary>One line of manifest.txt or blocks.txt. Kind: material, glass, file, kind, or the GUID of the stock
    /// definition a block's definition is a copy of.</summary>
    private readonly record struct Entry(Guid Id, string File, string Kind)
    {
        public bool Material => Kind is "material" or "glass";
        public Guid? Parent => Guid.TryParse(Kind, out var g) ? g : null;
        public bool Block => Kind == "kind" || Parent != null;
    }

    /// <summary>The plugin's own blocks (Art/blockdefs.py): the seat a saddled Windmare carries, and the same box without a way in.</summary>
    public static readonly Guid SaddlePrefab = new("b3e51f70-6a2c-4c1d-8e0f-5d94a7c30102"), BodyPrefab = new("b3e51f70-6a2c-4c1d-8e0f-5d94a7c30202"),
        SaddleBlock = new("b3e51f70-6a2c-4c1d-8e0f-5d94a7c30107"), BodyBlock = new("b3e51f70-6a2c-4c1d-8e0f-5d94a7c30207");
    /// <summary>The world that is loading or loaded has those blocks.</summary>
    public static volatile bool Blocks;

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
        var blocks = Path.Combine(Folder, "blocks.txt");
        _entries = File.ReadAllLines(manifest).Concat(File.Exists(blocks) ? File.ReadAllLines(blocks) : []).Where(l => l.Length > 0 && l[0] != '#').Select(l => l.Split(" | ")).Select(p => new Entry(Guid.Parse(p[0].Trim()), p[1].Trim(), p[2].Trim())).ToArray();
        foreach (var e in _entries)
            f.Need($"file Content\\Kemik\\{e.File}", () => File.Exists(Path.Combine(Folder, e.File)));
    }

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
        if (ours.Count == 0 && blocks.Count == 0)
        {
            (Ready, Blocks) = (true, has);
            return before; // already in the list
        }
        RegisterFiles();
        var list = ours.Select(e => new DefinitionLoadingData(e.Id, e.Kind == "glass" ? typeof(PBRTransparentMaterialDefinition) : typeof(PBRMaterialDefinition))).ToList();
        list.AddRange(blocks.Where(e => e.Parent == null).Select(e => new DefinitionLoadingData(e.Id, typeof(BlockKindDefinition))));
        // Each copy names the stock definition it is a copy of, and that one has to list its copies.
        foreach (var family in blocks.Where(e => e.Parent != null).GroupBy(e => e.Parent!.Value))
        {
            var parent = known[family.Key];
            foreach (var e in family)
                list.Add(new DefinitionLoadingData(e.Id, parent.Type, PartialDefinitionKind.Copy, parent.Guid));
            list.Add(new DefinitionLoadingData(parent.Guid, parent.Type, [], [.. family.Select(e => e.Id)], parent.PartialKind, parent.BaseGuid, parent.Flags));
        }
        var merged = world.MergeWith(new DefinitionList(list.ToArray()), out _);
        Log.Write($"{ours.Count} materials{(blocks.Count > 0 ? " and the Windmare's seat and body" : "")} added to the world's definitions ({known.Count} -> {merged.Definitions.Count}).");
        (Ready, Blocks) = (true, has || blocks.Count > 0);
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
