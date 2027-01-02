"""The Side Contracts terminal, modelled here (no asset): a wall kiosk of 1 m by 0.5 m, 1.75 m high, in a dark
grey-green, in the manner of the game's own contract terminal (buttressed frame, a screen set back in it) but smaller
and its own. Every part is real geometry with bevelled edges; colour, wear, dirt in the corners, the screen's picture
and the glow are baked into one atlas (the screen has a large share of it, so its writing stays sharp).
Written as build\\side-contracts.glb, which kemik.py turns into the game's files like any other model (name: Desk).
   blender -b --factory-startup --python desk.py [-- preview-folder]
Axes here: x right, y forward (the screen looks that way), z up; the terminal stands on z = 0 about x = 0, y = 0,
its back (y = -0.25) against the wall."""
import bpy, bmesh, os, sys, math
import numpy as np
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__)); BUILD = os.path.join(HERE, 'build'); OUT = os.path.join(BUILD, 'side-contracts.glb')
ARGS = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
PREVIEW = ARGS[0] if ARGS else None
SIZE = 2048                      # the atlas
SCREEN_ROWS = .40                # the share of the atlas (from its top) that is the screen's

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
col = sc.collection

# ---------------------------------------------------------------- looks
# name: (colour in linear light, metallic, roughness, how much its edges wear to bare metal, glow)
LOOKS = {
    'Hull': ((.062, .104, .079), .30, .50, 1.0, 0),            # the dark grey-green paint
    'Panel': ((.088, .142, .108), .30, .55, .8, 0),            # the same, a shade lighter: set-in panels
    'Trim': ((.030, .042, .036), .55, .42, .6, 0),             # frame, foot, hood
    'Steel': ((.32, .33, .32), 1.0, .32, 0, 0),                # bare metal: bolts, rails
    'Rubber': ((.012, .013, .012), .0, .85, 0, 0),             # keys, feet, cable
    'Accent': ((.80, .23, .02), .10, .45, .7, 0),              # amber paint
    'Dark': ((.004, .006, .005), .2, .6, 0, 0),                # inside of vents and slots
    'Lamp': ((1.0, .33, .04), .0, .4, 0, 1),                   # amber lights
    'Light': ((.12, 1.0, .45), .0, .4, 0, 1),                  # green lights
    'Screen': ((0, 0, 0), .0, .08, 0, 1),                      # the screen (its picture is painted below)
}
ORDER = list(LOOKS)
parts = []


def finish(me, look, bevel=.008, segments=2, smooth=True, name='part'):
    """One part: its look, its edges bevelled, its shading by the faces' sizes."""
    me.materials.append(mat(look))
    ob = bpy.data.objects.new(name, me); col.objects.link(ob)
    for p in me.polygons:
        p.use_smooth = smooth
    if bevel:
        b = ob.modifiers.new('bevel', 'BEVEL'); b.width = bevel; b.segments = segments; b.limit_method = 'ANGLE'; b.angle_limit = math.radians(40)
        b.harden_normals = True; b.miter_outer = 'MITER_ARC'
    w = ob.modifiers.new('normals', 'WEIGHTED_NORMAL'); w.keep_sharp = True; w.weight = 80
    parts.append(ob); return ob


_mats = {}


def mat(look):
    if look not in _mats:
        _mats[look] = bpy.data.materials.new(look)
    return _mats[look]


def solid(points, faces, look, **kw):
    me = bpy.data.meshes.new('m'); me.from_pydata([tuple(p) for p in points], [], faces); me.update()
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    return finish(me, look, **kw)


def box(x0, x1, y0, y1, z0, z1, look, **kw):
    x0, x1 = sorted((x0, x1)); y0, y1 = sorted((y0, y1)); z0, z1 = sorted((z0, z1))
    p = [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0), (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)]
    return solid(p, [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], look, **kw)


def prism(outline, lo, hi, axis, look, **kw):
    """A flat outline (pairs) pushed from lo to hi along an axis: 'x' (outline in y, z), 'y' (x, z) or 'z' (x, y)."""
    put = {'x': lambda a, b, t: (t, a, b), 'y': lambda a, b, t: (a, t, b), 'z': lambda a, b, t: (a, b, t)}[axis]
    n = len(outline); p = [put(a, b, lo) for a, b in outline] + [put(a, b, hi) for a, b in outline]
    f = [tuple(range(n)), tuple(range(n, 2 * n))] + [(i, (i + 1) % n, (i + 1) % n + n, i + n) for i in range(n)]
    return solid(p, f, look, **kw)


def rod(a, b, radius, look, sides=12, **kw):
    """A round bar from a to b."""
    a, b = Vector(a), Vector(b); d = (b - a); L = d.length; bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=sides, radius1=radius, radius2=radius, depth=L)
    me = bpy.data.meshes.new('m'); bm.to_mesh(me); bm.free()
    me.transform(Matrix.Translation((a + b) / 2) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4())
    return finish(me, look, **{'bevel': min(.004, radius * .3), 'segments': 1, **kw})


