"""Turns one of the models in ..\\assets (a .glb with its movements) into what the plugin loads:
   build\\<Name>.mesh       skin: bones, parts, vertices (read by VrmBuilder, which writes the game's .vrm)
   build\\<Name>.anim       every movement, 30 frames a second: each bone's place, turn and size in the model's own space
   build\\<Name>_cm/_nr/_add.dds           the opaque part's three textures (one atlas: their pictures and a palette of plain colours)
   build\\<Name>_glass_cm/_nr/_add.dds     the see-through part's, if the model has one
   build\\<Name>.json       what was found: size, bones, movements, sockets

Usage: blender -b --factory-startup --python kemik.py -- <Name> [preview folder]

Works for skinned animals and for props moved by their nodes alike: every bone of every armature and every other
object becomes one flat "bone", and each frame stores where that bone is as a whole. Axes here: x right, y forward, z up."""
import bpy, os, sys, json, math, struct
import numpy as np
from mathutils import Matrix, Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import write_dds, F

HERE = os.path.dirname(os.path.abspath(__file__)); ASSETS = os.path.join(HERE, '..', 'assets'); OUT = os.path.join(HERE, 'build')

# yaw: degrees about z that turn the model's front to +y. ground: put its lowest point of the rest pose at z = 0.
# loops: movements that repeat. double: objects whose faces are seen from both sides. lods: fractions of the triangles.
SPECS = {
    'Tricheliped': dict(src='alien-tripod-v4.glb', size=1.0, yaw=180, tex=1024, root='Root', loops=['scuttle'], lods=(.45, .15)),
    'Vorathorn': dict(src='alien-tree-animated.glb', size=1.0, yaw=180, tex=2048, root='Ground_Anchor', loops=['idle'], lods=(.45, .15)),
    'Windmare': dict(src='five-legged-mount-v2.glb', size=1.0, yaw=180, tex=2048, root='Root', loops=['idle', 'walk', 'trot', 'gallop'], lods=(.45, .15)),
    'Skrillhop': dict(src='alien-bird-v4.glb', size=2.0, yaw=180, tex=2048, root='root', loops=['hop_loop'], lods=(.45, .15)),
    'Glimmerwing': dict(src='alien-dragonfly-v10.glb', size=1.25, yaw=0, tex=1024, root='Body', double=['Wing'], lods=(.4, .12),
                        loops=['hover', 'forward_flight', 'bank_left', 'bank_right', 'climb_flight', 'dive_flight', 'glide_flight', 'glide_bank_left', 'glide_bank_right']),
    'Leviathan': dict(src='alien-sky-leviathan-v2.glb', size=1.0, yaw=180, tex=2048, root='Flight Attitude', ground=False, loops=['fly'], lods=(.5, .2)),
    'Saddle': dict(src='futuristic-saddle-v3.glb', size=1.0, yaw=180, tex=256, ground=False, lods=(.4,)),
    'Trap': dict(src='wildlife-capture-pod.glb', size=1.0, yaw=180, tex=256, ground=False, double=['membrane', 'halo', 'streak', 'scan'], lods=()),
    'Containment': dict(src='wildlife-containment-vessel-v2.glb', size=1.0, yaw=180, tex=512, ground=False, double=['observation', 'Side obs'], lods=(.4,)),
    'Relay': dict(src='relay-07.glb', size=1.0, yaw=180, tex=1024, ground=False, loops=['activate'], lods=(.4,)),
    # (the author's kiosk; its display is blank in the model: Art/kiosk.py paints what is on it. Its lights blink.)
    'Desk': dict(src='Side Contracts Kiosk.glb', size=1.0, yaw=180, tex=2048, ground=False, loops=['status_lights'], lods=(),
                 paint={'Main display | blank glass': ('KioskScreen.png', 'KioskGlow.png')},
                 # (its lettering lies a fifth of a millimetre over the cabinet: too little for the game, which showed
                 # the cabinet through it. Each of these is moved out of its surface by so many metres.)
                 proud={'Side_Contracts_Header': .003, 'Touch_Keyboard_Display': .003, 'Insignia': .003}),
}
C = np.array([[1, 0, 0], [0, 0, 1], [0, -1, 0]], float)      # these axes -> the game's (y up, forward is -z)


