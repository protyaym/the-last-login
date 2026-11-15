"""Printed and hand-made items from the script: flyer, calendars, sticky note, posters,
newspaper, labels, screen, keyboard, rug, scorch mark, kid's drawing.

Everything is fictional. Phone numbers use the 555-01xx range.
"""
import calendar, math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageOps, ImageChops
from texlib import *

F = 'C:/Windows/Fonts/'
# on a Mac (no Windows fonts): the nearest system faces
MAC = '/System/Library/Fonts/Supplemental/'
MAC_FONTS = {'Inkfree.ttf': 'Bradley Hand Bold.ttf', 'segoesc.ttf': 'Bradley Hand Bold.ttf', 'arial.ttf': 'Arial.ttf',
             'arialbd.ttf': 'Arial Bold.ttf', 'arialn.ttf': 'Arial Narrow.ttf', 'georgia.ttf': 'Georgia.ttf',
             'georgiai.ttf': 'Georgia Italic.ttf', 'georgiab.ttf': 'Georgia Bold.ttf', 'impact.ttf': 'Impact.ttf'}
def font(name, size):
    if os.path.exists(F + name):
        return ImageFont.truetype(F + name, size)
    return ImageFont.truetype(MAC + MAC_FONTS.get(name, name), size)

R = np.random.default_rng(714)


def paper(w, h, base=(236, 230, 212), yellow=0.3, seed=1, grain=10):
    n = fbm(h, w, 4, seed, oct=5)
    f = np.random.default_rng(seed).random((h, w))
    f = ndimage.gaussian_filter(f, 0.8)
    b = np.array(base, float)[None, None, :] / 255
    c = b * (0.94 + 0.08 * n[..., None]) * (0.97 + 0.05 * norm01(f)[..., None])
    c = c * (1 - yellow * 0.25 * norm01(fbm(h, w, 2, seed + 1))[..., None] * np.array([0, 0.08, 0.35])[None, None, :])
    # darker, yellower edges
    y, x = np.mgrid[0:h, 0:w]
    e = np.minimum(np.minimum(x, w - 1 - x), np.minimum(y, h - 1 - y)) / max(w, h)
    c = c * (1 - yellow * 0.25 * np.exp(-e * 40))[..., None]
    return Image.fromarray((np.clip(c, 0, 1) * 255).astype(np.uint8), 'RGB')


def ink_blend(img, ink, color, opacity=0.95):
    """Multiply-style ink: ink is an L mask."""
    a = np.asarray(ink, float)[..., None] / 255 * opacity
    base = np.asarray(img, float) / 255
    col_ = np.array(color, float)[None, None, :] / 255
    out = base * (1 - a) + (base * col_) * a
    return Image.fromarray((out * 255).astype(np.uint8), 'RGB')


def text_mask(size, items):
    m = Image.new('L', size, 0); d = ImageDraw.Draw(m)
    for (xy, s, fnt, anchor) in items:
        d.text(xy, s, font=fnt, fill=255, anchor=anchor)
    return m


def wobble_ellipse(d, cx, cy, rx, ry, width, fill, seed=0, turns=1.15):
    r = np.random.default_rng(seed)
    pts = []
    N = 90
    ph = r.random() * 6.28
    for k in range(int(N * turns)):
        a = ph + k / N * 2 * math.pi
        j = 1 + 0.05 * math.sin(a * 3 + r.random()) + 0.02 * r.normal()
        grow = 1 + 0.08 * k / N
        pts.append((cx + math.cos(a) * rx * j * grow, cy + math.sin(a) * ry * j * grow))
    d.line(pts, fill=fill, width=width, joint='curve')


def crease(img, n=2, seed=3, vertical=True):
    a = np.asarray(img, float) / 255
    h, w = a.shape[:2]
    y, x = np.mgrid[0:h, 0:w]
    r = np.random.default_rng(seed)
    for i in range(n):
        if vertical:
            p = w * (i + 1) / (n + 1) + r.normal(0, 4)
            d = x - p
        else:
            p = h * (i + 1) / (n + 1) + r.normal(0, 4)
            d = y - p
        a = a * (1 - 0.10 * np.exp(-(d / 2.5) ** 2))[..., None] * (1 + 0.04 * np.exp(-((d - 5) / 4) ** 2))[..., None]
    return Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8), 'RGB')


# ------------------------------------------------------------------ portrait
def school_photo(w, h, seed=5):
    """A grainy, photocopied head-and-shoulders portrait: a teenage boy, shaggy black hair."""
    img = Image.new('L', (w, h), 150)
    d = ImageDraw.Draw(img)
    for yy in range(h):
        d.line([(0, yy), (w, yy)], fill=int(170 - 60 * yy / h))
    cx = w * 0.5
    # shoulders / denim jacket
    d.ellipse([cx - w * 0.62, h * 0.72, cx + w * 0.62, h * 1.5], fill=70)
    d.polygon([(cx - w * 0.12, h * 0.72), (cx + w * 0.12, h * 0.72), (cx, h * 0.9)], fill=200)   # t-shirt V
    d.line([(cx - w * 0.12, h * 0.72), (cx - w * 0.05, h * 0.98)], fill=40, width=4)
    d.line([(cx + w * 0.12, h * 0.72), (cx + w * 0.05, h * 0.98)], fill=40, width=4)
    # neck
    d.rectangle([cx - w * 0.09, h * 0.55, cx + w * 0.09, h * 0.75], fill=160)
    # face
    d.ellipse([cx - w * 0.2, h * 0.2, cx + w * 0.2, h * 0.66], fill=185)
    # ears
    d.ellipse([cx - w * 0.235, h * 0.38, cx - w * 0.17, h * 0.49], fill=165)
    d.ellipse([cx + w * 0.17, h * 0.38, cx + w * 0.235, h * 0.49], fill=165)
    # hair: shaggy, falling over the forehead
    d.chord([cx - w * 0.23, h * 0.1, cx + w * 0.23, h * 0.52], 180, 360, fill=25)
    r = np.random.default_rng(seed)
    for k in range(26):
        x0 = cx - w * 0.22 + k * w * 0.44 / 25
        d.polygon([(x0 - 9, h * 0.3), (x0 + 9, h * 0.3), (x0 + r.normal(0, 4), h * (0.36 + r.random() * 0.06))], fill=25)
    # brows, eyes, nose, mouth (soft)
    for s in (-1, 1):
        ex = cx + s * w * 0.085
        d.line([(ex - w * 0.045, h * 0.395), (ex + w * 0.045, h * 0.39)], fill=40, width=5)
        d.ellipse([ex - w * 0.03, h * 0.415, ex + w * 0.03, h * 0.44], fill=235)
        d.ellipse([ex - w * 0.013, h * 0.417, ex + w * 0.013, h * 0.438], fill=30)
    d.line([(cx, h * 0.44), (cx - w * 0.02, h * 0.51), (cx + w * 0.01, h * 0.515)], fill=120, width=3)
    d.arc([cx - w * 0.06, h * 0.53, cx + w * 0.06, h * 0.58], 10, 170, fill=90, width=4)
    img = img.filter(ImageFilter.GaussianBlur(2.2))
    a = np.asarray(img, float)
    a = a + np.random.default_rng(seed).normal(0, 14, a.shape)
    a = (a - 128) * 1.35 + 128                         # photocopy contrast
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), 'L')


