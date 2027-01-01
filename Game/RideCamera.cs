using System.Reflection;
using Keen.Game2.Client.GameSystems.CameraSystems.Adapters;
using Keen.Game2.Client.GameSystems.CameraSystems.Modes;
using Keen.Game2.Simulation.WorldObjects.CubeGrids;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.Library.Mathematics;
using SE2Core;

namespace SE2AnimalsOfKemik.Game;

/// <summary>
/// Third person while riding. The game puts its camera where it would for a ship the size of the saddle's box: close,
/// and high above it. Here it goes behind the rider, a little over their head (tuning.json: RideCamera...).
/// Client thread.
/// </summary>
internal static class RideCamera
{
    private static FieldInfo? _adapter;
    private static CubeGridThirdPersonAdapterComponent? _ours;
    private static ThirdPersonCameraComponent? _camera;
    private static double _back;
    private static bool _said;

    public static void Declare(Feature f)
    {
        f.Postfix(typeof(CubeGridThirdPersonAdapterComponent), "Init", typeof(RideCamera), nameof(AdapterReady));
        f.Postfix(typeof(ThirdPersonCameraComponent), "GetDefaultCameraDistance", typeof(RideCamera), nameof(Distance));
        f.Postfix(typeof(ThirdPersonCameraComponent), "GetDefaultCameraAngle", typeof(RideCamera), nameof(Angle));
        _adapter = f.NeedField(typeof(ThirdPersonCameraComponent), "_thirdPersonAdapter");
    }

    /// <summary>The camera of a seat has been set up: if it is a saddle, it looks at the rider's head from now on.</summary>
    private static void AdapterReady(CubeGridThirdPersonAdapterComponent __instance)
    {
        if (!Saddle(__instance))
            return;
        _ours = __instance;
        __instance.RelativeTransform = Focus();
        if (!_said)
        {
            _said = true;
            Log.Write("The camera behind the rider is set.");
        }
    }

    private static void Distance(ThirdPersonCameraComponent __instance, ref float __result)
    {
        if (!Riding(__instance))
            return;
        (_camera, _back) = (__instance, Tuning.Current.RideCameraBack);
        __result = (float)_back;
    }

    /// <summary>The game's angles here are degrees.</summary>
    private static void Angle(ThirdPersonCameraComponent __instance, ref Vector3 __result)
    {
        if (Riding(__instance))
            __result = new Vector3(0, (float)Tuning.Current.RideCameraPitch, 0);
    }

    private static bool Riding(ThirdPersonCameraComponent camera) => _adapter?.GetValue(camera) is CubeGridThirdPersonAdapterComponent a && Saddle(a);

    private static bool Saddle(CubeGridThirdPersonAdapterComponent adapter)
    {
        if (ReferenceEquals(adapter, _ours))
            return true;
        var grid = adapter.ObservedEntityRootInHierarchy?.TryGet<CubeGridComponent>();
        if (grid == null)
            return false;
        if (grid.DisplayName.RawText == Bodies.SaddleName)
            return true;
        foreach (var block in grid.CubeBlockStorage.GetAllCubeBlocks())
            if (block?.Definition.Guid == Content.SaddleBlock)
                return true;
        return false;
    }

    /// <summary>What the camera looks at, from the seat's block: a little over the rider's head.</summary>
    private static RelativeTransform Focus() => new(new Vector3(.125f, (float)Tuning.Current.RideCameraHeight, -.2f), Quaternion.Identity);

    /// <summary>Every frame: height and distance follow tuning.json while the game runs.</summary>
    public static void Tick()
    {
        if (_ours is not { } adapter)
            return;
        adapter.RelativeTransform = Focus();
        if (_camera is { } camera && _back != Tuning.Current.RideCameraBack)
        {
            _back = Tuning.Current.RideCameraBack;
            if (camera.Entity?.CompositionData != null)
                camera.ForceDistance((float)_back);
            else
                _camera = null;
        }
    }

    public static void Leave() => (_ours, _camera) = (null, null);
}
