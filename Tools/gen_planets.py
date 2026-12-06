"""Generates the space + planet textures for Majors Orbit (equirectangular, wrap around a sphere).
Usage: python3 Tools/gen_planets.py [all]   ("all" also rebuilds sky, rings, glows; needs numpy, scipy, pillow). Output: Assets/MajorsOrbit/Resources/Tex/"""
import os, sys
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter

OUT = os.path.join(os.path.dirname(__file__), '..', 'Assets', 'MajorsOrbit', 'Resources', 'Tex')
W, H = 2048, 1024


def perm(seed):
    p = np.random.default_rng(seed).permutation(256)
    return np.concatenate([p, p, p])


def perlin(x, y, z, p):
    xi = np.floor(x).astype(np.int64); yi = np.floor(y).astype(np.int64); zi = np.floor(z).astype(np.int64)
    xf = x - xi; yf = y - yi; zf = z - zi
    xi &= 255; yi &= 255; zi &= 255
    u = xf * xf * xf * (xf * (xf * 6 - 15) + 10)
    v = yf * yf * yf * (yf * (yf * 6 - 15) + 10)
    w = zf * zf * zf * (zf * (zf * 6 - 15) + 10)

    def grad(h, a, b, c):
        h = h & 15
        uu = np.where(h < 8, a, b)
        vv = np.where(h < 4, b, np.where((h == 12) | (h == 14), a, c))
        return np.where(h & 1 == 0, uu, -uu) + np.where(h & 2 == 0, vv, -vv)

    A = p[xi] + yi; AA = p[A] + zi; AB = p[A + 1] + zi
    B = p[xi + 1] + yi; BA = p[B] + zi; BB = p[B + 1] + zi
    lerp = lambda t, a, b: a + t * (b - a)
    x1 = lerp(u, grad(p[AA], xf, yf, zf), grad(p[BA], xf - 1, yf, zf))
    x2 = lerp(u, grad(p[AB], xf, yf - 1, zf), grad(p[BB], xf - 1, yf - 1, zf))
    y1 = lerp(v, x1, x2)
    x3 = lerp(u, grad(p[AA + 1], xf, yf, zf - 1), grad(p[BA + 1], xf - 1, yf, zf - 1))
    x4 = lerp(u, grad(p[AB + 1], xf, yf - 1, zf - 1), grad(p[BB + 1], xf - 1, yf - 1, zf - 1))
    y2 = lerp(v, x3, x4)
    return lerp(w, y1, y2)


def sphere(w=W, h=H):
    lon = (np.arange(w) + 0.5) / w * 2 * np.pi - np.pi
    lat = np.pi / 2 - (np.arange(h) + 0.5) / h * np.pi
    lon, lat = np.meshgrid(lon, lat)
    return np.cos(lat) * np.cos(lon), np.sin(lat), np.cos(lat) * np.sin(lon), lat


def fbm(X, Y, Z, seed, freq=2.0, octaves=7, gain=0.5, ridged=False):
    p = perm(seed)
    total = np.zeros_like(X); amp = 1.0; norm = 0.0
    for o in range(octaves):
        n = perlin(X * freq + 13.7 * o, Y * freq + 7.1 * o, Z * freq + 3.3 * o, p)
        if ridged:
            n = 1.0 - np.abs(n) * 2.0
        total += n * amp; norm += amp
        amp *= gain; freq *= 2.0
    return total / norm


def norm01(a):
    lo, hi = np.percentile(a, 0.5), np.percentile(a, 99.5)
    return np.clip((a - lo) / (hi - lo), 0, 1)


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def hexrgb(s):
    s = s.lstrip('#')
    return np.array([int(s[i:i + 2], 16) for i in (0, 2, 4)], dtype=np.float64) / 255.0


def ramp(h, stops):
    xs = [s[0] for s in stops]
    cols = np.array([hexrgb(s[1]) for s in stops])
    return np.stack([np.interp(h, xs, cols[:, c]) for c in range(3)], axis=-1)


