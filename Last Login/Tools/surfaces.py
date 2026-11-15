"""Tiling surface textures for the Sato house (1992 decor, abandoned since).

Physical tile size (metres) goes into the manifest so Unity can set the tiling:
meshes carry UVs measured in metres.
"""
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from texlib import *

S = 1024
yy, xx = np.mgrid[0:S, 0:S] / S           # yy: 0 top .. 1 bottom (image space)
V = 1 - yy                                  # v up


# ------------------------------------------------------------------ exterior
def siding():
    """Lap clapboard, 100 mm exposure, muted blue-grey paint, weathered."""
    rows = 12                                           # 1.2 m tile
    r = np.floor(V * rows).astype(int)
    t = V * rows - r                                    # 0 bottom of board .. 1 top
    h = 1.0 - 0.55 * t                                  # thick butt at the bottom
    h = h * sstep(0.0, 0.05, t)                         # shadow line under the lap
    # butt joints: one or none per row
    R = rng(11)
    joint = np.ones((S, S))
    jx = R.random(rows)
    has = R.random(rows) < 0.55
    for i in range(rows):
        if not has[i]:
            continue
        d = np.abs(xx - jx[i])
        d = np.minimum(d, 1 - d)
        joint[r == i] = np.minimum(joint[r == i], sstep(0.0, 0.0025, d[r == i]))
    h *= 0.6 + 0.4 * joint
    g = grain(S, S, 3, 'u', stretch=60, freq=4, figure=0.3)
    h += g * 0.04
    base = col([0.47, 0.54, 0.59])
    tone = (R.random(rows)[np.clip(r, 0, rows - 1)] - 0.5) * 0.05
    c = base * (1 + tone[..., None])
    c = c * (0.93 + 0.1 * g[..., None])
    weather = fbm(S, S, 5, 21)
    streak = noise(S, S, 3, 90, 22) * 0.6 + noise(S, S, 5, 160, 23) * 0.4
    c = c * (1 - 0.06 * sstep(0.62, 0.9, streak)[..., None])
    c = c * (0.85 + 0.25 * weather[..., None])
    peel = sstep(0.75, 0.77, fbm(S, S, 14, 24, oct=4)) * (t > 0.08)
    wood = col([0.46, 0.43, 0.38]) * (0.8 + 0.3 * g[..., None])
    c = mix(c, wood, peel * 0.85)
    h -= peel * 0.03
    ao = 0.55 + 0.45 * sstep(0.0, 0.2, t)
    c *= ao[..., None] * joint[..., None] ** 0.5
    save('ext_siding', c, 0.12 + 0.05 * weather, h * 3.0, 5.0, tile=(1.2, 1.2))


def shingles():
    """Three-tab asphalt, 143 mm exposure, charcoal with granule speckle."""
    rows = 7
    r = np.floor(V * rows).astype(int)
    t = V * rows - r
    off = (r % 2) * (1 / 6)
    u = (xx + off) % 1.0
    tab = np.floor(u * 3).astype(int)
    tu = u * 3 - tab
    R = rng(31)
    tabtone = R.normal(0, 0.06, (rows, 3))[np.clip(r, 0, rows - 1), np.clip(tab, 0, 2)]
    slot = sstep(0.0, 0.006, np.minimum(tu, 1 - tu) / 3) * 1.0
    slot = np.where(t < 0.62, slot, 1.0)                     # keyways only on the exposed tab
    h = (1 - 0.4 * t) * sstep(0.0, 0.07, t) * (0.2 + 0.8 * slot)
    gran = RNG.random((S, S))
    gran = ndimage.uniform_filter(gran, 2, mode='wrap')
    c = col([0.22, 0.225, 0.235]) * (1 + tabtone[..., None])
    c = c * (0.75 + 0.5 * gran[..., None])
    speck = (RNG.random((S, S)) > 0.985)[..., None]
    c = np.where(speck, c * 1.8 + col([0.03, 0.02, 0.0]), c)
    algae = sstep(0.55, 0.8, noise(S, S, 4, 60, 33)) * sstep(0.45, 0.7, fbm(S, S, 3, 34))
    c = mix(c, col([0.10, 0.11, 0.09]), algae * 0.6)
    moss = sstep(0.72, 0.8, fbm(S, S, 6, 35)) * (t > 0.3)
    c = mix(c, col([0.16, 0.20, 0.09]), moss * 0.5)
    c *= (0.5 + 0.5 * sstep(0.0, 0.25, t))[..., None]
    c *= (0.35 + 0.65 * slot)[..., None]
    save('ext_shingles', c, 0.08 + 0.1 * gran, h * 2 + gran * 0.15, 6.0, tile=(1.0, 1.0))


def paint_wood(name, base, dirt=0.25, chips=0.0, smooth=0.35, seed=41, tile=1.0, brush=True):
    g = grain(S, S, seed, 'u', stretch=40, freq=5, figure=0.2)
    c = col(base) * (0.985 + 0.02 * g[..., None])
    if brush:
        b = noise(S, S, 160, 10, seed + 1)
        c *= (0.99 + 0.015 * b[..., None])
    grime = fbm(S, S, 4, seed + 2)
    c *= (1 - dirt * sstep(0.45, 0.9, grime))[..., None]
    h = g * 0.2
    if chips > 0:
        ch = sstep(0.80, 0.815, fbm(S, S, 28, seed + 3, oct=3)) * chips
        c = mix(c, col([0.62, 0.60, 0.55]) * (0.85 + 0.2 * g[..., None]), ch * 0.8)
        h -= ch * 0.5
    save(name, c, smooth - 0.1 * grime, h * 0.3, 1.0, tile=(tile, tile))


