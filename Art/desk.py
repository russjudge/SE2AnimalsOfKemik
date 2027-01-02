"""The Side Contracts terminal, made here from plain shapes (no asset): a kiosk of 1 m by 0.5 m, 1.75 m high, in a
dark grey-green, with a screen that says what it is. Written as build\\side-contracts.glb, which kemik.py turns into
the game's files like any other model (name: Desk). Run inside Blender:
   blender -b --factory-startup --python desk.py
Axes here: x right, y forward (the screen looks that way), z up; the terminal stands on z = 0 about x = 0, y = 0."""
import bpy, os, math
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, 'build', 'side-contracts.glb')

# name: (colour in linear light, metallic, roughness, glow colour, glow strength)
LOOKS = {
    'Hull': ((.055, .095, .072), .35, .55, None, 0),            # the dark grey-green of the cabinet
    'Trim': ((.018, .028, .023), .60, .45, None, 0),            # its darker edges
    'Glass': ((.004, .010, .008), .0, .12, None, 0),            # the screen where nothing is written
    'Words': ((.0, .0, .0), .0, .5, (.45, 1.0, .72), 4),        # what is written on it
    'Rows': ((.0, .0, .0), .0, .5, (.20, .62, .45), 2),         # the list under the words
    'Lamp': ((.0, .0, .0), .0, .5, (1.0, .62, .16), 4),         # the lamp under the hood, the mast's tip
    'Keys': ((.09, .12, .10), .2, .6, None, 0),
}
bpy.ops.wm.read_factory_settings(use_empty=True)      # (no cube, lamp and camera of Blender's own)
verts, faces, looks = [], [], []


def quad(a, b, c, d, look):
    """Seen from outside the corners go round against the clock."""
    n = len(verts); verts.extend([tuple(a), tuple(b), tuple(c), tuple(d)]); faces.append((n, n + 1, n + 2, n + 3)); looks.append(look)


def hexa(p, look):
    """Eight corners: the lower four against the clock seen from above, then the upper four above them."""
    p = [Vector(v) for v in p]
    quad(p[3], p[2], p[1], p[0], look); quad(p[4], p[5], p[6], p[7], look)
    for i in range(4):
        j = (i + 1) % 4; quad(p[i], p[j], p[j + 4], p[i + 4], look)


def box(x0, x1, y0, y1, z0, z1, look):
    hexa([(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0), (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)], look)


# ---- the cabinet
box(-.47, .47, -.23, .23, 0, .10, 'Trim')                     # the foot
box(-.40, .40, -.20, .18, .10, .16, 'Hull')
box(-.26, .26, -.20, .06, .16, 1.02, 'Hull')                  # the column
box(-.20, .20, .06, .072, .30, .90, 'Trim')                   # its front panel, with three slits of light
for z in (.78, .70, .62):
    box(-.15, .15, .072, .078, z, z + .018, 'Rows')
for s in (-1, 1):                                             # a fin at each side, wide at the foot
    x0, x1 = sorted((s * .30, s * .34))
    hexa([(x0, -.20, .16), (x1, -.20, .16), (x1, .17, .16), (x0, .17, .16), (x0, -.20, 1.02), (x1, -.20, 1.02), (x1, .02, 1.02), (x0, .02, 1.02)], 'Trim')
box(-.42, .42, -.05, .24, .98, 1.04, 'Trim')                  # the ledge with its keys
for row in range(2):
    for k in range(6):
        x = -.27 + k * .10; y = .10 + row * .06
        box(x, x + .05, y, y + .035, 1.04, 1.047, 'Keys')
# the head: its front leans back
LOW, HIGH = Vector((0, .12, 1.04)), Vector((0, .02, 1.58))
hexa([(-.46, -.22, 1.04), (.46, -.22, 1.04), (.46, .12, 1.04), (-.46, .12, 1.04), (-.46, -.22, 1.58), (.46, -.22, 1.58), (.46, .02, 1.58), (-.46, .02, 1.58)], 'Hull')
box(-.48, .48, -.23, .16, 1.58, 1.63, 'Trim')                 # the hood
box(-.40, .40, .16, .166, 1.592, 1.618, 'Lamp')
box(.36, .40, -.18, -.14, 1.63, 1.72, 'Trim')                 # the mast
box(.352, .408, -.188, -.132, 1.715, 1.75, 'Lamp')

