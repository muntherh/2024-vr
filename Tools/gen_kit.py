"""Generates the lab equipment and screen textures for Majors Orbit (drawn from scratch, neutral branding).
Usage: python3 Tools/gen_kit.py   (needs numpy + pillow; run gen_planets.py first for the map screens)."""
import os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageEnhance

HERE = os.path.dirname(__file__)
RES = os.path.join(HERE, '..', 'Assets', 'MajorsOrbit', 'Resources')
OUT = os.path.join(RES, 'Tex')
MONO = os.path.join(RES, 'Fonts', 'JetBrainsMono-Medium.ttf')
SANS = os.path.join(RES, 'Fonts', 'Inter-Bold.ttf')
SANSM = os.path.join(RES, 'Fonts', 'Inter-Medium.ttf')
rnd = random.Random(42)


def font(path, size):
    return ImageFont.truetype(path, size)


def save(img, name, q=90):
    path = os.path.join(OUT, name)
    if name.endswith('.jpg'):
        img.convert('RGB').save(path, quality=q)
    else:
        img.save(path)
    print('wrote', name, img.size)


def noise_fill(img, amount=6, seed=1):
    a = np.asarray(img).astype(np.int16)
    n = np.random.default_rng(seed).integers(-amount, amount + 1, size=a.shape[:2])
    a[..., :3] += n[..., None]
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), img.mode)


def port(d, x, y, s, led=None, body=(18, 20, 24)):
    """RJ45 jack, s = width in px."""
    d.rectangle([x, y, x + s, y + s * 0.82], fill=(150, 154, 160))
    d.rectangle([x + s * 0.08, y + s * 0.08, x + s * 0.92, y + s * 0.74], fill=body)
    d.rectangle([x + s * 0.36, y + s * 0.62, x + s * 0.64, y + s * 0.8], fill=body)
    for i in range(6):
        px = x + s * (0.22 + i * 0.1)
        d.line([px, y + s * 0.12, px, y + s * 0.3], fill=(196, 160, 70), width=max(1, int(s * 0.03)))
    if led:
        d.rectangle([x + s * 0.08, y - s * 0.16, x + s * 0.3, y - s * 0.04], fill=led[0])
        d.rectangle([x + s * 0.7, y - s * 0.16, x + s * 0.92, y - s * 0.04], fill=led[1])


def vents(d, x0, y0, x1, y1, step=9, col=(10, 11, 13)):
    y = y0
    row = 0
    while y < y1 - 3:
        x = x0 + (step if row % 2 else 0)
        while x < x1 - 8:
            d.rounded_rectangle([x, y, x + step * 1.2, y + 3], 1, fill=col)
            x += step * 2
        y += 7
        row += 1


def ears(d, w, h, col=(34, 36, 40)):
    for x in (0, w - 34):
        d.rectangle([x, 0, x + 34, h], fill=col)
        for y in (h * 0.25, h * 0.75):
            d.ellipse([x + 11, y - 6, x + 23, y + 6], fill=(8, 8, 9))


def panel_server(units, name, seed):
    w, h = 1024, 94 * units
    img = Image.new('RGB', (w, h), (24, 26, 30))
    d = ImageDraw.Draw(img)
    ears(d, w, h)
    r = random.Random(seed)
    bays = 8 if units == 2 else 4
    cols = bays // units if units == 2 else bays
    bw = (w - 34 * 2 - 250) / cols
    bh = (h - 16) / units
    for row in range(units):
        for c in range(cols):
            x = 44 + c * bw; y = 8 + row * bh
            d.rounded_rectangle([x, y, x + bw - 6, y + bh - 6], 4, fill=(38, 41, 47), outline=(70, 74, 82))
            vents(d, x + 14, y + 12, x + bw - 40, y + bh - 14, 7, (16, 17, 20))
            d.rectangle([x + bw - 30, y + 10, x + bw - 14, y + bh - 16], fill=(52, 56, 64))
            d.ellipse([x + bw - 28, y + bh - 14, x + bw - 22, y + bh - 8], fill=(60, 230, 120) if r.random() > 0.15 else (255, 170, 40))
    x0 = w - 34 - 240
    d.rounded_rectangle([x0, 10, w - 44, h - 10], 5, fill=(18, 19, 22), outline=(58, 62, 70))
    vents(d, x0 + 12, 20, w - 110, h - 16, 8, (6, 6, 8))
    d.ellipse([w - 96, h / 2 - 16, w - 64, h / 2 + 16], fill=(30, 32, 36), outline=(110, 116, 126))
    d.ellipse([w - 88, h / 2 - 8, w - 72, h / 2 + 8], fill=(70, 190, 255))
    d.text((x0 + 14, h - 30), 'NODE-%02d' % seed, font=font(MONO, 15), fill=(150, 156, 168))
    save(noise_fill(img, 3, seed), name)