def clipname(n):
    return n.split('|')[0].strip().lower().replace(' ', '_')


def rot_z(deg):
    a = math.radians(deg); m = np.eye(4); m[:2, :2] = [[math.cos(a), -math.sin(a)], [math.sin(a), math.cos(a)]]; return m


def unscaled(m):
    """The matrix without its sizes: a node that rests at size 0 (hidden) still has a place and a turn."""
    loc, q, _ = Matrix(m).decompose(); return np.array(Matrix.Translation(loc) @ q.to_matrix().to_4x4())


def bind_world(ob, cache):
    if ob.name not in cache:
        local = unscaled(ob.matrix_local)
        cache[ob.name] = local if ob.parent is None else bind_world(ob.parent, cache) @ local
    return cache[ob.name]


def image_of(nt, bsdf, socket):
    n = next((l.from_node for l in nt.links if l.to_node == bsdf and l.to_socket.name == socket), None)
    while n is not None and n.type != 'TEX_IMAGE':
        n = next((l.from_node for l in nt.links if l.to_node == n), None)
    return n.image if n is not None else None


def pixels(im, size):
    w, h = im.size; px = np.empty(w * h * 4, F); im.pixels.foreach_get(px); px = px.reshape(h, w, 4)[::-1]      # top row first
    ys = (np.arange(size) + .5) * h / size; xs = (np.arange(size) + .5) * w / size
    if h >= size * 2 and w >= size * 2 and h % size == 0 and w % size == 0:
        k = h // size; j = w // size; return px.reshape(size, k, size, j, 4).mean((1, 3))
    return px[ys.astype(int)][:, xs.astype(int)]