# ---- the screen, on the leaning front. Its own directions: across (to the reader's right), up along it, out of it.
UP = (HIGH - LOW).normalized(); LONG = (HIGH - LOW).length; ACROSS = Vector((-1, 0, 0)); OUT_OF = ACROSS.cross(UP)


def on_screen(u, v, out):
    """u: metres to the reader's right of its middle. v: metres up from its lower edge."""
    return LOW + ACROSS * u + UP * v + OUT_OF * out


def plate(u0, u1, v0, v1, out, look):
    quad(on_screen(u0, v0, out), on_screen(u1, v0, out), on_screen(u1, v1, out), on_screen(u0, v1, out), look)
    for (a, b) in (((u0, v0), (u1, v0)), ((u1, v0), (u1, v1)), ((u1, v1), (u0, v1)), ((u0, v1), (u0, v0))):      # its rim
        quad(on_screen(*a, 0), on_screen(*b, 0), on_screen(*b, out), on_screen(*a, out), look)


plate(-.41, .41, .05, LONG - .04, .006, 'Trim')
plate(-.37, .37, .08, LONG - .07, .010, 'Glass')
for i, (length, v) in enumerate(((.46, .235), (.38, .175), (.42, .115))):      # three entries of a list
    plate(-.30, -.27, v, v + .03, .013, 'Words')
    plate(-.24, -.24 + length, v + .004, v + .026, .013, 'Rows')

me = bpy.data.meshes.new('Desk'); me.from_pydata(verts, [], faces)
for name, (colour, metal, rough, glow, strength) in LOOKS.items():
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    b.inputs['Base Color'].default_value = (*colour, 1); b.inputs['Metallic'].default_value = metal; b.inputs['Roughness'].default_value = rough
    if glow:
        b.inputs['Emission Color'].default_value = (*glow, 1); b.inputs['Emission Strength'].default_value = strength
    me.materials.append(m)
order = list(LOOKS)
for p, look in zip(me.polygons, looks):
    p.material_index = order.index(look); p.use_smooth = False
me.update()
desk = bpy.data.objects.new('Desk', me); bpy.context.scene.collection.objects.link(desk)

# ---- the words: the game's letters are not to be had here, Blender's own are
curve = bpy.data.curves.new('words', 'FONT'); curve.body = 'SIDE CONTRACTS'; curve.size = .072; curve.align_x = 'CENTER'; curve.align_y = 'CENTER'
words = bpy.data.objects.new('words', curve); bpy.context.scene.collection.objects.link(words)
bpy.context.view_layer.update()
flat = bpy.data.meshes.new_from_object(words.evaluated_get(bpy.context.evaluated_depsgraph_get()))
place = Matrix.Identity(4)
for i, axis in enumerate((ACROSS, UP, OUT_OF)):
    for k in range(3):
        place[k][i] = axis[k]
at = on_screen(0, .355, .0135)
for k in range(3):
    place[k][3] = at[k]
flat.transform(place)
flat.materials.clear(); flat.materials.append(bpy.data.materials['Words'])
for p in flat.polygons:
    p.material_index = 0; p.use_smooth = False
lettering = bpy.data.objects.new('Lettering', flat); bpy.context.scene.collection.objects.link(lettering)
bpy.data.objects.remove(words)
print(f'DESK {len(me.polygons)} faces, lettering {len(flat.polygons)} faces, {min(v.co.x for v in flat.vertices):.3f} .. {max(v.co.x for v in flat.vertices):.3f} across')

os.makedirs(os.path.dirname(OUT), exist_ok=True)
bpy.ops.export_scene.gltf(filepath=OUT, export_format='GLB', use_selection=False, export_apply=True, export_yup=True, export_animations=False)
print('DESK written', OUT)