def turned(ob, angle, about, axis='X'):
    """Turns a part about a point."""
    m = Matrix.Translation(Vector(about)) @ Matrix.Rotation(angle, 4, axis) @ Matrix.Translation(-Vector(about))
    ob.data.transform(m); return ob


def bolt(x, y, z, facing='y', r=.011):
    d = {'y': (0, .006, 0), 'x': (.006, 0, 0), '-x': (-.006, 0, 0), 'z': (0, 0, .006)}[facing]
    rod((x, y, z), (x + d[0], y + d[1], z + d[2]), r, 'Steel', sides=6, bevel=.0015)


# ---------------------------------------------------------------- the terminal
W = .5          # half its width
# the foot: a chamfered plinth, with a kick plate and rubber pads
prism([(-.48, -.24), (.48, -.24), (.48, .17), (.42, .24), (-.42, .24), (-.48, .17)], 0, .07, 'z', 'Trim', bevel=.012)
prism([(-.44, -.22), (.44, -.22), (.44, .15), (.39, .20), (-.39, .20), (-.44, .15)], .07, .12, 'z', 'Hull', bevel=.010)
box(-.30, .30, .20, .215, .015, .055, 'Accent', bevel=.004)                       # the amber kick strip
for x in (-.36, .36):
    box(x - .05, x + .05, .232, .246, .0, .045, 'Rubber', bevel=.004)

# the two buttresses, as on the game's own terminal: a plate at each side, wide at the foot, with a window cut in it
for s in (-1, 1):
    x0, x1 = sorted((s * .405, s * .445))
    outer = [(-.22, .12), (.19, .12), (.19, .30), (.055, .98), (.055, 1.66), (-.22, 1.66)]      # (y, z)
    prism(outer, x0, x1, 'x', 'Trim', bevel=.010)
    # the lightening window, as a darker plate set in either side, and its amber edge
    for xs in ((x0 - .002, x0 + .004), (x1 - .004, x1 + .002)):
        prism([(-.15, .24), (.10, .24), (.10, .36), (.00, .86), (-.15, .86)], xs[0], xs[1], 'x', 'Dark', bevel=0)
    prism([(.135, .30), (.19, .30), (.055, .98), (.02, .98)], x0 - .006, x1 + .006, 'x', 'Accent', bevel=.004)
    for z in (.18, 1.05, 1.58):
        bolt(x1 if s > 0 else x0, -.16, z, 'x' if s > 0 else '-x')
        bolt(x1 if s > 0 else x0, .00 if z > 1 else .12, z, 'x' if s > 0 else '-x')

# the lower cabinet between them
box(-.40, .40, -.22, .10, .12, .97, 'Hull', bevel=.012)
# its front: a service door set proud, with louvres, a handle, a strip of warning paint and status lights
box(-.33, .33, .10, .118, .17, .90, 'Panel', bevel=.006)
box(-.27, .27, .116, .124, .24, .52, 'Dark', bevel=0)                               # the louvre opening
for i in range(7):
    z = .255 + i * .038
    turned(box(-.27, .27, .112, .136, z, z + .010, 'Trim', bevel=.002), math.radians(-35), (0, .124, z + .005))
box(-.29, .29, .118, .128, .225, .24, 'Trim', bevel=.003); box(-.29, .29, .118, .128, .52, .535, 'Trim', bevel=.003)
box(-.29, -.275, .118, .128, .225, .535, 'Trim', bevel=.003); box(.275, .29, .118, .128, .225, .535, 'Trim', bevel=.003)
# the warning strip: amber and dark by turns
for i in range(12):
    x = -.30 + i * .05
    prism([(x, .56), (x + .025, .56), (x + .045, .60), (x + .020, .60)], .118, .1215, 'y', 'Accent' if True else 'Dark', bevel=0)
box(-.31, .31, .1175, .120, .555, .605, 'Dark', bevel=0)
# the maker's plate and the lights above the strip
box(-.29, -.05, .118, .123, .66, .84, 'Trim', bevel=.003)                           # a plate for the name (painted below)
for i in range(4):
    box(.06 + i * .06, .10 + i * .06, .118, .125, .80, .84, 'Light' if i < 3 else 'Lamp', bevel=.003)
box(.05, .29, .118, .122, .66, .76, 'Dark', bevel=.002)                             # a card slot's surround
box(.08, .26, .120, .126, .700, .712, 'Steel', bevel=.002)
rod((.22, .128, .30), (.22, .128, .46), .009, 'Steel'); rod((.22, .118, .30), (.22, .131, .30), .006, 'Steel'); rod((.22, .118, .46), (.22, .131, .46), .006, 'Steel')
for (x, z) in ((-.315, .185), (.315, .185), (-.315, .885), (.315, .885)):
    bolt(x, .118, z)