def missing_flyer():
    W, H = 1100, 1420
    img = paper(W, H, (240, 236, 222), yellow=1.0, seed=11)
    ink = Image.new('L', (W, H), 0); d = ImageDraw.Draw(ink)
    d.text((W / 2, 150), 'MISSING', font=font('impact.ttf', 210), fill=255, anchor='mm')
    d.rectangle([60, 265, W - 60, 272], fill=255)
    ph = school_photo(440, 520)
    pw = ImageOps.invert(ph)
    ink.paste(pw, (W // 2 - 220, 300))
    d.rectangle([W // 2 - 222, 298, W // 2 + 222, 822], outline=255, width=3)
    fb = font('arialbd.ttf', 78); fr = font('arial.ttf', 40); fs = font('arial.ttf', 34)
    d.text((W / 2, 900), 'REN SATO', font=fb, fill=255, anchor='mm')
    d.text((W / 2, 975), 'AGE 16', font=font('arialbd.ttf', 50), fill=255, anchor='mm')
    d.text((W / 2, 1045), 'BELIEVED RUNAWAY', font=font('arialbd.ttf', 46), fill=255, anchor='mm')
    d.text((W / 2, 1100), 'LAST SEEN JULY 14, 1992', font=fr, fill=255, anchor='mm')
    d.text((W / 2, 1160), "5'8\"  \u2022  130 lbs  \u2022  Black hair  \u2022  Brown eyes", font=fs, fill=255, anchor='mm')
    d.text((W / 2, 1205), 'Last seen wearing a blue denim jacket.', font=fs, fill=255, anchor='mm')
    d.text((W / 2, 1290), 'Anyone with information please contact the', font=fs, fill=255, anchor='mm')
    d.text((W / 2, 1335), 'Alder County Sheriff\u2019s Office  (555) 0142', font=font('arialbd.ttf', 36), fill=255, anchor='mm')
    ink = ink.filter(ImageFilter.GaussianBlur(0.6))
    img = ink_blend(img, ink, (18, 18, 20), 0.92)
    img = crease(img, 1, 12, vertical=False)
    img = crease(img, 1, 13, vertical=True)
    # pin hole and a bit of old tape
    d2 = ImageDraw.Draw(img)
    d2.ellipse([W / 2 - 6, 18, W / 2 + 6, 30], fill=(90, 80, 60))
    save_print('print_missing_flyer', img, (0.216, 0.279))


def landscape(w, h, seed, kind='lake'):
    r = np.random.default_rng(seed)
    img = Image.new('RGB', (w, h)); d = ImageDraw.Draw(img)
    for y in range(h):
        t = y / h
        c = (int(110 + 90 * t), int(150 + 70 * t), int(205 + 30 * t)) if kind == 'lake' else (int(200 - 60 * t), int(180 - 40 * t), int(170 - 20 * t))
        d.line([(0, y), (w, y)], fill=c)
    # mountains
    for layer, (col_, base) in enumerate([((120, 130, 150), 0.45), ((70, 95, 90), 0.58), ((40, 70, 50), 0.68)]):
        pts = [(0, h)]
        x = 0; y0 = h * base
        while x <= w:
            pts.append((x, y0 + r.normal(0, h * 0.04) - math.sin(x / w * 3 + layer) * h * 0.08))
            x += w / 30
        pts.append((w, h))
        d.polygon(pts, fill=col_)
    if kind == 'lake':
        d.rectangle([0, h * 0.72, w, h], fill=(60, 100, 130))
        for k in range(40):
            y = h * 0.72 + r.random() * h * 0.28
            x = r.random() * w
            d.line([(x, y), (x + r.random() * 60, y)], fill=(150, 180, 200), width=2)
    else:  # lighthouse on rocks
        d.polygon([(0, h), (0, h * 0.8), (w * 0.4, h * 0.7), (w * 0.7, h * 0.78), (w, h * 0.75), (w, h)], fill=(60, 55, 50))
        lx = w * 0.62
        d.polygon([(lx - 20, h * 0.74), (lx + 20, h * 0.74), (lx + 12, h * 0.3), (lx - 12, h * 0.3)], fill=(235, 235, 230))
        for k in range(3):
            yy = h * (0.38 + k * 0.12)
            d.polygon([(lx - 14 - k * 2, yy), (lx + 14 + k * 2, yy), (lx + 15 + k * 2, yy + h * 0.05), (lx - 15 - k * 2, yy + h * 0.05)], fill=(170, 40, 35))
        d.rectangle([lx - 16, h * 0.25, lx + 16, h * 0.3], fill=(250, 240, 180))
        d.polygon([(lx - 18, h * 0.25), (lx + 18, h * 0.25), (lx, h * 0.19)], fill=(40, 40, 40))
    return img.filter(ImageFilter.GaussianBlur(1.2))


def calendar_page(name, year, month, circles=(), star=None, notes=None, kind='lake', seed=20, size=(0.30, 0.46)):
    W, H = 900, 1380
    img = paper(W, H, (246, 244, 238), yellow=0.8, seed=seed)
    pic = landscape(W - 80, 560, seed, kind)
    img.paste(pic, (40, 40))
    d = ImageDraw.Draw(img)
    d.text((W / 2, 632), 'ALDER STREET HARDWARE  \u2022  Since 1954  \u2022  (555) 0188', font=font('arial.ttf', 24), fill=(90, 90, 90), anchor='mm')
    mname = calendar.month_name[month].upper()
    d.text((W / 2, 700), f'{mname}  {year}', font=font('ROCKB.TTF', 64), fill=(150, 30, 30), anchor='mm')
    cal = calendar.Calendar(firstweekday=6)
    weeks = cal.monthdayscalendar(year, month)
    gx0, gy0 = 40, 760; cw = (W - 80) / 7; ch = (H - 40 - gy0 - 50) / len(weeks)
    for i, dn in enumerate(['SUN', 'MON', 'TUE', 'WED', 'THU', 'FRI', 'SAT']):
        d.text((gx0 + cw * (i + 0.5), gy0 + 22), dn, font=font('arialbd.ttf', 24), fill=(60, 60, 60) if i else (150, 30, 30), anchor='mm')
    gy0 += 48
    for wi, wk in enumerate(weeks):
        for di, day in enumerate(wk):
            x0 = gx0 + di * cw; y0 = gy0 + wi * ch
            d.rectangle([x0, y0, x0 + cw, y0 + ch], outline=(150, 150, 150), width=2)
            if day:
                d.text((x0 + 10, y0 + 6), str(day), font=font('arial.ttf', 34), fill=(40, 40, 40) if di else (150, 30, 30))
    pen = Image.new('L', (W, H), 0); pd = ImageDraw.Draw(pen)
    def cell(day):
        for wi, wk in enumerate(weeks):
            if day in wk:
                di = wk.index(day)
                return gx0 + di * cw, gy0 + wi * ch
    for k, day in enumerate(circles):
        x0, y0 = cell(day)
        wobble_ellipse(pd, x0 + cw * 0.34, y0 + ch * 0.32, cw * 0.36, ch * 0.33, 7, 255, seed + k)
    if star:
        x0, y0 = cell(star)
        pts = []
        for k in range(10):
            a = k * math.pi / 5 - math.pi / 2
            rr = 22 if k % 2 == 0 else 9
            pts.append((x0 + cw * 0.78 + math.cos(a) * rr, y0 + ch * 0.28 + math.sin(a) * rr))
        pd.line(pts + [pts[0]], fill=255, width=4)
    pen = pen.filter(ImageFilter.GaussianBlur(0.9))
    img = ink_blend(img, pen, (200, 20, 25), 0.9)
    if notes:
        hand = Image.new('L', (W, H), 0); hd = ImageDraw.Draw(hand)
        for day, txt in notes:
            x0, y0 = cell(day)
            hd.text((x0 + 8, y0 + 46), txt, font=font('Inkfree.ttf', 25), fill=255)
        hand = hand.filter(ImageFilter.GaussianBlur(0.5))
        img = ink_blend(img, hand, (20, 30, 110), 0.9)
    d = ImageDraw.Draw(img)
    d.ellipse([W / 2 - 10, 10, W / 2 + 10, 30], fill=(60, 55, 50))      # hanging hole
    save_print(name, img, size)


def sticky_note():
    W = 420
    a = fbm(W, W, 3, 31, oct=4)
    c = np.array([250, 234, 110], float)[None, None, :] / 255 * (0.95 + 0.08 * a[..., None])
    img = Image.fromarray((np.clip(c, 0, 1) * 255).astype(np.uint8), 'RGB')
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, W, 60], fill=(238, 220, 96))
    ink = Image.new('L', (W, W), 0); hd = ImageDraw.Draw(ink)
    # Ren's hand: where to look (the first clue -> the book on his shelf)
    f = font('Inkfree.ttf', 50)
    lines = ['Page number 47,', 'Theory of', 'Digitization']
    for i, l in enumerate(lines):
        hd.text((26 + i * 6, 92 + i * 86), l, font=f, fill=255, stroke_width=1, stroke_fill=255)
    hd.line([(40, 362), (360, 350)], fill=255, width=3)
    ink = ink.rotate(-3, resample=Image.BICUBIC, fillcolor=0).filter(ImageFilter.GaussianBlur(0.6))
    img = ink_blend(img, ink, (25, 35, 120), 0.95)
    save_print('print_sticky', img, (0.076, 0.076), smooth=0.2)


def poster_rocket():
    W, H = 1000, 1500
    img = Image.new('RGB', (W, H)); d = ImageDraw.Draw(img)
    for y in range(H):
        t = y / H
        d.line([(0, y), (W, y)], fill=(int(10 + 40 * t), int(14 + 40 * t), int(40 + 70 * t)))
    r = np.random.default_rng(41)
    for _ in range(500):
        x, y = r.random() * W, r.random() * H * 0.8
        s = r.random() ** 3 * 3 + 0.5
        d.ellipse([x - s, y - s, x + s, y + s], fill=(255, 255, 240))
    cx = W / 2
    # Saturn V silhouette, stages
    d.polygon([(cx - 70, 1150), (cx + 70, 1150), (cx + 70, 650), (cx - 70, 650)], fill=(236, 236, 230))
    for yb in (760, 880, 1000, 1100):
        d.rectangle([cx - 70, yb, cx + 70, yb + 26], fill=(25, 25, 25))
    d.polygon([(cx - 70, 650), (cx + 70, 650), (cx + 52, 520), (cx - 52, 520)], fill=(236, 236, 230))
    d.rectangle([cx - 52, 470, cx + 52, 520], fill=(236, 236, 230))
    d.polygon([(cx - 52, 470), (cx + 52, 470), (cx + 30, 400), (cx - 30, 400)], fill=(210, 210, 205))
    d.rectangle([cx - 5, 300, cx + 5, 400], fill=(220, 220, 215))
    d.text((cx, 820), 'U\nS\nA', font=font('arialbd.ttf', 40), fill=(25, 25, 25), anchor='mm', align='center')
    for s in (-1, 1):
        d.polygon([(cx + s * 70, 1080), (cx + s * 110, 1170), (cx + s * 70, 1150)], fill=(200, 200, 195))
    # flame + smoke
    flame = Image.new('L', (W, H), 0); fd = ImageDraw.Draw(flame)
    fd.polygon([(cx - 60, 1150), (cx + 60, 1150), (cx + 130, 1320), (cx, 1450), (cx - 130, 1320)], fill=255)
    flame = flame.filter(ImageFilter.GaussianBlur(25))
    fl = np.asarray(flame, float)[..., None] / 255
    base = np.asarray(img, float)
    base = base * (1 - fl) + fl * np.array([255, 190, 80])[None, None, :]
    smoke = norm01(fbm(H, W, 6, 42))
    y_, x_ = np.mgrid[0:H, 0:W]
    sm = np.clip((y_ - 1250) / 250, 0, 1) * smoke
    base = base * (1 - sm[..., None] * 0.8) + sm[..., None] * 0.8 * np.array([200, 190, 180])[None, None, :]
    img = Image.fromarray(np.clip(base, 0, 255).astype(np.uint8))
    d = ImageDraw.Draw(img)
    d.text((cx, 120), 'SATURN V', font=font('ROCKEB.TTF', 130), fill=(245, 200, 90), anchor='mm')
    d.text((cx, 215), 'APOLLO 11  \u2022  JULY 16, 1969', font=font('ROCK.TTF', 44), fill=(230, 230, 220), anchor='mm')
    d.text((cx, 1470), 'HEIGHT 363 FT  \u2022  THRUST 7.6 MILLION LBF', font=font('arial.ttf', 28), fill=(40, 40, 40), anchor='mm')
    img = age(img, 43, 0.5)
    save_print('print_poster_rocket', img, (0.61, 0.915))


def age(img, seed, amt=0.5):
    a = np.asarray(img, float) / 255
    h, w = a.shape[:2]
    n = fbm(h, w, 3, seed)
    a = a * (1 - amt * 0.15 * n[..., None]) + amt * 0.06 * np.array([0.9, 0.8, 0.5])[None, None, :]
    return Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8))


