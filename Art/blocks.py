"""The shapes of the plugin's own blocks: plain boxes, never drawn (blockdefs.py hides them), that give a Windmare
something solid and give the game a seat to put the rider in. Run by blocks.ps1 inside Blender:
   blender -b --factory-startup --python blocks.py -- <output folder>
Game axes: x right, y up, -z forward. Every face lies on a plane 0.125 + k * 0.25, as the game's cells do."""
import os, sys
import bmesh, bpy

OUT = sys.argv[sys.argv.index('--') + 1]
# name: (min, max) in metres around the block's own middle. The Windmare's: from its belly to the top of the saddle.
BOXES = {'KemikWindmareBox': ((-0.375, -0.875, -0.875), (0.625, 0.125, 1.625)),
         # the containment vessel with its hatch shut: 1.25 m wide, 1.5 m high, 2 m long
         'KemikContainmentBox': ((-0.625, -0.625, -0.875), (0.625, 0.875, 1.125))}

for name, (lo, hi) in BOXES.items():
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts:
        g = [lo[i] + (v.co[i] + 0.5) * (hi[i] - lo[i]) for i in range(3)]
        v.co = (g[0], -g[2], g[1])      # Blender: +Z up, -Y is the block's +Z
    bmesh.ops.triangulate(bm, faces=bm.faces)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    uv = bm.loops.layers.uv.new('UVMap')
    for f in bm.faces:
        n = [abs(c) for c in f.normal]; k = n.index(max(n))
        for l in f.loops:
            c = l.vert.co
            l[uv].uv = (0.5 + 0.4 * (c.y if k == 0 else c.x), 0.5 + 0.4 * (c.y if k == 2 else c.z))
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    me.materials.append(bpy.data.materials.get('PaintedMetalColorable') or bpy.data.materials.new('PaintedMetalColorable'))
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
    ob['SECTION'] = 'Seat'
    for o in bpy.context.scene.objects: o.select_set(o is ob)
    bpy.context.view_layer.objects.active = ob
    folder = os.path.join(OUT, name, 'NonFractured'); os.makedirs(folder, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(folder, name + '.fbx'), check_existing=False, use_selection=True, object_types={'MESH'}, use_custom_props=True,
                             apply_scale_options='FBX_SCALE_ALL', use_mesh_modifiers=True, mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False)
    print('BOX', name, lo, hi)
