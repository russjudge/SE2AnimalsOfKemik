// VrmBuilder <Game2 folder> inspect <file.vrm>
// VrmBuilder <Game2 folder> build <mesh.bin> <out.vrm>
// VrmBuilder <Game2 folder> item <Name.mesh> <Name.anim> <movement> <first|last|frame> <size> <out.vrm> <material GUIDs>
// VrmBuilder <Game2 folder> moving <Name.mesh> <Name.anim> <out.vrm> <material GUIDs>     only what moves: the rest is a block's model
// VrmBuilder <Game2 folder> block <Name.mesh> <Name.anim> <movement> <first|last|frame> <out.vrm> <x,y,z of the box's low corner> <of its high corner> <material GUIDs>
using System.Runtime.InteropServices;
using System.Runtime.Loader;
AppContext.SetData("Keen.VRage.Library.DefaultMetadataContextAssemblies", "VRage.Core;VRage.Core.Game;VRage.Physics");
var game = args[0];
if (args[1] is "item" or "block")   // lets the engine's physics run on its own, outside the game (for the collider)
{
    AppContext.SetData("Keen.VRage.Library.UsePerExecutionContextSingletons", true);
    Environment.SetEnvironmentVariable("PATH", game + ";" + Environment.GetEnvironmentVariable("PATH"));
}
AssemblyLoadContext.Default.Resolving += (c, n) => { var p = Path.Combine(game, n.Name + ".dll"); return File.Exists(p) ? c.LoadFromAssemblyPath(p) : null; };
AssemblyLoadContext.Default.ResolvingUnmanagedDll += (a, n) => { foreach (var f in new[] { n, n + ".dll", n.Replace(".dll", "") + "64.dll" }) if (NativeLibrary.TryLoad(Path.Combine(game, f), out var h)) return h; return 0; };
return Vrm.Run(args[1..]);