def panel_switch():
    w, h = 1024, 94
    img = Image.new('RGB', (w, h), (30, 46, 66))
    d = ImageDraw.Draw(img)
    ears(d, w, h, (40, 44, 50))
    d.rectangle([34, 0, w - 34, 6], fill=(46, 66, 92))
    d.text((48, 12), 'SWITCH 24', font=font(SANS, 15), fill=(214, 226, 240))
    for i, c in enumerate([(60, 230, 120), (60, 230, 120), (255, 170, 40)]):
        d.ellipse([52 + i * 16, 44, 60 + i * 16, 52], fill=c)
    d.text((48, 62), 'PWR SYS', font=font(MONO, 11), fill=(170, 184, 200))
    s = 24
    x0 = 150
    r = random.Random(3)
    for g in range(4):
        for c in range(6):
            for row in range(2):
                x = x0 + g * (6 * (s + 4) + 16) + c * (s + 4)
                y = 20 + row * (s + 10)
                on = r.random() > 0.35
                port(d, x, y, s, ((60, 230, 120) if on else (40, 60, 50), (255, 190, 60) if on and r.random() > 0.5 else (60, 54, 36)))
    for i in range(4):
        x = 884 + i * 26
        d.rectangle([x, 30, x + 21, 64], fill=(140, 146, 154))
        d.rectangle([x + 3, 34, x + 18, 60], fill=(14, 15, 18))
    d.text((884, 68), 'SFP 25-28', font=font(MONO, 11), fill=(170, 184, 200))
    save(noise_fill(img, 3, 3), 'panel_switch.png')