def resistor(d, x, y, horiz=True, c=(230, 240, 255), w=3):
    L = 60
    if horiz:
        pts = [(x, y)] + [(x + 10 + k * 8, y + (-10 if k % 2 == 0 else 10)) for k in range(6)] + [(x + L, y)]
    else:
        pts = [(x, y)] + [(x + (-10 if k % 2 == 0 else 10), y + 10 + k * 8) for k in range(6)] + [(x, y + L)]
    d.line(pts, fill=c, width=w)


def poster_circuit():
    W, H = 1000, 1500
    img = Image.new('RGB', (W, H), (22, 60, 120)); d = ImageDraw.Draw(img)
    for x in range(0, W, 25):
        d.line([(x, 0), (x, H)], fill=(40, 80, 140), width=1)
    for y in range(0, H, 25):
        d.line([(0, y), (W, y)], fill=(40, 80, 140), width=1)
    c = (225, 235, 255)
    d.text((W / 2, 80), 'ANALOG & DIGITAL', font=font('ENGR.TTF', 70), fill=c, anchor='mm')
    d.text((W / 2, 150), 'CIRCUIT REFERENCE CHART', font=font('arialbd.ttf', 40), fill=c, anchor='mm')
    r = np.random.default_rng(51)
    # op-amp blocks, resistors, caps, ICs
    for k in range(6):
        ox = 80 + (k % 2) * 450; oy = 260 + (k // 2) * 400
        d.rectangle([ox - 20, oy - 20, ox + 400, oy + 340], outline=(120, 160, 210), width=2)
        # op amp triangle
        d.polygon([(ox + 150, oy + 60), (ox + 150, oy + 200), (ox + 260, oy + 130)], outline=c, width=3)
        d.text((ox + 175, oy + 95), '\u2212', font=font('arial.ttf', 30), fill=c)
        d.text((ox + 175, oy + 150), '+', font=font('arial.ttf', 30), fill=c)
        d.line([(ox + 20, oy + 100), (ox + 150, oy + 100)], fill=c, width=3)
        resistor(d, ox + 40, oy + 100)
        d.line([(ox + 20, oy + 165), (ox + 150, oy + 165)], fill=c, width=3)
        d.line([(ox + 260, oy + 130), (ox + 360, oy + 130)], fill=c, width=3)
        d.line([(ox + 300, oy + 130), (ox + 300, oy + 30), (ox + 110, oy + 30), (ox + 110, oy + 100)], fill=c, width=3)
        resistor(d, ox + 170, oy + 30)
        # capacitor + ground
        d.line([(ox + 330, oy + 130), (ox + 330, oy + 220)], fill=c, width=3)
        d.line([(ox + 305, oy + 220), (ox + 355, oy + 220)], fill=c, width=4)
        d.line([(ox + 305, oy + 234), (ox + 355, oy + 234)], fill=c, width=4)
        d.line([(ox + 330, oy + 234), (ox + 330, oy + 280)], fill=c, width=3)
        for g in range(3):
            d.line([(ox + 312 + g * 6, oy + 280 + g * 8), (ox + 348 - g * 6, oy + 280 + g * 8)], fill=c, width=3)
        # IC
        d.rectangle([ox + 30, oy + 230, ox + 170, oy + 300], outline=c, width=3)
        for p in range(7):
            d.line([(ox + 45 + p * 18, oy + 222), (ox + 45 + p * 18, oy + 230)], fill=c, width=3)
            d.line([(ox + 45 + p * 18, oy + 300), (ox + 45 + p * 18, oy + 308)], fill=c, width=3)
        d.text((ox + 100, oy + 265), ['LM741', 'NE555', '74LS00', 'LM386', '7805', 'CD4017'][k], font=font('consola.ttf', 26), fill=c, anchor='mm')
        d.text((ox + 190, oy + 318), f'FIG. {k + 1}', font=font('consola.ttf', 20), fill=(150, 180, 220), anchor='mm')
    d.text((W / 2, H - 50), 'ELECTRONICS HOBBYIST SERIES  No. 7', font=font('consola.ttf', 26), fill=(150, 180, 220), anchor='mm')
    img = age(img, 52, 0.6)
    save_print('print_poster_circuit', img, (0.61, 0.915))


def poster_planets():
    W, H = 1500, 1000
    img = Image.new('RGB', (W, H), (8, 8, 18)); d = ImageDraw.Draw(img)
    r = np.random.default_rng(61)
    for _ in range(700):
        x, y = r.random() * W, r.random() * H
        s = r.random() ** 3 * 2.5 + 0.4
        d.ellipse([x - s, y - s, x + s, y + s], fill=(230, 230, 255))
    d.ellipse([-900, -200, 120, 1200], fill=(255, 190, 60))
    planets = [('MERCURY', 12, (170, 160, 150)), ('VENUS', 26, (230, 200, 140)), ('EARTH', 28, (70, 120, 200)),
               ('MARS', 18, (200, 90, 60)), ('JUPITER', 90, (210, 170, 130)), ('SATURN', 76, (220, 200, 150)),
               ('URANUS', 44, (160, 210, 220)), ('NEPTUNE', 42, (80, 110, 210)), ('PLUTO', 8, (180, 170, 160))]
    x = 200
    for name, rad, cc in planets:
        x += rad + 42
        d.ellipse([x - rad, H / 2 - rad, x + rad, H / 2 + rad], fill=cc)
        if name == 'SATURN':
            d.ellipse([x - rad * 1.9, H / 2 - rad * 0.45, x + rad * 1.9, H / 2 + rad * 0.45], outline=(200, 180, 140), width=6)
        if name == 'JUPITER':
            for b in range(-3, 4):
                d.line([(x - rad * 0.95, H / 2 + b * 20), (x + rad * 0.95, H / 2 + b * 20)], fill=(180, 130, 100), width=6)
        d.text((x, H / 2 + 150 + (40 if rad < 20 else 0)), name, font=font('GOTHICB.TTF', 26), fill=(220, 220, 230), anchor='mm')
        x += rad + 42
    d.text((W / 2 + 100, 90), 'OUR SOLAR SYSTEM', font=font('GOTHICB.TTF', 80), fill=(240, 240, 250), anchor='mm')
    img = age(img, 62, 0.4)
    save_print('print_poster_planets', img, (0.915, 0.61))


def graph_schematic():
    """Ren's own pencil drawing on graph paper, pinned to the corkboard."""
    W, H = 1200, 850
    img = paper(W, H, (245, 245, 240), yellow=0.5, seed=71)
    d = ImageDraw.Draw(img)
    for x in range(0, W, 24):
        d.line([(x, 0), (x, H)], fill=(170, 200, 210), width=1)
    for y in range(0, H, 24):
        d.line([(0, y), (W, y)], fill=(170, 200, 210), width=1)
    pen = Image.new('L', (W, H), 0); p = ImageDraw.Draw(pen)
    hf = font('Inkfree.ttf', 40); hs = font('Inkfree.ttf', 28)
    p.text((40, 30), 'DOORWAY v3 - headset I/O', font=hf, fill=255)
    p.line([(40, 80), (560, 76)], fill=255, width=3)
    # headset outline (side view)
    p.arc([120, 180, 520, 560], 180, 360, fill=255, width=4)
    p.line([(120, 370), (160, 520), (480, 520), (520, 370)], fill=255, width=4)
    p.rectangle([380, 380, 540, 460], outline=255, width=4)
    p.text((392, 400), 'VISOR', font=hs, fill=255)
    for k in range(6):
        a = math.pi + k * math.pi / 5
        x0, y0 = 320 + math.cos(a) * 200, 370 + math.sin(a) * 190
        p.ellipse([x0 - 10, y0 - 10, x0 + 10, y0 + 10], outline=255, width=3)
        p.line([(x0, y0), (620 + k * 10, 160 + k * 55)], fill=255, width=2)
    p.text((690, 150), 'EEG x6  (Fp1 Fp2 T3 T4 O1 O2)', font=hs, fill=255)
    p.rectangle([640, 240, 900, 420], outline=255, width=4)
    p.text((660, 300), 'AMP BOARD\n  gain x10k', font=hs, fill=255)
    p.line([(900, 330), (1000, 330)], fill=255, width=4)
    p.rectangle([1000, 260, 1150, 400], outline=255, width=4)
    p.text((1015, 305), 'ADC ->\n  PC', font=hs, fill=255)
    p.text((640, 470), '!! need SAFETY CUTOFF before', font=hf, fill=255)
    p.text((640, 520), '   anyone else tries it', font=hf, fill=255)
    wobble_ellipse(p, 820, 520, 230, 60, 3, 255, 72, 1.05)
    p.text((60, 620), '7/10  - Chi keeps asking. NOT YET.', font=hs, fill=255)
    p.text((60, 680), 'feedback loop @ 40Hz ??  -> screen isn\'t a screen', font=hs, fill=255)
    p.text((60, 740), 'max session 20 min (dizzy after)', font=hs, fill=255)
    pen = pen.filter(ImageFilter.GaussianBlur(0.7))
    img = ink_blend(img, pen, (60, 60, 70), 0.85)
    img = crease(img, 1, 73, True)
    save_print('print_schematic', img, (0.42, 0.297))


def newspaper():
    W, H = 1300, 1700
    img = paper(W, H, (232, 228, 214), yellow=0.8, seed=81)
    ink = Image.new('L', (W, H), 0); d = ImageDraw.Draw(ink)
    d.text((W / 2, 90), 'The Alder County Gazette', font=font('OLDENGL.TTF' if False else 'georgiab.ttf', 92), fill=255, anchor='mm')
    d.line([(40, 160), (W - 40, 160)], fill=255, width=4)
    d.text((40, 185), 'THURSDAY, JULY 16, 1992', font=font('georgia.ttf', 26), fill=255, anchor='lm')
    d.text((W - 40, 185), '35 CENTS', font=font('georgia.ttf', 26), fill=255, anchor='rm')
    d.line([(40, 208), (W - 40, 208)], fill=255, width=2)
    d.text((W / 2, 290), 'LOCAL TEEN STILL MISSING', font=font('FRAMDCN.TTF', 110), fill=255, anchor='mm')
    d.text((W / 2, 380), 'Sheriff: no sign of struggle; family says boy \u201cjust gone\u201d', font=font('georgiai.ttf', 40), fill=255, anchor='mm')
    ph = ImageOps.invert(school_photo(330, 400, 82))
    ink.paste(ph, (60, 440))
    d.text((60, 860), 'Ren Sato, 16, in his school photograph.', font=font('georgiai.ttf', 22), fill=255)
    body = ("ALDER \u2014 Searchers returned Wednesday to the woods behind Alder Street as the search for "
            "a 16-year-old boy entered its third day. Ren Sato was last seen at his family's home on the "
            "night of July 13. His bedroom showed no sign of forced entry, deputies said, and nothing of "
            "value appears to have been taken. \u201cHe didn't take his shoes,\u201d a neighbor said. "
            "The boy's father, who repairs computers from the family's basement, declined to comment. "
            "Sheriff's deputies say they are treating the case as a runaway. Classmates describe Sato as "
            "quiet and brilliant; he won first prize at last year's county science fair for a device he "
            "described only as \u201ca better screen.\u201d A power outage was reported on Alder Street "
            "shortly after 11 p.m. on the night he disappeared. Anyone with information is asked to call "
            "the Sheriff's Office at (555) 0142.")
    fnt = font('georgia.ttf', 27)
    def wrap(txt, width):
        words = txt.split(); lines = []; cur = ''
        for w_ in words:
            t = (cur + ' ' + w_).strip()
            if d.textlength(t, font=fnt) > width:
                lines.append(cur); cur = w_
            else:
                cur = t
        lines.append(cur); return lines
    col1 = wrap(body, 440)
    y = 440
    for l in col1[:24]:
        d.text((430, y), l, font=fnt, fill=255); y += 36
    y2 = 900
    rest = col1[24:] + wrap('Continued on A6. Related: County fair opens Saturday; heat advisory through the weekend; '
                          'school board meets on bus routes; high school football practice begins August 3.', 1180)
    for l in rest:
        d.text((60, y2), l, font=fnt, fill=255); y2 += 36
    d.line([(40, y2 + 20), (W - 40, y2 + 20)], fill=255, width=2)
    for k in range(9):
        d.rectangle([60, y2 + 50 + k * 40, 60 + 1180 * (0.6 + 0.4 * ((k * 37) % 10) / 10), y2 + 66 + k * 40], fill=140)
    ink = ink.filter(ImageFilter.GaussianBlur(0.6))
    img = ink_blend(img, ink, (20, 20, 22), 0.9)
    img = crease(img, 1, 83, vertical=False)
    save_print('print_newspaper', img, (0.38, 0.50))


def labels():
    """Marker labels (alpha) for boxes and floppy disks."""
    items = [('label_junk', 'JUNK', 'Inkfree.ttf', 180, (520, 240)),
             ('label_xmas', 'XMAS', 'Inkfree.ttf', 170, (520, 240)),
             ('label_taxes', 'TAXES\n88-91', 'Inkfree.ttf', 110, (520, 260)),
             ('label_cables', 'CABLES', 'Inkfree.ttf', 150, (620, 240)),
             ('label_chi', 'CHI - toys', 'Inkfree.ttf', 120, (620, 240)),
             ('label_kitchen', 'KITCHEN', 'Inkfree.ttf', 130, (620, 240)),
             ('label_parts', 'PARTS\n486 / 386', 'Inkfree.ttf', 95, (560, 260)),
             ('label_monitors', 'MONITORS\n(dead)', 'Inkfree.ttf', 95, (600, 260))]
    for name, txt, fn, sz, (W, H) in items:
        m = Image.new('L', (W, H), 0); d = ImageDraw.Draw(m)
        d.multiline_text((W / 2, H / 2), txt, font=font(fn, sz), fill=255, anchor='mm', align='center', spacing=4)
        m = m.filter(ImageFilter.GaussianBlur(1.0))
        img = Image.new('RGBA', (W, H), (18, 18, 20, 0)); img.putalpha(m)
        save_print(name, img, (W / 1000 * 0.5, H / 1000 * 0.5), alpha=True)
    # floppy labels atlas: 3 labels, white paper, typed/handwritten
    for name, txt in (('floppy_v1', 'DOORWAY v1'), ('floppy_v2', 'DOORWAY v2'), ('floppy_dnr', 'DO NOT RUN')):
        W, H = 360, 200
        img = paper(W, H, (246, 246, 242), yellow=0.3, seed=hash(name) % 1000)
        d = ImageDraw.Draw(img)
        for y in range(70, H, 30):
            d.line([(10, y), (W - 10, y)], fill=(170, 190, 220), width=2)
        d.rectangle([0, 0, W, 40], fill=(200, 60, 60) if 'dnr' in name else (70, 110, 190))
        ink = Image.new('L', (W, H), 0); hd = ImageDraw.Draw(ink)
        hd.text((20, 72), txt, font=font('Inkfree.ttf', 52), fill=255)
        if 'dnr' in name:
            hd.line([(20, 140), (330, 136)], fill=255, width=5)
        ink = ink.filter(ImageFilter.GaussianBlur(0.6))
        img = ink_blend(img, ink, (15, 15, 20) if 'dnr' not in name else (170, 10, 10), 0.95)
        save_print('print_' + name, img, (0.054, 0.030))


def boot_screen():
    W, H = 1024, 768
    img = Image.new('RGB', (W, H), (4, 5, 4)); d = ImageDraw.Draw(img)
    f = font('lucon.ttf', 30)
    lines = ['RENOS BIOS v1.07  (C) 1991 R.SATO', '', 'MEMORY TEST ........ 16384K OK', 'LOADING RENOS v3.1', '',
             'WELCOME, REN.', '', 'PASSWORD: _']
    for i, l in enumerate(lines):
        d.text((50, 60 + i * 44), l, font=f, fill=(215, 220, 210))
    img = img.filter(ImageFilter.GaussianBlur(0.8))
    a = np.asarray(img, float)
    y = np.arange(H)[:, None, None]
    a = a * (0.85 + 0.15 * (np.sin(y * math.pi / 2) ** 2))
    save_print('print_screen_boot', Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)), (0.28, 0.21), smooth=0.9)