def porch_boards():
    n = 12
    c_ = np.floor(xx * n).astype(int)
    tu = xx * n - c_
    R = rng(51)
    gap = sstep(0.0, 0.03, np.minimum(tu, 1 - tu))
    # end joints
    jv = R.random(n)[np.clip(c_, 0, n - 1)]
    d = np.abs(V - jv); d = np.minimum(d, 1 - d)
    joint = sstep(0.0, 0.004, d)
    g = grain(S, S, 52, 'v', stretch=50, freq=4, figure=0.4)
    paint = col([0.44, 0.46, 0.47]) * (1 + R.normal(0, 0.04, n)[np.clip(c_, 0, n - 1)][..., None])
    wear = sstep(0.55, 0.8, fbm(S, S, 5, 53)) * sstep(0.1, 0.5, np.minimum(tu, 1 - tu) * 2)
    wood = col([0.40, 0.34, 0.27]) * (0.7 + 0.5 * g[..., None])
    c = mix(paint * (0.9 + 0.12 * g[..., None]), wood, wear * 0.8)
    c *= (0.85 + 0.2 * fbm(S, S, 3, 54))[..., None]
    c *= (gap * joint)[..., None] * 0.9 + 0.1
    h = gap * joint + g * 0.05
    save('ext_porch', c, 0.15 + 0.1 * (1 - wear), h, 4.0, tile=(1.08, 1.08))


def brick():
    W, H = 1024, 683                                    # 0.9 x 0.6 m
    y, x = np.mgrid[0:H, 0:W]
    u = x / W * 0.9; v = (H - y) / H * 0.6
    course = np.floor(v / 0.075).astype(int)
    cv = v - course * 0.075
    off = (course % 2) * 0.1125
    bu = (u + off) % 0.9
    bi = np.floor(bu / 0.225).astype(int)
    cu = bu - bi * 0.225
    mort = (cv < 0.010) | (cu < 0.010)
    R = rng(61)
    tint = R.normal(0, 1, (20, 8, 3))
    t = tint[np.clip(course, 0, 7), np.clip(bi, 0, 3)]
    base = np.array([0.46, 0.20, 0.14])
    c = base + t * np.array([0.05, 0.025, 0.02])
    burnt = (R.random((8, 8)) < 0.15)[np.clip(course, 0, 7), np.clip(bi, 0, 3)]
    c = np.where(burnt[..., None], c * 0.55, c)
    nn = fbm(H, W, 8, 62, oct=5)
    c = c * (0.8 + 0.35 * nn[..., None])
    mc = np.array([0.55, 0.53, 0.49]) * (0.85 + 0.2 * fbm(H, W, 20, 63)[..., None])
    c = np.where(mort[..., None], mc, c)
    soot = sstep(0.6, 0.95, noise(H, W, 3, 30, 64))
    c *= (1 - 0.12 * soot)[..., None]
    hgt = np.where(mort, 0.0, 1.0) + nn * 0.2
    hgt = ndimage.gaussian_filter(hgt, 1.2, mode='wrap')
    save('ext_brick', c, 0.1, hgt, 4.0, tile=(0.9, 0.6))


def concrete(name='ext_concrete', base=(0.50, 0.49, 0.47), tile=2.0, joints=None, seed=71, smooth=0.12, stain=0.3):
    n = fbm(S, S, 4, seed, oct=6)
    fine = RNG.random((S, S)); fine = ndimage.uniform_filter(fine, 2, mode='wrap')
    c = col(base) * (0.82 + 0.3 * n[..., None]) * (0.94 + 0.12 * fine[..., None])
    st = sstep(0.55, 0.85, fbm(S, S, 3, seed + 1))
    c *= (1 - stain * st)[..., None]
    pits = (RNG.random((S, S)) > 0.997)
    pits = ndimage.binary_dilation(pits, iterations=1)
    c = np.where(pits[..., None], c * 0.6, c)
    h = n * 0.5 + fine * 0.2 - pits * 0.6
    if joints:
        k = joints
        ju = np.abs(((xx * k) % 1) - 0.5); jv = np.abs(((yy * k) % 1) - 0.5)
        j = np.minimum(sstep(0.495, 0.5, ju), 1) + sstep(0.495, 0.5, jv)
        j = np.clip(j, 0, 1)
        c *= (1 - 0.6 * j)[..., None]
        h -= j
        broom = noise(S, S, 400, 3, seed + 5)
        c *= (0.97 + 0.06 * broom[..., None])
    save(name, c, smooth, h, 2.0, tile=(tile, tile))


def grass():
    n = fbm(S, S, 6, 81, oct=6)
    blades = RNG.random((S, S))
    blades = ndimage.uniform_filter(blades, (3, 1), mode='wrap') * 0.5 + ndimage.uniform_filter(RNG.random((S, S)), (1, 3), mode='wrap') * 0.5
    dry = sstep(0.6, 0.85, fbm(S, S, 3, 82)) * 0.6
    g1 = col([0.13, 0.20, 0.07]); g2 = col([0.22, 0.30, 0.10]); d = col([0.35, 0.32, 0.18])
    c = mix(g1, g2, blades)
    c = mix(c, d, dry * 0.6)
    c *= (0.85 + 0.25 * n[..., None])
    save('ext_grass', c, 0.08 + 0.1 * blades, blades + n, 3.0, tile=(3.0, 3.0))