def panel_patch():
    w, h = 1024, 94
    img = Image.new('RGB', (w, h), (22, 23, 26))
    d = ImageDraw.Draw(img)
    ears(d, w, h)
    s = 30
    for c in range(24):
        x = 58 + c * (s + 7.5) + (c // 6) * 6
        port(d, x, 34, s, None, (12, 12, 14))
        d.text((x + 6, 14), '%d' % (c + 1), font=font(MONO, 12), fill=(190, 194, 204))
    d.text((58, 72), 'PATCH PANEL  CAT6', font=font(MONO, 11), fill=(130, 136, 146))
    save(noise_fill(img, 3, 4), 'panel_patch.png')


def panel_blank():
    w, h = 1024, 94
    img = Image.new('RGB', (w, h), (20, 21, 24))
    d = ImageDraw.Draw(img)
    ears(d, w, h)
    vents(d, 60, 16, w - 60, h - 14, 9, (8, 8, 10))
    save(noise_fill(img, 3, 5), 'panel_blank.png')


def router_panels():
    """Compact enterprise branch router, fixed chassis (proportions after a 1100-series class device; neutral branding)."""
    w, h = 1024, 140
    # front: bezel, status LEDs, vents
    img = Image.new('RGB', (w, h), (44, 62, 80))
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, w, 12], fill=(58, 80, 102))
    d.rectangle([0, h - 10, w, h], fill=(30, 42, 56))
    d.text((40, 30), 'R-1100', font=font(SANS, 34), fill=(228, 236, 246))
    d.text((40, 76), 'INTEGRATED SERVICES ROUTER', font=font(MONO, 15), fill=(170, 190, 210))
    labels = ['PWR', 'SYS', 'VPN', 'WAN', 'LAN', 'WLAN']
    cols = [(60, 230, 120), (60, 230, 120), (60, 70, 76), (60, 230, 120), (60, 230, 120), (60, 70, 76)]
    for i, (t, c) in enumerate(zip(labels, cols)):
        x = 470 + i * 62
        d.ellipse([x, 44, x + 14, 58], fill=c)
        d.text((x - 8, 68), t, font=font(MONO, 13), fill=(190, 204, 220))
    vents(d, 860, 28, 1000, 112, 9, (18, 26, 36))
    save(noise_fill(img, 3, 6), 'router_front.png')

    # rear (I/O side): power, switch ports, WAN ports, console, USB
    img = Image.new('RGB', (w, h), (40, 44, 50))
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, w, 8], fill=(60, 64, 72))
    d.rounded_rectangle([26, 34, 96, 104], 6, fill=(16, 17, 20), outline=(90, 94, 102))      # power inlet
    d.text((30, 110), 'DC 12V', font=font(MONO, 13), fill=(200, 204, 212))
    d.rounded_rectangle([116, 48, 168, 92], 5, fill=(20, 20, 22), outline=(90, 94, 102))    # rocker switch
    d.rectangle([122, 54, 162, 70], fill=(200, 60, 50))
    s = 46
    d.rectangle([204, 18, 620, 126], outline=(230, 190, 60), width=2)
    d.text((212, 2), 'LAN  GE 0/1/0-7', font=font(MONO, 13), fill=(230, 190, 60))
    for i in range(8):
        x = 216 + (i % 4) * (s + 54) + 0
        y = 32 + (i // 4) * 48
        port(d, x, y, s, ((60, 230, 120), (60, 54, 36)))
        d.text((x + s + 4, y + 10), '%d' % i, font=font(MONO, 14), fill=(214, 218, 226))
    d.rectangle([640, 18, 838, 126], outline=(90, 190, 255), width=2)
    d.text((648, 2), 'WAN  GE 0/0/0-1', font=font(MONO, 13), fill=(90, 190, 255))
    for i in range(2):
        x = 656 + i * 92
        port(d, x, 52, s, ((60, 230, 120), (255, 190, 60)))
        d.text((x + 2, 104), '0/0/%d' % i, font=font(MONO, 13), fill=(214, 218, 226))
    port(d, 868, 52, s, None, (30, 110, 170))                                               # console (light blue)
    d.text((862, 104), 'CONSOLE', font=font(MONO, 13), fill=(120, 200, 255))
    d.rectangle([944, 56, 1000, 80], fill=(150, 154, 160)); d.rectangle([950, 62, 994, 74], fill=(30, 80, 190))
    d.text((952, 104), 'USB', font=font(MONO, 13), fill=(214, 218, 226))
    save(noise_fill(img, 3, 7), 'router_rear.png')


def keyboard():
    w, h = 1024, 340
    img = Image.new('RGB', (w, h), (20, 21, 24))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([4, 4, w - 4, h - 4], 14, fill=(30, 31, 35), outline=(60, 62, 68))
    rows = [14, 14, 13, 12, 9]
    ky = 18
    kh = (h - 36) / 5
    for r, n in enumerate(rows):
        x = 18
        widths = [1.0] * n
        if r == 1: widths[-1] = 1.6
        if r == 2: widths[0] = 1.5; widths[-1] = 1.8
        if r == 3: widths[0] = 2.0; widths[-1] = 2.3
        if r == 4: widths = [1.3, 1.3, 1.3, 6.2, 1.3, 1.3, 1.0, 1.0, 1.0]
        unit = (w - 36) / sum(widths)
        for wd in widths:
            kw = unit * wd
            d.rounded_rectangle([x + 3, ky + 3, x + kw - 3, ky + kh - 3], 6, fill=(46, 48, 54), outline=(18, 18, 20))
            d.rounded_rectangle([x + 7, ky + 5, x + kw - 7, ky + kh - 10], 5, fill=(58, 60, 67))
            x += kw
        ky += kh
    save(img, 'keyboard.png')


def pc_front():
    w, h = 256, 512
    img = Image.new('RGB', (w, h), (26, 27, 31))
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, w, 60], fill=(34, 36, 41))
    d.ellipse([w / 2 - 14, 18, w / 2 + 14, 46], fill=(20, 21, 24), outline=(120, 126, 136))
    d.ellipse([w / 2 - 6, 26, w / 2 + 6, 38], fill=(70, 190, 255))
    for i in range(2):
        d.rectangle([40 + i * 50, 76, 76 + i * 50, 88], fill=(12, 12, 14), outline=(90, 94, 102))
    d.ellipse([160, 74, 176, 90], fill=(12, 12, 14), outline=(90, 94, 102))
    vents(d, 30, 120, w - 30, h - 40, 9, (8, 8, 10))
    save(noise_fill(img, 3, 8), 'pc_front.png')