# the console: a deck leaning toward the reader, with keys, a pad for the palm and a guard rail
DECK = []
DECK.append(prism([(-.22, .955), (.13, .955), (.235, 1.00), (.235, 1.03), (.13, 1.075), (-.22, 1.075)], -.42, .42, 'x', 'Trim', bevel=.008))      # (y, z)
lean = math.atan2(.045, .105)                  # the deck's top falls toward the reader
def on_deck(u0, u1, v0, v1, h, look, **kw):
    """On the deck's leaning top: u across, v from the reader toward the screen (metres), h above it."""
    o = box(u0, u1, .13 + v0, .13 + v1, 1.075, 1.075 + h, look, **kw)
    return turned(o, -lean, (0, .13, 1.075))
for row in range(3):
    for k in range(10):
        on_deck(-.345 + k * .041, -.312 + k * .041, .008 + row * .030, .030 + row * .030, .007, 'Rubber', bevel=.002, segments=1)
on_deck(.10, .34, .010, .092, .004, 'Dark', bevel=.002)                             # the palm pad
on_deck(.115, .325, .022, .080, .0055, 'Light', bevel=0)
on_deck(-.345, -.312, .098, .104, .004, 'Lamp', bevel=0)
rod((-.38, .262, 1.005), (.38, .262, 1.005), .010, 'Steel')                         # the rail
for x in (-.38, .38):
    rod((x, .235, 1.005), (x, .262, 1.005), .008, 'Steel')

# the head: a frame leaning back, the screen set into it
TILT = math.radians(10); PIVOT = (0, .08, 1.09)
def head(o): return turned(o, TILT, PIVOT)
# (Leaning back, its top comes 0.1 m nearer the wall: it is only as deep as keeps it in front of the wall.)
head(box(-.40, .40, -.11, .08, 1.09, 1.63, 'Hull', bevel=.012))                     # the housing
# the frame round the screen: four bars, their corners cut
head(prism([(-.40, 1.09), (.40, 1.09), (.40, 1.16), (.345, 1.185), (-.345, 1.185), (-.40, 1.16)], .08, .115, 'y', 'Trim', bevel=.006))
head(prism([(-.40, 1.63), (.40, 1.63), (.40, 1.555), (.345, 1.53), (-.345, 1.53), (-.40, 1.555)], .08, .115, 'y', 'Trim', bevel=.006))
head(prism([(-.40, 1.16), (-.345, 1.185), (-.345, 1.53), (-.40, 1.555)], .08, .115, 'y', 'Trim', bevel=.006))
head(prism([(.40, 1.16), (.345, 1.185), (.345, 1.53), (.40, 1.555)], .08, .115, 'y', 'Trim', bevel=.006))
SCREEN = head(box(-.345, .345, .078, .088, 1.185, 1.53, 'Screen', bevel=0, smooth=False))      # the glass
SCREEN.name = 'screen'
head(box(-.12, .12, .115, .119, 1.575, 1.612, 'Accent', bevel=.003))                # the name plate over the screen (painted below)
for x in (-.372, .372):
    for z in (1.125, 1.595):
        head(rod((x, .115, z), (x, .121, z), .010, 'Steel', sides=6, bevel=.0015))
for i in range(3):                                                                  # lights in the lower bar
    head(box(.20 + i * .045, .23 + i * .045, .115, .120, 1.125, 1.145, 'Light' if i else 'Lamp', bevel=.002))
head(box(-.33, -.20, .115, .119, 1.122, 1.148, 'Dark', bevel=.002))                 # a speaker's slot
for i in range(5):
    head(box(-.32 + i * .024, -.31 + i * .024, .117, .121, 1.126, 1.144, 'Trim', bevel=0))
# ears that hold the head to the buttresses
for s in (-1, 1):
    box(s * .40, s * .41, -.18, .04, 1.16, 1.58, 'Panel', bevel=.004)
# the hood, with a light strip under its lip
head(prism([(-.13, 1.63), (.10, 1.63), (.20, 1.655), (.20, 1.675), (.10, 1.70), (-.13, 1.70)], -.46, .46, 'x', 'Trim', bevel=.008))
head(box(-.36, .36, .135, .185, 1.650, 1.656, 'Lamp', bevel=0))
head(box(-.30, .30, -.10, .04, 1.70, 1.712, 'Panel', bevel=.004))                   # a cover plate on top
for x in (-.27, .27):
    for y in (-.07, .01):
        head(rod((x, y, 1.712), (x, y, 1.717), .009, 'Steel', sides=6, bevel=.0015))
