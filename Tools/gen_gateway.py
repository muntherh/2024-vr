"""Textures for the Gateway (the transition world): sky above a sea of clouds, cloud puffs, the gate's energy swirl,
deck plates, statue metal and floating-tower panels. Usage: python3 Tools/gen_gateway.py   (numpy, scipy, pillow)."""
import os, sys
import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(__file__))
from gen_planets import perlin, perm, fbm, sphere, smooth, hexrgb, norm01  # noqa: E402

OUT = os.path.join(os.path.dirname(__file__), '..', 'Assets', 'MajorsOrbit', 'Resources', 'Tex')


def mix(a, b, t):
    return a + (b - a) * t[..., None]


def save_rgb(a, name, q=90):
    Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8), 'RGB').save(os.path.join(OUT, name), quality=q)
    print('wrote', name)


def save_rgba(a, name):
    Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8), 'RGBA').save(os.path.join(OUT, name))
    print('wrote', name)


def noise2(w, h, seed, freq, octaves=5, ridged=False):
    y, x = np.mgrid[0:h, 0:w].astype(np.float64)
    return fbm(x / w * freq, y / h * freq, np.full_like(x, 0.37), seed, 1.0, octaves, ridged=ridged)


def sky():
    """Equirectangular sky: dramatic clouds, a low warm sun straight ahead (+Z), and a sea of clouds below."""
    W, H = 3072, 1536
    X, Y, Z, lat = sphere(W, H)
    s = np.array([0.0, np.sin(np.radians(9)), np.cos(np.radians(9))])
    cosang = X * s[0] + Y * s[1] + Z * s[2]
    warm = hexrgb('#ffe2b8')

    t = np.clip(Y, 0, 1) ** 0.55
    rgb = mix(np.zeros(X.shape + (3,)) + hexrgb('#c8ced8'), np.zeros(X.shape + (3,)) + hexrgb('#4c5f7a'), t)
    rgb += warm * (np.exp(-(1 - cosang) * 14) * 0.28)[..., None]

    w = fbm(X, Y * 2, Z, 91, 1.6, 4)
    n = fbm(X * 1.3 + w * 0.6, Y * 3.2 + w * 0.6, Z * 1.3 + w * 0.6, 92, 1.0, 7)
    eps = 0.05
    n2 = fbm((X + s[0] * eps) * 1.3 + w * 0.6, (Y + s[1] * eps) * 3.2 + w * 0.6, (Z + s[2] * eps) * 1.3 + w * 0.6, 92, 1.0, 7)
    cover = smooth(-0.16, 0.18, n + 0.16 - 0.12 * np.clip(Y, 0, 1)) * smooth(-0.02, 0.05, Y)
    lit = np.clip((n - n2) * 9 + 0.45, 0, 1)
    cloud = mix(np.zeros(X.shape + (3,)) + hexrgb('#5d6676'), np.zeros(X.shape + (3,)) + hexrgb('#f2efe9'), lit)
    cloud += warm * (np.exp(-(1 - cosang) * 7) * 0.55 * lit)[..., None]
    rgb = mix(rgb, cloud, cover * 0.96)

    # the sun peeks through
    core = np.exp(-(1 - cosang) * 2500) * 3 + np.exp(-(1 - cosang) * 260) * 0.5
    rgb += warm * (core * (1 - cover * 0.65))[..., None]

    # sea of clouds below the horizon
    sea = norm01(fbm(X * 2.6, Y * 5, Z * 2.6, 93, 1.0, 6))
    sea_lit = np.clip((sea - norm01(fbm((X + s[0] * 0.03) * 2.6, (Y + s[1] * 0.03) * 5, (Z + s[2] * 0.03) * 2.6, 93, 1.0, 6))) * 4 + 0.6, 0, 1)
    below = mix(np.zeros(X.shape + (3,)) + hexrgb('#7d8796'), np.zeros(X.shape + (3,)) + hexrgb('#eef0f2'), sea * 0.6 + sea_lit * 0.4)
    below += warm * (np.exp(-(1 - cosang) * 5) * 0.3)[..., None]
    below = mix(below, np.zeros(X.shape + (3,)) + hexrgb('#55606f'), np.clip(-Y * 1.4, 0, 1) ** 1.5)
    rgb = mix(rgb, below, smooth(0.01, -0.02, Y))
    rgb += hexrgb('#ffffff') * (np.exp(-(Y / 0.035) ** 2) * 0.12)[..., None]  # horizon haze
    save_rgb(rgb, 'sky_gate.jpg', 92)