def tiles():
    n = 512
    rng = np.random.default_rng(9)
    base = np.zeros((n, n, 3)) + np.array([36, 40, 48])
    base += rng.normal(0, 2.2, (n, n, 1))
    for k in (0, n // 2):
        base[k:k + 3, :] = [18, 20, 24]; base[:, k:k + 3] = [18, 20, 24]
        base[k + 3:k + 5, :] += 8; base[:, k + 3:k + 5] += 8
    save(Image.fromarray(np.clip(base, 0, 255).astype(np.uint8)), 'floor_rep.jpg', 88)
    wall = np.zeros((n, n, 3)) + np.array([34, 38, 46])
    wall += rng.normal(0, 1.6, (n, n, 1))
    wall[:, 0:3] = [20, 22, 27]; wall[:, 3:5] += 7
    wall[n // 2:n // 2 + 2, :] -= 5
    save(Image.fromarray(np.clip(wall, 0, 255).astype(np.uint8)), 'wall_rep.jpg', 88)
    ceil = np.zeros((n, n, 3)) + np.array([24, 26, 31])
    ceil += rng.normal(0, 1.5, (n, n, 1))
    ceil[0:4, :] = [44, 47, 54]; ceil[:, 0:4] = [44, 47, 54]
    save(Image.fromarray(np.clip(ceil, 0, 255).astype(np.uint8)), 'ceil_rep.jpg', 88)


def screen_base(tint):
    img = Image.new('RGB', (1024, 576), (6, 10, 16))
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, 1024, 34], fill=(12, 20, 30))
    for i, c in enumerate([(255, 95, 86), (255, 189, 46), (39, 201, 63)]):
        d.ellipse([14 + i * 22, 10, 28 + i * 22, 24], fill=c)
    return img, d


def screen_code(tint, name, seed):
    img, d = screen_base(tint)
    r = random.Random(seed)
    f = font(MONO, 17)
    d.text((90, 7), 'monitor.py  —  training simulation', font=font(MONO, 15), fill=(150, 164, 180))
    lines = [
        ('def ', 'scan_segment', '(hosts, timeout=2):'), ('    ', 'results', ' = []'), ('    for ', 'host', ' in hosts:'),
        ('        ', 'reply', ' = probe(host, timeout)'), ('        if ', 'reply.ok', ':'), ('            ', 'results', '.append(host)'),
        ('    return ', 'results', ''), ('', '', ''), ('class ', 'Alert', ':'), ('    def ', '__init__', '(self, level, text):'),
        ('        self.', 'level', ' = level'), ('        self.', 'text', ' = text'), ('', '', ''), ('def ', 'triage', '(alert):'),
        ('    if ', 'alert.level', ' >= HIGH:'), ('        ', 'notify', '(team="soc")'), ('    ', 'log', '.write(alert.text)'),
        ('', '', ''), ('for ', 'event', ' in stream():'), ('    ', 'triage', '(parse(event))'),
    ]
    y = 48
    for i, (a, b, c) in enumerate(lines * 2):
        if y > 550: break
        d.text((14, y), '%3d' % (i + 1), font=f, fill=(70, 84, 100))
        x = 62
        d.text((x, y), a, font=f, fill=(200, 120, 220)); x += d.textlength(a, font=f)
        d.text((x, y), b, font=f, fill=tint); x += d.textlength(b, font=f)
        d.text((x, y), c, font=f, fill=(200, 210, 222))
        y += 24
    save(img, name)