def keyboard_top():
    """Top-down legend texture for a 1990s 101-key keyboard (beige keys, grey mods)."""
    W, H = 1840, 600
    img = Image.new('RGB', (W, H), (150, 145, 132)); d = ImageDraw.Draw(img)
    u = 38  # px per key unit (19 mm)
    rows = [
        [('Esc', 1), (None, 1), ('F1', 1), ('F2', 1), ('F3', 1), ('F4', 1), (None, .5), ('F5', 1), ('F6', 1), ('F7', 1), ('F8', 1), (None, .5), ('F9', 1), ('F10', 1), ('F11', 1), ('F12', 1)],
        [('`', 1)] + [(c, 1) for c in '1234567890-='] + [('Bksp', 2)],
        [('Tab', 1.5)] + [(c, 1) for c in 'QWERTYUIOP[]'] + [('\\', 1.5)],
        [('Caps', 1.75)] + [(c, 1) for c in "ASDFGHJKL;'"] + [('Enter', 2.25)],
        [('Shift', 2.25)] + [(c, 1) for c in 'ZXCVBNM,./'] + [('Shift', 2.75)],
        [('Ctrl', 1.5), (None, 1), ('Alt', 1.5), ('', 7), ('Alt', 1.5), (None, 1), ('Ctrl', 1.5)],
    ]
    scale = W / (u * 23.5)
    uu = u * scale
    f = font('arial.ttf', int(15 * scale)); fb = font('arialbd.ttf', int(12 * scale))
    y = 20
    for ri, row in enumerate(rows):
        x = 20
        for lab, wu in row:
            if lab is not None:
                mod = len(lab) > 1 or lab == ''
                cc = (205, 198, 180) if not mod else (170, 166, 155)
                d.rounded_rectangle([x + 3, y + 3, x + wu * uu - 3, y + uu - 3], radius=6, fill=cc, outline=(120, 115, 105), width=2)
                d.rounded_rectangle([x + 9, y + 7, x + wu * uu - 9, y + uu - 13], radius=5, fill=tuple(int(v * 1.05) for v in cc))
                d.text((x + 14, y + 12), lab, font=f if len(lab) == 1 else fb, fill=(45, 45, 45))
            x += wu * uu
        y += uu + (10 if ri == 0 else 0)
    # nav + numpad blocks
    x0 = 20 + 15.5 * uu
    for r_ in range(2):
        for c_ in range(3):
            d.rounded_rectangle([x0 + c_ * uu + 3, 20 + (1 + r_) * uu + 13, x0 + (c_ + 1) * uu - 3, 20 + (2 + r_) * uu + 7], radius=6, fill=(170, 166, 155), outline=(120, 115, 105), width=2)
    for c_ in range(3):
        d.rounded_rectangle([x0 + c_ * uu + 3, 20 + 5 * uu + 13, x0 + (c_ + 1) * uu - 3, 20 + 6 * uu + 7], radius=6, fill=(170, 166, 155), outline=(120, 115, 105), width=2)
    d.rounded_rectangle([x0 + uu + 3, 20 + 4 * uu + 13, x0 + 2 * uu - 3, 20 + 5 * uu + 7], radius=6, fill=(170, 166, 155), outline=(120, 115, 105), width=2)
    xn = x0 + 3.5 * uu
    for r_ in range(5):
        for c_ in range(4):
            d.rounded_rectangle([xn + c_ * uu + 3, 20 + (1 + r_) * uu + 13, xn + (c_ + 1) * uu - 3, 20 + (2 + r_) * uu + 7], radius=6, fill=(205, 198, 180), outline=(120, 115, 105), width=2)
            lab = ['Num/*-', '789+', '456+', '123E', '0.. E'][r_][c_]
            d.text((xn + c_ * uu + 14, 20 + (1 + r_) * uu + 22), lab, font=f, fill=(45, 45, 45))
    img = age(img, 91, 0.4)
    save_print('print_keyboard', img, (0.47, 0.155), smooth=0.35)


