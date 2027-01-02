"""Draws an exported <Name>.mesh (Art/kemik.py's own file: what the game's model is made from) with its colour atlas:
the exported corners, triangles and UVs, not Blender's materials."""
import bpy, sys, struct, numpy as np, math
from mathutils import Vector
a = sys.argv[sys.argv.index('--') + 1:]
mesh, atlas, out = a[0], a[1], a[2]
f = open(mesh, 'rb'); bones, lods, parts = struct.unpack('<3i', f.read(12))
for i in range(bones):
    n = struct.unpack('<i', f.read(4))[0]; f.read(n); f.read(16)
n = struct.unpack('<i', f.read(4))[0]; counts = struct.unpack(f'<{parts}i', f.read(4 * parts))
rows = np.frombuffer(f.read(n * 80), '<f4').reshape(n, 20); idx = np.frombuffer(f.read(sum(counts) * 4), '<i4').reshape(-1, 3)
idx = idx[:counts[0] // 3]
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
me = bpy.data.meshes.new('m'); pos = rows[:, :3]
# game (x right, y up, z back) -> Blender (x, -z, y)
me.from_pydata([(float(p[0]), float(-p[2]), float(p[1])) for p in pos], [], [tuple(int(i) for i in t[[0, 2, 1]]) for t in idx])
uv = me.uv_layers.new(name='UV')
for poly in me.polygons:
    for li in poly.loop_indices:
        r = rows[me.loops[li].vertex_index]; uv.data[li].uv = (float(r[10]), 1 - float(r[11]))
o = bpy.data.objects.new('o', me); sc.collection.objects.link(o)
m = bpy.data.materials.new('a'); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']
t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(atlas); nt.links.new(t.outputs['Color'], b.inputs['Base Color']); nt.links.new(t.outputs['Color'], b.inputs['Emission Color'])
b.inputs['Emission Strength'].default_value = .6; me.materials.append(m)
lo = pos.min(0); hi = pos.max(0)
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam
turn = float(a[3]) if len(a) > 3 else 25
aim = Vector((0, 0, 1.2)); d = 1.5; cam.location = aim + Vector((math.sin(math.radians(turn)) * d, -math.cos(math.radians(turn)) * d * (1 if lo[2] < -hi[2] or True else -1), .35))
cam.rotation_euler = (aim - cam.location).to_track_quat('-Z', 'Y').to_euler(); cam.data.lens = 40
sun = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); sc.collection.objects.link(sun); sun.rotation_euler = (math.radians(50), 0, math.radians(20)); sun.data.energy = 3
sc.world = bpy.data.worlds.new('w'); sc.world.color = (.2, .2, .2)
sc.render.engine = 'BLENDER_EEVEE'; sc.render.resolution_x = 900; sc.render.resolution_y = 700; sc.render.filepath = out; bpy.ops.render.render(write_still=True)
print('MESHLOOK', n, 'corners', len(idx), 'triangles', 'z', lo[2], hi[2])
