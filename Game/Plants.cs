using System.Threading;
using Keen.Game2.Client.GameSystems.Render;
using Keen.VRage.Game.Client.Render;
using SE2Core;

namespace SE2AnimalsOfKemik.Game;

/// <summary>A guard against a way the game stops. A tree that was once knocked about is kept by the game as a thing of
/// its own. When the ground it stands in is changed (rock raised for a station), the server breaks that tree at
/// once and tells every client so - also a client on whose side the tree is not in the scene, and so has no model
/// to show. The game's own step then hides the parts of a model that is not there: the drawing thread finds
/// nothing by that number and the game stops ("KeyNotFoundException: EntityMaterialsComponent"; before it the
/// game's own complaint "RenderModelEntity not initialized - signal received when entity is out of scene").
/// Here that step is left out in exactly that case: there is nothing to hide, and the tree is taken away by the
/// server in the same breath.</summary>
internal static class Plants
{
    private static int _spared;

    public static void Declare(Feature f) =>
        f.Prefix(typeof(PlanetFloraEntityRenderComponent), "OnFractureIntegrityChanged", typeof(Plants), nameof(Shown));

    /// <summary>False (the game's step is left out) only for a plant that has no model in the scene.</summary>
    private static bool Shown(ModelRenderBaseComponent __instance)
    {
        if (__instance.RenderModelEntity.IsValid)
            return true;
        if (Interlocked.Increment(ref _spared) == 1)
            Log.Write("A plant was broken where it is not drawn (the ground under it was changed): the game's step for it is left out, as it would have stopped the game. (Logged once.)");
        return false;
    }
}