def puffs():
    for k in range(3):
        n = 512
        rng = np.random.default_rng(200 + k)
        y, x = np.mgrid[0:n, 0:n].astype(np.float64) / n
        d = np.zeros((n, n))
        for _ in range(9):
            cx, cy = rng.uniform(0.24, 0.76), rng.uniform(0.38, 0.66)
            r = rng.uniform(0.1, 0.2)
            d += np.exp(-((x - cx) ** 2 + (y - cy) ** 2) / (2 * r * r))
        d *= smooth(0.82, 0.62, y)  # flatter base
        detail = noise2(n, n, 210 + k, 6, 5)
        dens = d * (0.8 + 0.5 * detail)
        up = np.roll(dens, 10, axis=0)  # density a little higher up (light comes from above)
        lit = np.clip((dens - up) * 2.5 + 0.6, 0, 1)
        lit *= np.clip(1.15 - y * 0.6, 0, 1)
        rgba = np.zeros((n, n, 4))
        rgba[..., :3] = mix(np.zeros((n, n, 3)) + hexrgb('#7f8898'), np.zeros((n, n, 3)) + hexrgb('#f6f4f0'), lit)
        rgba[..., 3] = smooth(0.35, 0.9, dens) * 0.95
        save_rgba(rgba, 'cloud_puff_%d.png' % k)


def swirl():
    n = 1024
    y, x = np.mgrid[0:n, 0:n].astype(np.float64)
    dx, dy = (x - n / 2 + 0.5) / (n / 2), (y - n / 2 + 0.5) / (n / 2)
    r = np.hypot(dx, dy) + 1e-6
    th = np.arctan2(dy, dx)
    turb = noise2(n, n, 220, 5, 5)
    arms = 0.5 + 0.5 * np.sin(th * 4 + np.log(r) * 7 + turb * 3.2)
    fine = 0.5 + 0.5 * np.sin(th * 11 - np.log(r) * 15 + turb * 5)
    a = arms ** 3 * 0.75 + fine ** 6 * 0.35
    a *= smooth(1.0, 0.86, r)
    a += np.exp(-((r - 0.93) / 0.035) ** 2) * 0.7          # bright rim
    a += np.exp(-(r / 0.2) ** 2) * 0.9                      # bright centre
    rgba = np.zeros((n, n, 4)); rgba[..., :3] = 1.0; rgba[..., 3] = np.clip(a, 0, 1)
    save_rgba(rgba, 'swirl.png')


def deck():
    n = 1024
    rng = np.random.default_rng(230)
    base = np.zeros((n, n, 3)) + hexrgb('#4a525e')
    var = noise2(n, n, 231, 3, 4) * 0.06
    base += var[..., None]
    plates = 4
    p = n // plates
    for i in range(plates):
        for j in range(plates):
            base[i * p:(i + 1) * p, j * p:(j + 1) * p] *= rng.uniform(0.88, 1.08)
    for k in range(plates + 1):
        c = min(k * p, n - 3)
        base[c:c + 3, :] = hexrgb('#1f242b'); base[:, c:c + 3] = hexrgb('#1f242b')
        base[c + 3:c + 5, :] *= 1.15; base[:, c + 3:c + 5] *= 1.15
    for i in range(plates):
        for j in range(plates):
            for (oy, ox) in [(14, 14), (14, p - 18), (p - 18, 14), (p - 18, p - 18)]:
                base[i * p + oy:i * p + oy + 5, j * p + ox:j * p + ox + 5] = hexrgb('#2a3038')
    grime = noise2(n, n, 232, 12, 5)
    base *= (0.9 + 0.15 * grime)[..., None]
    save_rgb(base, 'deck_rep.jpg', 88)


