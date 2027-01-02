using Keen.VRage.Core.Model;
using Keen.VRage.Core.Model.Data;
using Keen.VRage.Core.Model.Serialization;
using Keen.VRage.Core.Render;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Library.Memory;
using Keen.VRage.Library.Utils;

static class Vrm
{
    public static int Run(string[] a)
    {
        // (section=Name:x,y,z:x,y,z - every triangle of a block's model inside that box, metres about the model's own
        // origin, is a section of its mesh with that name: what the game lights up where the block is used.)
        if (a.FirstOrDefault(x => x.StartsWith("section=")) is { } given)
        {
            _sectionGiven = given["section=".Length..];
            a = a.Where(x => !x.StartsWith("section=")).ToArray();
        }
        if (a[0] is "item" or "block") Colliders.Start();
        else if (!BumpAllocator.Instance.Initialized) BumpAllocator.Instance.Initialize();
        return a[0] == "inspect" ? Inspect(a[1])
            : a[0] == "item" ? Item(a[1], a[2], a[3], a[4], float.Parse(a[5], System.Globalization.CultureInfo.InvariantCulture), a[6], a[7..].Select(Guid.Parse).ToArray())
            : a[0] == "moving" ? Build(a[1], a[3], a[4..].Select(Guid.Parse).ToArray(), Moving(a[2]))
            // (block, with two more corners before the materials: the box it collides with, about the model's own origin)
            : a[0] == "block" && a.Length > 10 && a[8].Contains(',') ? Item(a[1], a[2], a[3], a[4], 1, a[5], a[10..].Select(Guid.Parse).ToArray(), Corner(a[6]), Corner(a[7]), Corner(a[8]), Corner(a[9]))
            : a[0] == "block" ? Item(a[1], a[2], a[3], a[4], 1, a[5], a[8..].Select(Guid.Parse).ToArray(), Corner(a[6]), Corner(a[7]))
            : Build(a[1], a[2], a[3..].Select(Guid.Parse).ToArray());
    }

    /// <summary>Writes a model that doesn't move, for an item in the hand or lying on the ground: the skinned model held in
    /// one frame of one movement, its middle at the origin, in the given size, with a box to collide with.</summary>
    /// <summary>Which bones of a movement file ever move, in any of its movements. (A model whose lights are switched
    /// by the size of their bones: what never moves is the cabinet, what moves are the lights.)</summary>
    static bool[] Moving(string movements)
    {
        using var m = new BinaryReader(File.OpenRead(movements));
        m.ReadBytes(4); int nb = m.ReadInt32(), nc = m.ReadInt32();
        for (int i = 0; i < nb; i++) { m.ReadBytes(m.ReadInt32()); m.ReadBytes(12); }
        var moving = new bool[nb]; float[] first = null;
        for (int c = 0; c < nc; c++)
        {
            m.ReadBytes(m.ReadInt32());
            int frames = m.ReadInt32(); m.ReadBytes(24);
            var all = new float[frames * nb * 10];
            System.Buffer.BlockCopy(m.ReadBytes(frames * nb * 40), 0, all, 0, frames * nb * 40);
            first ??= all[..(nb * 10)];
            for (int f = 0; f < frames; f++)
                for (int b = 0; b < nb; b++)
                    for (int k = 0; k < 10 && !moving[b]; k++)
                        if (Math.Abs(all[(f * nb + b) * 10 + k] - first[b * 10 + k]) > 1e-4f) moving[b] = true;
        }
        return moving;
    }

    // (as it was given: a field of one of the game's own kinds here would ask for the game's files before
    // Program has said where they are)
    static string _sectionGiven;

