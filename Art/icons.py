"""Renders the inventory pictures of the three items: <Content/Kemik>/<Name>Icon.png, 200 x 200 on nothing, as the game's
own item pictures are (which are DDS files named .png: the game takes a picture for a menu by that ending). Run in Blender: blender -b --factory-startup --python icons.py -- <Name> <Content/Kemik folder>
The trap is shown without its field and the containment with its hatch shut: the first frame of their one movement."""
import bpy, os, struct, sys
import numpy as np
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__)); ASSETS = os.path.join(HERE, '..', 'assets')
SPECS = {'Saddle': ('futuristic-saddle-v3.glb', (-.9, -1.3, .55)), 'Trap': ('wildlife-capture-pod.glb', (-.9, -1.3, .75)),
         'Containment': ('wildlife-containment-vessel-v2.glb', (-1.1, -1.2, .6)),
         # the block: seen from its front (+y here... the .glb's front is +z, Blender's -y), with its lights on
         'Relay': ('relay-07.glb', (-.8, -1.4, .45)),
         # the animals, for the screen of the first research station (pictures.ps1): "blender ... -- <Name> <folder> lcd"
         'Tricheliped': ('alien-tripod-v4.glb', (-.9, -1.3, .6)), 'Vorathorn': ('alien-tree-animated.glb', (-.7, -1.4, .3)),
         'Windmare': ('five-legged-mount-v2.glb', (-1.2, -1.1, .35)), 'Skrillhop': ('alien-bird-v4.glb', (-1.1, -1.2, .25)),
         'Glimmerwing': ('alien-dragonfly-v10.glb', (-.8, -1.2, .8))}
FRAME = {'Relay': 18}       # how far into the first movement (of 30 frames a second)
SIZE = 200


def main(name, out, lcd=False):
    """lcd: a picture for a screen instead - <Name>Pic.dds, 1024 x 512 as the wide screen's own pixels are: the animal
    in the right half on a dark ground, the left half left dark for the words."""
    SIZE = 512 if lcd else 200
    src, eye = SPECS[name]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    bpy.ops.import_scene.gltf(filepath=os.path.join(ASSETS, src))
    for o in [o for o in bpy.data.objects if o.name.startswith('Icosphere')]:
        bpy.data.objects.remove(o)
    objects = list(bpy.data.objects)
    act = next(iter(sorted(bpy.data.actions, key=lambda a: a.name)), None)
    if act is not None:
        for o in objects:
            slot = next((s for s in act.slots if s.identifier == 'OB' + o.name), None)
            if slot is None:
                continue
            if not o.animation_data: o.animation_data_create()
            o.animation_data.action = act; o.animation_data.action_slot = slot
        sc.frame_set(int(act.frame_range[0]) + FRAME.get(name, 0))
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    lo, hi = np.full(3, 1e9), np.full(3, -1e9)
    for o in objects:
        if o.type != 'MESH':
            continue
        e = o.evaluated_get(dg); m = e.matrix_world
        if min(abs(x) for x in m.to_scale()) < 1e-3:      # the field: not there yet
            o.hide_render = True
            continue
        for c in e.bound_box:
            p = np.array(m @ Vector(c)); lo, hi = np.minimum(lo, p), np.maximum(hi, p)
    size = float(np.linalg.norm(hi - lo)); mid = (lo + hi) / 2
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = size * 1.02
    cam.location = mid + np.array(eye) * size * 2; cam.data.clip_end = size * 10; cam.data.clip_start = size / 100
    t = bpy.data.objects.new('t', None); sc.collection.objects.link(t); t.location = mid
    k = cam.constraints.new('TRACK_TO'); k.target = t
    for rot, energy in (((.8, .2, 2.4), 4.5), ((1.2, 0, -1.0), 1.5)):
        sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sc.collection.objects.link(sun); sun.rotation_euler = rot; sun.data.energy = energy
    sc.world = bpy.data.worlds.new('w'); sc.world.color = (.05, .07, .08) if lcd else (.35, .37, .4)
    sc.render.engine = 'BLENDER_EEVEE'; sc.render.resolution_x = SIZE; sc.render.resolution_y = SIZE; sc.render.resolution_percentage = 100
    sc.render.film_transparent = not lcd; sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA'
    png = os.path.join(bpy.app.tempdir, name + 'Icon.png')
    sc.render.filepath = png; bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(png)
    px = np.array(im.pixels[:], np.float32).reshape(SIZE, SIZE, 4)[::-1]       # as stored (sRGB), top row first
    print(f'{name}: covers {float((px[..., 3] > .5).mean()):.2f} of the picture')
    if lcd:
        wide = np.empty((SIZE, SIZE * 2, 4), np.float32); wide[:] = px[2, 2]; wide[:, SIZE:] = px
        # (the seam: the render's left edge runs out into the ground colour over 48 pixels)
        k = np.clip(np.arange(SIZE, dtype=np.float32) / 48, 0, 1)[None, :, None]
        wide[:, SIZE:] = px[2, 2] * (1 - k) + px * k
        px = wide
    H, W = px.shape[:2]
    data, n = b'', 0
    while True:
        data += np.clip(px * 255 + .5, 0, 255).astype(np.uint8).tobytes(); n += 1
        if min(px.shape[:2]) <= 1:
            break
        h, w = px.shape[0] // 2 * 2, px.shape[1] // 2 * 2; px = px[:h, :w]
        a = px[..., 3:4]; c = px[..., :3] * a                                    # colours weighed by how solid they are
        a2 = (a[::2, ::2] + a[1::2, ::2] + a[::2, 1::2] + a[1::2, 1::2]) / 4
        c2 = (c[::2, ::2] + c[1::2, ::2] + c[::2, 1::2] + c[1::2, 1::2]) / 4
        px = np.concatenate([c2 / np.maximum(a2, 1e-5), a2], 2)
    hd = struct.pack('<4s7I44x', b'DDS ', 124, 0x2100F, H, W, W * 4, 1, n)
    hd += struct.pack('<2I4s5I', 32, 4, b'DX10', 0, 0, 0, 0, 0) + struct.pack('<5I', 0x401008, 0, 0, 0, 0)
    hd += struct.pack('<5I', 29, 3, 0, 1, 0)                                     # R8G8B8A8 sRGB, as the game's item pictures
    open(os.path.join(out, name + ('Pic.dds' if lcd else 'Icon.png')), 'wb').write(hd + data)
    import shutil; shutil.copy(png, os.path.join(os.environ.get('TEMP', '.'), 'animals-of-kemik', name + ('Pic_look.png' if lcd else 'Icon_look.png')))


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]
    main(a[0], a[1], len(a) > 2 and a[2] == 'lcd')