def clock_face():
    W = 600
    img = Image.new('RGB', (W, W), (242, 238, 226)); d = ImageDraw.Draw(img)
    c = W / 2
    for k in range(60):
        a = k / 60 * 2 * math.pi
        r0 = c * (0.84 if k % 5 == 0 else 0.9)
        d.line([(c + math.sin(a) * r0, c - math.cos(a) * r0), (c + math.sin(a) * c * 0.95, c - math.cos(a) * c * 0.95)], fill=(30, 30, 30), width=6 if k % 5 == 0 else 2)
    for h in range(1, 13):
        a = h / 12 * 2 * math.pi
        d.text((c + math.sin(a) * c * 0.7, c - math.cos(a) * c * 0.7), str(h), font=font('georgia.ttf', 58), fill=(30, 30, 30), anchor='mm')
    d.text((c, c + 110), 'QUARTZ', font=font('arial.ttf', 22), fill=(90, 90, 90), anchor='mm')
    save_print('print_clock', age(img, 101, 0.4), (0.25, 0.25), smooth=0.6)


def rug():
    W, H = 900, 1300
    img = Image.new('RGB', (W, H), (120, 30, 32)); d = ImageDraw.Draw(img)
    navy, ivory, gold, dark = (30, 38, 70), (215, 200, 170), (190, 140, 70), (60, 18, 20)
    for k, (m, cc) in enumerate([(0, navy), (26, ivory), (34, navy), (70, gold), (78, navy), (100, (120, 30, 32))]):
        d.rectangle([m, m, W - m, H - m], fill=cc)
    # border motif
    for y in range(40, H - 40, 36):
        for x in (52, W - 52):
            d.polygon([(x, y), (x + 10, y + 18), (x, y + 36), (x - 10, y + 18)], fill=gold)
    for x in range(40, W - 40, 36):
        for y in (52, H - 52):
            d.polygon([(x, y), (x + 18, y + 10), (x + 36, y), (x + 18, y - 10)], fill=gold)
    cx, cy = W / 2, H / 2
    pts = []
    for k in range(64):
        a = k / 64 * 2 * math.pi
        rr = 1 + 0.18 * math.cos(8 * a)
        pts.append((cx + math.sin(a) * 250 * rr, cy - math.cos(a) * 380 * rr))
    d.polygon(pts, fill=navy)
    pts2 = [(cx + (x - cx) * 0.72, cy + (y - cy) * 0.72) for x, y in pts]
    d.polygon(pts2, fill=ivory)
    pts3 = [(cx + (x - cx) * 0.45, cy + (y - cy) * 0.45) for x, y in pts]
    d.polygon(pts3, fill=(120, 30, 32))
    d.ellipse([cx - 45, cy - 45, cx + 45, cy + 45], fill=gold)
    for sx in (-1, 1):
        for sy in (-1, 1):
            d.pieslice([cx + sx * 330 - 170, cy + sy * 560 - 170, cx + sx * 330 + 170, cy + sy * 560 + 170], 0, 360, fill=navy)
    for _ in range(1800):
        x, y = R.random() * W, R.random() * H
        d.point((x, y), fill=dark)
    a = np.asarray(img.filter(ImageFilter.GaussianBlur(1.3)), float) / 255
    n = RNG.random(a.shape[:2]); n = ndimage.gaussian_filter(n, 0.7)
    a = a * (0.85 + 0.25 * norm01(n)[..., None]) * (0.9 + 0.12 * norm01(fbm(H, W, 3, 111))[..., None])
    a = a * 0.9 + 0.06 * np.array([0.6, 0.58, 0.54])     # dust
    save_print('print_rug', Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)), (1.8, 2.6), smooth=0.03)


def runner():
    W, H = 400, 1200
    img = Image.new('RGB', (W, H), (105, 28, 30)); d = ImageDraw.Draw(img)
    d.rectangle([0, 0, 40, H], fill=(30, 38, 70)); d.rectangle([W - 40, 0, W, H], fill=(30, 38, 70))
    d.rectangle([44, 0, 52, H], fill=(190, 140, 70)); d.rectangle([W - 52, 0, W - 44, H], fill=(190, 140, 70))
    for y in range(0, H, 150):
        d.polygon([(W / 2, y + 20), (W / 2 + 70, y + 75), (W / 2, y + 130), (W / 2 - 70, y + 75)], fill=(30, 38, 70))
        d.polygon([(W / 2, y + 45), (W / 2 + 35, y + 75), (W / 2, y + 105), (W / 2 - 35, y + 75)], fill=(190, 140, 70))
    a = np.asarray(img.filter(ImageFilter.GaussianBlur(1.2)), float) / 255
    n = RNG.random(a.shape[:2]); n = ndimage.gaussian_filter(n, 0.7)
    a = a * (0.85 + 0.25 * norm01(n)[..., None])
    save_print('print_runner', Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)), (0.7, 2.1), smooth=0.03)


def scorch():
    W = 512
    y, x = np.mgrid[0:W, 0:W] / W - 0.5
    r = np.sqrt((x * 1.3) ** 2 + y ** 2)
    n = fbm(W, W, 5, 121)
    rr = r + (n - 0.5) * 0.18
    core = sstep(0.16, 0.05, rr)
    halo = sstep(0.42, 0.12, rr)
    a = np.clip(halo * 0.85 + core * 0.15, 0, 1)
    c = np.zeros((W, W, 3)) + np.array([0.12, 0.08, 0.05])
    c = c * (1 - core[..., None]) + np.array([0.03, 0.025, 0.02]) * core[..., None]
    melt = (RNG.random((W, W)) > 0.7) * core
    c = c + melt[..., None] * 0.05
    img = Image.fromarray((np.dstack([c, a]) * 255).astype(np.uint8), 'RGBA')
    save_print('print_scorch', img, (0.7, 0.55), alpha=True, smooth=0.05)


def water_stain():
    W = 512
    y, x = np.mgrid[0:W, 0:W] / W - 0.5
    n = fbm(W, W, 4, 131)
    r = np.sqrt(x ** 2 + y ** 2) + (n - 0.5) * 0.25
    fill = sstep(0.36, 0.2, r) * 0.35
    ring = np.exp(-((r - 0.34) / 0.012) ** 2) * 0.6 + np.exp(-((r - 0.25) / 0.01) ** 2) * 0.35
    a = np.clip(fill + ring, 0, 1)
    c = np.zeros((W, W, 3)) + np.array([0.50, 0.38, 0.22])
    img = Image.fromarray((np.dstack([c, a * 0.7]) * 255).astype(np.uint8), 'RGBA')
    save_print('print_waterstain', img, (1.1, 1.1), alpha=True, smooth=0.1)