# the mast with its beacon, and an aerial
rod((.36, -.19, 1.62), (.36, -.19, 1.715), .016, 'Trim'); rod((.36, -.19, 1.715), (.36, -.19, 1.742), .021, 'Lamp', bevel=.005)
rod((.36, -.19, 1.742), (.36, -.19, 1.75), .017, 'Trim')
rod((-.36, -.19, 1.60), (-.36, -.19, 1.75), .005, 'Steel', sides=8)
# at the back: a conduit down the left side and a junction box
rod((-.30, -.225, .14), (-.30, -.225, 1.50), .018, 'Rubber'); box(-.36, -.24, -.245, -.215, .60, .78, 'Trim', bevel=.006)
for z in (.30, .95, 1.35):
    box(-.325, -.275, -.245, -.215, z, z + .03, 'Steel', bevel=.003)

# ---------------------------------------------------------------- one mesh
dg = bpy.context.evaluated_depsgraph_get(); bm = bmesh.new()
screen_faces = None
for ob in parts:
    me = bpy.data.meshes.new_from_object(ob.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)
    slot = ORDER.index(me.materials[0].name); n0 = len(bm.faces); bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    for f in bm.faces[n0:]:
        f.material_index = slot
    bpy.data.meshes.remove(me)
me = bpy.data.meshes.new('Desk'); bm.normal_update()
# keep the normals the modifiers made: they are in the corner data the bmesh took over
bm.to_mesh(me); bm.free()
for o in parts:
    bpy.data.objects.remove(o)
for n in ORDER:
    me.materials.append(mat(n))
desk = bpy.data.objects.new('Desk', me); col.objects.link(desk)
bpy.context.view_layer.objects.active = desk; desk.select_set(True)
print(f'DESK {len(me.polygons)} faces, {sum(len(p.vertices) - 2 for p in me.polygons)} triangles')

# ---------------------------------------------------------------- where each face is in the atlas
# The screen's front takes the top of the atlas whole; everything else is unwrapped below it.
si = ORDER.index('Screen'); uv = me.uv_layers.new(name='UV')
front = []      # the screen's face that looks at the reader
n_out = Vector((0, math.cos(TILT), math.sin(TILT)))
for p in me.polygons:
    if p.material_index == si and p.normal.dot(n_out) > .99:
        front.append(p.index)
assert len(front) == 1, f'the screen has {len(front)} fronts'
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=.004, area_weight=0, correct_aspect=True, scale_to_bounds=False)
bpy.ops.uv.pack_islands(margin=.004, rotate=True)
bpy.ops.object.mode_set(mode='OBJECT')
uv = me.uv_layers['UV']                 # (the layer's data has moved while the mesh was being edited)
data = np.empty(len(me.loops) * 2, np.float32); uv.uv.foreach_get('vector', data); data = data.reshape(-1, 2)
low = 1 - SCREEN_ROWS - .01
data[:, 1] *= low                       # everything into the lower part (v = 0 is the picture's bottom row)
p = me.polygons[front[0]]
across = Vector((-1, 0, 0)); up = Vector((0, -math.sin(TILT), math.cos(TILT)))      # (the reader's right is -x)
cs = [me.vertices[me.loops[l].vertex_index].co for l in p.loop_indices]
us = [c.dot(across) for c in cs]; vs = [c.dot(up) for c in cs]
SW, SH = max(us) - min(us), max(vs) - min(vs)          # the glass: metres across and up
for l, u, v in zip(p.loop_indices, us, vs):
    data[l] = (.01 + .98 * (u - min(us)) / SW, 1 - SCREEN_ROWS + .005 + (SCREEN_ROWS - .01) * (v - min(vs)) / SH)
uv.uv.foreach_set('vector', data.reshape(-1)); me.update()
print(f'SCREEN glass {SW:.3f} m by {SH:.3f} m')

# ---------------------------------------------------------------- what is painted: the screen, and two name plates
def lettering(text, size, weight=0):
    """The outline of a line of writing as a black-and-white picture (white = ink); rendered by Blender's own letters."""
    return text, size