def asphalt():
    n = fbm(S, S, 5, 91, oct=6)
    agg = RNG.random((S, S)); agg = ndimage.uniform_filter(agg, 2, mode='wrap')
    c = col([0.11, 0.11, 0.115]) * (0.75 + 0.5 * agg[..., None]) * (0.85 + 0.3 * n[..., None])
    spk = (RNG.random((S, S)) > 0.99)[..., None]
    c = np.where(spk, c + 0.12, c)
    img = Image.new('L', (S, S), 0); d = ImageDraw.Draw(img)
    R = rng(92)
    for _ in range(14):
        x, y = R.random() * S, R.random() * S
        a = R.random() * 6.28
        for k in range(40):
            a += R.normal(0, 0.5)
            nx, ny = x + math.cos(a) * 9, y + math.sin(a) * 9
            d.line([(x % S, y % S), (nx % S, ny % S)], fill=255, width=2) if abs(nx % S - x % S) < 20 and abs(ny % S - y % S) < 20 else None
            x, y = nx, ny
    cr = np.asarray(img) / 255.0
    c *= (1 - 0.7 * cr)[..., None]
    save('ext_asphalt', c, 0.1 + 0.25 * sstep(0.6, 0.8, n), agg - cr, 3.0, tile=(3.0, 3.0))


# ------------------------------------------------------------------ interior floors
def oak_floor(name='int_oak', base=(0.56, 0.37, 0.20), seed=101, dust=0.25, tile=1.2):
    n = 21                                              # 57 mm strips across 1.2 m
    r = np.floor(V * n).astype(int)
    tv = V * n - r
    R = rng(seed)
    # random board lengths along u per row, tileable: cut points
    cuts = [np.sort(R.random(R.integers(1, 3))) for _ in range(n)]
    bid = np.zeros((S, S), int); joint = np.ones((S, S))
    for i in range(n):
        m = r == i
        cs = cuts[i]
        idx = np.searchsorted(cs, xx[m]) % len(cs)
        bid[m] = i * 10 + idx
        d = np.min(np.abs(xx[m][:, None] - cs[None, :]), axis=1)
        d = np.minimum(d, 1 - np.max(np.abs(xx[m][:, None] - cs[None, :]), axis=1))
        joint[m] = sstep(0.0, 0.0018, d)
    tone = R.normal(0, 1, 1000)[bid % 1000]
    g = grain(S, S, seed + 1, 'u', stretch=70, freq=5, figure=0.7)
    fig = noise(S, S, 60, 3, seed + 2)
    c = col(base) * (1 + 0.09 * tone[..., None])
    c = c * (0.78 + 0.35 * g[..., None]) * (0.95 + 0.08 * fig[..., None])
    seam = sstep(0.0, 0.06, tv) * sstep(0.0, 0.06, 1 - tv) * joint
    c *= (0.45 + 0.55 * seam)[..., None]
    # 7 years of dust and a dulled finish
    dl = fbm(S, S, 3, seed + 3)
    c = mix(c, col([0.52, 0.49, 0.44]), dust * (0.6 + 0.4 * dl))
    scratch = noise(S, S, 2, 500, seed + 4) > 0.93
    c = np.where(scratch[..., None], c * 1.08, c)
    sm = 0.42 - 0.25 * dust * dl + 0.0 * g
    save(name, c, sm, seam * 1.0 + g * 0.08, 5.0, tile=(tile, tile))


def carpet(name, base, seed, tile=1.0, mottle=0.12):
    fib = RNG.random((S, S)); fib = ndimage.gaussian_filter(fib, 0.7, mode='wrap')
    m = fbm(S, S, 4, seed)
    c = col(base) * (0.82 + 0.35 * norm01(fib)[..., None]) * (1 - mottle + 2 * mottle * m[..., None])
    track = sstep(0.6, 0.85, fbm(S, S, 2, seed + 1))
    c = mix(c, c * 0.8 + col([0.05, 0.04, 0.03]), track * 0.4)
    save(name, c, 0.03, fib * 1.5 + m * 0.3, 3.0, tile=(tile, tile))


def linoleum():
    """Faux-tile vinyl sheet, 300 mm squares, beige, early 90s."""
    k = 2
    u = (xx * k) % 1; v = (yy * k) % 1
    grout = np.minimum(sstep(0.0, 0.01, np.minimum(u, 1 - u)), sstep(0.0, 0.01, np.minimum(v, 1 - v)))
    cell = (np.floor(xx * k) + np.floor(yy * k)) % 2
    base = mix(col([0.80, 0.74, 0.62]), col([0.76, 0.69, 0.56]), cell)
    spk = RNG.random((S, S)); spk = ndimage.uniform_filter(spk, 3, mode='wrap')
    c = base * (0.9 + 0.2 * spk[..., None])
    marble = sstep(0.5, 0.7, noise(S, S, 8, 8, 111) + 0.2 * noise(S, S, 30, 30, 112))
    c = mix(c, col([0.66, 0.58, 0.45]), marble * 0.25)
    c *= (0.7 + 0.3 * grout)[..., None]
    grime = fbm(S, S, 3, 113)
    c *= (1 - 0.12 * grime)[..., None]
    save('int_lino', c, 0.45 - 0.2 * grime, grout, 2.0, tile=(0.6, 0.6))


