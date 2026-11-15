"""Style audit: does each snapshot translate "The Default" (260927_Art Style) into dusk + rain?

Measures every PNG in Snapshots/ against the Default preview and against the mood brief, and
writes Snapshots/style_audit.md plus before/after contact sheets (Snapshots/_audit_*.png).
Numbers flag problems; the pictures decide. Run after every build:

    python3 Tools/style_audit.py
"""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SNAP = os.path.join(ROOT, 'Snapshots')
BEFORE = os.path.join(ROOT, 'Snapshots_before_style')
DEFAULT = os.path.expanduser('~/Documents/Human Machine Interaction/260927_Art Style/02_Style Previews/Default.png')

BASEMENT = ('int_basement', 'x_workbench', 'x_workshop', 'x_laundry')


def metrics(path):
    a = np.asarray(Image.open(path).convert('RGB'), dtype=np.float32) / 255.0
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    L = 0.2126 * r + 0.7152 * g + 0.0722 * b
    mx, mn = a.max(-1), a.min(-1)
    sat = np.where(mx > 1e-3, (mx - mn) / np.maximum(mx, 1e-3), 0)
    lit = L > 0.08
    return {
        'mean': float(L.mean()),
        'p5': float(np.percentile(L, 5)),
        'p95': float(np.percentile(L, 95)),
        'black': float((L < 0.04).mean() * 100),
        'clip': float((L > 0.98).mean() * 100),
        'warmth': float((r - b)[lit].mean()) if lit.any() else 0.0,
        'warm_accent': float(((r - b > 0.12) & (L > 0.35)).mean() * 100),
        'cool': float(((b - r) > 0.05).mean() * 100),
        'sat': float(sat.mean()),
        'contrast': float(L.std()),
    }


def kind(name):
    if name.endswith('_day'):
        return 'day'
    if name == 'x_front_door_out':
        return 'porch'       # the porch lamp fills the frame: a warm pocket in the cool dusk
    if name.startswith('ext_'):
        return 'exterior'
    if name.startswith(BASEMENT):
        return 'basement'
    return 'interior'


def checks(name, m, ref):
    k = kind(name)
    out = []

    def c(ok, label):
        out.append(('PASS' if ok else 'WARN') + ' ' + label)

    if k == 'exterior':
        c(0.10 <= m['mean'] <= 0.40, f"dusk exposure {m['mean']:.2f} in 0.10-0.40")
        c(m['warmth'] < 0.03, f"cool dusk dominant (warmth {m['warmth']:+.3f} < +0.03)")
        c(m['warm_accent'] >= 0.15, f"warm pockets (windows, porch, lamp) {m['warm_accent']:.2f}% >= 0.15%")
        c(m['black'] < 6, f"no crushed blacks {m['black']:.1f}% < 6%")
    elif k == 'porch':
        c(0.12 <= m['mean'] <= 0.45, f"exposure {m['mean']:.2f} in 0.12-0.45")
        c(m['warm_accent'] >= 2, f"porch light reads warm {m['warm_accent']:.2f}% >= 2%")
        c(m['cool'] >= 10, f"cool dusk still frames it {m['cool']:.1f}% cool px >= 10%")
        c(m['black'] < 6, f"no crushed blacks {m['black']:.1f}% < 6%")
    elif k == 'interior':
        c(0.16 <= m['mean'] <= 0.55, f"exposure {m['mean']:.2f} in 0.16-0.55")
        c(m['warmth'] > 0.03, f"Default warmth (R-B {m['warmth']:+.3f} > +0.03; Default {ref['warmth']:+.3f})")
        c(m['black'] < 3, f"never-black shadows {m['black']:.1f}% < 3%")
        c(m['clip'] < 2, f"no blown whites {m['clip']:.1f}% < 2%")
    elif k == 'basement':
        c(0.12 <= m['mean'] <= 0.50, f"exposure {m['mean']:.2f} in 0.12-0.50")
        c(m['warmth'] > 0.0, f"bulb-warm (R-B {m['warmth']:+.3f} > 0)")
        c(m['black'] < 6, f"shadows hold colour {m['black']:.1f}% < 6%")
    else:
        c(0.28 <= m['mean'] <= 0.72, f"day exposure {m['mean']:.2f} in 0.28-0.72")
        c(m['black'] < 2, f"no crushed blacks {m['black']:.1f}% < 2%")
    c(m['sat'] >= 0.6 * ref['sat'], f"colourful like the Default (sat {m['sat']:.2f} >= {0.6 * ref['sat']:.2f})")
    return k, out