def main(name, preview):
    spec = SPECS[name]; os.makedirs(OUT, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    bpy.ops.import_scene.gltf(filepath=os.path.join(ASSETS, spec['src']))
    for o in [o for o in bpy.data.objects if o.name.startswith('Icosphere')]:
        bpy.data.objects.remove(o)
    # proud: a flat piece that lies on another is moved out along the way it faces
    for oname, by in spec.get('proud', {}).items():
        me = bpy.data.objects[oname].data
        way = sum((p.normal * p.area for p in me.polygons), Vector()).normalized()
        for v in me.vertices: v.co += way * by
        me.update()
    # paint: a material of the model gets a picture of the plugin's own (and how much of it glows), from build\\
    for mname, (colour, glowing) in spec.get('paint', {}).items():
        m = bpy.data.materials[mname]; nt = m.node_tree; bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
        for socket, file in (('Base Color', colour), ('Emission Color', glowing)):
            for l in [l for l in nt.links if l.to_node == bsdf and l.to_socket.name == socket]: nt.links.remove(l)
            t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.join(OUT, file)); t.image.colorspace_settings.name = 'Non-Color'
            nt.links.new(t.outputs['Color'], bsdf.inputs[socket])
        bsdf.inputs['Emission Strength'].default_value = 1.0
        if hasattr(m, 'surface_render_method'): m.surface_render_method = 'DITHERED'
        m.blend_method = 'OPAQUE'
    fps = sc.render.fps
    objects = list(bpy.data.objects)
    arms = [o for o in objects if o.type == 'ARMATURE']
    meshes = [o for o in objects if o.type == 'MESH']
    cache = {}
    X = rot_z(spec.get('yaw', 0)); X[:3, :3] *= spec['size']

    # ---- bones: every armature bone, then every other object
    bones = []      # (name, kind, object, bone name, bind matrix in the scene)
    index = {}
    for a in arms:
        ab = bind_world(a, cache)
        for b in a.data.bones:
            index[(a.name, b.name)] = len(bones); bones.append((b.name, 'bone', a, b.name, ab @ np.array(b.matrix_local)))
    skinned = {}
    for o in objects:
        if o.type == 'ARMATURE':
            continue
        arm = o.find_armature() if o.type == 'MESH' and o.vertex_groups else None
        if arm is not None:
            skinned[o.name] = arm; continue
        index[(o.name, None)] = len(bones); bones.append((o.name, 'node', o, None, bind_world(o, cache)))
    for o in meshes:
        o.modifiers.clear()
    names = [b[0] for b in bones]
    assert len(set(names)) == len(names), 'two bones with one name'

    # ---- materials: pictures get a tile of the atlas each, plain colours a cell of the palette, see-through ones their own palette
    tiles, plain, glass = [], [], []      # tile: (key, material); plain/glass: material
    where = {}                            # material name -> ('tile', i) | ('plain', i) | ('glass', i)
    for m in bpy.data.materials:
        if m.users == 0:
            continue
        nt = m.node_tree; bsdf = next((n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'), None) if nt else None
        im = image_of(nt, bsdf, 'Base Color') if bsdf else None
        if getattr(m, 'surface_render_method', '') == 'BLENDED' or m.blend_method == 'BLEND':
            where[m.name] = ('glass', len(glass)); glass.append(m)
        elif im is not None:
            key = im.name
            i = next((i for i, t in enumerate(tiles) if t[0] == key), None)
            if i is None:
                i = len(tiles); tiles.append((key, m))
            where[m.name] = ('tile', i)
        else:
            where[m.name] = ('plain', len(plain)); plain.append(m)
    n_tiles = len(tiles) + (1 if plain else 0)
    grid = max(1, math.ceil(math.sqrt(n_tiles))); S = spec['tex']; T = S // grid
    cm = np.zeros((S, S, 4), F); nr = np.zeros((S, S, 4), F); ex = np.zeros((S, S, 4), F)
    nr[..., :3] = (.498, .498, 1.0); nr[..., 3] = .6; ex[..., 0] = 1

    def value(bsdf, socket, default):
        s = bsdf.inputs.get(socket) if bsdf else None
        if s is None: return default
        v = s.default_value
        return np.array(v[:]) if hasattr(v, '__len__') else float(v)

    report = {}
    for i, (key, m) in enumerate(tiles):
        nt = m.node_tree; bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
        y, x = (i // grid) * T, (i % grid) * T
        col = pixels(image_of(nt, bsdf, 'Base Color'), T); cm[y:y + T, x:x + T, :3] = col[..., :3]
        n = image_of(nt, bsdf, 'Normal'); orm = image_of(nt, bsdf, 'Roughness'); em = image_of(nt, bsdf, 'Emission Color')
        if n is not None:
            p = pixels(n, T); nr[y:y + T, x:x + T, 0] = p[..., 0]; nr[y:y + T, x:x + T, 1] = 1 - p[..., 1]; nr[y:y + T, x:x + T, 2] = p[..., 2]
        if orm is not None:
            p = pixels(orm, T); nr[y:y + T, x:x + T, 3] = np.clip(p[..., 1], .05, 1); cm[y:y + T, x:x + T, 3] = p[..., 2]
        else:
            nr[y:y + T, x:x + T, 3] = value(bsdf, 'Roughness', .6); cm[y:y + T, x:x + T, 3] = value(bsdf, 'Metallic', 0)
        strength = value(bsdf, 'Emission Strength', 0)
        if em is not None and strength > 0:
            e = pixels(em, T)[..., :3]
            if em.name == key:      # the picture itself glows: only its bright, strongly coloured parts do in the game
                lum = e.max(-1); sat = lum - e.min(-1); g = np.clip((sat - .35) * 3, 0, 1) * np.clip((lum - .4) * 3, 0, 1)
            else:
                g = np.clip(e.max(-1) * 1.5, 0, 1)
            ex[y:y + T, x:x + T, 1] = g * min(1, strength) * spec.get('glow', 1)
        report[m.name] = dict(tile=i, image=key, emission=None if em is None else em.name, strength=float(strength))
    cells = max(1, math.ceil(math.sqrt(max(1, len(plain))))); cell = max(4, T // cells)
    if plain:
        py, px = (len(tiles) // grid) * T, (len(tiles) % grid) * T
        for i, m in enumerate(plain):
            bsdf = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None) if m.node_tree else None
            base = value(bsdf, 'Base Color', np.array([.5, .5, .5, 1]))[:3]; emc = value(bsdf, 'Emission Color', np.array([0, 0, 0, 1]))[:3]
            strength = value(bsdf, 'Emission Strength', 0); glow = float(emc.max() * min(strength, 4) / 4) if strength > 0 else 0
            y, x = py + (i // cells) * cell, px + (i % cells) * cell
            shown = emc / max(emc.max(), 1e-6) if glow > .02 else base
            cm[y:y + cell, x:x + cell, :3] = np.clip(shown, 0, 1) ** (1 / 2.2) if False else np.clip(shown, 0, 1)
            cm[y:y + cell, x:x + cell, 3] = value(bsdf, 'Metallic', 0); nr[y:y + cell, x:x + cell, 3] = max(.05, value(bsdf, 'Roughness', .5))
            ex[y:y + cell, x:x + cell, 1] = min(1, glow * 2) if glow > .02 else 0
            report[m.name] = dict(plain=i, colour=[round(float(c), 3) for c in shown], glow=round(glow, 3))
    # linear colours -> the picture's (sRGB) values
    srgb = lambda c: np.where(c <= .0031308, c * 12.92, 1.055 * np.clip(c, 1e-9, None) ** (1 / 2.4) - .055)
    if plain:
        py, px = (len(tiles) // grid) * T, (len(tiles) % grid) * T
        cm[py:py + T, px:px + T, :3] = srgb(cm[py:py + T, px:px + T, :3])
    for i, (key, m) in enumerate(tiles):      # Blender gives picture colours as linear light
        y, x = (i // grid) * T, (i % grid) * T; cm[y:y + T, x:x + T, :3] = srgb(cm[y:y + T, x:x + T, :3])
    write_dds(os.path.join(OUT, name + '_cm.dds'), cm, True); write_dds(os.path.join(OUT, name + '_nr.dds'), nr, False)
    write_dds(os.path.join(OUT, name + '_add.dds'), ex[::2, ::2] if S >= 512 else ex, False)
    gcells = max(1, math.ceil(math.sqrt(max(1, len(glass))))); GS = 64; gcell = GS // gcells
    if glass:
        gcm = np.zeros((GS, GS, 4), F); gnr = np.zeros((GS, GS, 4), F); gex = np.zeros((GS, GS, 4), F)
        gnr[..., :3] = (.498, .498, 1.0); gnr[..., 3] = .15; gex[..., 0] = 1
        for i, m in enumerate(glass):
            bsdf = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None) if m.node_tree else None
            base = value(bsdf, 'Base Color', np.array([.5, .5, .5, 1])); alpha = float(value(bsdf, 'Alpha', 1.0)) if bsdf else .4
            alpha = min(alpha, float(base[3])) if len(base) > 3 else alpha
            emc = value(bsdf, 'Emission Color', np.array([0, 0, 0, 1]))[:3]; strength = value(bsdf, 'Emission Strength', 0)
            lit = base[:3] * alpha + emc * min(strength, 3) * .5      # the game adds this colour to what is behind
            y, x = (i // gcells) * gcell, (i % gcells) * gcell
            gcm[y:y + gcell, x:x + gcell, :3] = srgb(np.clip(lit, 0, 1)); gex[y:y + gcell, x:x + gcell, 3] = np.clip(alpha, .03, 1)
            report[m.name] = dict(glass=i, colour=[round(float(c), 3) for c in lit], alpha=round(alpha, 3))
        write_dds(os.path.join(OUT, name + '_glass_cm.dds'), gcm, True); write_dds(os.path.join(OUT, name + '_glass_nr.dds'), gnr, False)
        write_dds(os.path.join(OUT, name + '_glass_add.dds'), gex, False)

    # ---- the skin
    def rows_of(o, ratio):
        me = o.data
        if ratio < 1 and len(me.polygons) > 60:
            c = o.copy(); c.data = me.copy(); sc.collection.objects.link(c)
            mod = c.modifiers.new('d', 'DECIMATE'); mod.ratio = ratio
            dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(c.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)
            bpy.data.objects.remove(c)
        else:
            me = me.copy()
        if not me.uv_layers: me.uv_layers.new(name='UV')
        me.uv_layers[0].name = 'UV'; me.calc_loop_triangles(); me.calc_tangents(uvmap='UV')
        get = lambda col, attr, n, dt=F: (lambda x: (col.foreach_get(attr, x), x.reshape(-1, n) if n > 1 else x)[1])(np.empty(len(col) * n, dt))
        co = get(me.vertices, 'co', 3); li = get(me.loops, 'vertex_index', 1, np.int32); nrm = get(me.corner_normals, 'vector', 3)
        tan = get(me.loops, 'tangent', 3); sign = get(me.loops, 'bitangent_sign', 1); uv = get(me.uv_layers['UV'].uv, 'vector', 2)
        tris = get(me.loop_triangles, 'loops', 3, np.int32); poly = get(me.loop_triangles, 'polygon_index', 1, np.int32)
        mat = get(me.polygons, 'material_index', 1, np.int32)[poly]
        bad = np.linalg.norm(tan, axis=1) < 1e-4
        if bad.any():
            alt = np.cross(nrm[bad], [0.3, 0.5, 0.81]); tan[bad] = alt / np.linalg.norm(alt, axis=1, keepdims=True)
        B = X @ bind_world(o, cache); R = B[:3, :3] / spec['size']
        W = np.zeros((len(co), max(4, len(bones))), F)      # (four to a corner, also where the model has fewer bones)
        if o.name in skinned:
            arm = skinned[o.name]; g2b = {g.index: index[(arm.name, g.name)] for g in o.vertex_groups if (arm.name, g.name) in index}
            for v in me.vertices:
                for g in v.groups:
                    if g.group in g2b: W[v.index, g2b[g.group]] = g.weight
            lost = W.sum(1) < 1e-5
            if lost.any(): W[lost, index[(arm.name, arm.data.bones[0].name)]] = 1
        else:
            W[:, index[(o.name, None)]] = 1
        order = np.argsort(-W, 1)[:, :4]; w4 = np.take_along_axis(W, order, 1); w4 /= w4.sum(1, keepdims=True)
        pos = co @ B[:3, :3].T + B[:3, 3]
        # one corner per triangle corner: the material decides where in the atlas its colour is
        corner = tris.reshape(-1); cmat = np.repeat(mat, 3)
        slots = [s.material.name if s.material else None for s in o.material_slots] or [None]
        uvc = uv[corner].copy(); uvc[:, 1] = 1 - uvc[:, 1]; part = np.zeros(len(corner), np.int32)
        for si, mn in enumerate(slots):
            sel = cmat == si
            if not sel.any(): continue
            kind, i = where.get(mn, ('plain', 0))
            if kind == 'tile':
                # (a picture that is laid out more than once is folded back into its tile - but not one that reaches
                # exactly to its edge: 1.0 folded back is 0.0, and a piece that spans its whole picture, as a label
                # or a screen does, was left with its far corners on the near edge: a smear where its picture should be)
                u = uvc[sel]; u = np.where((u >= 0) & (u <= 1), u, u - np.floor(u)); u = np.clip(u, .5 / T, 1 - .5 / T)
                uvc[sel] = (u + [i % grid, i // grid]) / grid
            elif kind == 'plain':
                uvc[sel] = [((len(tiles) % grid) * T + (i % cells + .5) * cell) / S, ((len(tiles) // grid) * T + (i // cells + .5) * cell) / S]
            else:
                uvc[sel] = [((i % gcells) + .5) * gcell / GS, ((i // gcells) + .5) * gcell / GS]; part[sel] = 1
        v = li[corner]
        g = lambda a: a @ C.T
        row = np.concatenate([g(pos[v]), g(nrm[corner] @ R.T), g(tan[corner] @ R.T), sign[corner][:, None], uvc, order[v].astype(F), w4[v]], 1).astype('<f4')
        two = any(s.lower() in o.name.lower() for s in spec.get('double', []))
        bpy.data.meshes.remove(me)
        return row, part, two

    def lod(ratio):
        R, P, D = [], [], []
        for o in meshes:
            if len(o.data.polygons) == 0: continue
            row, part, two = rows_of(o, ratio); R.append(row); P.append(part); D.append(np.full(len(part), two))
        row = np.concatenate(R); part = np.concatenate(P); two = np.concatenate(D)
        out_rows, out_idx, counts = [], [], []
        base = 0
        for p in range(2 if glass else 1):
            sel = np.nonzero(part == p)[0]; r = row[sel]
            key = np.round(r * [1e4] * 3 + [0] * 0 if False else r, 4)
            _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True)
            idx = inv.reshape(-1, 3)[:, [0, 2, 1]]      # the game winds its triangles clockwise
            both = two[sel].reshape(-1, 3)[:, 0] | (p == 1)
            if both.any():
                # the other side: the same corners the other way round, with the normal turned
                back = r[first].copy(); back[:, 3:6] *= -1; n0 = len(first)
                idx = np.concatenate([idx, (idx[both][:, [0, 2, 1]] + n0)]); out_rows.append(np.concatenate([r[first], back]))
            else:
                out_rows.append(r[first])
            out_idx.append(idx.reshape(-1) + base); counts.append(idx.size); base += len(out_rows[-1])
        return np.concatenate(out_rows).astype('<f4'), np.concatenate(out_idx).astype('<i4'), counts

    heads = [(X @ b[4])[:3, 3] for b in bones]
    lods = [lod(1.0)] + [lod(r) for r in spec.get('lods', ())]
    lo = lods[0][0][:, :3].min(0); hi = lods[0][0][:, :3].max(0)
    lift = -lo[1] if spec.get('ground', True) else 0.0      # game axes: y is up
    with open(os.path.join(OUT, name + '.mesh'), 'wb') as f:
        f.write(struct.pack('<3i', len(bones), len(lods), 2 if glass else 1))
        for b, h in zip(bones, heads):
            s = b[0].encode(); hg = C @ h; f.write(struct.pack('<i', len(s)) + s + struct.pack('<i3f', -1, hg[0], hg[1] + lift, hg[2]))
        for rows, idx, counts in lods:
            rows = rows.copy(); rows[:, 1] += lift
            f.write(struct.pack('<i', len(rows))); f.write(struct.pack(f'<{len(counts)}i', *counts)); f.write(rows.tobytes()); f.write(idx.tobytes())

    # ---- movements
    acts = sorted(bpy.data.actions, key=lambda a: a.name)
    def play(act):
        for o in objects:
            slot = next((s for s in act.slots if s.identifier == 'OB' + o.name), None) if act is not None else None
            if slot is None:
                if o.animation_data: o.animation_data.action = None
                continue
            if not o.animation_data: o.animation_data_create()
            o.animation_data.action = act; o.animation_data.action_slot = slot
    Xi = np.linalg.inv(X); binds_inv = [np.linalg.inv(b[4]) for b in bones]
    Cm = np.eye(4); Cm[:3, :3] = C; Cmi = Cm.T
    def sample():
        out = np.zeros((len(bones), 10), F)
        for i, (bn, kind, o, pb, bind) in enumerate(bones):
            Wm = np.array(o.matrix_world) @ np.array(o.pose.bones[pb].matrix) if kind == 'bone' else np.array(o.matrix_world)
            Hm = np.eye(4); Hm[:3, 3] = heads[i]
            A = Cm @ (X @ Wm @ binds_inv[i] @ Xi @ Hm) @ Cmi
            L = A[:3, :3]; s = np.linalg.norm(L, axis=0)
            Rm = np.eye(3)
            if s.min() > 1e-5:
                Rm = L / s
                if np.linalg.det(Rm) < 0: Rm[:, 0] *= -1; s[0] *= -1
            else:
                s = np.where(s > 1e-5, s, 0)
            q = Matrix(Rm).to_quaternion()
            out[i] = [A[0, 3], A[1, 3] + lift, A[2, 3], q.x, q.y, q.z, q.w, s[0], s[1], s[2]]
        return out
    clips = []; root = names.index(spec['root']) if spec.get('root') in names else 0
    for act in acts:
        play(act); f0, f1 = act.frame_range; seconds = (f1 - f0) / fps; n = max(1, round(seconds * 30))
        frames = []
        for k in range(n + 1):
            fr = f0 + (f1 - f0) * k / n; sc.frame_set(int(fr), subframe=fr - int(fr)); bpy.context.view_layer.update(); frames.append(sample())
        frames = np.stack(frames); cn = clipname(act.name); loop = cn in spec.get('loops', [])
        travel = frames[-1, root, :3] - frames[0, root, :3]
        if loop:      # it stays where it is: the plugin moves it
            frames[:, :, :3] -= np.linspace(0, 1, n + 1)[:, None, None] * travel
        # a turned-over quaternion is the same turn: keep each bone's on one side so that blending goes the short way
        for k in range(1, n + 1):
            flip = (frames[k, :, 3:7] * frames[k - 1, :, 3:7]).sum(1) < 0; frames[k, flip, 3:7] *= -1
        clips.append((cn, frames, loop, float(np.linalg.norm(travel[[0, 2]]) / seconds) if seconds > 0 else 0.0, travel))
        print(f'   {cn}: {seconds:.2f} s, {n + 1} frames, loop {loop}, root travels {np.round(travel, 2)}')
    play(None); sc.frame_set(0); bpy.context.view_layer.update()
    rest = sample()[None]
    clips.append(('rest', rest, False, 0.0, np.zeros(3)))
    with open(os.path.join(OUT, name + '.anim'), 'wb') as f:
        f.write(b'KAN2' + struct.pack('<2i', len(bones), len(clips)))
        for b, h in zip(bones, heads):
            s = b[0].encode(); hg = C @ h; f.write(struct.pack('<i', len(s)) + s + struct.pack('<3f', hg[0], hg[1] + lift, hg[2]))
        for cn, frames, loop, speed, travel in clips:
            s = cn.encode(); f.write(struct.pack('<i', len(s)) + s + struct.pack('<2i5f', len(frames), int(loop), 30.0, speed, *travel)); f.write(frames.astype('<f4').tobytes())
    info = dict(name=name, bones=names, min=[float(x) for x in lo + [0, lift, 0]], max=[float(x) for x in hi + [0, lift, 0]], glass=bool(glass),
                triangles=[int(sum(c)) // 3 for _, _, c in lods], clips={c[0]: dict(seconds=(len(c[1]) - 1) / 30, loop=c[2], speed=c[3], travel=[float(x) for x in c[4]]) for c in clips},
                heads={n: [float(x) for x in C @ h + [0, lift, 0]] for n, h in zip(names, heads)}, materials=report)
    json.dump(info, open(os.path.join(OUT, name + '.json'), 'w'), indent=1)
    print(f'{name}: {len(bones)} bones, triangles {info["triangles"]}, box {np.round(info["min"], 2)} .. {np.round(info["max"], 2)} (x right, y up, -z forward)')

    if preview:      # a look at it from the front-left, as the game will face it (+y is forward here)
        os.makedirs(preview, exist_ok=True)
        for o in objects:
            if o.parent is None: o.matrix_world = Matrix(X) @ o.matrix_world
        bpy.context.view_layer.update()
        size = float(np.linalg.norm(hi - lo)); mid = (lo + hi) / 2; mid = np.array([mid[0], -mid[2], mid[1]])
        cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
        cam.location = mid + np.array([-.9, 1.3, .55]) * size; cam.data.clip_end = size * 10; cam.data.clip_start = size / 500
        t = bpy.data.objects.new('t', None); sc.collection.objects.link(t); t.location = mid
        k = cam.constraints.new('TRACK_TO'); k.target = t
        sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sc.collection.objects.link(sun); sun.rotation_euler = (.8, .2, 2.4); sun.data.energy = 4
        sc.world = bpy.data.worlds.new('w'); sc.world.color = (.25, .27, .3)
        sc.render.engine = 'BLENDER_EEVEE'; sc.render.resolution_x = 900; sc.render.resolution_y = 700
        sc.render.filepath = os.path.join(preview, name + '.png'); bpy.ops.render.render(write_still=True)


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]
    main(a[0], a[1] if len(a) > 1 else None)