def hex_tile():
    W = 1024; n = 12
    w = W / n; r = w / math.sqrt(3); m = 7
    H = int(round(m * 3 * r))
    y, x = np.mgrid[0:H, 0:W].astype(float)
    # axial hex distance: centers on rows every 1.5r, odd rows offset w/2
    best = np.full((H, W), 1e9); idx = np.zeros((H, W), int)
    k = 0
    for row in range(-1, 2 * m + 1):
        cy = row * 1.5 * r
        for colm in range(-1, n + 1):
            cx = colm * w + (row % 2) * w / 2
            dx = np.abs(x - cx); dy = np.abs(y - cy)
            # pointy-top hex metric: equals the apothem on every edge
            d = np.maximum(dx, 0.5 * dx + (math.sqrt(3) / 2) * dy)
            upd = d < best
            best = np.where(upd, d, best); idx = np.where(upd, k, idx); k += 1
    a = w / 2
    edge = sstep(a * 0.84, a * 0.95, best)
    R = rng(121)
    tone = R.normal(0, 0.02, k + 5)[idx]
    c = col([0.90, 0.90, 0.87]) * (1 + tone[..., None])
    grout = col([0.52, 0.50, 0.46]) * (0.85 + 0.3 * fbm(H, W, 10, 122)[..., None])
    c = mix(c, grout, edge)
    save('int_hextile', c, 0.75 - 0.6 * edge, 1 - edge, 3.0, tile=(n * 0.03, n * 0.03 * H / W))


def wall_tile(name, base, seed, tile=0.44, k=4, smooth=0.8):
    u = (xx * k) % 1; v = (yy * k) % 1
    e = np.minimum(np.minimum(u, 1 - u), np.minimum(v, 1 - v))
    grout = 1 - sstep(0.008, 0.02, e)
    bevel = sstep(0.008, 0.06, e)
    R = rng(seed)
    cid = (np.floor(xx * k) * 7 + np.floor(yy * k)).astype(int)
    tone = R.normal(0, 0.025, 64)[cid % 64]
    c = col(base) * (1 + tone[..., None]) * (0.96 + 0.04 * bevel[..., None])
    craze = noise(S, S, 60, 60, seed + 1)
    c *= (1 - 0.03 * sstep(0.7, 0.72, craze))[..., None]
    gc = col([0.62, 0.60, 0.55]) * (0.8 + 0.3 * fbm(S, S, 8, seed + 2)[..., None])
    c = mix(c, gc, grout)
    save(name, c, smooth * (1 - grout) + 0.1, bevel, 4.0, tile=(tile, tile))


# ------------------------------------------------------------------ walls
def age_paper(c, seed, amount=1.0):
    y = fbm(S, S, 3, seed)
    c = mix(c, c * col([1.0, 0.93, 0.78]), 0.35 * amount * y)
    st = sstep(0.72, 0.9, fbm(S, S, 2, seed + 1))
    c = mix(c, col([0.55, 0.45, 0.30]), st * 0.25 * amount)
    seam = sstep(0.0, 0.003, np.minimum(xx, 1 - xx))
    c *= (0.9 + 0.1 * seam)[..., None]
    return c


def wallpaper_hall():
    """Cream ground, fine sage double stripes, small rosebuds between."""
    base = col([0.86, 0.82, 0.70])
    img = Image.new('RGB', (S, S), (0, 0, 0)); d = ImageDraw.Draw(img)
    cols_ = 8
    for i in range(cols_):
        x0 = (i + 0.5) * S / cols_
        for dx in (-9, 9):
            d.line([(x0 + dx, 0), (x0 + dx, S)], fill=(255, 0, 0), width=3)
    for i in range(cols_):
        for j in range(6):
            cx = i * S / cols_ + (j % 2) * 0 + S / cols_ * 0.0
            cy = (j + 0.5) * S / 6
            cx = i * S / cols_
            for ox in (0, S):
                d.ellipse([cx - 11 + ox - S, cy - 11, cx + 11 + ox - S, cy + 11], fill=(0, 255, 0))
                d.ellipse([cx - 11 + ox, cy - 11, cx + 11 + ox, cy + 11], fill=(0, 255, 0))
                for a in (-1, 1):
                    d.ellipse([cx + a * 14 - 7 + ox, cy + 8, cx + a * 14 + 7 + ox, cy + 18], fill=(0, 0, 255))
    m = np.asarray(img.filter(ImageFilter.GaussianBlur(0.8))) / 255.0
    c = base
    c = mix(c, col([0.55, 0.62, 0.50]), m[..., 0] * 0.8)
    c = mix(c, col([0.70, 0.40, 0.40]), m[..., 1] * 0.8)
    c = mix(c, col([0.45, 0.55, 0.40]), m[..., 2] * 0.8)
    c = c * (0.96 + 0.06 * fbm(S, S, 30, 131)[..., None])
    c = age_paper(c, 132)
    save('int_paper_hall', c, 0.12, m.sum(-1) * 0.2 + fbm(S, S, 40, 133) * 0.3, 1.0, tile=(0.53, 0.53))


def star_shape(cx, cy, R, r, rot=0):
    pts = []
    for k in range(10):
        a = rot + k * math.pi / 5 - math.pi / 2
        rad = R if k % 2 == 0 else r
        pts.append((cx + math.cos(a) * rad, cy + math.sin(a) * rad))
    return pts