def relief(h, lat, strength):
    """Bakes soft relief into the colour so mountains read without a normal map."""
    h = gaussian_filter(h, 1.6, mode=('nearest', 'wrap'))
    dx = (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) / np.maximum(np.cos(lat), 0.15)
    dy = np.zeros_like(h); dy[1:-1] = h[:-2] - h[2:]
    return np.clip(1.0 + strength * 0.75 * (dx * -0.8 + dy * 0.9), 0.62, 1.38)


def save(rgb, name, quality=92):
    img = Image.fromarray((np.clip(rgb, 0, 1) * 255 + 0.5).astype(np.uint8), 'RGB')
    img.save(os.path.join(OUT, name), quality=quality)
    print('wrote', name, img.size)
    return img


def mix(a, b, t):
    return a + (b - a) * t[..., None]


def planet_net(X, Y, Z, lat):
    h = norm01(fbm(X, Y, Z, 11, 1.7, 8) + 0.35 * fbm(X, Y, Z, 12, 5.0, 5, ridged=True))
    sea = np.percentile(h, 74)
    depth = np.clip((sea - h) / sea, 0, 1)
    ocean = ramp(depth, [(0, '#27c4cf'), (0.05, '#1a93c4'), (0.16, '#0f5cab'), (0.45, '#0a3a86'), (1, '#061f55')])
    land_h = np.clip((h - sea) / (1 - sea), 0, 1)
    land = ramp(land_h, [(0, '#c9c08a'), (0.04, '#4f8a3c'), (0.3, '#3b6a34'), (0.55, '#5d6452'), (0.82, '#84888c'), (1, '#e9eef4')])
    snow = smooth(0.7, 0.95, np.abs(np.sin(lat)) + 0.25 * fbm(X, Y, Z, 13, 6, 4)) * smooth(0.0, 0.06, land_h)
    land = mix(land, np.ones(3) * np.array([0.95, 0.97, 1.0]), snow)
    ice = smooth(0.9, 0.97, np.abs(np.sin(lat)) + 0.08 * fbm(X, Y, Z, 14, 8, 4))
    is_land = smooth(sea - 0.002, sea + 0.004, h)
    rgb = mix(ocean, land, is_land)
    rgb = mix(rgb, np.array([0.92, 0.96, 1.0]), ice * 0.9)
    shade = relief(np.maximum(h, sea), lat, 55.0)
    return rgb * shade[..., None], h, sea


def planet_sec(X, Y, Z, lat):
    h = norm01(fbm(X, Y, Z, 21, 1.5, 8) + 0.45 * fbm(X, Y, Z, 22, 4.0, 6, ridged=True))
    sea = np.percentile(h, 42)
    depth = np.clip((sea - h) / sea, 0, 1)
    ocean = ramp(depth, [(0, '#1f9c86'), (0.06, '#13725f'), (0.25, '#0b4a44'), (1, '#04201f')])
    land_h = np.clip((h - sea) / (1 - sea), 0, 1)
    forest = 0.5 + 0.5 * fbm(X, Y, Z, 23, 24, 4)
    land = ramp(land_h, [(0, '#3a6b3d'), (0.12, '#1f5230'), (0.42, '#173f27'), (0.62, '#343a36'), (0.88, '#262b2c'), (1, '#6f7a78')])
    land = land * (0.78 + 0.4 * forest)[..., None]
    rgb = mix(ocean, land, smooth(sea - 0.002, sea + 0.004, h))
    shade = relief(np.maximum(h, sea), lat, 70.0)
    return rgb * shade[..., None], h, sea


def planet_is(X, Y, Z, lat):
    base = norm01(fbm(X, Y, Z, 31, 1.6, 8))
    steps = 7.0
    t = base * steps
    f = t - np.floor(t)
    h = (np.floor(t) + smooth(0.72, 1.0, f)) / steps  # mesas and terraces
    h = norm01(h + 0.06 * fbm(X, Y, Z, 32, 9, 4))
    rgb = ramp(h, [(0, '#8a5a2c'), (0.18, '#b8793c'), (0.42, '#d49b55'), (0.62, '#e2b676'), (0.82, '#c98646'), (1, '#f1dcb0')])
    band = 0.5 + 0.5 * fbm(X, Y * 3.0, Z, 33, 3.0, 5)
    rgb = rgb * (0.86 + 0.26 * band)[..., None]
    river = np.abs(fbm(X, Y, Z, 34, 2.6, 6))
    rmask = (1 - smooth(0.004, 0.022, river)) * (1 - smooth(0.35, 0.6, base))
    bank = (1 - smooth(0.02, 0.07, river)) * (1 - smooth(0.4, 0.65, base))
    rgb = mix(rgb, hexrgb('#6f8a45'), bank * 0.55)
    rgb = mix(rgb, hexrgb('#5fb3b8'), rmask * 0.95)
    shade = relief(h, lat, 60.0)
    return rgb * shade[..., None], h, 0.0