def pcb():
    W = 1024
    img = Image.new('RGB', (W, W), (20, 90, 45)); d = ImageDraw.Draw(img)
    r = np.random.default_rng(141)
    for _ in range(160):
        x, y = r.integers(0, W), r.integers(0, W)
        pts = [(x, y)]
        for k in range(r.integers(2, 6)):
            if r.random() < 0.5:
                x += r.integers(-200, 200)
            else:
                y += r.integers(-200, 200)
            pts.append((x, y))
        d.line(pts, fill=(60, 150, 80), width=int(r.integers(3, 8)))
        d.ellipse([pts[-1][0] - 7, pts[-1][1] - 7, pts[-1][0] + 7, pts[-1][1] + 7], fill=(200, 180, 110))
    for _ in range(18):
        x, y = r.integers(40, W - 200), r.integers(40, W - 120)
        w, h = r.integers(90, 220), r.integers(40, 80)
        d.rectangle([x, y, x + w, y + h], fill=(22, 22, 24))
        for p in range(0, w - 10, 16):
            d.rectangle([x + 6 + p, y - 8, x + 12 + p, y], fill=(190, 190, 190))
            d.rectangle([x + 6 + p, y + h, x + 12 + p, y + h + 8], fill=(190, 190, 190))
        d.text((x + 10, y + h / 2 - 8), ['74HC04', 'LM324', 'AD620', '4MHz', 'ICL7660', 'MAX232'][r.integers(0, 6)], font=font('consola.ttf', 18), fill=(200, 200, 200))
    for _ in range(40):
        x, y = r.integers(0, W), r.integers(0, W)
        d.rectangle([x, y, x + 34, y + 12], fill=[(190, 150, 90), (60, 90, 170), (150, 40, 40)][r.integers(0, 3)])
    save_print('print_pcb', img, (0.12, 0.12), smooth=0.55)


def science_fair():
    W, H = 1100, 850
    img = paper(W, H, (246, 242, 228), yellow=0.4, seed=151)
    d = ImageDraw.Draw(img)
    d.rectangle([30, 30, W - 30, H - 30], outline=(150, 120, 60), width=10)
    d.rectangle([48, 48, W - 48, H - 48], outline=(150, 120, 60), width=3)
    d.text((W / 2, 150), 'Alder County Science Fair', font=font('georgiab.ttf', 62), fill=(40, 40, 60), anchor='mm')
    d.text((W / 2, 230), '1991', font=font('georgia.ttf', 48), fill=(40, 40, 60), anchor='mm')
    d.text((W / 2, 330), 'FIRST PRIZE', font=font('ROCKB.TTF', 90), fill=(150, 30, 30), anchor='mm')
    d.text((W / 2, 440), 'awarded to', font=font('georgiai.ttf', 38), fill=(40, 40, 60), anchor='mm')
    d.text((W / 2, 520), 'Ren Sato', font=font('BRUSHSCI.TTF', 96), fill=(20, 20, 60), anchor='mm')
    d.text((W / 2, 610), 'for “A Better Screen” — a biofeedback display', font=font('georgiai.ttf', 32), fill=(40, 40, 60), anchor='mm')
    d.ellipse([W - 260, H - 260, W - 110, H - 110], fill=(200, 160, 60))
    d.ellipse([W - 245, H - 245, W - 125, H - 125], outline=(160, 120, 40), width=4)
    save_print('print_certificate', img, (0.28, 0.216), smooth=0.3)


def kid_drawing():
    W, H = 1100, 850
    img = paper(W, H, (250, 250, 248), yellow=0.2, seed=161)
    r = np.random.default_rng(162)
    layers = []
    def crayon(pts, color, width=9):
        m = Image.new('L', (W, H), 0); d = ImageDraw.Draw(m)
        jp = [(x + r.normal(0, 2), y + r.normal(0, 2)) for x, y in pts]
        d.line(jp, fill=255, width=width, joint='curve')
        g = (np.random.default_rng(len(layers)).random((H, W)) > 0.35).astype(np.uint8) * 255
        m = ImageChops.multiply(m, Image.fromarray(g, 'L'))
        layers.append((m.filter(ImageFilter.GaussianBlur(0.8)), color))
    # sun
    for k in range(12):
        a = k / 12 * 6.28
        crayon([(950 + math.cos(a) * 70, 120 + math.sin(a) * 70), (950 + math.cos(a) * 120, 120 + math.sin(a) * 120)], (240, 180, 20))
    crayon([(950 + math.cos(a / 30) * 60, 120 + math.sin(a / 30) * 60) for a in range(0, 200)], (240, 180, 20), 14)
    # ground
    crayon([(0, 760), (300, 740), (700, 770), (1100, 750)], (60, 160, 60), 16)
    def person(cx, h, color, hair=False, star=False):
        top = 760 - h
        crayon([(cx + math.cos(a / 30) * h * 0.12, top + h * 0.12 + math.sin(a / 30) * h * 0.12) for a in range(0, 200)], (40, 40, 40), 7)
        crayon([(cx, top + h * 0.24), (cx, top + h * 0.62)], color, 12)
        crayon([(cx - h * 0.22, top + h * 0.4), (cx, top + h * 0.32), (cx + h * 0.22, top + h * 0.4)], color, 9)
        crayon([(cx - h * 0.15, 760), (cx, top + h * 0.62), (cx + h * 0.15, 760)], (40, 60, 160), 10)
        if hair:
            crayon([(cx - h * 0.13, top + h * 0.06), (cx, top - h * 0.03), (cx + h * 0.13, top + h * 0.06)], (20, 20, 20), 12)
        if star:
            pts = []
            for k in range(11):
                a = k * math.pi / 5 - math.pi / 2
                rr = 22 if k % 2 == 0 else 9
                pts.append((cx + h * 0.1 + math.cos(a) * rr, top + math.sin(a) * rr))
            crayon(pts, (240, 120, 180), 6)
    person(360, 420, (40, 90, 200), hair=True)
    person(620, 290, (220, 60, 120), star=True)
    # holding hands
    crayon([(452, 490), (560, 545)], (40, 40, 40), 7)
    hand = Image.new('L', (W, H), 0); hd = ImageDraw.Draw(hand)
    hd.text((280, 250), 'REN', font=font('comicbd.ttf', 64), fill=255)
    hd.text((560, 380), 'ME', font=font('comicbd.ttf', 64), fill=255)
    hd.text((60, 60), 'by Chiro  age 8', font=font('comic.ttf', 44), fill=255)
    layers.append((hand.filter(ImageFilter.GaussianBlur(1)), (200, 40, 40)))
    for m, c in layers:
        img = ink_blend(img, m, c, 0.95)
    img = crease(img, 1, 163, True)
    save_print('print_kid_drawing', img, (0.28, 0.216), smooth=0.1)


def fridge_note():
    W, H = 600, 420
    img = paper(W, H, (250, 250, 245), yellow=0.3, seed=171)
    ink = Image.new('L', (W, H), 0); d = ImageDraw.Draw(ink)
    d.text((30, 30), 'Ren -', font=font('segoesc.ttf', 44), fill=255)
    d.text((30, 110), 'dentist Thurs 4:00', font=font('segoesc.ttf', 40), fill=255)
    d.text((30, 180), 'take Chi to swim 7/14', font=font('segoesc.ttf', 40), fill=255)
    d.text((300, 290), '- Mom', font=font('segoesc.ttf', 44), fill=255)
    ink = ink.filter(ImageFilter.GaussianBlur(0.6))
    img = ink_blend(img, ink, (30, 30, 90), 0.9)
    save_print('print_fridge_note', img, (0.15, 0.105), smooth=0.1)


def photo_back():
    W, H = 700, 520
    a = np.asarray(paper(W, H, (150, 120, 85), yellow=0.2, seed=181), float)
    img = Image.fromarray(a.astype(np.uint8))
    ink = Image.new('L', (W, H), 0); d = ImageDraw.Draw(ink)
    d.text((70, 190), 'Sato family - Lake Alder', font=font('segoesc.ttf', 44), fill=255)
    d.text((70, 260), 'summer 1991', font=font('segoesc.ttf', 44), fill=255)
    ink = ink.filter(ImageFilter.GaussianBlur(0.6))
    img = ink_blend(img, ink, (25, 25, 60), 0.9)
    save_print('print_photo_back', img, (0.25, 0.20), smooth=0.1)


def book_spines():
    """Atlas of 16 spines, each 64 px wide, 512 tall."""
    W, H = 1024, 512
    img = Image.new('RGB', (W, H)); d = ImageDraw.Draw(img)
    titles = ['DIGITAL LOGIC', 'C PROGRAMMING', 'MICROPROCESSORS', 'RADIO HANDBOOK', 'PHYSICS II', 'ASTRONOMY',
              'CALCULUS', 'SIGNALS', 'NEURAL NETS', 'ROCKETRY', 'ASSEMBLY', 'OPTICS', 'BRAIN & MIND', 'DUNE', 'FOUNDATION', 'ATLAS']
    cols_ = [(120, 30, 30), (30, 50, 110), (40, 90, 50), (200, 170, 90), (60, 60, 60), (20, 20, 40), (150, 90, 30), (90, 30, 90),
             (30, 100, 110), (170, 60, 30), (70, 70, 110), (200, 200, 190), (110, 40, 40), (190, 140, 60), (40, 40, 40), (50, 80, 60)]
    for i, (t, c) in enumerate(zip(titles, cols_)):
        x0 = i * 64
        d.rectangle([x0, 0, x0 + 64, H], fill=c)
        light = tuple(min(255, v + 90) for v in c) if sum(c) < 400 else (30, 30, 30)
        d.rectangle([x0 + 4, 30, x0 + 60, 36], fill=light); d.rectangle([x0 + 4, H - 60, x0 + 60, H - 54], fill=light)
        tm = Image.new('L', (H - 120, 64), 0); td = ImageDraw.Draw(tm)
        td.text(((H - 120) / 2, 32), t, font=font('arialbd.ttf', 26), fill=255, anchor='mm')
        tm = tm.rotate(90, expand=True)
        layer = Image.new('RGB', tm.size, light)
        img.paste(layer, (x0, 60), tm)
    a = np.asarray(img, float) / 255
    a = a * (0.85 + 0.2 * norm01(fbm(H, W, 6, 191))[..., None])
    save_print('print_books', Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)), (1.0, 1.0), smooth=0.25)