def wallpaper_stars():
    """Chiro's room: lilac with cream stars and dots."""
    base = col([0.70, 0.64, 0.80])
    img = Image.new('L', (S, S), 0); d = ImageDraw.Draw(img)
    dots = Image.new('L', (S, S), 0); dd = ImageDraw.Draw(dots)
    R = rng(141)
    for i in range(4):
        for j in range(4):
            cx = (i + 0.5 + (j % 2) * 0.5) * S / 4; cy = (j + 0.5) * S / 4
            rot = R.random() * 1.2
            for ox in (-S, 0, S):
                d.polygon(star_shape(cx + ox, cy, 46, 19, rot), fill=255)
    for _ in range(90):
        x, y = R.random() * S, R.random() * S
        for ox in (-S, 0, S):
            for oy in (-S, 0, S):
                dd.ellipse([x + ox - 4, y + oy - 4, x + ox + 4, y + oy + 4], fill=255)
    m = np.asarray(img.filter(ImageFilter.GaussianBlur(0.8))) / 255.0
    q = np.asarray(dots.filter(ImageFilter.GaussianBlur(0.6))) / 255.0
    c = mix(base, col([0.97, 0.92, 0.72]), m * 0.9)
    c = mix(c, col([0.95, 0.95, 0.98]), q * 0.7)
    c = c * (0.96 + 0.06 * fbm(S, S, 30, 142)[..., None])
    c = age_paper(c, 143, 0.7)
    save('int_paper_stars', c, 0.14, m * 0.3 + q * 0.2, 1.0, tile=(0.53, 0.53))


def wallpaper_floral(name='int_paper_floral', bg=(0.78, 0.64, 0.62), fg=(0.93, 0.88, 0.80), leaf=(0.48, 0.56, 0.42), seed=151):
    base = col(bg)
    fl = Image.new('L', (S, S), 0); lf = Image.new('L', (S, S), 0)
    d = ImageDraw.Draw(fl); e = ImageDraw.Draw(lf)
    R = rng(seed)
    for i in range(5):
        for j in range(5):
            cx = (i + (j % 2) * 0.5) * S / 5; cy = (j + 0.5) * S / 5
            for ox in (-S, 0, S):
                x = cx + ox
                # stem + leaves
                e.line([(x, cy), (x - 20, cy + 55)], fill=255, width=4)
                e.ellipse([x - 38, cy + 18, x - 14, cy + 30], fill=255)
                e.ellipse([x - 2, cy + 26, x + 22, cy + 38], fill=255)
                for k in range(5):
                    a = k * 2 * math.pi / 5 + R.random() * 0.2
                    px, py = x + math.cos(a) * 13, cy + math.sin(a) * 13
                    d.ellipse([px - 11, py - 11, px + 11, py + 11], fill=255)
                d.ellipse([x - 6, cy - 6, x + 6, cy + 6], fill=128)
    f = np.asarray(fl.filter(ImageFilter.GaussianBlur(1))) / 255.0
    l = np.asarray(lf.filter(ImageFilter.GaussianBlur(1))) / 255.0
    c = mix(base, col(leaf), l * 0.85)
    c = mix(c, col(fg), f * 0.9)
    c = c * (0.96 + 0.06 * fbm(S, S, 30, seed + 1)[..., None])
    c = age_paper(c, seed + 2)
    save(name, c, 0.12, f * 0.3 + l * 0.2, 1.0, tile=(0.53, 0.53))


def wallpaper_damask():
    base = col([0.52, 0.58, 0.47])
    img = Image.new('L', (S, S), 0); d = ImageDraw.Draw(img)
    def medallion(cx, cy):
        pts = []
        for k in range(360):
            a = k / 360 * 2 * math.pi
            rr = 70 + 28 * math.cos(4 * a) + 12 * math.cos(8 * a)
            pts.append((cx + math.sin(a) * rr * 0.62, cy - math.cos(a) * rr))
        d.polygon(pts, fill=255)
        d.polygon([(cx + math.sin(a / 57.3) * 34, cy - math.cos(a / 57.3) * 50) for a in range(0, 360, 4)], fill=110)
        for s in (-1, 1):
            d.ellipse([cx + s * 60 - 9, cy - 9, cx + s * 60 + 9, cy + 9], fill=255)
    for i in range(2):
        for j in range(2):
            cx = (i + 0.5) * S / 2; cy = (j + 0.5) * S / 2
            for ox in (-S, 0, S):
                for oy in (-S, 0, S):
                    medallion(cx + ox, cy + oy)
                    medallion(cx + ox + S / 4, cy + oy + S / 4)
    m = np.asarray(img.filter(ImageFilter.GaussianBlur(1.0))) / 255.0
    c = mix(base, col([0.66, 0.66, 0.50]), m * 0.55)
    c = c * (0.96 + 0.06 * fbm(S, S, 30, 161)[..., None])
    c = age_paper(c, 162)
    save('int_paper_damask', c, 0.18 + 0.15 * m, m * 0.4, 1.0, tile=(0.53, 0.53))


def paneling():
    """Den: 1970s dark walnut sheet paneling with random grooves."""
    g = grain(S, S, 171, 'v', stretch=60, freq=6, figure=0.8)
    grooves = [0.0, 0.203, 0.5, 0.797]
    d = np.min([np.minimum(np.abs(xx - gx), 1 - np.abs(xx - gx)) for gx in grooves], axis=0)
    gr = sstep(0.0015, 0.004, d)
    R = rng(172)
    strip = np.floor(xx * 12).astype(int)
    tone = R.normal(0, 0.07, 12)[strip]
    c = col([0.30, 0.19, 0.11]) * (1 + tone[..., None]) * (0.7 + 0.55 * g[..., None])
    c *= (0.25 + 0.75 * gr)[..., None]
    save('int_paneling', c, 0.42 - 0.2 * (1 - gr), gr + g * 0.05, 4.0, tile=(1.22, 1.22))


