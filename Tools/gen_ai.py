"""Textures for the AI Lab: plot markers (dot, ring, diamond) and the core sphere's panelling.
Usage: python3 Tools/gen_ai.py   (numpy, scipy, pillow)."""
import os, sys
import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(__file__))
from gen_planets import smooth, hexrgb  # noqa: E402
from gen_gateway import noise2  # noqa: E402

OUT = os.path.join(os.path.dirname(__file__), '..', 'Assets', 'MajorsOrbit', 'Resources', 'Tex')


def rgba(alpha, name, n):
    a = np.zeros((n, n, 4)); a[..., :3] = 1.0; a[..., 3] = np.clip(alpha, 0, 1)
    Image.fromarray((a * 255 + 0.5).astype(np.uint8), 'RGBA').save(os.path.join(OUT, name))
    print('wrote', name)


def markers():
    n = 128
    y, x = np.mgrid[0:n, 0:n].astype(np.float64)
    dx, dy = (x - n / 2 + 0.5) / (n / 2), (y - n / 2 + 0.5) / (n / 2)
    r = np.hypot(dx, dy)
    rgba(smooth(0.92, 0.8, r), 'dot.png', n)
    rgba(smooth(0.94, 0.84, r) * smooth(0.56, 0.68, r), 'ring.png', n)
    d = np.abs(dx) + np.abs(dy)
    rgba(smooth(0.95, 0.85, d) * (1 - 0.8 * smooth(0.52, 0.42, d)), 'diamond.png', n)


def core():
    n = 1024
    base = np.zeros((n, n, 3)) + hexrgb('#e6e4ec')
    base *= (0.92 + 0.1 * noise2(n, n, 260, 4, 4))[..., None]
    rng = np.random.default_rng(261)
    for k in range(0, n, 64):
        base[k:k + 3, :] = hexrgb('#8f8c99')
    for row in range(0, n, 64):
        x = 0
        while x < n:
            w = int(rng.integers(64, 220))
            base[row:row + 64, x:x + 3] = hexrgb('#8f8c99')
            if rng.random() < 0.25:
                base[row + 18:row + 46, x + 14:x + min(w - 14, 90)] = hexrgb('#3b3846')
            x += w
    Image.fromarray((np.clip(base, 0, 1) * 255).astype(np.uint8)).save(os.path.join(OUT, 'core_rep.jpg'), quality=88)
    print('wrote core_rep.jpg')


if __name__ == '__main__':
    markers(); core()
