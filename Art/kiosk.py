"""The Side Contracts terminal is the author's model (assets\\Side Contracts Kiosk.glb, with its lights' movement
"Status_Lights" and the box it collides with, assets\\Side Contracts Kiosk-box-collision.glb). Its display is left
blank in the model for the plugin to fill: this paints that picture, and reads what the block's definition needs to
know of the model - where the display is and the box it collides with.
   build\\KioskScreen.png, build\\KioskGlow.png    the display's picture and how much of it glows (kemik.py puts them
                                                   on the material "Main display | blank glass")
   build\\Kiosk.json                               the display and the collision box, in the game's axes about the
                                                   middle of the model's foot (x right, y up, -z the way it looks)
   blender -b --factory-startup --python kiosk.py [-- preview-folder]"""
import bpy, os, sys, json, math
import numpy as np
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__)); BUILD = os.path.join(HERE, 'build'); ASSETS = os.path.join(HERE, '..', 'assets')
MODEL = os.path.join(ASSETS, 'Side Contracts Kiosk.glb'); COLLIDER = os.path.join(ASSETS, 'Side Contracts Kiosk-box-collision.glb')
DISPLAY = 'Main_Display'
W, H = 2048, 1024        # painted at twice the width the texture keeps, so the letters' edges are smooth


def game(v):
    """The model's axes (x right, y away from the reader, z up) to the game's, turned to look along -z."""
    return (-v[0], v[2], v[1])


