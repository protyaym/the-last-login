"""Shared helpers for procedural textures: tileable noise, normal maps, saving.

Every surface texture is written as <name>.png (RGB albedo, A = smoothness) and
<name>_n.png (tangent-space normal map, OpenGL / Y+ convention, which Unity expects).
"""
import json, os
import numpy as np
from PIL import Image
from scipy import ndimage

OUT = os.path.join(os.path.dirname(__file__), '..', 'Assets', 'LastLogin', 'Textures')
os.makedirs(OUT, exist_ok=True)
MANIFEST = {}
RNG = np.random.default_rng(1992)


def rng(seed):
    return np.random.default_rng(seed)


def noise(h, w, fy, fx, seed, order=3):
    """Tileable value noise: a (fy, fx) random grid upsampled with periodic bicubic."""
    g = rng(seed).random((fy, fx))
    z = ndimage.zoom(g, (h / fy, w / fx), order=order, mode='grid-wrap', grid_mode=True)
    z = z[:h, :w]
    if z.shape != (h, w):
        z = np.pad(z, ((0, h - z.shape[0]), (0, w - z.shape[1])), mode='wrap')
    return z


def fbm(h, w, f, seed, oct=5, aniso=(1, 1), gain=0.5):
    tot = np.zeros((h, w)); a = 1.0; norm = 0.0
    for i in range(oct):
        fy = max(1, int(round(f * aniso[0]))); fx = max(1, int(round(f * aniso[1])))
        tot += noise(h, w, fy, fx, seed + i * 101) * a
        norm += a; a *= gain; f *= 2
    return tot / norm


def norm01(a):
    lo, hi = np.percentile(a, 0.5), np.percentile(a, 99.5)
    return np.clip((a - lo) / (hi - lo + 1e-9), 0, 1)


def sstep(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0, 1)
    return t * t * (3 - 2 * t)


def col(c):
    return np.array(c, dtype=np.float64).reshape(1, 1, 3)


def mix(a, b, t):
    t = t[..., None] if np.ndim(t) == 2 else t
    return a * (1 - t) + b * t


def normal_from_height(hgt, strength):
    """hgt: HxW, larger = raised. strength scales slope (pixels)."""
    dx = (np.roll(hgt, -1, 1) - np.roll(hgt, 1, 1)) * 0.5
    dy = (np.roll(hgt, -1, 0) - np.roll(hgt, 1, 0)) * 0.5   # +row = down = -v
    nx = -dx * strength
    ny = dy * strength
    nz = np.ones_like(hgt)
    l = np.sqrt(nx * nx + ny * ny + nz * nz)
    n = np.stack([nx / l, ny / l, nz / l], -1)
    return n


def save(name, albedo, smooth, height=None, nstrength=0.0, tile=(1.0, 1.0),
         metal=0.0, nscale=1.0, extra=None):
    albedo = np.clip(albedo, 0, 1)
    if np.ndim(smooth) == 0:
        smooth = np.full(albedo.shape[:2], float(smooth))
    rgba = np.dstack([albedo, np.clip(smooth, 0, 1)])
    Image.fromarray((rgba * 255 + 0.5).astype(np.uint8), 'RGBA').save(os.path.join(OUT, name + '.png'))
    entry = dict(tile=list(tile), metal=metal, normal=False)
    if height is not None and nstrength > 0:
        n = normal_from_height(height, nstrength)
        Image.fromarray(((n * 0.5 + 0.5) * 255 + 0.5).astype(np.uint8), 'RGB').save(os.path.join(OUT, name + '_n.png'))
        entry['normal'] = True
        entry['nscale'] = nscale
    if extra:
        entry.update(extra)
    MANIFEST[name] = entry
    print('  ', name, albedo.shape[1], 'x', albedo.shape[0])


def save_print(name, img, size_m, smooth=0.15, alpha=False, extra=None):
    """A one-off printed item (poster, calendar, label). size_m = physical (w, h) metres."""
    img = img.convert('RGBA')
    if not alpha:
        a = Image.new('L', img.size, int(smooth * 255))
        img.putalpha(a)
    img.save(os.path.join(OUT, name + '.png'))
    entry = dict(tile=list(size_m), metal=0.0, normal=False, print=True, alpha=alpha, smooth=smooth)
    if extra:
        entry.update(extra)
    MANIFEST[name] = entry
    print('  ', name, img.size)


def write_manifest():
    path = os.path.join(OUT, 'manifest.json')
    old = {}
    if os.path.exists(path):
        try:
            old = json.load(open(path))
        except Exception:
            old = {}
    old.update(MANIFEST)
    json.dump(old, open(path, 'w'), indent=1, sort_keys=True)


def grain(h, w, seed, along='u', stretch=40, freq=6, figure=0.6):
    """Wood grain field in 0..1. along='u' = grain runs horizontally."""
    base = fbm(h, w, freq, seed, oct=4)
    # long, thin structures: noise with very different frequencies per axis
    fy, fx = (int(freq * stretch), max(1, int(freq))) if along == 'u' else (max(1, int(freq)), int(freq * stretch))
    lines = noise(h, w, fy, fx, seed + 7) * 0.6 + noise(h, w, fy * 2, fx * 2, seed + 8) * 0.4
    warp = fbm(h, w, 3, seed + 9, oct=3)
    rings = np.sin((lines * 6 + warp * 4) * np.pi * 2) * 0.5 + 0.5
    return norm01(lines * (1 - figure) + rings * figure * 0.6 + base * 0.2)
