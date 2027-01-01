# Lengthens the stride of the Windmare's gallop: the recorded one covers 0.9 m a stride (3.8 m/s), far too little
# for an animal that runs 40 m/s. Each leg is turned as a whole about its hip, further along the swing it already makes.
#   python stride.py <in .anim> <out .anim> [factor]
# Plain Python (no numpy, no Blender). Art\build.ps1 runs it after the conversion; it reads the converter's file in
# Art\build and writes the one in Content\Kemik, so running it twice does not lengthen the stride twice.
import math, struct, sys

LEGS = ['Front.C', 'Front.L', 'Front.R', 'Hind.L', 'Hind.R']
CLIPS = {'gallop': 2.4}


def qmul(a, b):     # xyzw
    ax, ay, az, aw = a; bx, by, bz, bw = b
    return (aw * bx + ax * bw + ay * bz - az * by, aw * by - ax * bz + ay * bw + az * bx, aw * bz + ax * by - ay * bx + az * bw, aw * bw - ax * bx - ay * by - az * bz)


def main(src, dst, factor=None):
    f = open(src, 'rb'); head = f.read(4); nb, nc = struct.unpack('<2i', f.read(8))
    def txt():
        n = struct.unpack('<i', f.read(4))[0]; return f.read(n).decode()
    names, heads, clips = [], [], []
    for i in range(nb):
        names.append(txt()); heads.append(f.read(12))
    for c in range(nc):
        n = txt(); meta = f.read(28); fr = struct.unpack('<i', meta[:4])[0]
        clips.append((n, meta, fr, list(struct.unpack('<%df' % (fr * nb * 10), f.read(fr * nb * 40)))))
    for n, meta, fr, d in clips:
        k = factor or CLIPS.get(n)
        if n not in CLIPS:
            continue
        fps = struct.unpack('<f', meta[8:12])[0]
        for leg in LEGS:
            hip, low, hoof = (names.index(leg + s) for s in ('.Upper', '.Lower', '.Hoof'))
            def at(frame, bone): o = (frame * nb + bone) * 10; return d[o], d[o + 1], d[o + 2]
            # how far back the hoof is from under the hip, as an angle (0: straight down)
            swing = []
            for fi in range(fr):
                h, t = at(fi, hip), at(fi, hoof)
                swing.append(math.atan2(t[2] - h[2], h[1] - t[1]))
            mean = sum(swing[:-1]) / (fr - 1)
            for fi in range(fr):
                phi = -(k - 1) * (swing[fi] - mean)     # about x; positive turns the leg forward (-z)
                c, s = math.cos(phi), math.sin(phi)
                r = (math.sin(phi / 2), 0.0, 0.0, math.cos(phi / 2))
                h = at(fi, hip)
                for bone in (hip, low, hoof):
                    o = (fi * nb + bone) * 10
                    y, z = d[o + 1] - h[1], d[o + 2] - h[2]
                    d[o + 1], d[o + 2] = h[1] + y * c - z * s, h[2] + y * s + z * c
                    d[o + 3:o + 7] = qmul(r, tuple(d[o + 3:o + 7]))
            z = [at(fi, hoof)[2] for fi in range(fr)]; y = [at(fi, hoof)[1] for fi in range(fr)]
            print('  %s %s: hoof z %.2f..%.2f (stride %.2f m), y %.2f..%.2f' % (n, leg, min(z), max(z), max(z) - min(z), min(y), max(y)))
    out = open(dst, 'wb'); out.write(head); out.write(struct.pack('<2i', nb, nc))
    for n, h in zip(names, heads):
        b = n.encode(); out.write(struct.pack('<i', len(b))); out.write(b); out.write(h)
    for n, meta, fr, d in clips:
        b = n.encode(); out.write(struct.pack('<i', len(b))); out.write(b); out.write(meta); out.write(struct.pack('<%df' % len(d), *d))
    out.close()


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2], float(sys.argv[3]) if len(sys.argv) > 3 else None)