def painting():
    W, H = 1200, 800
    img = landscape(W, H, 191, 'lake').filter(ImageFilter.ModeFilter(9)).filter(ImageFilter.GaussianBlur(1.5))
    a = np.asarray(img, float) / 255
    # warm varnish, brush strokes, canvas weave, age
    a = a * np.array([1.0, 0.92, 0.75])[None, None, :]
    strokes = noise(H, W, 120, 30, 192) * 0.6 + noise(H, W, 60, 200, 193) * 0.4
    weave = (np.sin(np.arange(W)[None, :] * 1.3) * np.sin(np.arange(H)[:, None] * 1.3)) * 0.5 + 0.5
    a = a * (0.9 + 0.14 * strokes[..., None]) * (0.96 + 0.05 * weave[..., None])
    y, x = np.mgrid[0:H, 0:W]
    vig = 1 - 0.35 * (((x - W / 2) / (W / 2)) ** 2 + ((y - H / 2) / (H / 2)) ** 2)
    a = a * vig[..., None] * 0.85
    save_print('print_painting', Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)), (0.84, 0.56), smooth=0.45)


def wrap(d, text, f, width):
    """Lines of `text` no wider than `width` px in font `f`."""
    out, line = [], ''
    for w in text.split():
        t = (line + ' ' + w).strip()
        if d.textlength(t, font=f) <= width: line = t
        else: out.append(line); line = w
    if line: out.append(line)
    return out


def scrawl(d, pts, rng_, width=3, jitter=2.0, passes=2, fill=255):
    """A hand-drawn stroke through `pts`: drawn twice, each a little off the line."""
    for _ in range(passes):
        q = [(x + rng_.normal(0, jitter), y + rng_.normal(0, jitter)) for x, y in pts]
        d.line(q, fill=fill, width=width, joint='curve')


def ellipse_pts(cx, cy, rx, ry, a0=0.0, a1=2 * math.pi, n=48):
    return [(cx + rx * math.cos(a0 + (a1 - a0) * i / n), cy + ry * math.sin(a0 + (a1 - a0) * i / n)) for i in range(n + 1)]


def book_page47():
    """Page 47 of Ren's 'Theory of Digitization' (the cream book on his shelf): sampling and
    what a record keeps; over the margin and the text, his rough ballpoint sketch of the
    headset, a line underlined. Square: it is the picture the item viewer shows."""
    W = 1024
    img = paper(W, W, (240, 232, 210), yellow=0.45, seed=471, grain=8)
    a = np.asarray(img, float) / 255
    y, x = np.mgrid[0:W, 0:W]
    a *= (1 - 0.32 * np.exp(-x / 60.0))[..., None]                       # the gutter, by the spine
    a *= (1 - 0.06 * ((y - W / 2) / (W / 2)) ** 2)[..., None]
    img = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8))
    ink = Image.new('L', (W, W), 0); d = ImageDraw.Draw(ink)
    head = font('georgia.ttf', 22)
    d.text((110, 64), 'THEORY OF DIGITIZATION', font=head, fill=255)
    d.text((W - 110, 64), '47', font=font('georgia.ttf', 26), fill=255, anchor='ra')
    d.line([(110, 100), (W - 110, 100)], fill=200, width=2)
    d.text((110, 128), '3.4   Sampling the Continuous Signal', font=font('georgiab.ttf', 30), fill=255)
    body = font('georgia.ttf', 24)
    paras = [
        'A signal measured at the scalp is continuous: it rises and falls without pause. To store it we '
        'must sample it -- measure it at regular instants -- and quantize each measurement to one of a '
        'finite set of levels. If the sampling rate exceeds twice the highest frequency present, the '
        'original can in principle be recovered exactly (the Nyquist criterion). Below that rate, '
        'components fold back as aliases, and the record no longer describes its source.',
        'Every digitization is therefore a choice of what to keep. A record of sixteen channels at 256 '
        'samples per second is a faithful copy of some things and silent about others. Whether such a '
        'record could ever stand in for the thing it measured is a question this chapter leaves open.',
    ]
    yy = 186
    marks = []
    for para in paras:
        for i, line in enumerate(wrap(d, para, body, W - 220)):
            d.text((110 + (34 if i == 0 else 0), yy), line, font=body, fill=255)
            if 'stand in for' in line or 'the thing it measured' in line: marks.append((yy, line))
            yy += 34
        yy += 16
    # Fig. 3.7: a sampled wave
    fy = yy + 40
    d.line([(150, fy + 80), (470, fy + 80)], fill=180, width=2)
    wave = [(150 + i * 2, fy + 80 - 60 * math.sin(i * 2 * math.pi / 120)) for i in range(160)]
    d.line(wave, fill=210, width=2)
    for i in range(0, len(wave), 15):
        d.ellipse([wave[i][0] - 5, wave[i][1] - 5, wave[i][0] + 5, wave[i][1] + 5], fill=255)
        d.line([(wave[i][0], fy + 80), wave[i]], fill=150, width=1)
    d.text((150, fy + 170), 'Fig. 3.7  A wave and its samples.', font=font('georgiai.ttf', 21), fill=230)
    img = ink_blend(img, ink.filter(ImageFilter.GaussianBlur(0.5)), (40, 34, 30), 0.92)

    # Ren's ballpoint: the underline, and the headset sketched rough over the lower right
    pen = Image.new('L', (W, W), 0); p = ImageDraw.Draw(pen)
    r = np.random.default_rng(47)
    for (ly, line) in marks:
        x1 = 110 + d.textlength(line, font=body)
        scrawl(p, [(110, ly + 30), ((110 + x1) / 2, ly + 33), (x1, ly + 29)], r, 3, 1.2)
    cx, cy = 745, 760
    R = 140
    scrawl(p, ellipse_pts(cx, cy, R, R * 0.9, math.pi, 2 * math.pi), r, 4, 2.5)            # the dome
    scrawl(p, [(cx - R - 6, cy), (cx - R + 20, cy + 24), (cx + R - 20, cy + 24), (cx + R + 6, cy)], r, 4, 2.5)   # the rim
    scrawl(p, [(cx - R + 22, cy + 22), (cx - R + 30, cy + 62), (cx + R - 30, cy + 62), (cx + R - 22, cy + 22)], r, 3, 2.0)  # the visor
    for k in range(5):
        p.line([(cx - 90 + k * 45, cy + 28), (cx - 100 + k * 45, cy + 58)], fill=255, width=2)   # its hatching
    for k in range(7):
        ang = math.pi + math.pi * (k + 0.5) / 7
        ex, ey = cx + (R - 4) * math.cos(ang), cy + (R - 4) * 0.9 * math.sin(ang)
        scrawl(p, ellipse_pts(ex, ey, 10, 8, n=14), r, 3, 1.0, 1)                          # electrodes
    scrawl(p, ellipse_pts(cx - 10, cy - 70, 42, 20, n=20), r, 3, 1.5, 1)                    # a board on top
    scrawl(p, [(cx + R - 10, cy - 50), (cx + R + 40, cy - 40), (cx + R + 60, cy + 30), (cx + R + 50, cy + 110)], r, 4, 2.0)  # the cable
    hand = font('Inkfree.ttf', 34)
    p.text((cx + 70, cy + 92), '14 ch?', font=hand, fill=255)
    p.text((cx - 300, cy + 120), 'like this', font=hand, fill=255)
    scrawl(p, [(cx - 170, cy + 130), (cx - 150, cy + 80), (cx - R + 10, cy + 30)], r, 3, 1.5)
    scrawl(p, [(cx - R - 6, cy + 52), (cx - R + 10, cy + 30), (cx - R + 2, cy + 58)], r, 3, 1.0, 1)
    pen = pen.filter(ImageFilter.GaussianBlur(0.7))
    img = ink_blend(img, pen, (28, 40, 125), 0.9)
    save_print('print_book_p47', img, (0.16, 0.16), smooth=0.1)


