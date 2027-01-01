using Keen.VRage.Core.EngineComponents.Utils;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Library.Memory;
using Keen.VRage.Physics;
using Keen.VRage.Physics.Colliders;
using Keen.VRage.Physics.Havok;

/// <summary>Collision shapes, made by the game's own physics outside the game (as Art/BlockBuilder does).</summary>
static class Colliders
{
    static IVRagePhysics _physics;

    public static void Start()
    {
        var physics = VRageHavok.Create((s, m) => { if (s >= Keen.VRage.Library.Diagnostics.LogSeverity.Warning) Console.WriteLine($"  physics {s}: {m}"); });
        // the engine part keeps its services in its own execution context; work inside that one
        var inner = ((Keen.VRage.DCS.Components.Component)physics).Entity.Get<SelfContainedEngineComponent>();
        ExecutionContext.Restore((ExecutionContext)typeof(SelfContainedEngineComponent).GetField("_context", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(inner));
        if (!BumpAllocator.Instance.Initialized) BumpAllocator.Instance.Initialize();
        _physics = physics;
    }

    public static byte[] Box(Vector3 half)
    {
        var physics = _physics;
        var args = new BoxColliderArgs(new OrientedBoundingBox(Vector3.Zero, half, Quaternion.Identity));
        args.ConvexParameters.BuildMassProperties = true;
        using var b = physics.Colliders.AllocateBox(args);
        IPhysicsCollider one = b;
        physics.Colliders.SetScaledMassProperties(one);
        using Buffer<byte> bytes = default;
        physics.Colliders.SerializeColliders(new ReadOnlySpan<IPhysicsCollider>(in one), bytes);
        return bytes.Data.ToArray();
    }
}
