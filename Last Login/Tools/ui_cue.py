"""The guidance arrow (instructions P24): chalk, drawn by hand, instead of a row of cyan squares.
Assets/LastLogin/Resources/UiCue/chalk_arrow.png, pointing right; GuidedTour.Cue turns it. A soft dark
halo so it reads on pale wallpaper as well as on the dark.

    python Tools/ui_cue.py        (a venv with pillow, numpy, scipy)
"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', 'Assets', 'LastLogin', 'Resources', 'UiCue')
S = 512


def stroke(d, pts, rng, width):
    """One hand stroke: the path gone over a few times, never quite the same."""
    for _ in range(4):
        q = []
        for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
            for k in np.linspace(0, 1, 14):
                q.append((x0 + (x1 - x0) * k + rng.normal(0, 3.2), y0 + (y1 - y0) * k + rng.normal(0, 3.2)))
        d.line(q, fill=255, width=int(width + rng.integers(-3, 4)), joint='curve')


def main():
    os.makedirs(OUT, exist_ok=True)
    rng = np.random.default_rng(14)
    m = Image.new('L', (S, S), 0)
    d = ImageDraw.Draw(m)
    # a shaft with a little bow in it, and a head of two separate strokes, overshooting as a hand does
    stroke(d, [(62, 290), (170, 262), (300, 250), (438, 256)], rng, 24)
    stroke(d, [(316, 128), (376, 188), (452, 256)], rng, 26)
    stroke(d, [(452, 254), (384, 322), (306, 388)], rng, 26)
    a = np.asarray(m.filter(ImageFilter.GaussianBlur(2.2)), float) / 255
    # chalk: the dust catching the grain of what it's drawn on, streaked along the stroke
    grain = rng.random((S, S))
    grain = np.asarray(Image.fromarray((grain * 255).astype(np.uint8)).resize((S // 2, S // 2)).resize((S, S), Image.BICUBIC), float) / 255
    streak = rng.random((S // 12, S))
    streak = np.asarray(Image.fromarray((streak * 255).astype(np.uint8)).resize((S, S), Image.BICUBIC), float) / 255
    chalk = a * np.clip(0.42 + 1.05 * grain * (0.55 + 0.75 * streak), 0, 1)
    halo = np.asarray(m.filter(ImageFilter.GaussianBlur(20)), float) / 255
    halo = np.clip(halo * 2.3, 0, 1) * 0.86
    out = np.zeros((S, S, 4))
    col = np.array([246, 239, 220]) / 255
    dark = np.array([22, 13, 20]) / 255
    alpha = chalk + halo * (1 - chalk)
    for c in range(3):
        out[..., c] = (col[c] * chalk + dark[c] * halo * (1 - chalk)) / np.maximum(alpha, 1e-3)
    out[..., 3] = alpha
    Image.fromarray((out * 255).astype(np.uint8), 'RGBA').save(os.path.join(OUT, 'chalk_arrow.png'))
    print('chalk_arrow', S)


if __name__ == '__main__':
    main()
