// Usage: ModelBuilder <Game2 folder> <fbx folder> <output folder> <model name> <box min x,y,z> <box max x,y,z>
// The box, in metres, is what the model is for collisions, for the cells it takes and for where neighbours attach.
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Loader;

// lets the engine's physics run on its own, outside the game
AppContext.SetData("Keen.VRage.Library.UsePerExecutionContextSingletons", true);
AppContext.SetData("Keen.VRage.Library.DefaultMetadataContextAssemblies", "VRage.Core;VRage.Core.Game;VRage.Physics");
var game = args[0];
AssemblyLoadContext.Default.Resolving += (c, n) => { var p = Path.Combine(game, n.Name + ".dll"); return File.Exists(p) ? c.LoadFromAssemblyPath(p) : null; };
AssemblyLoadContext.Default.ResolvingUnmanagedDll += (a, n) => { foreach (var f in new[] { n, n + ".dll", n.Replace(".dll", "") + "64.dll" }) if (NativeLibrary.TryLoad(Path.Combine(game, f), out var h)) return h; return 0; };
Environment.SetEnvironmentVariable("PATH", game + ";" + Environment.GetEnvironmentVariable("PATH"));
return Go(args);

// Apart, so that nothing of the game is looked up before its folder is known.
[MethodImpl(MethodImplOptions.NoInlining)]
static int Go(string[] a)
{
    float[] P(string s) => s.Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray();
    return Builder.Run(a[1], a[2], a[3], P(a[4]), P(a[5]));
}