def planet_ai(X, Y, Z, lat):
    ridge = fbm(X, Y, Z, 41, 2.2, 7, ridged=True)
    h = norm01(0.55 * fbm(X, Y, Z, 42, 1.4, 7) + 0.6 * ridge)
    sea = np.percentile(h, 22)
    lake = ramp(np.clip((sea - h) / sea, 0, 1), [(0, '#5a48c4'), (0.2, '#2f2590'), (1, '#140f4d')])
    land_h = np.clip((h - sea) / (1 - sea), 0, 1)
    land = ramp(land_h, [(0, '#4a2a78'), (0.25, '#6a3fa8'), (0.5, '#8a5bcf'), (0.78, '#a67be6'), (0.95, '#d9c2ff'), (1, '#f6efff')])
    facet = np.round((0.5 + 0.5 * fbm(X, Y, Z, 43, 14, 3)) * 5) / 5  # crystalline faceting
    land = land * (0.78 + 0.4 * facet)[..., None]
    rgb = mix(lake, land, smooth(sea - 0.002, sea + 0.004, h))
    shade = relief(np.maximum(h, sea), lat, 80.0)
    return rgb * shade[..., None], h, sea


def planet_se(X, Y, Z, lat):
    h = norm01(fbm(X, Y, Z, 51, 1.6, 8) + 0.5 * fbm(X, Y, Z, 52, 3.5, 6, ridged=True))
    rgb = ramp(h, [(0, '#d9a56b'), (0.1, '#b9683a'), (0.3, '#8e3d22'), (0.55, '#a8482a'), (0.8, '#bf6238'), (0.96, '#d29a72'), (1, '#ecd9c4')])
    canyon = np.abs(fbm(X, Y, Z, 53, 2.2, 6))
    cmask = (1 - smooth(0.004, 0.03, canyon)) * (1 - smooth(0.3, 0.55, h))
    rgb = mix(rgb, hexrgb('#e2b683'), cmask * 0.85)
    cap = smooth(0.8, 0.95, np.sin(lat) + 0.18 * fbm(X, Y, Z, 54, 5, 5))  # ivory north cap
    rgb = mix(rgb, hexrgb('#f4ece0'), cap)
    shade = relief(h, lat, 75.0)
    return rgb * shade[..., None], h, 0.0


def clouds(X, Y, Z):
    """Cloud cover (0..1). It is baked into each planet's colour map so the clouds are lit with the planet."""
    warp = fbm(X, Y, Z, 61, 2.0, 4)
    c = fbm(X + 0.35 * warp, Y * 1.6 + 0.35 * warp, Z + 0.35 * warp, 62, 2.4, 7)
    return smooth(0.08, 0.42, c) * 0.92


CLOUDS = {'net': (0.85, (1, 1, 1), 0), 'sec': (0.6, (0.93, 0.97, 0.95), 500), 'is': (0.5, (1, 0.95, 0.86), 900),
          'ai': (0.6, (0.97, 0.93, 1), 1300), 'se': (0.4, (1, 0.92, 0.84), 1700)}


