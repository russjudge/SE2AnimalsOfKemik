using System.Reflection;
using Keen.Game2.Client.GameSystems.CameraSystems.Adapters;
using Keen.Game2.Client.GameSystems.CameraSystems.Modes;
using Keen.Game2.Simulation.WorldObjects.CubeGrids;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.DCS.Components;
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
    private static Entity? _oursGrid;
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
        (_ours, _oursGrid) = (__instance, __instance.ObservedEntityRootInHierarchy);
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
        // Known already - as long as it still watches the grid it was known by (a ship's camera is never touched).
        if (ReferenceEquals(adapter, _ours))
        {
            if (_oursGrid != null && ReferenceEquals(adapter.ObservedEntityRootInHierarchy, _oursGrid) && _oursGrid.CompositionData != null)
                return true;
            (_ours, _oursGrid, _camera) = (null, null, null);
        }
        var grid = adapter.ObservedEntityRootInHierarchy?.TryGet<CubeGridComponent>();
        if (grid == null)
            return false;
        // Only a grid of one block can be a saddle: a ship's blocks are not gone through every frame.
        if (grid.CubeBlockStorage.CubeBlockCount > 1)
            return false;
        if (grid.DisplayName.RawText == Bodies.SaddleName)
            return true;
        foreach (var block in grid.CubeBlockStorage.GetAllCubeBlocks())
            if (block?.Definition.Guid == Content.SaddleBlock)
                return true;
        return false;
    }

    /// <summary>What the camera looks at, from the seat's block: a little over the rider's head.</summary>
    /// <remarks>The seat's block is tipped forward with the rider (RideLean), about the point the rider sits on. The
    /// camera hangs on that block: the point it looks at and the level it turns about are tipped back here, so that
    /// the view from behind stays as it is. (The game: camera = focus point * (angle, distance).)</remarks>
    private static RelativeTransform Focus()
    {
        var t = Tuning.Current;
        float x = .125f, up = (float)t.RideCameraHeight, ahead = .2f;
        if (!Board.Riding || t.RideLean <= 0)
            return new(new Vector3(x, up, -ahead), Quaternion.Identity);
        float lean = (float)(t.RideLean * Math.PI / 180), c = MathF.Cos(lean), s = MathF.Sin(lean);
        // From the seat's point, in the upright frame, then as the tipped block sees it.
        float du = up - (float)Bodies.SeatHigh, da = ahead - (float)Bodies.SeatAhead;
        return new(new Vector3(x, (float)Bodies.SeatHigh + du * c + da * s, -((float)Bodies.SeatAhead + da * c - du * s)), Quaternion.CreateFromYawPitchRoll(0, lean, 0));
    }

    /// <summary>Every frame: height and distance follow tuning.json while the game runs.</summary>
    public static void Tick()
    {
        if (_ours is not { } adapter)
            return;
        if (!Board.Riding || _oursGrid?.CompositionData == null || !ReferenceEquals(adapter.ObservedEntityRootInHierarchy, _oursGrid))
        {
            if (_oursGrid?.CompositionData == null)
                (_ours, _oursGrid, _camera) = (null, null, null);
            return;
        }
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

    public static void Leave() => (_ours, _oursGrid, _camera) = (null, null, null);
}