def headset_drawing():
    """The detailed drawing of the headset Ren pinned over his desk (where the missing poster
    was): front and side views in careful ink on graph paper, every part labelled, a title
    block. Square sheet."""
    W = 1200
    img = paper(W, W, (236, 236, 226), yellow=0.3, seed=921, grain=8)
    g = ImageDraw.Draw(img)
    for k in range(0, W, 30):
        c = (196, 210, 222) if k % 150 else (172, 192, 210)
        g.line([(k, 0), (k, W)], fill=c, width=1); g.line([(0, k), (W, k)], fill=c, width=1)
    ink = Image.new('L', (W, W), 0); d = ImageDraw.Draw(ink)
    r = np.random.default_rng(92)
    lab = font('arialn.ttf', 24)
    hand = font('Inkfree.ttf', 30)
    def label(x, y, tx, ty, text, anchor='la'):
        d.line([(x, y), (tx, ty)], fill=255, width=2)
        d.ellipse([x - 4, y - 4, x + 4, y + 4], fill=255)
        d.text((tx + (6 if anchor == 'la' else -6), ty - 14), text, font=lab, fill=255, anchor=anchor)
    # FRONT VIEW
    fx, fy = 360, 520
    d.text((fx, 150), 'FRONT', font=font('arialbd.ttf', 28), fill=255, anchor='ma')
    scrawl(d, ellipse_pts(fx, fy, 230, 230, math.pi, 2 * math.pi, 64), r, 3, 0.4, 1)
    d.line([(fx - 236, fy), (fx + 236, fy)], fill=255, width=3)
    d.rectangle([fx - 236, fy, fx + 236, fy + 30], outline=255, width=3)                 # the rim
    d.rectangle([fx - 200, fy + 30, fx + 200, fy + 92], outline=255, width=3)            # the visor
    for k in range(0, 400, 14): d.line([(fx - 200 + k, fy + 92), (fx - 186 + k, fy + 30)], fill=120, width=1)
    for k in range(7):
        ang = math.pi + math.pi * (k + 0.5) / 7
        ex, ey = fx + 222 * math.cos(ang), fy + 222 * math.sin(ang) * 0.98
        d.ellipse([ex - 12, ey - 12, ex + 12, ey + 12], outline=255, width=3)
        d.text((ex, ey - 34), f'E{k + 1}', font=font('arialn.ttf', 20), fill=255, anchor='ma')
    d.rectangle([fx - 70, fy - 200, fx + 70, fy - 140], outline=255, width=3)            # amp board on top
    for k in range(5): d.rectangle([fx - 56 + k * 24, fy - 186, fx - 44 + k * 24, fy - 154], outline=255, width=2)
    # dimension
    d.line([(fx - 236, fy + 150), (fx + 236, fy + 150)], fill=255, width=2)
    for xx in (fx - 236, fx + 236): d.line([(xx, fy + 136), (xx, fy + 164)], fill=255, width=2)
    d.text((fx, fy + 160), '21 cm', font=lab, fill=255, anchor='ma')
    # SIDE VIEW
    sx, sy = 880, 520
    d.text((sx, 150), 'SIDE', font=font('arialbd.ttf', 28), fill=255, anchor='ma')
    scrawl(d, ellipse_pts(sx, sy, 200, 220, math.pi, 2 * math.pi, 64), r, 3, 0.4, 1)
    d.rectangle([sx - 206, sy, sx + 206, sy + 30], outline=255, width=3)
    d.polygon([(sx - 206, sy + 30), (sx - 120, sy + 30), (sx - 150, sy + 92), (sx - 206, sy + 92)], outline=255, width=3)   # visor, side
    d.rectangle([sx + 160, sy - 120, sx + 210, sy - 60], outline=255, width=3)          # connector at the back
    d.line([(sx + 210, sy - 90), (sx + 260, sy - 70), (sx + 270, sy + 60), (sx + 250, sy + 260)], fill=255, width=4)   # ribbon cable
    d.line([(sx + 222, sy - 84), (sx + 272, sy - 64), (sx + 282, sy + 60), (sx + 262, sy + 260)], fill=255, width=2)
    # callouts
    label(fx - 150, fy - 170, 150, 230, 'Ag/AgCl electrodes x14', 'ra' if False else 'la')
    label(fx, fy - 170, fx + 120, 250, 'amp board (x3)')
    label(fx + 150, fy + 62, fx + 300, fy + 250, 'smoked visor - LEDs behind')
    label(sx + 185, sy - 90, sx + 60, 250, 'DB-25 to PC (serial)')
    label(sx + 262, sy + 200, sx + 120, sy + 330, 'ribbon, 16 cond.')
    # title block
    tb = (720, 940, 1140, 1140)
    d.rectangle(tb, outline=255, width=3)
    d.line([(720, 1000), (1140, 1000)], fill=255, width=2)
    d.line([(940, 1000), (940, 1140)], fill=255, width=2)
    d.text((732, 952), 'DOORWAY - headset, rev C', font=font('arialbd.ttf', 28), fill=255)
    d.text((732, 1012), 'DRAWN  R. SATO', font=lab, fill=255)
    d.text((732, 1048), 'DATE  6 / 92', font=lab, fill=255)
    d.text((952, 1012), 'SCALE  1:2', font=lab, fill=255)
    d.text((952, 1048), 'SHEET  1 of 1', font=lab, fill=255)
    d.text((732, 1090), 'all channels to the scalp', font=font('arialn.ttf', 22), fill=255)
    # in his hand, lower left, big and in red ballpoint: how to run it -- step 1 is the next clue
    # (switch his PC on; user: the instruction larger and clearer -- it was 30 px in the blue ink)
    note = Image.new('L', (W, W), 0); n = ImageDraw.Draw(note)
    big = font('Inkfree.ttf', 60)
    n.text((62, 768), 'to run it:', font=font('Inkfree.ttf', 54), fill=255, stroke_width=1, stroke_fill=255)
    n.text((62, 850), '1 - switch the PC on', font=big, fill=255, stroke_width=2, stroke_fill=255)
    n.text((62, 945), '2 - headset on, snug', font=big, fill=255, stroke_width=1, stroke_fill=255)   # (user: no "type DOORWAY")
    scrawl(n, [(56, 934), (330, 940), (612, 930)], r, 5, 1.0)          # step 1, underlined
    n.text((62, 1035), '(check E3 / E5 contact)', font=font('Inkfree.ttf', 34), fill=255)
    ink = ink.filter(ImageFilter.GaussianBlur(0.6))
    img = ink_blend(img, ink, (22, 30, 70), 0.93)
    img = ink_blend(img, note.filter(ImageFilter.GaussianBlur(0.6)), (150, 26, 32), 0.96)
    save_print('print_headset_drawing', img, (0.25, 0.25), smooth=0.12)


def screen_standby():
    """Ren's CRT before his PC is switched on: the tube lit, no signal -- an even, dim phosphor
    glow, scanlines, darker corners (the material's emission tints it green-cyan)."""
    W, H = 512, 384
    y, x = np.mgrid[0:H, 0:W]
    v = 0.2 * (1 - 0.5 * (((x - W / 2) / (W / 2)) ** 2 + ((y - H / 2) / (H / 2)) ** 2))   # 0.1 read as off once linear
    v = v * np.where(y % 3 == 0, 0.7, 1.0) + 0.012 * np.random.default_rng(5).random((H, W))
    a = np.clip(np.stack([v, v, v], -1) * 255, 0, 255).astype(np.uint8)
    save_print('print_screen_standby', Image.fromarray(a), (0.28, 0.21), smooth=0.9)


def main():
    missing_flyer()
    calendar_page('print_cal_jul92', 1992, 7, circles=(14,), kind='lake', seed=21)
    calendar_page('print_cal_mar91', 1991, 3, circles=(3,), star=3, kind='lighthouse', seed=22)
    calendar_page('print_cal_kitchen', 1992, 7, notes=[(3, 'Chi - swim'), (9, 'Ren dentist'), (14, 'Chi swim 5pm'),
                                                        (18, 'Grandma'), (21, 'MOVERS 8am')], circles=(21,), kind='lake', seed=23)
    sticky_note(); book_page47(); headset_drawing(); screen_standby(); poster_rocket(); poster_circuit(); poster_planets(); graph_schematic(); newspaper(); labels()
    boot_screen(); keyboard_top(); clock_face(); rug(); runner(); scorch(); water_stain(); pcb(); science_fair()
    kid_drawing(); fridge_note(); photo_back(); book_spines()
    write_manifest()


def fuse_plate():
    """The plate on the fuse box's door in the hall (instructions P8): big, plain, readable by torchlight."""
    W, H = 640, 240
    img = paper(W, H, (226, 216, 186), yellow=0.25, seed=88, grain=6)
    g = ImageDraw.Draw(img)
    g.rectangle((10, 10, W - 11, H - 11), outline=(44, 38, 32), width=8)
    g.text((W / 2, H / 2 - 4), 'FUSES', font=font('arialbd.ttf', 138), fill=(38, 32, 28), anchor='mm')
    for x, y in ((26, 26), (W - 26, 26), (26, H - 26), (W - 26, H - 26)):
        g.ellipse((x - 7, y - 7, x + 7, y + 7), fill=(92, 84, 72))
    save_print('print_fuse_plate', img, (0.2, 0.075), smooth=0.1)


def ren_placard():
    """The name on Ren's door (instructions P13): a bit of pine he cut himself, his name burned in."""
    W, H = 640, 256
    img = paper(W, H, (196, 150, 96), yellow=0.1, seed=14, grain=10)
    g = ImageDraw.Draw(img)
    r = np.random.default_rng(14)
    for y in range(0, H, 5):   # the grain
        g.line([(0, y + r.integers(-1, 2)), (W, y + r.integers(-1, 2))], fill=tuple(int(c) for c in (178 + r.integers(-10, 8), 132 + r.integers(-8, 8), 82 + r.integers(-8, 6))), width=1)
    g.rectangle((6, 6, W - 7, H - 7), outline=(120, 80, 44), width=6)
    g.text((W / 2 + 3, H / 2 + 3), 'Ren', font=font('Inkfree.ttf', 170), fill=(92, 58, 30), anchor='mm', stroke_width=4, stroke_fill=(92, 58, 30))
    g.text((W / 2, H / 2), 'Ren', font=font('Inkfree.ttf', 170), fill=(44, 24, 12), anchor='mm', stroke_width=3, stroke_fill=(44, 24, 12))
    for x in (30, W - 30):
        g.ellipse((x - 9, H / 2 - 9, x + 9, H / 2 + 9), fill=(70, 60, 50))
    save_print('print_ren_placard', img, (0.24, 0.095), smooth=0.1)


if __name__ == '__main__':
    if len(sys.argv) > 1:   # only these prints (e.g. sticky_note book_page47): the manifest merges
        for name in sys.argv[1:]: globals()[name]()
        write_manifest()
    else:
        main()
