"""The few sounds that were not among the given recordings, made from shaped noise. Usage: python sounds.py <output folder>
   vor_sprout (20 s) and vor_ungrow (8 s): the tree's cue sheet names them, but their files were not in the assets folder.
   A recording dropped into assets\\alien-tree-audio-v2 as sprout.wav / ungrow.wav replaces these.
   thud, squelch, hit: a body falling, the tree's grip, a blow landing."""
import sys, os, wave
import numpy as np
SR = 48000; rng = np.random.default_rng(11)
HERE = os.path.dirname(os.path.abspath(__file__))


def band(x, lo, hi):
    s = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1 / SR); s[(f < lo) | (f > hi)] = 0; return np.fft.irfft(s, len(x))


def creaks(sec, count, lo, hi, rising):
    n = int(sec * SR); y = np.zeros(n)
    for _ in range(count):
        at = rng.random() ** (.7 if rising else 1.4) * (sec - .6); d = .12 + rng.random() * .45; m = int(d * SR)
        t = np.arange(m) / SR; f0 = lo + rng.random() * (hi - lo); sweep = f0 * (1 + (.35 if rising else -.3) * t / d)
        saw = 2 * ((np.cumsum(sweep) / SR) % 1) - 1      # stick and slip: a rough, slowly sliding tone
        grit = band(rng.normal(0, 1, m), 400, 3500) * .5
        e = np.sin(np.pi * t / d) ** 2 * (.3 + .7 * rng.random())
        i = int(at * SR); y[i:i + m] += (band(saw, 80, 2500) * .6 + grit * (saw > .2)) * e
    bed = band(rng.normal(0, 1, n), 60, 500) * .05 * np.sin(np.pi * np.arange(n) / n)
    return y + bed


def save(path, x, peak):
    x = x / (np.abs(x).max() + 1e-9) * peak
    with wave.open(path, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).astype('<i2').tobytes())


if __name__ == '__main__':
    out = sys.argv[1]; given = os.path.join(HERE, '..', 'assets', 'alien-tree-audio-v2')
    for name, src, make in (('vor_sprout', 'sprout.wav', lambda: creaks(20, 46, 70, 210, True)), ('vor_ungrow', 'ungrow.wav', lambda: creaks(8, 24, 60, 180, False))):
        if os.path.exists(os.path.join(given, src)):
            open(os.path.join(out, name + '.wav'), 'wb').write(open(os.path.join(given, src), 'rb').read())
        else:
            save(os.path.join(out, name + '.wav'), make(), .07)
    n = int(.5 * SR); t = np.arange(n) / SR
    save(os.path.join(out, 'thud.wav'), np.sin(2 * np.pi * 55 * t * np.exp(-t * 2)) * np.exp(-t * 14) + band(rng.normal(0, 1, n), 100, 900) * np.exp(-t * 30) * .5, .25)
    save(os.path.join(out, 'squelch.wav'), band(rng.normal(0, 1, n), 300, 2200) * np.exp(-t * 9) * (.5 + .5 * np.sin(2 * np.pi * 23 * t)), .12)
    save(os.path.join(out, 'hit.wav'), band(rng.normal(0, 1, n), 150, 4000) * np.exp(-t * 40) + np.sin(2 * np.pi * 110 * t) * np.exp(-t * 25) * .6, .22)
    print('sounds made')
