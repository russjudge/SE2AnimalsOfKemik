using Keen.VRage.Core.EngineComponents.Utils;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Library.Memory;
using Keen.VRage.Library.Utils;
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

    /// <summary>A block's "precise" collider, the one the game works its mount points out from (a block model without
    /// one attaches to nothing): here the same box, as a mesh, all of it the model's one material.</summary>
    public static (byte[] Collider, Keen.VRage.Core.Model.MeshMaterialId[] Materials) PreciseBox(Vector3 lo, Vector3 hi, string material)
    {
        var physics = _physics;
        var corners = new Vector3[8];
        for (int i = 0; i < 8; i++) corners[i] = new Vector3((i & 1) == 0 ? lo.X : hi.X, (i & 2) == 0 ? lo.Y : hi.Y, (i & 4) == 0 ? lo.Z : hi.Z);
        // two triangles a side, counter-clockwise seen from outside
        int[] quads = [0, 4, 6, 2, 1, 3, 7, 5, 0, 1, 5, 4, 2, 6, 7, 3, 0, 2, 3, 1, 4, 5, 7, 6];
        var at = new List<Vector3>(); var normals = new List<Vector3>(); var index = new List<int>();
        for (int q = 0; q < 6; q++)
        {
            Vector3 a = corners[quads[q * 4]], b = corners[quads[q * 4 + 1]], c = corners[quads[q * 4 + 2]], d = corners[quads[q * 4 + 3]];
            var n = Vector3.Normalize(Vector3.Cross(b - a, c - a));
            int first = at.Count;
            at.AddRange([a, b, c, d]); normals.AddRange([n, n, n, n]);
            index.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
        }
        var vertices = new Keen.VRage.Core.Model.Data.VertexData
        {
            Vertices = at.ToArray(), Normals = normals.Select(n => Keen.VRage.Core.Render.VertexFormatHelper.PackNormalB4(n)).ToArray(),
            Tangents = normals.Select(_ => Keen.VRage.Core.Render.VertexFormatHelper.PackTangentSignB4(new Vector4(1, 0, 0, 1))).ToArray(),
            TexCoords = at.Select(_ => new HalfVector2(new Vector2(.5f, .5f))).ToArray(), TriangleIndices = index.ToArray(),
        };
        var id = new Keen.VRage.Core.Model.MeshMaterialId(material);
        var mesh = new Keen.VRage.Core.Model.Data.MeshData { Parts = [new Keen.VRage.Core.Model.Data.MeshData.Part { PartId = new Keen.VRage.Core.Model.MeshPartId(material), Material = id, IndicesCount = index.Count }], Sections = [] };
        using var used = Keen.VRage.Library.Memory.Buffer.Inline8<Keen.VRage.Core.Model.MeshMaterialId>("PreciseBox");
        using IPhysicsCollider built = physics.Colliders.BuildFromModel(in vertices, in mesh, used);
        IPhysicsCollider one = built;
        using Buffer<byte> bytes = default;
        physics.Colliders.SerializeColliders(new ReadOnlySpan<IPhysicsCollider>(in one), bytes);
        var map = new Keen.VRage.Core.Model.MeshMaterialId[used.Count];
        for (int i = 0; i < used.Count; i++) map[i] = used[i];
        return (bytes.Data.ToArray(), map);
    }

    public static byte[] Box(Vector3 half, Vector3 middle = default)
    {
        var physics = _physics;
        var args = new BoxColliderArgs(new OrientedBoundingBox(middle, half, Quaternion.Identity));
        args.ConvexParameters.BuildMassProperties = true;
        using var b = physics.Colliders.AllocateBox(args);
        IPhysicsCollider one = b;
        physics.Colliders.SetScaledMassProperties(one);
        using Buffer<byte> bytes = default;
        physics.Colliders.SerializeColliders(new ReadOnlySpan<IPhysicsCollider>(in one), bytes);
        return bytes.Data.ToArray();
    }
}