def text_mask(text, w, h, x0, y0, x1, y1, bold=False, right=False):
    """Where the letters are, as a w by h picture of 0..1 (top row first): the text fitted into the box (fractions)."""
    s2 = bpy.data.scenes.new('t'); cu = bpy.data.curves.new('t', 'FONT'); cu.body = text; cu.align_x = 'LEFT'; cu.align_y = 'BOTTOM'
    if bold: cu.offset = .012
    ob = bpy.data.objects.new('t', cu); s2.collection.objects.link(ob)
    m = bpy.data.materials.new('ink'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    e = nt.nodes.new('ShaderNodeEmission'); o = nt.nodes.new('ShaderNodeOutputMaterial'); nt.links.new(e.outputs[0], o.inputs[0]); cu.materials.append(m)
    bpy.context.view_layer.update()
    tm = bpy.data.meshes.new_from_object(ob); xs = [v.co.x for v in tm.vertices]; ys = [v.co.y for v in tm.vertices]
    bw, bh = max(xs) - min(xs), max(ys) - min(ys); bpy.data.meshes.remove(tm)
    pw, ph = int((x1 - x0) * w), int((y1 - y0) * h)
    scale = max(bw / pw, bh / ph)      # metres per pixel
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s2.collection.objects.link(cam); s2.camera = cam
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = scale * max(pw, ph)
    left = min(xs) - (scale * pw - bw if right else 0)
    cam.location = (left + scale * pw / 2, min(ys) + bh / 2, 5)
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


def paint():
    """The display: the board's name, what it lists, and how it is opened. In the kiosk's own ice blue, one amber mark.
    Colours as the eye sees them (0..1); returns them and how much each place glows."""
    img = np.zeros((H, W, 3), np.float32); glow = np.zeros((H, W), np.float32)
    ice = np.array((.42, .90, 1.0)); dim = np.array((.10, .36, .46)); amber = np.array((1.0, .62, .16)); pale = np.array((.86, .97, 1.0)); back = np.array((.008, .030, .045))
    img[:] = back; glow[:] = .10
    yy, xx = np.mgrid[0:H, 0:W]
    img *= (1 - .30 * ((yy % 6) < 2))[..., None]                       # scan lines
    def rect(x0, y0, x1, y1, c, g=1.0):
        a, b, c0, d = int(x0 * W), int(x1 * W), int(y0 * H), int(y1 * H); img[c0:d, a:b] = c; glow[c0:d, a:b] = g
    def frame(x0, y0, x1, y1, c, t=.003, g=1.0):
        rect(x0, y0, x1, y0 + t * W / H, c, g); rect(x0, y1 - t * W / H, x1, y1, c, g); rect(x0, y0, x0 + t, y1, c, g); rect(x1 - t, y0, x1, y1, c, g)
    rect(.035, .07, .965, .20, dim * .5, .4); rect(.035, .07, .043, .20, amber, 1)                 # the head line
    frame(.035, .26, .965, .80, dim, g=.6)
    rect(.05, .30, .95, .55, dim * .55, .5); rect(.05, .30, .056, .55, ice, 1)                       # the listing
    rect(.068, .345, .10, .505, amber, 1)
    rect(.05, .59, .95, .76, dim * .16, .2); rect(.05, .59, .056, .76, dim, .5)                      # an empty line
    rect(.38, .85, .62, .94, dim * .45, .5); frame(.38, .85, .62, .94, ice, g=1)                     # the key
    words = (('INDEPENDENT CONTRACT BOARD', (.06, .095, .60, .175), pale, True, False),
             ('DUSTSPIRE JUNCTION', (.66, .105, .95, .165), amber, False, True),
             ('ANIMAL RESEARCH STATION', (.115, .335, .80, .43), pale, True, False),
             ('KEMIK    10 000 CREDITS', (.115, .455, .60, .515), ice * .8, False, False),
             ('1 LISTING', (.78, .46, .935, .51), ice, False, True),
             ('NO FURTHER LISTINGS', (.075, .645, .50, .705), ice * .45, False, False),
             ('OPEN', (.45, .872, .55, .918), pale, True, False))
    for text, box, colour, bold, right in words:
        m = text_mask(text, W, H, *box, bold=bold, right=right)
        img = img * (1 - m[..., None]) + colour * m[..., None]; glow = np.maximum(glow * (1 - m), m * min(1, float(colour.max()) + .1))
    vign = 1 - .45 * (((xx / W - .5) * 2) ** 2 + ((yy / H - .5) * 2) ** 2) / 2
    return img * vign[..., None], glow * vign


def save(name, a, w, h):
    im = bpy.data.images.new(name, w, h, alpha=False); im.colorspace_settings.name = 'Non-Color'
    rgba = np.ones((h, w, 4), np.float32); rgba[..., :3] = np.clip(a, 0, 1) if a.ndim == 3 else np.clip(a, 0, 1)[..., None]
    im.pixels.foreach_set(rgba[::-1].reshape(-1)); im.filepath_raw = os.path.join(BUILD, name + '.png'); im.file_format = 'PNG'; im.save()


def bounds(objects):
    pts = [o.matrix_world @ Vector(c) for o in objects for c in o.bound_box]
    g = [game(p) for p in pts]
    return [min(p[i] for p in g) for i in range(3)], [max(p[i] for p in g) for i in range(3)]


os.makedirs(BUILD, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
pic, glow = paint()
# (kemik.py takes a picture's numbers as linear light and turns them into the texture's sRGB itself.)
lin = np.where(pic <= .04045, pic / 12.92, ((pic + .055) / 1.055) ** 2.4)
save('KioskScreen', lin.reshape(H, W // 2, 2, 3).mean(2), W // 2, H)
save('KioskGlow', glow.reshape(H, W // 2, 2).mean(2), W // 2, H)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=MODEL)
bpy.context.view_layer.update()
d = bpy.data.objects[DISPLAY]; me = d.data
# The display's glass: the faces that look at the reader. Its middle, its size, and how far it leans back.
front = [p for p in me.polygons if (d.matrix_world.to_3x3() @ p.normal).y < -.9]
pts = [d.matrix_world @ me.vertices[i].co for p in front for i in p.vertices]
n = sum(((d.matrix_world.to_3x3() @ p.normal) * p.area for p in front), Vector()).normalized()
lo = Vector([min(p[i] for p in pts) for i in range(3)]); hi = Vector([max(p[i] for p in pts) for i in range(3)])
lean = math.degrees(math.atan2(n.z, -n.y))
whole_lo, whole_hi = bounds([o for o in bpy.data.objects if o.type == 'MESH'])
screen_lo, screen_hi = bounds([d])
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=COLLIDER)
bpy.context.view_layer.update()
box_lo, box_hi = bounds([o for o in bpy.data.objects if o.type == 'MESH'])
info = dict(display=dict(middle=[round(c, 4) for c in game((lo + hi) / 2)], width=round(hi.x - lo.x, 4), height=round(math.hypot(hi.z - lo.z, hi.y - lo.y), 4), lean=round(lean, 2)),
            screen=dict(lo=[round(c, 4) for c in screen_lo], hi=[round(c, 4) for c in screen_hi]),
            collider=dict(lo=[round(c, 4) for c in box_lo], hi=[round(c, 4) for c in box_hi]), model=dict(lo=[round(c, 4) for c in whole_lo], hi=[round(c, 4) for c in whole_hi]))
json.dump(info, open(os.path.join(BUILD, 'Kiosk.json'), 'w'), indent=1)
print('KIOSK', json.dumps(info))