def paint_screen(w, h):
    """The screen's picture, w by h, top row first: values 0..1 of (r, g, b) and how much it glows."""
    img = np.zeros((h, w, 3), np.float32); glow = np.zeros((h, w), np.float32)
    green = np.array((.30, 1.0, .66)); dim = np.array((.10, .42, .28)); amber = np.array((1.0, .58, .12)); back = np.array((.004, .022, .016))
    img[:] = back
    yy, xx = np.mgrid[0:h, 0:w]
    img *= (1 - .35 * ((yy % 4) == 0))[..., None]                       # scan lines
    vign = 1 - .55 * (((xx / w - .5) * 2) ** 2 + ((yy / h - .5) * 2) ** 2) / 2
    def rect(x0, y0, x1, y1, c, g=1.0):
        x0, x1, y0, y1 = int(x0 * w), int(x1 * w), int(y0 * h), int(y1 * h); img[y0:y1, x0:x1] = c; glow[y0:y1, x0:x1] = g
    def frame(x0, y0, x1, y1, c, t=.004, g=1.0):
        rect(x0, y0, x1, y0 + t * w / h, c, g); rect(x0, y1 - t * w / h, x1, y1, c, g); rect(x0, y0, x0 + t, y1, c, g); rect(x1 - t, y0, x1, y1, c, g)
    glow[:] = .10
    rect(.03, .05, .97, .215, dim * .55, .45); rect(.03, .05, .045, .215, amber, 1)          # the header bar
    frame(.03, .26, .97, .93, dim, g=.6)
    rows = ((.30, .42, True), (.445, .565, False), (.59, .71, False), (.735, .855, False))
    for y0, y1, lit in rows:
        rect(.05, y0, .95, y1, dim * (.50 if lit else .16), .5 if lit else .2)
        rect(.05, y0, .058, y1, green if lit else dim, 1 if lit else .5)
        rect(.075, y0 + .03, .115, y1 - .03, amber if lit else dim * .8, 1 if lit else .4)   # the entry's mark
    rect(.80, .335, .93, .385, green, 1)                                                     # "open" tag on the first
    img *= vign[..., None]
    return img, glow