def shell():
    """Triangular lattice for the Cyber planet's protective geodesic shell (transparent)."""
    w, h = 2048, 1024
    u = np.arange(w)[None, :] / w; v = np.arange(h)[:, None] / h
    n = 28.0
    a = u * n * 2; b = v * n; c = a * 0.5 + b; d = a * 0.5 - b
    def line(t, width):
        f = np.abs(t - np.round(t))
        return 1 - smooth(0.0, width, f)
    g = np.maximum(np.maximum(line(b, 0.035), line(c, 0.035)), line(d, 0.035))
    fade = smooth(0.02, 0.2, v) * smooth(0.02, 0.2, 1 - v)
    rgba = np.zeros((h, w, 4)); rgba[..., 0] = 0.55; rgba[..., 1] = 1.0; rgba[..., 2] = 0.9
    rgba[..., 3] = g * 0.5 * fade + 0.035
    Image.fromarray((np.clip(rgba, 0, 1) * 255).astype(np.uint8), 'RGBA').save(os.path.join(OUT, 'shell_sec.png'))
    print('wrote shell_sec.png')


def ring():
    """Radial strip for the Data/AI planet's particulate rings: u = inner -> outer."""
    w, h = 1024, 64
    rng = np.random.default_rng(71)
    u = np.arange(w) / w
    band = np.zeros(w)
    for f, amp in [(6, 0.5), (17, 0.3), (41, 0.25), (97, 0.2)]:
        band += amp * np.sin(u * f * 2 * np.pi + rng.uniform(0, 6.28))
    band = norm01(band)
    gaps = 1 - 0.85 * np.exp(-((u - 0.42) / 0.035) ** 2) - 0.6 * np.exp(-((u - 0.7) / 0.02) ** 2)
    alpha = (0.25 + 0.75 * band) * gaps * smooth(0, 0.06, u) * smooth(0, 0.1, 1 - u)
    grain = rng.uniform(0.55, 1.0, size=(h, w))
    rgba = np.zeros((h, w, 4))
    col = ramp(band, [(0, '#8a6ad6'), (0.6, '#cdb6ff'), (1, '#ffffff')])
    rgba[..., :3] = col[None, :, :]
    rgba[..., 3] = alpha[None, :] * grain * 0.85
    Image.fromarray((np.clip(rgba, 0, 1) * 255).astype(np.uint8), 'RGBA').save(os.path.join(OUT, 'ring_ai.png'))
    print('wrote ring_ai.png')


def glow():
    n = 256
    y, x = np.mgrid[0:n, 0:n]
    r = np.hypot(x - n / 2 + 0.5, y - n / 2 + 0.5) / (n / 2)
    a = np.clip(1 - r, 0, 1) ** 2.2
    rgba = np.zeros((n, n, 4)); rgba[..., :3] = 1; rgba[..., 3] = a
    Image.fromarray((rgba * 255).astype(np.uint8), 'RGBA').save(os.path.join(OUT, 'glow.png'))
    # rim halo: bright just outside the planet's edge (planet radius = 0.78 of the quad half-size)
    edge = 0.78
    halo = np.where(r < edge, smooth(edge - 0.16, edge, r) * 0.55, np.clip(1 - (r - edge) / (1 - edge), 0, 1) ** 2.4)
    rgba[..., 3] = halo
    Image.fromarray((np.clip(rgba, 0, 1) * 255).astype(np.uint8), 'RGBA').save(os.path.join(OUT, 'halo.png'))
    # sun flare
    n = 512
    y, x = np.mgrid[0:n, 0:n]
    dx, dy = x - n / 2 + 0.5, y - n / 2 + 0.5
    r = np.hypot(dx, dy) / (n / 2)
    ang = np.arctan2(dy, dx)
    core = np.clip(1 - r, 0, 1) ** 6
    soft = np.clip(1 - r, 0, 1) ** 2 * 0.35
    rays = (0.5 + 0.5 * np.cos(ang * 8)) ** 8 * np.clip(1 - r, 0, 1) ** 1.5 * 0.35
    a = np.clip(core + soft + rays, 0, 1)
    rgba = np.zeros((n, n, 4)); rgba[..., 0] = 1.0; rgba[..., 1] = 0.82; rgba[..., 2] = 0.6; rgba[..., 3] = a
    Image.fromarray((rgba * 255).astype(np.uint8), 'RGBA').save(os.path.join(OUT, 'flare.png'))
    # soft contact shadow
    n = 128
    y, x = np.mgrid[0:n, 0:n]
    r = np.hypot(x - n / 2 + 0.5, y - n / 2 + 0.5) / (n / 2)
    rgba = np.zeros((n, n, 4)); rgba[..., 3] = np.clip(1 - r, 0, 1) ** 1.6 * 0.75
    Image.fromarray((rgba * 255).astype(np.uint8), 'RGBA').save(os.path.join(OUT, 'shadow.png'))
    print('wrote glow/halo/flare/shadow')


