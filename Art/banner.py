"""The picture of a side contract in the terminal's "Side Contracts" tab: <Content/Kemik>/<Name>Banner.png, 1840 x 690
as the game's own contract banners are (which are DDS files named .png). Run in Blender:
    blender -b --factory-startup --python banner.py -- <Name> <Content/Kemik folder> [look folder] [crop=0..1]

Where it comes from, the first that is there:
  assets\\pictures\\<Name>.png (or .jpg)   a picture of the author's - a screenshot of the place; a strip of it is
                                          taken, as wide as the banner is: its middle, or with "crop=0.2" a fifth
                                          of what is left over cut from the top and the rest from the bottom
  build\\<Name>.json                      the station's own blocks as boxes (written by the scratch test "boxes" from
                                          Station.cs: cells of 0.25 m, x right, y up, z back) - drawn as a model of
                                          the station on Kemik's ground. Not a photograph: every block is a plain box.
"""
import bpy, os, sys, json, math, struct
import numpy as np
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__)); ASSETS = os.path.join(HERE, '..', 'assets'); BUILD = os.path.join(HERE, 'build')
args = sys.argv[sys.argv.index('--') + 1:]
CROP = float(next((a[5:] for a in args if a.startswith('crop=')), .5)); args = [a for a in args if not a.startswith('crop=')]
NAME, OUT = args[0], args[1]; LOOK = args[2] if len(args) > 2 else None
W, H = 1840, 690

# what each kind of block looks like from far away: colour, metal, rough, glow, see-through
LOOKS = {
    'ArmorCubeLight250': ((.33, .36, .37), .6, .55, 0, 1), 'ArmorSlab25Light': ((.28, .31, .33), .6, .5, 0, 1),
    'InteriorWallFlat250': ((.56, .6, .6), .2, .6, 0, 1), 'InteriorWallFlatHalf250': ((.56, .6, .6), .2, .6, 0, 1), 'HalfCoverWall125': ((.42, .45, .45), .3, .6, 0, 1),
    'DeckPanel250': ((.2, .22, .24), .5, .5, 0, 1), 'Truss250': ((.16, .17, .18), .7, .5, 0, 1),
    'WindowFlat250': ((.25, .55, .65), 0, .1, .15, .45),
    'Spotlight50': ((1, .93, .8), 0, .4, 14, 1), 'LightPanel150': ((.85, .95, 1), 0, .4, 6, 1), 'InteriorLight50': ((.85, .95, 1), 0, .4, 6, 1),
    'LCDWide300': ((.2, .85, 1), 0, .3, 5, 1), 'Laptop': ((.2, .85, 1), 0, .3, 1.5, 1),
    'Locker200': ((.1, .3, .36), .5, .45, 0, 1), 'CargoContainer150': ((.42, .34, .14), .4, .5, 0, 1), 'Crate100': ((.4, .3, .12), .2, .6, 0, 1),
    'Battery250': ((.12, .4, .2), .5, .45, 0, 1), 'Antenna150': ((.7, .72, .72), .8, .3, 0, 1), 'Barrel125': ((.5, .2, .08), .5, .5, 0, 1),
    'Table250': ((.45, .47, .48), .4, .5, 0, 1), 'Bed200': ((.3, .36, .5), 0, .8, 0, 1), 'Timer50': ((.1, .12, .13), .5, .4, 0, 1), 'Button25': ((.8, .5, .1), 0, .4, 2, 1),
}
PLAIN = ((.36, .38, .4), .4, .5, 0, 1)
M = .25


def write(px, path):
    """px: H x W x 4, sRGB values, top row first."""
    data, n = b'', 0
    while True:
        data += np.clip(px * 255 + .5, 0, 255).astype(np.uint8).tobytes(); n += 1
        if min(px.shape[:2]) <= 1:
            break
        h, w = px.shape[0] // 2 * 2, px.shape[1] // 2 * 2; px = px[:h, :w]
        px = (px[::2, ::2] + px[1::2, ::2] + px[::2, 1::2] + px[1::2, 1::2]) / 4
    hd = struct.pack('<4s7I44x', b'DDS ', 124, 0x2100F, H, W, W * 4, 1, n)
    hd += struct.pack('<2I4s5I', 32, 4, b'DX10', 0, 0, 0, 0, 0) + struct.pack('<5I', 0x401008, 0, 0, 0, 0)
    hd += struct.pack('<5I', 29, 3, 0, 1, 0)                                     # R8G8B8A8 sRGB, as the game's own banners
    open(path, 'wb').write(hd + data)


def pixels(im):
    w, h = im.size; px = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(px)
    return px.reshape(h, w, 4)[::-1]


bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
own = next((os.path.join(ASSETS, 'pictures', NAME + e) for e in ('.png', '.jpg', '.jpeg') if os.path.exists(os.path.join(ASSETS, 'pictures', NAME + e))), None)
if own:
    im = bpy.data.images.load(own); w, h = im.size
    # the middle of it, in the banner's proportions, then to the banner's size
    cw, ch = (w, round(w * H / W)) if w * H <= h * W else (round(h * W / H), h)
    px = pixels(im); y0, x0 = round((h - ch) * CROP), (w - cw) // 2; px = px[y0:y0 + ch, x0:x0 + cw]
    ys = ((np.arange(H) + .5) * ch / H).astype(int); xs = ((np.arange(W) + .5) * cw / W).astype(int)
    if ch >= 2 * H:      # (much larger: every pixel the mean of those it stands for)
        k = ch // H; px = px[:H * k, :cw // k * k].reshape(H, k, cw // k, k, 4).mean((1, 3)); xs = ((np.arange(W) + .5) * px.shape[1] / W).astype(int); ys = np.arange(H)
    px = px[ys][:, xs].copy(); px[..., 3] = 1
    # (An ordinary picture's numbers are as they are stored, which is what the banner wants; only a picture of
    # floating-point numbers - .exr, .hdr - is linear light and has to be turned.)
    if im.is_float:
        px[..., :3] = np.where(px[..., :3] <= .0031308, px[..., :3] * 12.92, 1.055 * np.clip(px[..., :3], 1e-9, None) ** (1 / 2.4) - .055)
    print(f'BANNER {NAME}: from {os.path.basename(own)} ({w} x {h}), {cw} x {ch} of it, {round((h - ch) * CROP)} rows under its top')