def text_mask(text, w, h, x0, y0, x1, y1, bold=False):
    """Where the letters are, as a w by h picture of 0..1 (top row first): text fitted into the box (fractions)."""
    s2 = bpy.data.scenes.new('t'); cu = bpy.data.curves.new('t', 'FONT'); cu.body = text; cu.align_x = 'LEFT'; cu.align_y = 'BOTTOM'
    if bold: cu.offset = .012
    ob = bpy.data.objects.new('t', cu); s2.collection.objects.link(ob)
    m = bpy.data.materials.new('ink'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    e = nt.nodes.new('ShaderNodeEmission'); o = nt.nodes.new('ShaderNodeOutputMaterial'); nt.links.new(e.outputs[0], o.inputs[0]); cu.materials.append(m)
    bpy.context.view_layer.update(); dgl = bpy.context.evaluated_depsgraph_get()
    tm = bpy.data.meshes.new_from_object(ob); xs = [v.co.x for v in tm.vertices]; ys = [v.co.y for v in tm.vertices]
    bw, bh = max(xs) - min(xs), max(ys) - min(ys); bpy.data.meshes.remove(tm)
    pw, ph = int((x1 - x0) * w), int((y1 - y0) * h)
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s2.collection.objects.link(cam); s2.camera = cam
    cam.data.type = 'ORTHO'; scale = max(bw / pw, bh / ph)      # metres per pixel
    cam.data.ortho_scale = scale * max(pw, ph); cam.location = (min(xs) + scale * pw / 2, min(ys) + scale * ph / 2 - (scale * ph - bh) / 2, 5)
    s2.render.resolution_x = pw; s2.render.resolution_y = ph; s2.render.resolution_percentage = 100
    s2.render.engine = 'BLENDER_EEVEE'; s2.render.film_transparent = True; s2.view_settings.view_transform = 'Standard'
    s2.world = bpy.data.worlds.new('tw'); s2.world.color = (0, 0, 0)
    path = os.path.join(BUILD, '_text.png'); s2.render.filepath = path; s2.render.image_settings.file_format = 'PNG'; s2.render.image_settings.color_mode = 'RGBA'
    bpy.ops.render.render(write_still=True, scene=s2.name)
    im = bpy.data.images.load(path); px = np.empty(pw * ph * 4, np.float32); im.pixels.foreach_get(px); a = px.reshape(ph, pw, 4)[::-1, :, 3]
    bpy.data.images.remove(im); os.remove(path)
    bpy.data.objects.remove(ob); bpy.data.objects.remove(cam); bpy.data.scenes.remove(s2)
    out = np.zeros((h, w), np.float32); X0, Y0 = int(x0 * w), int(y0 * h); out[Y0:Y0 + ph, X0:X0 + pw] = a
    return out


SPX_W, SPX_H = int(.98 * SIZE), int((SCREEN_ROWS - .01) * SIZE)
pic, picglow = paint_screen(SPX_W, SPX_H)
green = np.array((.30, 1.0, .66)); amber = np.array((1.0, .58, .12)); pale = np.array((.75, 1.0, .88))
for text, box_, colour, bold in (('SIDE CONTRACTS', (.065, .075, .70, .19), pale, True),
                                 ('ANIMAL RESEARCH STATION', (.135, .335, .77, .385), pale, False),
                                 ('OPEN', (.815, .343, .915, .378), np.array((.0, .06, .04)), True),
                                 ('NO FURTHER LISTINGS', (.135, .485, .60, .525), green * .55, False),
                                 ('DUSTSPIRE JUNCTION', (.72, .10, .95, .135), amber, False),
                                 ('INDEPENDENT BOARD', (.72, .15, .95, .18), green * .7, False),
                                 ('PRESS TO OPEN', (.40, .955, .60, .985), green * .6, False)):
    m = text_mask(text, SPX_W, SPX_H, *box_, bold=bold)
    pic = pic * (1 - m[..., None]) + colour * m[..., None]; picglow = np.maximum(picglow * (1 - m), m * min(1, float(colour.max()) + .2))

# ---------------------------------------------------------------- the shaders that are baked
# One node group makes, for a look: colour (paint worn to metal on the edges, dirt in the corners), metal, roughness.
def bake_material(m, look, what):
    colour, metal, rough, wear, glows = LOOKS[look]
    m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); N = nt.nodes.new; L = nt.links.new
    out = N('ShaderNodeOutputMaterial'); em = N('ShaderNodeEmission'); L(em.outputs[0], out.inputs[0])
    geo = N('ShaderNodeNewGeometry'); bev = N('ShaderNodeBevel'); bev.samples = 8; bev.inputs['Radius'].default_value = .012
    # edges: where the rounded normal leaves the true one
    dot = N('ShaderNodeVectorMath'); dot.operation = 'DOT_PRODUCT'; L(geo.outputs['Normal'], dot.inputs[0]); L(bev.outputs[0], dot.inputs[1])
    edge = N('ShaderNodeMapRange'); edge.inputs['From Min'].default_value = .90; edge.inputs['From Max'].default_value = .995
    edge.inputs['To Min'].default_value = 1; edge.inputs['To Max'].default_value = 0; L(dot.outputs['Value'], edge.inputs['Value'])
    noise = N('ShaderNodeTexNoise'); noise.inputs['Scale'].default_value = 38; noise.inputs['Detail'].default_value = 6; noise.inputs['Roughness'].default_value = .7
    big = N('ShaderNodeTexNoise'); big.inputs['Scale'].default_value = 5; big.inputs['Detail'].default_value = 5
    chip = N('ShaderNodeMath'); chip.operation = 'MULTIPLY'; L(edge.outputs[0], chip.inputs[0])
    nr = N('ShaderNodeMapRange'); nr.inputs['From Min'].default_value = .42; nr.inputs['From Max'].default_value = .62; L(noise.outputs['Fac'], nr.inputs['Value']); L(nr.outputs[0], chip.inputs[1])
    worn = N('ShaderNodeMath'); worn.operation = 'MULTIPLY'; worn.inputs[1].default_value = wear; L(chip.outputs[0], worn.inputs[0])
    ao = N('ShaderNodeAmbientOcclusion'); ao.samples = 24; ao.inputs['Distance'].default_value = .16
    aor = N('ShaderNodeMapRange'); aor.inputs['From Min'].default_value = .25; aor.inputs['From Max'].default_value = .95
    aor.inputs['To Min'].default_value = .30; aor.inputs['To Max'].default_value = 1; L(ao.outputs['AO'], aor.inputs['Value'])
    # dust that settles on what looks up, and streaks of grime
    up = N('ShaderNodeSeparateXYZ'); L(geo.outputs['Normal'], up.inputs[0])
    dust = N('ShaderNodeMapRange'); dust.inputs['From Min'].default_value = .55; dust.inputs['From Max'].default_value = 1
    dust.inputs['To Min'].default_value = 0; dust.inputs['To Max'].default_value = .16; L(up.outputs['Z'], dust.inputs['Value'])
    if what == 'colour':
        base = N('ShaderNodeRGB'); base.outputs[0].default_value = (*colour, 1)
        vary = N('ShaderNodeMixRGB'); vary.blend_type = 'MULTIPLY'; vary.inputs['Fac'].default_value = .5
        vr = N('ShaderNodeMapRange'); vr.inputs['To Min'].default_value = .72; vr.inputs['To Max'].default_value = 1.18; L(big.outputs['Fac'], vr.inputs['Value'])
        L(base.outputs[0], vary.inputs[1]); L(vr.outputs[0], vary.inputs[2])
        metalc = N('ShaderNodeRGB'); metalc.outputs[0].default_value = (.42, .43, .41, 1)
        mix = N('ShaderNodeMixRGB'); L(worn.outputs[0], mix.inputs['Fac']); L(vary.outputs[0], mix.inputs[1]); L(metalc.outputs[0], mix.inputs[2])
        dustc = N('ShaderNodeRGB'); dustc.outputs[0].default_value = (.30, .22, .13, 1)          # Kemik's dust
        dm = N('ShaderNodeMixRGB'); L(dust.outputs[0], dm.inputs['Fac']); L(mix.outputs[0], dm.inputs[1]); L(dustc.outputs[0], dm.inputs[2])
        shade = N('ShaderNodeMixRGB'); shade.blend_type = 'MULTIPLY'; shade.inputs['Fac'].default_value = 1
        L(dm.outputs[0], shade.inputs[1]); L(aor.outputs[0], shade.inputs[2])
        if glows:
            L(base.outputs[0], em.inputs['Color'])
        else:
            L(shade.outputs[0], em.inputs['Color'])
    elif what == 'orm':            # red: unused (1), green: roughness, blue: metal (as glTF has them)
        r = N('ShaderNodeMath'); r.operation = 'MULTIPLY_ADD'; r.inputs[1].default_value = -.22 if not metal >= 1 else .2; r.inputs[2].default_value = rough
        L(worn.outputs[0], r.inputs[0])
        r2 = N('ShaderNodeMath'); r2.operation = 'ADD'; L(r.outputs[0], r2.inputs[0])
        rn = N('ShaderNodeMapRange'); rn.inputs['To Min'].default_value = -.07; rn.inputs['To Max'].default_value = .09; L(noise.outputs['Fac'], rn.inputs['Value']); L(rn.outputs[0], r2.inputs[1])
        r3 = N('ShaderNodeMath'); r3.operation = 'ADD'; L(r2.outputs[0], r3.inputs[0]); L(dust.outputs[0], r3.inputs[1])
        mt = N('ShaderNodeMath'); mt.operation = 'MULTIPLY_ADD'; mt.inputs[1].default_value = 1 - metal; mt.inputs[2].default_value = metal; L(worn.outputs[0], mt.inputs[0])
        comb = N('ShaderNodeCombineXYZ'); comb.inputs[0].default_value = 1; L(r3.outputs[0], comb.inputs[1]); L(mt.outputs[0], comb.inputs[2])
        L(comb.outputs[0], em.inputs['Color'])
    elif what == 'glow':
        em.inputs['Color'].default_value = (1, 1, 1, 1) if glows else (0, 0, 0, 1)
    elif what == 'normal':         # a real surface: the bake takes its normal
        nt.nodes.remove(em); b = N('ShaderNodeBsdfPrincipled'); L(b.outputs[0], out.inputs[0])
        bump = N('ShaderNodeBump'); bump.inputs['Strength'].default_value = .05 if look not in ('Screen', 'Lamp', 'Light') else 0; bump.inputs['Distance'].default_value = .002
        L(noise.outputs['Fac'], bump.inputs['Height']); L(bump.outputs[0], b.inputs['Normal'])
    # the picture the bake writes into
    t = N('ShaderNodeTexImage'); t.name = 'target'; nt.nodes.active = t
    return t


sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 16; sc.cycles.use_denoising = False
sc.render.bake.margin = 6; sc.render.bake.use_clear = True
sc.view_settings.view_transform = 'Standard'
baked = {}
for what in ('colour', 'orm', 'glow', 'normal'):
    im = bpy.data.images.new('Desk_' + what, SIZE, SIZE, alpha=False, float_buffer=True); im.colorspace_settings.name = 'Non-Color'
    for look in ORDER:
        bake_material(mat(look), look, what).image = im
    bpy.context.view_layer.objects.active = desk; desk.select_set(True)
    if what == 'normal':
        bpy.ops.object.bake(type='NORMAL', normal_space='TANGENT')
    else:
        bpy.ops.object.bake(type='EMIT')
    px = np.empty(SIZE * SIZE * 4, np.float32); im.pixels.foreach_get(px); baked[what] = px.reshape(SIZE, SIZE, 4)[::-1].copy()      # top row first
    print('BAKED', what, float(baked[what][..., :3].mean()))

# the screen's picture goes over its part of the atlas
X0 = int(.01 * SIZE); Y0 = int(.005 * SIZE)
# (painted in display values; the atlas holds linear light)
baked['colour'][Y0:Y0 + SPX_H, X0:X0 + SPX_W, :3] = np.where(pic <= .04045, pic / 12.92, ((pic + .055) / 1.055) ** 2.4)
baked['glow'][Y0:Y0 + SPX_H, X0:X0 + SPX_W, :3] = picglow[..., None]
baked['orm'][Y0:Y0 + SPX_H, X0:X0 + SPX_W, :3] = (1, .10, 0)
baked['normal'][Y0:Y0 + SPX_H, X0:X0 + SPX_W, :3] = (.5, .5, 1)
# a margin round it, so that no other colour bleeds in at the small sizes of the picture
for k in ('colour', 'glow', 'orm', 'normal'):
    a = baked[k]; a[:Y0, :, :3] = a[Y0:Y0 + 1, :, :3]; a[Y0 + SPX_H:int(SCREEN_ROWS * SIZE), :, :3] = a[Y0 + SPX_H - 1:Y0 + SPX_H, :, :3]
    a[:int(SCREEN_ROWS * SIZE), :X0, :3] = a[:int(SCREEN_ROWS * SIZE), X0:X0 + 1, :3]; a[:int(SCREEN_ROWS * SIZE), X0 + SPX_W:, :3] = a[:int(SCREEN_ROWS * SIZE), X0 + SPX_W - 1:X0 + SPX_W, :3]