def statue():
    n = 1024
    base = np.zeros((n, n, 3)) + hexrgb('#24262b')
    f = noise2(n, n, 240, 7, 5)
    lines = 1 - smooth(0.0, 0.025, np.abs(f))
    f2 = noise2(n, n, 241, 16, 4)
    lines2 = 1 - smooth(0.0, 0.02, np.abs(f2))
    gold = hexrgb('#8a7350')
    base = mix(base, np.zeros_like(base) + gold, np.clip(lines * 0.75 + lines2 * 0.35, 0, 1))
    xs = np.arange(n)
    for k in range(0, n, 128):
        base[:, k:k + 3] = hexrgb('#141518')
    base *= (0.85 + 0.25 * noise2(n, n, 242, 4, 4))[..., None]
    save_rgb(base, 'statue_rep.jpg', 88)


def tower():
    w, h = 512, 1024
    rng = np.random.default_rng(250)
    base = np.zeros((h, w, 3)) + hexrgb('#2c3340')
    for y0 in range(0, h, 64):
        base[y0:y0 + 4] = hexrgb('#171b22')
        base[y0 + 4:y0 + 64] *= rng.uniform(0.85, 1.12)
    for _ in range(420):
        x0, y0 = rng.integers(8, w - 24), rng.integers(8, h - 14)
        on = rng.random() < 0.28
        col = hexrgb('#ffb45e') * rng.uniform(0.8, 1.1) if on else hexrgb('#1a1f27')
        base[y0:y0 + 6, x0:x0 + rng.integers(8, 22)] = col
    base *= (0.9 + 0.2 * noise2(w, h, 251, 5, 4))[..., None]
    save_rgb(base, 'tower_rep.jpg', 88)


def city():
    """A night city seen through a window (for the Security Lab), mostly monochrome like the user's reference."""
    w, h = 2048, 1024
    rng = np.random.default_rng(270)
    y = np.linspace(0, 1, h)[:, None]
    sky = hexrgb('#05070b')[None, None, :] * (1 - y[..., None]) + hexrgb('#1c2430')[None, None, :] * y[..., None] * 0.9
    img = np.broadcast_to(sky, (h, w, 3)).copy()
    lights = np.zeros((h, w))
    for layer, (count, hmin, hmax, tone, density) in enumerate([(70, 0.15, 0.4, 0.085, 0.025), (45, 0.25, 0.62, 0.055, 0.04), (22, 0.4, 0.92, 0.03, 0.06)]):
        for _ in range(count):
            bw = int(rng.integers(30, 120)) if layer < 2 else int(rng.integers(70, 200))
            x0 = int(rng.integers(-40, w))
            top = int(h * (1 - rng.uniform(hmin, hmax)))
            x1 = min(w, x0 + bw); x0 = max(0, x0)
            if x1 <= x0: continue
            img[top:, x0:x1] = tone + rng.uniform(-0.01, 0.01)
            gx, gy = (4, 6) if layer < 2 else (6, 9)
            for yy in range(top + 6, h - 4, gy):
                for xx in range(x0 + 3, x1 - 3, gx):
                    if rng.random() < density:
                        lights[yy:yy + 2 + layer // 2, xx:xx + 2 + layer // 2] = rng.uniform(0.35, 1.0)
            if layer == 2 and rng.random() < 0.3:
                ax = (x0 + x1) // 2
                img[max(0, top - 60):top, ax - 2:ax + 2] = 0.05
                lights[max(0, top - 62):max(0, top - 56), ax - 3:ax + 3] = 1.4
    from scipy.ndimage import gaussian_filter
    glow = gaussian_filter(lights, 2.5) * 1.6 + gaussian_filter(lights, 18) * 2.5
    tint = hexrgb('#dfe8f2')
    img += (lights * 0.9 + glow)[..., None] * tint * 0.6
    haze = np.exp(-((1 - y) - 0.25) ** 2 / 0.02) * 0.05
    img += haze[..., None] * hexrgb('#9fb4cc')
    specks = rng.random((h, w)) < 0.0007
    img[specks] += 0.5
    save_rgb(np.clip(img, 0, 1), 'city_night.jpg', 90)


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    which = sys.argv[1:] or ['puffs', 'swirl', 'deck', 'statue', 'tower', 'sky']
    for name in which:
        globals()[name]()