def contact(names, path, title):
    tw, th = 480, 270
    rows = [n for n in names if os.path.exists(os.path.join(BEFORE, n + '.png'))]
    if not rows:
        return
    sheet = Image.new('RGB', (tw * 2 + 30, (th + 26) * len(rows) + 40), (24, 22, 28))
    d = ImageDraw.Draw(sheet)
    d.text((10, 10), title + '   (left: before   right: The Default at dusk, rain)', fill=(230, 220, 200))
    for i, n in enumerate(rows):
        y = 40 + i * (th + 26)
        d.text((10, y), n, fill=(200, 190, 175))
        for j, src in enumerate((BEFORE, SNAP)):
            im = Image.open(os.path.join(src, n + '.png')).convert('RGB').resize((tw, th), Image.LANCZOS)
            sheet.paste(im, (10 + j * (tw + 10), y + 16))
    sheet.save(path)


def main():
    ref = metrics(DEFAULT)
    names = sorted(f[:-4] for f in os.listdir(SNAP) if f.endswith('.png') and not f.startswith('_'))
    lines = ['# Style audit: The Default -> Sato house, dusk, moderate rain', '',
             f"Reference (Default.png): mean {ref['mean']:.2f}, p5 {ref['p5']:.2f}, black {ref['black']:.1f}%, "
             f"warmth {ref['warmth']:+.3f}, sat {ref['sat']:.2f}", '',
             '| view | kind | mean | p5 | black% | clip% | warmth | warm accents% | sat | before mean | checks |',
             '|---|---|---|---|---|---|---|---|---|---|---|']
    warn = 0
    for n in names:
        m = metrics(os.path.join(SNAP, n + '.png'))
        b = os.path.join(BEFORE, n + '.png')
        bm = metrics(b)['mean'] if os.path.exists(b) else float('nan')
        k, cs = checks(n, m, ref)
        warn += sum(1 for x in cs if x.startswith('WARN'))
        flag = '; '.join(x for x in cs if x.startswith('WARN')) or 'all pass'
        lines.append(f"| {n} | {k} | {m['mean']:.2f} | {m['p5']:.2f} | {m['black']:.1f} | {m['clip']:.1f} | "
                     f"{m['warmth']:+.3f} | {m['warm_accent']:.2f} | {m['sat']:.2f} | {bm:.2f} | {flag} |")
    lines += ['', f'{len(names)} views, {warn} warnings.']
    open(os.path.join(SNAP, 'style_audit.md'), 'w').write('\n'.join(lines) + '\n')
    print('\n'.join(lines))
    contact(['ext_front', 'ext_front_wide', 'ext_porch', 'ext_rear', 'x_front_door_out'], os.path.join(SNAP, '_audit_exterior.png'), 'Exterior')
    contact(['int_hall_from_door', 'int_living', 'int_den', 'int_kitchen', 'int_nook', 'x_dining'], os.path.join(SNAP, '_audit_ground.png'), 'Ground floor')
    contact(['x_ren_search', 'int_ren_room', 'x_ren_desk_close', 'x_ren_window', 'int_chiro', 'int_parents', 'int_bath'], os.path.join(SNAP, '_audit_upper.png'), 'Upper floor')
    contact(['int_basement_workshop', 'x_workbench', 'int_basement_laundry', 'x_hall_table', 'x_hall_table_down'], os.path.join(SNAP, '_audit_basement_clues.png'), 'Basement + clue close-ups')


if __name__ == '__main__':
    sys.exit(main())