else:
    boxes = json.load(open(os.path.join(BUILD, NAME + '.json')))
    mats = {}

    def look(block, build):
        key = (block, build < 1)
        if key in mats: return mats[key]
        colour, metal, rough, glow, solid = LOOKS.get(block, PLAIN)
        if build < 1: colour = tuple(c * f for c, f in zip(colour, (.75, .6, .5)))      # (what is half torn down: rust)
        m = bpy.data.materials.new(block); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']
        b.inputs['Base Color'].default_value = (*colour, 1); b.inputs['Metallic'].default_value = metal; b.inputs['Roughness'].default_value = rough
        if glow: b.inputs['Emission Color'].default_value = (*colour, 1); b.inputs['Emission Strength'].default_value = glow
        if solid < 1:
            b.inputs['Alpha'].default_value = solid
            if hasattr(m, 'surface_render_method'): m.surface_render_method = 'BLENDED'
        mats[key] = m
        return m

    lo = Vector([min(b['lo'][i] for b in boxes) for i in range(3)]) * M; hi = Vector([max(b['hi'][i] for b in boxes) for i in range(3)]) * M
    for b in boxes:
        # game (x right, y up, z back) -> Blender (x right, y away, z up): y_blender = -z_game
        l, h = Vector(b['lo']) * M, Vector(b['hi']) * M
        if b['build'] < 1: h = Vector((h.x, l.y + (h.y - l.y) * max(.25, b['build']), h.z))      # (a wall half torn down stands half as high)
        bpy.ops.mesh.primitive_cube_add(size=1, location=((l.x + h.x) / 2, -(l.z + h.z) / 2, (l.y + h.y) / 2))
        o = bpy.context.object; o.scale = (h.x - l.x - .01, h.z - l.z - .01, h.y - l.y - .01); o.data.materials.append(look(b['block'], b['build']))
        if b['block'].startswith('Armor') or b['block'].startswith('Interior') or b['block'] == 'DeckPanel250':
            mod = o.modifiers.new('b', 'BEVEL'); mod.width = .03; mod.segments = 2
        if b['block'] == 'Truss250':      # (a truss is a frame, not a box)
            mod = o.modifiers.new('w', 'WIREFRAME'); mod.thickness = .07; mod.use_replace = True
    mid = (lo + hi) / 2; floor = lo.y + 2.0      # (the foundation stands two metres out of the rock raised for it)
    # Kemik's ground: the flat top the station stands on, its sides falling away, and the plain around it
    soil = bpy.data.materials.new('soil'); soil.use_nodes = True; nt = soil.node_tree; sb = nt.nodes['Principled BSDF']
    noise = nt.nodes.new('ShaderNodeTexNoise'); noise.inputs['Scale'].default_value = .35; noise.inputs['Detail'].default_value = 8
    ramp = nt.nodes.new('ShaderNodeValToRGB'); ramp.color_ramp.elements[0].color = (.12, .075, .04, 1); ramp.color_ramp.elements[1].color = (.3, .2, .1, 1)
    nt.links.new(noise.outputs['Fac'], ramp.inputs['Fac']); nt.links.new(ramp.outputs['Color'], sb.inputs['Base Color']); sb.inputs['Roughness'].default_value = .95
    bump = nt.nodes.new('ShaderNodeBump'); bump.inputs['Strength'].default_value = .5; nt.links.new(noise.outputs['Fac'], bump.inputs['Height']); nt.links.new(bump.outputs['Normal'], sb.inputs['Normal'])
    hx, hy = (hi.x - lo.x) / 2 + 4, (hi.z - lo.z) / 2 + 4; drop, run = 6.0, 14.0
    v = [(-hx, -hy, 0), (hx, -hy, 0), (hx, hy, 0), (-hx, hy, 0), (-hx - run, -hy - run, -drop), (hx + run, -hy - run, -drop), (hx + run, hy + run, -drop), (-hx - run, hy + run, -drop)]
    far = 900
    v += [(-far, -far, -drop), (far, -far, -drop), (far, far, -drop), (-far, far, -drop)]
    f = [(0, 1, 2, 3), (4, 5, 1, 0), (5, 6, 2, 1), (6, 7, 3, 2), (7, 4, 0, 3), (8, 9, 5, 4), (9, 10, 6, 5), (10, 11, 7, 6), (11, 8, 4, 7)]
    me = bpy.data.meshes.new('ground'); me.from_pydata(v, [], f); g = bpy.data.objects.new('ground', me); sc.collection.objects.link(g)
    g.location = (mid.x, -mid.z, floor); me.materials.append(soil)
    # the sky of a dry world, late in its day; the sun low from the left
    sc.world = bpy.data.worlds.new('w'); sc.world.use_nodes = True; wn = sc.world.node_tree; bg = wn.nodes['Background']
    sky = wn.nodes.new('ShaderNodeTexGradient'); co = wn.nodes.new('ShaderNodeTexCoord'); mp = wn.nodes.new('ShaderNodeMapping'); cr = wn.nodes.new('ShaderNodeValToRGB')
    mp.inputs['Rotation'].default_value = (0, math.radians(-90), 0)
    cr.color_ramp.elements[0].position = .5; cr.color_ramp.elements[0].color = (.95, .72, .5, 1); cr.color_ramp.elements[1].position = .68; cr.color_ramp.elements[1].color = (.22, .36, .6, 1)
    wn.links.new(co.outputs['Generated'], mp.inputs['Vector']); wn.links.new(mp.outputs['Vector'], sky.inputs['Vector']); wn.links.new(sky.outputs['Fac'], cr.inputs['Fac']); wn.links.new(cr.outputs['Color'], bg.inputs['Color'])
    bg.inputs['Strength'].default_value = 1.0
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sc.collection.objects.link(sun)
    sun.rotation_euler = (math.radians(66), 0, math.radians(-150)); sun.data.energy = 5; sun.data.color = (1, .86, .7); sun.data.angle = math.radians(2)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.lens = 40; cam.data.sensor_width = 36; cam.data.clip_end = 3000
    aim = Vector((mid.x + 3, -mid.z, floor + 4.5)); turn = math.radians(float(os.environ.get('BANNER_TURN', '-118'))); back = float(os.environ.get('BANNER_BACK', '40'))
    cam.location = aim + Vector((math.cos(turn) * back, math.sin(turn) * back, float(os.environ.get('BANNER_UP', '4.5'))))
    cam.rotation_euler = (aim - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.engine = 'BLENDER_EEVEE'; sc.render.resolution_x = W; sc.render.resolution_y = H; sc.render.resolution_percentage = 100
    sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA'; sc.render.film_transparent = False
    try:
        sc.eevee.taa_render_samples = 64; sc.eevee.use_shadows = True; sc.eevee.use_raytracing = True
        sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'
    except Exception as e:
        print('BANNER setting left as it is:', e)
    png = os.path.join(bpy.app.tempdir, NAME + 'Banner.png'); sc.render.filepath = png; bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(png); im.colorspace_settings.name = 'Non-Color'      # (as stored: sRGB values)
    px = pixels(im).copy(); px[..., 3] = 1
    print(f'BANNER {NAME}: a model of its {len(boxes)} boxes, {hi.x - lo.x:.1f} m by {hi.z - lo.z:.1f} m')
write(px, os.path.join(OUT, NAME + 'Banner.png'))
if LOOK:
    o = bpy.data.images.new('look', W, H, alpha=True); o.colorspace_settings.name = 'Non-Color'
    o.pixels.foreach_set(px[::-1].ravel()); o.file_format = 'PNG'; o.filepath_raw = os.path.join(LOOK, NAME + 'Banner_look.png'); o.save()