def screen_logs(tint, name, seed):
    img, d = screen_base(tint)
    r = random.Random(seed)
    f = font(MONO, 16)
    d.text((90, 7), 'event log  —  SIMULATED DATA', font=font(MONO, 15), fill=(150, 164, 180))
    kinds = [('INFO ', (120, 200, 255), 'session opened  user=trainee'), ('INFO ', (120, 200, 255), 'backup job finished  ok'),
             ('WARN ', (255, 190, 60), 'repeated sign-in failure  host=lab-pc-07'), ('INFO ', (120, 200, 255), 'policy check passed'),
             ('ALERT', (255, 96, 96), 'unknown device joined segment B'), ('INFO ', (120, 200, 255), 'patch level verified'),
             ('WARN ', (255, 190, 60), 'certificate expires in 14 days'), ('INFO ', (120, 200, 255), 'scan complete  0 findings')]
    y = 46
    t = 9 * 3600 + 120
    while y < 556:
        k = r.choice(kinds)
        t += r.randint(2, 40)
        d.text((14, y), '%02d:%02d:%02d' % (t // 3600, t % 3600 // 60, t % 60), font=f, fill=(90, 104, 120))
        d.text((112, y), k[0], font=f, fill=k[1])
        d.text((176, y), k[2], font=f, fill=(196, 206, 218))
        y += 22
    save(img, name)


def screen_chart(tint, name, seed, title):
    img, d = screen_base(tint)
    r = random.Random(seed)
    d.text((90, 7), title + '  —  SIMULATED DATA', font=font(MONO, 15), fill=(150, 164, 180))
    for gy in range(5):
        y = 80 + gy * 54
        d.line([40, y, 640, y], fill=(22, 34, 48))
    pts = []
    v = 0.5
    for i in range(41):
        v = min(0.95, max(0.08, v + r.uniform(-0.12, 0.12)))
        pts.append((40 + i * 15, 296 - v * 216))
    d.polygon(pts + [(640, 296), (40, 296)], fill=tuple(int(c * 0.22) for c in tint))
    d.line(pts, fill=tint, width=3)
    for i in range(12):
        bh = r.uniform(0.2, 1.0) * 180
        d.rectangle([44 + i * 50, 540 - bh, 80 + i * 50, 540], fill=tuple(int(c * (0.45 + 0.5 * (i % 3 == 0))) for c in tint))
    d.arc([700, 70, 960, 330], 135, 405, fill=(26, 40, 56), width=26)
    d.arc([700, 70, 960, 330], 135, 135 + 270 * 0.72, fill=tint, width=26)
    d.text((772, 176), '72%', font=font(SANS, 50), fill=(232, 240, 250))
    d.text((758, 240), 'systems patched', font=font(SANSM, 17), fill=(150, 164, 180))
    for i in range(6):
        y = 370 + i * 30
        d.rectangle([700, y, 960, y + 16], fill=(16, 26, 38))
        d.rectangle([700, y, 700 + 260 * r.uniform(0.25, 0.95), y + 16], fill=tuple(int(c * 0.8) for c in tint))
    save(img, name)


def screen_map(key, tint, name, title, links):
    src = Image.open(os.path.join(OUT, 'planet_%s.jpg' % key)).resize((1024, 512))
    g = ImageEnhance.Brightness(src.convert('L')).enhance(0.9)
    a = np.asarray(g).astype(float) / 255
    col = np.stack([a * tint[0], a * tint[1], a * tint[2]], axis=-1) * 0.55 + np.array([4, 8, 14])
    img = Image.new('RGB', (1024, 576), (6, 10, 16))
    img.paste(Image.fromarray(np.clip(col, 0, 255).astype(np.uint8)), (0, 64))
    d = ImageDraw.Draw(img)
    for i in range(1, 12):
        d.line([i * 1024 / 12, 64, i * 1024 / 12, 576], fill=(20, 34, 46))
    for i in range(1, 6):
        d.line([0, 64 + i * 512 / 6, 1024, 64 + i * 512 / 6], fill=(20, 34, 46))
    d.rectangle([0, 0, 1024, 64], fill=(8, 14, 22))
    d.text((20, 14), title, font=font(SANS, 28), fill=(232, 240, 250))
    d.text((1024 - 250, 22), 'SIMULATED DATA', font=font(MONO, 18), fill=tint)
    r = random.Random(len(title))
    pts = [(r.randint(80, 944), r.randint(130, 520)) for _ in range(9)]
    if links:
        for i in range(len(pts) - 1):
            a0, b0 = pts[i], pts[i + 1]
            mid = ((a0[0] + b0[0]) / 2, min(a0[1], b0[1]) - 50)
            d.line([a0, mid, b0], fill=tint, width=2, joint='curve')
    for i, p in enumerate(pts):
        hot = (not links) and i % 4 == 0
        c = (255, 110, 96) if hot else tint
        d.ellipse([p[0] - 16, p[1] - 16, p[0] + 16, p[1] + 16], outline=c, width=2)
        d.ellipse([p[0] - 5, p[1] - 5, p[0] + 5, p[1] + 5], fill=c)
    save(img, name, 88)


def icon(kind):
    n = 256
    img = Image.new('RGB', (n, n), (14, 26, 44))
    d = ImageDraw.Draw(img)
    c = (226, 238, 252)
    if kind == 'pc':
        d.rounded_rectangle([44, 52, 212, 164], 10, outline=c, width=10)
        d.rectangle([112, 164, 144, 192], fill=c); d.rounded_rectangle([76, 190, 180, 204], 6, fill=c)
    elif kind == 'switch':
        d.rounded_rectangle([28, 92, 228, 164], 12, outline=c, width=10)
        for i in range(5):
            d.rectangle([52 + i * 32, 116, 72 + i * 32, 140], fill=c)
    elif kind == 'router':
        d.ellipse([40, 76, 216, 180], outline=c, width=10)
        for (x0, y0, x1, y1) in [(128, 96, 128, 160), (72, 128, 184, 128)]:
            d.line([x0, y0, x1, y1], fill=c, width=10)
        for p in [(128, 88, 110, 112, 146, 112), (128, 168, 110, 144, 146, 144), (60, 128, 86, 110, 86, 146), (196, 128, 170, 110, 170, 146)]:
            d.polygon(p, fill=c)
    elif kind == 'server':
        for i in range(3):
            y = 48 + i * 56
            d.rounded_rectangle([56, y, 200, y + 44], 8, outline=c, width=9)
            d.ellipse([74, y + 15, 88, y + 29], fill=c)
            d.line([110, y + 22, 180, y + 22], fill=c, width=7)
    save(img, 'icon_%s.png' % kind)


def main():
    os.makedirs(OUT, exist_ok=True)
    panel_server(2, 'panel_server2u_a.png', 1); panel_server(2, 'panel_server2u_b.png', 2); panel_server(1, 'panel_server1u.png', 11)
    panel_switch(); panel_patch(); panel_blank(); router_panels(); keyboard(); pc_front(); tiles()
    blue = (90, 190, 255); teal = (60, 232, 190)
    screen_code(blue, 'screen_code_net.png', 1); screen_code(teal, 'screen_code_sec.png', 2)
    screen_logs(teal, 'screen_logs_sec.png', 3); screen_logs(blue, 'screen_logs_net.png', 4)
    screen_chart(teal, 'screen_chart_sec.png', 5, 'threat overview'); screen_chart(blue, 'screen_chart_net.png', 6, 'link utilisation')
    screen_chart(teal, 'screen_chart_sec2.png', 15, 'endpoint health')
    screen_map('sec', teal, 'screen_map_sec.jpg', 'SECTOR MAP — EMERALD WORLD', False)
    screen_map('net', blue, 'screen_map_net.jpg', 'RELAY MAP — OCEAN WORLD', True)
    for k in ('pc', 'switch', 'router', 'server'): icon(k)


if __name__ == '__main__':
    main()