    static Vector3 Corner(string s) { var p = s.Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); return new Vector3(p[0], p[1], p[2]); }

    /// <summary>With lo and hi: a block's model instead. The model stands on the floor of that box (metres about the
    /// block's own middle, every face on a plane 0.125 + k * 0.25 as the game's cells are), in the middle of it, and the
    /// box is what it collides with - and what the game works out the block's cells from.</summary>
    /// <summary>With hitLo and hitHi too: what it collides with is that box (metres about the model's own origin, the
    /// middle of what it stands on) - an author's own collision box; the block's cells are still worked out from lo and hi.</summary>
    static int Item(string source, string movements, string clip, string which, float scale, string output, Guid[] materials, Vector3? lo = null, Vector3? hi = null,
        Vector3? hitLo = null, Vector3? hitHi = null)
    {
        float[] pose = null;
        // A block's model is what never moves; the plugin draws what moves over it (mode "moving").
        var moves = lo != null ? Moving(movements) : null;
        using (var m = new BinaryReader(File.OpenRead(movements)))
        {
            m.ReadBytes(4); int nb = m.ReadInt32(), nc = m.ReadInt32();
            for (int i = 0; i < nb; i++) { m.ReadBytes(m.ReadInt32()); m.ReadBytes(12); }
            for (int c = 0; c < nc; c++)
            {
                var cn = System.Text.Encoding.UTF8.GetString(m.ReadBytes(m.ReadInt32()));
                int frames = m.ReadInt32(); m.ReadBytes(24);
                var all = m.ReadBytes(frames * nb * 40);
                if (cn != clip) continue;
                pose = new float[nb * 10];
                System.Buffer.BlockCopy(all, (which == "last" ? frames - 1 : which == "first" ? 0 : Math.Min(int.Parse(which), frames - 1)) * nb * 40, pose, 0, nb * 40);
            }
        }
        if (pose == null) throw new ArgumentException($"{movements} has no movement '{clip}'");
        using var f = new BinaryReader(File.OpenRead(source));
        var name = Path.GetFileNameWithoutExtension(output);
        int bones = f.ReadInt32(), lods = f.ReadInt32(), parts = f.ReadInt32();
        if (materials.Length < parts) throw new ArgumentException($"{name} has {parts} parts: give as many materials");
        var heads = new Vector3[bones];
        for (int i = 0; i < bones; i++) { f.ReadBytes(f.ReadInt32()); f.ReadInt32(); heads[i] = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle()); }
        string[] partNames = parts == 1 ? [name] : [name, name + "_glass"];
        var data = new (VertexData V, int[] Counts)[lods];
        var cut = new (int Offset, int Count)[lods];
        (string Name, Vector3 Lo, Vector3 Hi)? _section = _sectionGiven?.Split(':') is { Length: 3 } sp && lo != null ? (sp[0], Corner(sp[1]), Corner(sp[2])) : null;
        Vector3 min = new(float.MaxValue), max = new(float.MinValue);
        for (int l = 0; l < lods; l++)
        {
            int n = f.ReadInt32();
            var counts = new int[parts];
            for (int p = 0; p < parts; p++) counts[p] = f.ReadInt32();
            var at = new Vector3[n]; var normals = new Vector3[n]; var tangents = new Vector4[n]; var uv = new HalfVector2[n];
            var lively = new bool[n];
            var r = new float[20];
            for (int i = 0; i < n; i++)
            {
                for (int k = 0; k < 20; k++) r[k] = f.ReadSingle();
                Vector3 v = new(r[0], r[1], r[2]), nr = new(r[3], r[4], r[5]), tg = new(r[6], r[7], r[8]), P = default, N = default, T = default;
                float sum = 0;
                for (int k = 0; k < 4; k++)
                {
                    float wgt = r[16 + k]; int o = (int)r[12 + k] * 10;
                    if (wgt <= 0) continue;
                    if (moves != null && moves[o / 10]) lively[i] = true;
                    var q = new Quaternion(pose[o + 3], pose[o + 4], pose[o + 5], pose[o + 6]);
                    Vector3 size = new(pose[o + 7], pose[o + 8], pose[o + 9]), safe = new(Math.Max(Math.Abs(size.X), 1e-6f), Math.Max(Math.Abs(size.Y), 1e-6f), Math.Max(Math.Abs(size.Z), 1e-6f));
                    P += wgt * (Vector3.Transform((v - heads[o / 10]) * size, q) + new Vector3(pose[o], pose[o + 1], pose[o + 2]));
                    N += wgt * Vector3.Transform(nr / safe, q); T += wgt * Vector3.Transform(tg * size, q);
                    sum += wgt;
                }
                at[i] = sum > 0 ? P / sum : v;
                normals[i] = N.LengthSquared() > 1e-12f ? Vector3.Normalize(N) : Vector3.Up;
                var t3 = T.LengthSquared() > 1e-12f ? Vector3.Normalize(T) : Vector3.Right;
                tangents[i] = new Vector4(t3.X, t3.Y, t3.Z, r[9]);
                uv[i] = new HalfVector2(new Vector2(r[10], r[11]));
            }
            // What the frame shrinks to nothing (the trap's field before it is thrown) is left out.
            var kept = new List<int>(); var keptCounts = new int[parts];
            bool Inside(int i) => _section is { } s && at[i].X >= s.Lo.X && at[i].Y >= s.Lo.Y && at[i].Z >= s.Lo.Z && at[i].X <= s.Hi.X && at[i].Y <= s.Hi.Y && at[i].Z <= s.Hi.Z;
            for (int p = 0; p < parts; p++)
            {
                // (the section's triangles come last in the first part: one run of the part's indices)
                var last = new List<int>();
                for (int t = 0; t < counts[p] / 3; t++)
                {
                    int a = f.ReadInt32(), b = f.ReadInt32(), c = f.ReadInt32();
                    if (Vector3.Cross(at[b] - at[a], at[c] - at[a]).Length() < 1e-9f || lively[a] || lively[b] || lively[c]) continue;
                    (p == 0 && Inside(a) && Inside(b) && Inside(c) ? last : kept).AddRange([a, b, c]); keptCounts[p] += 3;
                    if (l == 0) foreach (int i in (int[])[a, b, c]) (min, max) = (Vector3.Min(min, at[i]), Vector3.Max(max, at[i]));
                }
                if (p == 0) cut[l] = (keptCounts[0] - last.Count, last.Count);
                kept.AddRange(last);
            }
            // ... and so are the corners nothing uses any more.
            var slot = new int[n]; Array.Fill(slot, -1); var used = new List<int>();
            foreach (int i in kept) if (slot[i] < 0) { slot[i] = used.Count; used.Add(i); }
            data[l] = (new VertexData { Vertices = used.Select(i => at[i]).ToArray(), Normals = used.Select(i => VertexFormatHelper.PackNormalB4(normals[i])).ToArray(),
                Tangents = used.Select(i => VertexFormatHelper.PackTangentSignB4(tangents[i])).ToArray(), TexCoords = used.Select(i => uv[i]).ToArray(), TriangleIndices = kept.Select(i => slot[i]).ToArray() }, keptCounts);
        }
        var middle = (min + max) * 0.5f; var half = (max - min) * 0.5f * scale;
        var box = new BoundingBox(-half, half);
        byte[] collider; (byte[] Collider, MeshMaterialId[] Materials)? precise = null;
        if (lo is { } low && hi is { } high)
        {
            // the model's own origin is the middle of what it stands on
            var shift = new Vector3((low.X + high.X) * 0.5f, low.Y, (low.Z + high.Z) * 0.5f);
            foreach (var d in data)
                for (int i = 0; i < d.V.Vertices.Length; i++) d.V.Vertices[i] += shift;
            if (min.X + shift.X < low.X - .002f || max.X + shift.X > high.X + .002f || min.Y + shift.Y < low.Y - .002f || max.Y + shift.Y > high.Y + .002f || min.Z + shift.Z < low.Z - .002f || max.Z + shift.Z > high.Z + .002f)
                Console.WriteLine($"  {name}: the model ({min + shift} to {max + shift}) reaches out of its box");
            box = new BoundingBox(low, high); half = (high - low) * 0.5f;
            collider = hitLo is { } a0 && hitHi is { } a1 ? Colliders.Box((a1 - a0) * 0.5f, (a0 + a1) * 0.5f + shift) : Colliders.Box(half, (low + high) * 0.5f);
            if (hitLo is { } b0 && hitHi is { } b1) Console.WriteLine($"  {name}: collides as the box {b0 + shift} to {b1 + shift}");
            precise = Colliders.PreciseBox(low, high, partNames[0]);
        }
        else
        {
            foreach (var d in data)
                for (int i = 0; i < d.V.Vertices.Length; i++) d.V.Vertices[i] = (d.V.Vertices[i] - middle) * scale;
            collider = Colliders.Box(half);
        }
        using var stream = File.Create(output);
        using (var w = ModelSerializationHelper.GetModelWriter(stream, output))
        {
            var assign = new Dictionary<MeshMaterialId, Guid>();
            for (int p = 0; p < parts; p++) if (data[0].Counts[p] > 0) assign[new MeshMaterialId(partNames[p])] = materials[p];
            float far = Math.Max(half.Length() * 2, 0.3f);
            w.WriteModelData(new ModelData
            {
                BoundingBox = box, BoundingSphere = new BoundingSphere((box.Min + box.Max) * 0.5f, half.Length()),
                MaterialAssignments = assign, MaterialStateOverrides = new(),
                LODs = Enumerable.Range(0, lods).Select(l => new ModelData.LOD { Distance = l == 0 ? 0 : l == 1 ? far * 12 : far * 40 }).ToArray(),
            });
            using (var c = w.WriteColliders())
            {
                c.WriteColliderData(collider);
                if (precise is { } exact)
                {
                    c.WriteColliderPreciseData(exact.Collider);
                    c.WriteColliderPreciseAuxData(new PreciseColliderAuxData { PreciseColliderMaterialMap = exact.Materials });
                }
            }
            for (int l = 0; l < lods; l++)
            {
                using var o = w.WriteLOD(l);
                o.WriteVertexData(data[l].V);
                o.WriteMeshData(new MeshData { Parts = Enumerable.Range(0, parts).Where(p => data[l].Counts[p] > 0)
                    .Select(p => new MeshData.Part { PartId = new MeshPartId(partNames[p]), Material = new MeshMaterialId(partNames[p]), IndicesCount = data[l].Counts[p] }).ToArray(),
                    Sections = _section is { } s && cut[l].Count > 0
                        ? [new MeshData.Section { Name = new MeshSectionId(s.Name), Parts = [new MeshData.Section.SectionPart { PartIndex = 0, IndicesOffset = cut[l].Offset, IndicesCount = cut[l].Count }] }]
                        : [] });
                if (_section is { } said && l == 0) Console.WriteLine($"  {name}: section \"{said.Name}\" is {cut[l].Count / 3} triangles of {data[l].Counts[0] / 3}, from index {cut[l].Offset}");
            }
        }
        Console.WriteLine($"{name}.vrm '{clip}' {which} frame, {string.Join(" / ", data.Select(d => d.V.TriangleIndices.Length / 3))} triangles, {half.X * 2:0.###} x {half.Y * 2:0.###} x {half.Z * 2:0.###} m, collider {collider.Length} bytes");
        return 0;
    }

    /// <summary>Writes a skinned model from what kemik.py exported: flat bones, one or two parts (opaque, see-through).</summary>
    /// <summary>With "moving": only the triangles that a moving bone has a hand in (see Moving).</summary>
    static int Build(string source, string output, Guid[] materials, bool[] moving = null)
    {
        using var f = new BinaryReader(File.OpenRead(source));
        var name = Path.GetFileNameWithoutExtension(output);
        int bones = f.ReadInt32(), lods = f.ReadInt32(), parts = f.ReadInt32();
        if (materials.Length < parts) throw new ArgumentException($"{name} has {parts} parts: give as many materials");
        var skeleton = new SkinnedModelData.Bone[bones];
        for (int i = 0; i < bones; i++)
        {
            var bone = System.Text.Encoding.UTF8.GetString(f.ReadBytes(f.ReadInt32()));
            int parent = f.ReadInt32();
            var head = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
            skeleton[i] = new SkinnedModelData.Bone { Name = StringId.Get(bone), Parent = parent, Transform = Matrix.CreateTranslation(head) };
        }
        string[] partNames = parts == 1 ? [name] : [name, name + "_glass"];
        var data = new (VertexData V, SkinnedMeshData S, int[] Counts)[lods];
        Vector3 min = new(float.MaxValue), max = new(float.MinValue);
        for (int l = 0; l < lods; l++)
        {
            int n = f.ReadInt32();
            var counts = new int[parts];
            for (int p = 0; p < parts; p++) counts[p] = f.ReadInt32();
            int ni = counts.Sum();
            var v = new VertexData { Vertices = new Vector3[n], Normals = new Byte4[n], Tangents = new Byte4[n], TexCoords = new HalfVector2[n], TriangleIndices = new int[ni] };
            var s = new SkinnedMeshData { BoneIndices = new Vector4I[n], BoneWeights = new Vector4[n] };
            var r = new float[20];
            for (int i = 0; i < n; i++)
            {
                for (int k = 0; k < 20; k++) r[k] = f.ReadSingle();
                v.Vertices[i] = new Vector3(r[0], r[1], r[2]);
                (min, max) = (Vector3.Min(min, v.Vertices[i]), Vector3.Max(max, v.Vertices[i]));
                v.Normals[i] = VertexFormatHelper.PackNormalB4(Vector3.Normalize(new Vector3(r[3], r[4], r[5])));
                var t = Vector3.Normalize(new Vector3(r[6], r[7], r[8]));
                v.Tangents[i] = VertexFormatHelper.PackTangentSignB4(new Vector4(t.X, t.Y, t.Z, r[9]));
                v.TexCoords[i] = new HalfVector2(new Vector2(r[10], r[11]));
                s.BoneIndices[i] = new Vector4I((int)r[12], (int)r[13], (int)r[14], (int)r[15]);
                s.BoneWeights[i] = new Vector4(r[16], r[17], r[18], r[19]);
            }
            for (int i = 0; i < ni; i++) v.TriangleIndices[i] = f.ReadInt32();
            if (moving != null)
            {
                bool Lively(int i) { for (int k = 0; k < 4; k++) if (s.BoneWeights[i][k] > 0 && moving[s.BoneIndices[i][k]]) return true; return false; }
                var kept = new List<int>(); int from = 0;
                for (int p = 0; p < parts; p++)
                {
                    int had = counts[p]; counts[p] = 0;
                    for (int t = from; t < from + had; t += 3)
                        if (Lively(v.TriangleIndices[t]) || Lively(v.TriangleIndices[t + 1]) || Lively(v.TriangleIndices[t + 2])) { kept.AddRange(v.TriangleIndices[t..(t + 3)]); counts[p] += 3; }
                    from += had;
                }
                v.TriangleIndices = kept.ToArray();
            }
            data[l] = (v, s, counts);
        }
        // Room for the poses: the box decides whether the renderer draws the model at all.
        var size = max - min; float reach = size.Length() * 0.35f;
        var box = new BoundingBox(min - new Vector3(reach), max + new Vector3(reach));
        float far = Math.Max(size.Length(), 0.8f);
        using var stream = File.Create(output);
        using (var w = ModelSerializationHelper.GetModelWriter(stream, output))
        {
            var assign = new Dictionary<MeshMaterialId, Guid>();
            for (int p = 0; p < parts; p++) assign[new MeshMaterialId(partNames[p])] = materials[p];
            w.WriteModelData(new ModelData
            {
                BoundingBox = box, BoundingSphere = new BoundingSphere((box.Min + box.Max) * 0.5f, (box.Max - box.Min).Length() * 0.5f),
                MaterialAssignments = assign, MaterialStateOverrides = new(),
                LODs = Enumerable.Range(0, lods).Select(l => new ModelData.LOD { Distance = l == 0 ? 0 : l == 1 ? far * 7 : far * 22 }).ToArray(),
            });
            w.WriteSkinnedModelData(new SkinnedModelData { Bones = skeleton, LODs = Enumerable.Range(0, lods).Select(_ => new SkinnedModelData.LOD { BonesCount = bones }).ToArray() });
            using (w.WriteColliders()) { }
            for (int l = 0; l < lods; l++)
            {
                using var o = w.WriteLOD(l);
                o.WriteVertexData(data[l].V);
                var list = new List<MeshData.Part>(); int start = 0;
                for (int p = 0; p < parts; p++)
                {
                    if (data[l].Counts[p] > 0)
                        list.Add(new MeshData.Part { PartId = new MeshPartId(partNames[p]), Material = new MeshMaterialId(partNames[p]), IndicesCount = data[l].Counts[p] });
                    start += data[l].Counts[p];
                }
                o.WriteMeshData(new MeshData { Parts = list.ToArray(), Sections = [] });
                o.WriteSkinnedMeshData(data[l].S);
            }
        }
        Console.WriteLine($"{name}.vrm {bones} bones, {parts} parts, {string.Join(" / ", data.Select(d => d.V.TriangleIndices.Length / 3))} triangles");
        return 0;
    }

    static int Inspect(string file)
    {
        using var stream = File.OpenRead(file);
        using var r = ModelSerializationHelper.GetModelReader(Path.GetExtension(file), stream, file);
        var m = r.ReadModelData();
        Console.WriteLine($"box {m.BoundingBox.Min} {m.BoundingBox.Max} sphere {m.BoundingSphere} lods {string.Join(" ", m.LODs.Select(l => l.Distance))}");
        Console.WriteLine($"materials {string.Join(", ", m.MaterialAssignments.Select(k => k.Key.Id + "=" + k.Value))} overrides {m.MaterialStateOverrides?.Count}");
        SkinnedModelData? got = null;
        try { got = r.ReadSkinnedModelData(); } catch (NullReferenceException) { Console.WriteLine("no bones (a model that doesn't move)"); }
        if (got is { } sk)
        {
            Console.WriteLine($"bones {sk.Bones.Length}, per lod {string.Join(" ", sk.LODs.Select(l => l.BonesCount))}");
            foreach (var b in sk.Bones.Take(6)) Console.WriteLine($"  {b.Name} parent {b.Parent} T {b.Transform.Translation}");
        }
        for (int i = 0; i < m.LODs.Length; i++)
        {
            using var lod = r.ReadLOD(i);
            var v = lod.ReadVertexData(); var mesh = lod.ReadMeshData(); 
            int agree = 0, n = v.TriangleIndices.Length / 3; float wsum = 0;
            for (int t = 0; t < n; t++)
            {
                int a = v.TriangleIndices[t * 3], b = v.TriangleIndices[t * 3 + 1], c = v.TriangleIndices[t * 3 + 2];
                var face = Vector3.Cross(v.Vertices[b] - v.Vertices[a], v.Vertices[c] - v.Vertices[a]);
                if (Vector3.Dot(face, VertexFormatHelper.UnpackNormal(v.Normals[a])) > 0) agree++;
            }
            Console.WriteLine($"lod {i}: {v.Vertices.Length} vertices, {n} triangles, {agree} wound counter-clockwise seen from outside");
            Console.WriteLine($"  parts {string.Join(", ", mesh.Parts.Select(p => p.PartId + "/" + p.Material.Id + ":" + p.IndicesCount))}; sections {mesh.Sections?.Length}: {string.Join(", ", (mesh.Sections ?? []).Take(4).Select(s => s.Name + "(" + s.Parts.Length + ")"))}");
            if (got != null && lod.ReadSkinnedMeshData() is { } sm)
                Console.WriteLine($"  weights {sm.BoneWeights[0]} idx {sm.BoneIndices[0]}; sums {sm.BoneWeights.Min(w => w.X + w.Y + w.Z + w.W)}..{sm.BoneWeights.Max(w => w.X + w.Y + w.Z + w.W)}");
        }
        return 0;
    }
}