def sky():
    w, h = 4096, 2048
    X, Y, Z, lat = sphere(w, h)
    n1 = norm01(fbm(X, Y, Z, 81, 1.2, 6)); n2 = norm01(fbm(X, Y, Z, 82, 1.7, 6)); n3 = norm01(fbm(X, Y, Z, 83, 2.3, 5))
    rgb = np.zeros((h, w, 3)) + hexrgb('#02040b')
    rgb += hexrgb('#16307a') * (smooth(0.5, 0.95, n1) * 0.16)[..., None]
    rgb += hexrgb('#4a1f7a') * (smooth(0.55, 0.98, n2) * 0.12)[..., None]
    rgb += hexrgb('#0c5a58') * (smooth(0.6, 1.0, n3) * 0.09)[..., None]
    rng = np.random.default_rng(84)
    stars = np.zeros((h, w, 3))
    count = 9000
    z = rng.uniform(-1, 1, count); lon = rng.uniform(0, 2 * np.pi, count)
    slat = np.arcsin(z)
    px = (lon / (2 * np.pi) * w).astype(int) % w
    py = np.clip(((0.5 - slat / np.pi) * h).astype(int), 0, h - 1)
    mag = rng.pareto(2.6, count) * 0.16 + 0.1
    tint = np.stack([rng.uniform(0.8, 1.0, count), rng.uniform(0.85, 1.0, count), rng.uniform(0.9, 1.0, count)], axis=1)
    for i in range(count):
        m = min(mag[i], 1.6)
        sx = 1.0 / max(np.cos(slat[i]), 0.2)
        rad = 1 if m < 0.45 else 2 if m < 0.9 else 3
        rx = int(np.ceil(rad * sx))
        for oy in range(-rad, rad + 1):
            yy = py[i] + oy
            if yy < 0 or yy >= h: continue
            for ox in range(-rx, rx + 1):
                d2 = (ox / sx) ** 2 + oy ** 2
                stars[yy, (px[i] + ox) % w] += tint[i] * m * np.exp(-d2 * (2.2 if rad > 1 else 3.5))
    rgb += stars
    save(rgb, 'sky.jpg', 93)


def main():
    os.makedirs(OUT, exist_ok=True)
    X, Y, Z, lat = sphere()
    made = {}
    cover = clouds(X, Y, Z)
    for key, fn in [('net', planet_net), ('sec', planet_sec), ('is', planet_is), ('ai', planet_ai), ('se', planet_se)]:
        rgb, h, sea = fn(X, Y, Z, lat)
        amount, tint, shift = CLOUDS[key]
        c = np.roll(cover, shift, axis=1)[..., None] * amount
        rgb = np.clip(rgb, 0, 1) * (1 - c) + np.array(tint) * c
        made[key] = (save(rgb, 'planet_%s.jpg' % key), h, sea)
    rng = np.random.default_rng(5)
    for key in made:
        _, h, sea = made[key]
        hs = gaussian_filter(h, 6, mode=('nearest', 'wrap'))
        pts = []
        tries = 0
        while len(pts) < 8 and tries < 20000:
            tries += 1
            j = int(rng.integers(int(H * 0.22), int(H * 0.78))); i = int(rng.integers(0, W))
            if hs[j, i] < max(sea, np.percentile(hs, 55)) + 0.03: continue
            la = 90 - (j + 0.5) / H * 180; lo = (i + 0.5) / W * 360 - 180
            if all(abs(la - a) + min(abs(lo - b), 360 - abs(lo - b)) * 0.6 > 34 for a, b in pts): pts.append((round(la, 1), round(lo, 1)))
        print(key, 'land points (lat, lon):', pts)
    if 'all' in sys.argv:
        shell(); ring(); glow(); sky()


if __name__ == '__main__':
    main()