def plaster(name, base, seed, tile=1.0, stipple=0.5, smooth=0.1, stains=0.0):
    n = fbm(S, S, 6, seed, oct=5)
    st = RNG.random((S, S)); st = ndimage.gaussian_filter(st, 1.2, mode='wrap')
    c = col(base) * (0.93 + 0.1 * n[..., None]) * (1 - 0.05 * stipple + 0.1 * stipple * norm01(st)[..., None])
    if stains:
        s = sstep(0.68, 0.8, fbm(S, S, 2, seed + 1))
        ring = np.abs(fbm(S, S, 2, seed + 1) - 0.74) < 0.01
        c = mix(c, col([0.62, 0.52, 0.36]), s * 0.3 * stains)
        c = np.where(ring[..., None], c * (1 - 0.15 * stains), c)
    save(name, c, smooth, st * stipple + n * 0.3, 2.0, tile=(tile, tile))


def cmu():
    """Basement: 400 x 200 concrete block, unpainted, efflorescence at the bottom."""
    k_u, k_v = 2, 4
    course = np.floor(V * k_v).astype(int)
    off = (course % 2) * 0.5
    u = (xx * k_u + off) % 1
    v = (V * k_v) % 1
    e = np.minimum(np.minimum(u, 1 - u) * 2, np.minimum(v, 1 - v))
    mort = 1 - sstep(0.012, 0.03, e)
    n = fbm(S, S, 10, 181)
    por = RNG.random((S, S)); por = ndimage.uniform_filter(por, 2, mode='wrap')
    R = rng(182)
    bid = (course * 3 + np.floor(xx * k_u + off).astype(int)) % 32
    tone = R.normal(0, 0.05, 32)[bid]
    c = col([0.55, 0.54, 0.51]) * (1 + tone[..., None]) * (0.8 + 0.3 * n[..., None]) * (0.85 + 0.25 * por[..., None])
    c = mix(c, col([0.66, 0.65, 0.61]), mort * 0.7)
    save('int_cmu', c, 0.08, (1 - mort) + por * 0.25, 3.0, tile=(0.8, 0.8))


# ------------------------------------------------------------------ materials
def wood(name, base, seed, stretch=40, figure=0.6, smooth=0.4, knots=0, tile=1.0, dark=0.2):
    g = grain(S, S, seed, 'u', stretch=stretch, freq=5, figure=figure)
    c = col(base) * ((1 - dark) + dark * 2 * g[..., None])
    h = g * 0.4
    if knots:
        R = rng(seed + 1)
        for _ in range(knots):
            kx, ky = R.random(), R.random()
            dx = np.minimum(np.abs(xx - kx), 1 - np.abs(xx - kx)); dy = np.minimum(np.abs(yy - ky), 1 - np.abs(yy - ky))
            dd = np.sqrt((dx * 5) ** 2 + (dy * 40) ** 2 * 0.02 + dy ** 2 * 400)
            k = sstep(0.12, 0.0, dd)
            c = mix(c, col(base) * 0.35, k * 0.8)
    save(name, c, smooth, h, 2.0, tile=(tile, tile))


def plywood():
    g = grain(S, S, 191, 'u', stretch=30, freq=4, figure=0.9)
    c = col([0.72, 0.58, 0.40]) * (0.75 + 0.4 * g[..., None])
    stain = sstep(0.6, 0.8, fbm(S, S, 3, 192))
    c = mix(c, col([0.35, 0.28, 0.20]), stain * 0.35)
    oil = sstep(0.75, 0.9, fbm(S, S, 5, 193))
    c = mix(c, col([0.2, 0.18, 0.15]), oil * 0.4)
    save('mat_plywood', c, 0.15 + 0.2 * oil, g * 0.3, 1.5, tile=(1.2, 1.2))


def fabric(name, base, seed, weave=1.0, dust=0.0, tile=0.5, smooth=0.04, twill=False, creases=0.5):
    if twill:
        d = ((xx + yy) * 300) % 1
        w = np.sin(d * 2 * np.pi) * 0.5 + 0.5
    else:
        w = (np.sin(xx * S * np.pi / 2) * np.sin(yy * S * np.pi / 2)) * 0.5 + 0.5
    fib = RNG.random((S, S)); fib = ndimage.gaussian_filter(fib, 0.6, mode='wrap')
    cr = fbm(S, S, 3, seed, oct=4)
    ridge = 1 - np.abs(fbm(S, S, 4, seed + 1, oct=3) * 2 - 1)
    ridge = ndimage.gaussian_filter(ridge, 6, mode='wrap')
    cr2 = sstep(0.75, 0.95, ridge)
    c = col(base) * (0.9 + 0.1 * weave * w[..., None]) * (0.92 + 0.16 * norm01(fib)[..., None])
    c *= (1 - 0.06 * creases * cr2)[..., None]
    c *= (0.95 + 0.08 * cr[..., None])
    if dust:
        dl = fbm(S, S, 4, seed + 2)
        c = mix(c, col([0.62, 0.60, 0.56]), dust * (0.5 + 0.5 * dl))
    if twill:
        fade = fbm(S, S, 3, seed + 3)
        c = mix(c, c * 1.5 + 0.05, sstep(0.55, 0.8, fade) * 0.4)
    h = w * weave * 0.3 + fib * 0.3 - creases * cr2
    save(name, c, smooth, h, 2.0, tile=(tile, tile))