def picture(name, a, srgb):
    im = bpy.data.images.new(name, SIZE, SIZE, alpha=False); im.colorspace_settings.name = 'sRGB' if srgb else 'Non-Color'
    rgba = np.ones((SIZE, SIZE, 4), np.float32); rgba[..., :3] = np.clip(a[..., :3], 0, 1)
    im.pixels.foreach_set(rgba[::-1].reshape(-1)); im.filepath_raw = os.path.join(BUILD, name + '.png'); im.file_format = 'PNG'; im.save()
    return im


os.makedirs(BUILD, exist_ok=True)
# (The colour picture holds linear light, not display values: kemik.py reads a picture's numbers as they are
# stored and turns them into display values itself.)
images = {'colour': picture('DeskColour', baked['colour'], False), 'orm': picture('DeskOrm', baked['orm'], False),
          'glow': picture('DeskGlow', baked['glow'], False), 'normal': picture('DeskNormal', baked['normal'], False)}

# ---------------------------------------------------------------- one material with the baked pictures, as a .glb has it
final = bpy.data.materials.new('SideContracts'); final.use_nodes = True; nt = final.node_tree
b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); N = nt.nodes.new; L = nt.links.new
t = N('ShaderNodeTexImage'); t.image = images['colour']; L(t.outputs['Color'], b.inputs['Base Color'])
o = N('ShaderNodeTexImage'); o.image = images['orm']; sep = N('ShaderNodeSeparateColor'); L(o.outputs['Color'], sep.inputs[0])
L(sep.outputs['Green'], b.inputs['Roughness']); L(sep.outputs['Blue'], b.inputs['Metallic'])
g = N('ShaderNodeTexImage'); g.image = images['glow']; L(g.outputs['Color'], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 1
n = N('ShaderNodeTexImage'); n.image = images['normal']; nm = N('ShaderNodeNormalMap'); L(n.outputs['Color'], nm.inputs['Color']); L(nm.outputs[0], b.inputs['Normal'])
me.materials.clear(); me.materials.append(final)
for p in me.polygons:
    p.material_index = 0
me.update()
bpy.ops.export_scene.gltf(filepath=OUT, export_format='GLB', use_selection=False, export_apply=True, export_yup=True, export_animations=False)
print('DESK written', OUT)

# ---------------------------------------------------------------- a look at it
if PREVIEW:
    os.makedirs(PREVIEW, exist_ok=True)
    # in the preview the glow takes its colour from the colour picture, as in the game
    mixg = N('ShaderNodeMixRGB'); mixg.blend_type = 'MULTIPLY'; mixg.inputs['Fac'].default_value = 1
    L(t.outputs['Color'], mixg.inputs[1]); L(g.outputs['Color'], mixg.inputs[2]); L(mixg.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 3
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 96; sc.cycles.use_denoising = True
    sc.render.resolution_x = 900; sc.render.resolution_y = 1100; sc.view_settings.view_transform = 'Filmic' if 'Filmic' in [v.identifier for v in type(sc.view_settings).bl_rna.properties['view_transform'].enum_items] else 'AgX'
    floor = bpy.data.meshes.new('floor'); floor.from_pydata([(-4, -.25, 0), (4, -.25, 0), (4, 4, 0), (-4, 4, 0), (-4, -.25, 3), (4, -.25, 3)], [], [(0, 1, 2, 3), (0, 4, 5, 1)])
    fo = bpy.data.objects.new('floor', floor); col.objects.link(fo); fm = bpy.data.materials.new('floor'); fm.use_nodes = True
    fm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.23, .22, .21, 1); floor.materials.append(fm)
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); col.objects.link(sun); sun.rotation_euler = (math.radians(55), 0, math.radians(150)); sun.data.energy = 3.2; sun.data.angle = .1
    sc.world = bpy.data.worlds.new('w'); sc.world.use_nodes = True; sc.world.node_tree.nodes['Background'].inputs[0].default_value = (.55, .50, .45, 1); sc.world.node_tree.nodes['Background'].inputs[1].default_value = .7
    aim = bpy.data.objects.new('aim', None); col.objects.link(aim); aim.location = (0, 0, .9)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); col.objects.link(cam); sc.camera = cam; cam.data.lens = 50
    k = cam.constraints.new('TRACK_TO'); k.target = aim
    for name, at in (('front', (1.25, 3.1, 1.45)), ('side', (-2.9, 1.5, 1.2)), ('close', (.45, 1.25, 1.55))):
        cam.location = at; aim.location = (0, 0, 1.25 if name == 'close' else .9)
        sc.render.filepath = os.path.join(PREVIEW, f'Desk_{name}.png'); bpy.ops.render.render(write_still=True)
    print('PREVIEW written', PREVIEW)