def ticking():
    """Mattress ticking: off-white with blue stripes."""
    u = xx
    stripe = ((np.abs(((u * 10) % 1) - 0.5) < 0.12) | (np.abs(((u * 10 + 0.3) % 1) - 0.5) < 0.03)).astype(float)
    stripe = ndimage.gaussian_filter(stripe, 0.8, mode='wrap')
    c = mix(col([0.86, 0.84, 0.78]), col([0.30, 0.38, 0.55]), stripe * 0.9)
    tw = ((xx + yy) * 256) % 1
    c *= (0.95 + 0.07 * np.sin(tw * 6.28)[..., None])
    st = sstep(0.62, 0.8, fbm(S, S, 3, 201))
    c = mix(c, col([0.62, 0.50, 0.30]), st * 0.35)
    save('mat_ticking', c, 0.05, stripe * 0.2 + tw * 0.05, 1.0, tile=(0.5, 0.5))


def metal(name, base, seed, brushed=True, scratches=0.5, smooth=0.55, metal_=1.0, rust=0.0, tile=0.5):
    if brushed:
        b = noise(S, S, 600, 4, seed)
    else:
        b = fbm(S, S, 20, seed)
    c = col(base) * (0.92 + 0.1 * b[..., None])
    sc = (noise(S, S, 1, 400, seed + 1) > 0.95) | (noise(S, S, 400, 1, seed + 2) > 0.96)
    c = np.where(sc[..., None], c * (1 + 0.15 * scratches), c)
    sm = smooth + 0.1 * b - 0.2 * sc * scratches
    if rust:
        r = sstep(0.6, 0.8, fbm(S, S, 6, seed + 3))
        c = mix(c, col([0.42, 0.20, 0.08]) * (0.7 + 0.5 * fbm(S, S, 30, seed + 4)[..., None]), r * rust)
        sm = sm * (1 - r * rust)
    save(name, c, sm, b * 0.1, 1.0, tile=(tile, tile), metal=metal_)


def plastic(name, base, seed, smooth=0.35, tile=0.3, yellow=0.0):
    n = fbm(S, S, 6, seed)
    tex = RNG.random((S, S)); tex = ndimage.gaussian_filter(tex, 1.0, mode='wrap')
    c = col(base) * (0.97 + 0.05 * norm01(tex)[..., None])
    if yellow:
        c = mix(c, c * col([1.0, 0.94, 0.78]), yellow * (0.5 + 0.5 * n))
    save(name, c, smooth - 0.1 * norm01(tex), tex, 1.0, tile=(tile, tile))


def formica():
    spk = RNG.random((S, S))
    a = ndimage.uniform_filter(spk, 3, mode='wrap')
    c = col([0.84, 0.80, 0.70]) * (0.92 + 0.14 * a[..., None])
    dots = (spk > 0.985)[..., None]
    c = np.where(dots, col([0.45, 0.38, 0.30]), c)
    wear = sstep(0.6, 0.85, fbm(S, S, 3, 211))
    save('mat_formica', c, 0.5 - 0.25 * wear, a * 0.1, 1.0, tile=(0.6, 0.6))


def cork():
    g = RNG.random((S, S)); g = ndimage.uniform_filter(g, 4, mode='wrap')
    g2 = RNG.random((S, S)); g2 = ndimage.uniform_filter(g2, 9, mode='wrap')
    c = col([0.70, 0.52, 0.33]) * (0.7 + 0.5 * norm01(g)[..., None]) * (0.85 + 0.3 * norm01(g2)[..., None])
    save('mat_cork', c, 0.05, g + g2, 4.0, tile=(0.3, 0.3))


def cardboard():
    cor = np.sin(xx * 2 * np.pi * 120) * 0.5 + 0.5
    n = fbm(S, S, 4, 221)
    c = col([0.62, 0.47, 0.30]) * (0.93 + 0.05 * cor[..., None]) * (0.85 + 0.3 * n[..., None])
    water = sstep(0.7, 0.8, fbm(S, S, 3, 222))
    c = mix(c, c * 0.7, water * 0.6)
    save('mat_cardboard', c, 0.06, cor * 0.15 + n * 0.2, 1.5, tile=(0.5, 0.5))


def dust_sheet():
    fabric('mat_sheet', [0.82, 0.80, 0.74], 231, weave=1.0, dust=0.28, tile=0.6, creases=1.0)


def pegboard():
    k = 8
    u = (xx * k) % 1 - 0.5; v = (yy * k) % 1 - 0.5
    d = np.sqrt(u * u + v * v)
    hole = sstep(0.13, 0.1, d)
    n = fbm(S, S, 6, 311)
    c = col([0.42, 0.30, 0.19]) * (0.85 + 0.25 * n[..., None])
    c = mix(c, col([0.03, 0.02, 0.015]), hole)
    save('mat_pegboard', c, 0.15 * (1 - hole), 1 - hole, 4.0, tile=(0.2032, 0.2032))


def leaves():
    img = Image.new('L', (S, S), 0); d = ImageDraw.Draw(img)
    r = rng(321)
    tone = Image.new('L', (S, S), 0); dt = ImageDraw.Draw(tone)
    for _ in range(2600):
        x, y = r.random() * S, r.random() * S
        a = r.random() * 6.28; L = 14 + r.random() * 16; W = L * 0.45
        pts = []
        for k in range(12):
            t = k / 11 * 6.28
            px, py = math.cos(t) * L * 0.5, math.sin(t) * W * 0.5 * (1 - 0.3 * math.cos(t))
            pts.append((x + px * math.cos(a) - py * math.sin(a), y + px * math.sin(a) + py * math.cos(a)))
        v = int(120 + r.random() * 135)
        for ox in (-S, 0, S):
            for oy in (-S, 0, S):
                d.polygon([(p[0] + ox, p[1] + oy) for p in pts], fill=v)
    m = np.asarray(img.filter(ImageFilter.GaussianBlur(0.8)), float) / 255
    base = mix(col([0.05, 0.09, 0.03]), col([0.16, 0.26, 0.08]), m)
    base = mix(base, col([0.25, 0.3, 0.1]), sstep(0.7, 0.9, fbm(S, S, 4, 322)) * 0.4)
    gap = (m < 0.05)
    base = np.where(gap[..., None], col([0.02, 0.03, 0.015]), base)
    save('mat_leaves', base, 0.25 * m, m, 3.0, tile=(1.2, 1.2))


def bark():
    g = grain(S, S, 331, 'v', stretch=12, freq=10, figure=0.3)
    cr = sstep(0.55, 0.75, noise(S, S, 4, 40, 332))
    c = col([0.28, 0.24, 0.2]) * (0.6 + 0.6 * g[..., None])
    c *= (1 - 0.5 * cr)[..., None]
    save('mat_bark', c, 0.08, g - cr, 5.0, tile=(0.6, 0.6))


def main():
    print('exterior'); siding(); shingles(); porch_boards(); brick(); concrete(); \
        concrete('ext_sidewalk', (0.58, 0.57, 0.54), 1.5, joints=1, seed=75); grass(); asphalt()
    paint_wood('ext_trim', [0.84, 0.84, 0.81], dirt=0.18, chips=1.0, smooth=0.3, seed=41, tile=2.0)
    paint_wood('ext_door_red', [0.40, 0.09, 0.08], dirt=0.3, chips=0.6, smooth=0.45, seed=43)
    print('floors'); oak_floor(); oak_floor('int_oak_dark', (0.42, 0.27, 0.15), 105, dust=0.3)
    carpet('int_carpet_blue', [0.33, 0.40, 0.50], 241); carpet('int_carpet_rose', [0.66, 0.52, 0.55], 242)
    carpet('int_carpet_beige', [0.62, 0.56, 0.46], 243); carpet('int_carpet_runner', [0.42, 0.12, 0.12], 244, tile=0.9)
    linoleum(); hex_tile(); wall_tile('int_tile_mint', [0.64, 0.79, 0.72], 251)
    wall_tile('int_tile_white', [0.90, 0.90, 0.87], 252, tile=0.44)
    print('walls'); wallpaper_hall(); wallpaper_stars(); wallpaper_floral(); wallpaper_damask(); paneling(); cmu()
    plaster('int_ceiling', [0.87, 0.86, 0.82], 261, stipple=0.9, stains=0.0)
    plaster('int_paint_slate', [0.52, 0.60, 0.66], 262, stipple=0.3, smooth=0.15)
    plaster('int_paint_yellow', [0.90, 0.83, 0.60], 263, stipple=0.3, smooth=0.2)
    plaster('int_paint_white', [0.86, 0.86, 0.82], 264, stipple=0.3, smooth=0.2)
    plaster('int_paint_green', [0.60, 0.66, 0.58], 265, stipple=0.3, smooth=0.15)
    paint_wood('int_trim', [0.88, 0.87, 0.83], dirt=0.12, chips=0.0, smooth=0.5, seed=45)
    print('materials')
    wood('mat_walnut', [0.30, 0.19, 0.12], 271, smooth=0.45)
    wood('mat_oak', [0.62, 0.43, 0.24], 272, smooth=0.42, figure=0.8)
    wood('mat_pine', [0.74, 0.56, 0.36], 273, smooth=0.3, knots=3, figure=0.5)
    wood('mat_mahogany', [0.36, 0.14, 0.09], 274, smooth=0.5, figure=0.4)
    wood('mat_lumber', [0.64, 0.51, 0.35], 275, smooth=0.08, figure=0.3, dark=0.45)
    plywood()
    fabric('mat_denim', [0.20, 0.30, 0.47], 281, twill=True, tile=0.15)
    fabric('mat_wool_dark', [0.18, 0.17, 0.17], 282, tile=0.2)
    fabric('mat_canvas_tan', [0.56, 0.46, 0.32], 283, tile=0.2)
    fabric('mat_curtain', [0.68, 0.61, 0.50], 284, tile=0.4, dust=0.15)
    fabric('mat_upholstery', [0.40, 0.33, 0.28], 285, tile=0.3)
    fabric('mat_quilt_blue', [0.26, 0.33, 0.50], 286, tile=0.3)
    dust_sheet(); ticking()
    metal('mat_steel', [0.62, 0.62, 0.64], 291)
    metal('mat_shelf_grey', [0.42, 0.44, 0.45], 292, brushed=False, smooth=0.35, metal_=0.6, rust=0.3)
    metal('mat_iron', [0.12, 0.12, 0.12], 293, brushed=False, smooth=0.3, metal_=0.8, rust=0.4)
    metal('mat_brass', [0.62, 0.48, 0.24], 294, smooth=0.6)
    plastic('mat_beige', [0.80, 0.76, 0.66], 301, yellow=0.5)
    plastic('mat_black', [0.07, 0.07, 0.075], 302, smooth=0.4)
    plastic('mat_almond', [0.88, 0.85, 0.76], 303, smooth=0.65)
    plastic('mat_grey_plastic', [0.52, 0.53, 0.54], 304, smooth=0.3)
    formica(); cork(); cardboard()
    write_manifest()


if __name__ == '__main__':
    main()
