"""The newspaper cutting Chiro carries (Chapter 1's opening, on the street): the Alder County
Gazette, January 1993 -- "Search Called Off After 6 Months" -- cut from the front page under its
masthead, quarter-folded and carried for six years: yellowed, browner on the outer panels and
toward the edges, foxed, a damp tide mark, the ink rubbed away along the folds, the edges worn
and nicked. The type only: the photo's slot is left as bare paper and its rect is written beside
it (SourceArt/newspaper_cutting.json); Editor/NewspaperArt.cs prints Ren's photo
(SourceArt/ren_photo.jpg) into it in the house's painted style and paints the whole.

Everything is fictional (the layout follows a 1970s cutting the user gave as a reference; the
words are new). Phone numbers use the 555-01xx range.

  python cutting.py          (a venv with pillow, numpy, scipy)
"""
import json, math, os
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', 'SourceArt')
SUP = '/System/Library/Fonts/Supplemental/'
W, H = 1000, 1580
M = 46                              # margin inside the cut
GUT = 30                            # column gutter

def f(path, size, index=0):
    return ImageFont.truetype(path, size, index=index)

HOEFLER = SUP + 'Hoefler Text.ttc'
if not os.path.exists(HOEFLER): HOEFLER = '/System/Library/Fonts/Hoefler Text.ttc'
HEAD = lambda s: f(HOEFLER, s, 1)                                     # Hoefler Text Black
DECK = f(HOEFLER, 37, 2)                                              # its italic
BODY = f(SUP + 'Times New Roman.ttf', 33)
BOLD = f(SUP + 'Times New Roman Bold.ttf', 33)
CAP = f(SUP + 'Times New Roman Bold.ttf', 34)
SMALL = f(SUP + 'Times New Roman.ttf', 24)

LEAD = ("ALDER — Sheriff's deputies today called off the search for Ren Sato, the 16-year-old "
        "Alder Street boy missing since the night of July 13, after six months without a trace.")
P2 = ("The case will stay open, a spokesman for the Sheriff's Office said, but the ground search "
      "and the volunteer teams have been stood down.")
DECK_LINE = '\u201cNot a trace,\u201d deputies say; the family keeps a light on'
DATELINE = ('VOL. 71, NO. 14', 'ALDER, THURSDAY, JANUARY 14, 1993', '25 CENTS')
SUB1 = 'No Trace Found'
P3 = ("Searchers walked more than 40 square miles of woods, dragged Lake Alder twice and followed "
      "tips from three states. His bedroom showed no sign of forced entry and nothing was taken.")
P4 = ("Deputies first treated the case as a runaway. “He didn't take his shoes,” a "
      "neighbor said at the time.")
SUB2 = 'A Light Left On'
P5 = ("The boy's father, who repairs computers at home, declined to comment. Neighbors say the "
      "family has left a light on in the boy's room every night since July.")
P6 = ("Ren is described as 5 feet 8 and 130 pounds, with black hair and brown eyes. Anyone with "
      "information is asked to call the Sheriff's Office at (555) 0142.")


def smooth01(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def norm01(a):
    a = a - a.min()
    return a / (a.max() + 1e-9)


def fbm(h, w, scale, seed, octaves=4):
    rng = np.random.default_rng(seed)
    out = np.zeros((h, w))
    amp = 1.0
    for o in range(octaves):
        s = max(2, int(scale * 2 ** o))
        n = rng.random((s + 1, s + 1))
        out += amp * ndimage.zoom(n, (h / s, w / s), order=3)[:h, :w]
        amp *= 0.5
    return norm01(out)


def wrap(d, text, font, width):
    words, lines, cur = text.split(), [], ''
    for w_ in words:
        t = (cur + ' ' + w_).strip()
        if d.textlength(t, font=font) > width and cur:
            lines.append(cur); cur = w_
        else:
            cur = t
    lines.append(cur)
    return lines


def line_out(d, y, x0, width, line, font, justified, bold=0):
    """One column line: justified across the column (a paragraph's last line ragged); its first
    `bold` words heavier (the story's dateline)."""
    words = line.split()
    face = lambda k: BOLD if k < bold else font
    gap = d.textlength(' ', font=font)
    if justified and len(words) > 1:
        gap = (width - sum(d.textlength(w_, font=face(k)) for k, w_ in enumerate(words))) / (len(words) - 1)
    x = x0
    for k, w_ in enumerate(words):
        d.text((x, y), w_, font=face(k), fill=255)
        x += d.textlength(w_, font=face(k)) + gap


INDENT = 30


def curly(t):
    return t.replace("'", '\u2019')


def main():
    ink = Image.new('L', (W, H), 0)
    d = ImageDraw.Draw(ink)

    # the masthead, left on by the scissors: the paper's name as wide as the page, a thick and
    # thin rule, the dateline, a thin and thick rule
    name = 'The Alder County Gazette'
    size = 100
    while d.textlength(name, font=HEAD(size)) > W - 2 * M: size -= 1
    d.text((W / 2, 62), name, font=HEAD(size), fill=255, anchor='mm')
    d.rectangle((M, 108, W - M, 112), fill=255); d.line([(M, 118), (W - M, 118)], fill=255, width=1)
    d.text((M + 2, 137), DATELINE[0], font=SMALL, fill=255, anchor='lm')
    d.text((W / 2, 137), DATELINE[1], font=SMALL, fill=255, anchor='mm')
    d.text((W - M - 2, 137), DATELINE[2], font=SMALL, fill=255, anchor='rm')
    d.line([(M, 155), (W - M, 155)], fill=255, width=1); d.rectangle((M, 160, W - M, 163), fill=255)

    # the headline: two lines of heavy old-style serif, as wide as the column block allows; the
    # deck in its italic between short rules
    lines = ['Search Called Off', 'After 6 Months']
    size = 140
    while max(d.textlength(t, font=HEAD(size)) for t in lines) > W - 2 * M: size -= 2
    hf = HEAD(size)
    y = 172
    for t in lines:
        d.text((W / 2, y + size * 0.5), t, font=hf, fill=255, anchor='mm')
        y += int(size * 0.98)
    d.text((W / 2, y + 26), DECK_LINE, font=DECK, fill=255, anchor='mm')
    y += 56
    d.line([(W / 2 - 150, y), (W / 2 + 150, y)], fill=255, width=2)
    top = y + 18

    colw = (W - 2 * M - GUT) // 2
    xl, xr = M, M + colw + GUT
    lead = 37

    # the right column: Ren's photo (its slot left bare, a keyline round it), his name under it,
    # then the story goes on
    ph_w = colw
    ph_h = int(ph_w / 0.9)
    slot = (xr, top + 6, xr + ph_w, top + 6 + ph_h)
    d.rectangle((slot[0] - 2, slot[1] - 2, slot[2] + 1, slot[3] + 1), outline=255, width=1)
    d.text((xr + ph_w / 2, slot[3] + 30), 'Ren Sato', font=CAP, fill=255, anchor='mm')

    # the left column, then the right under the caption
    paras = [('p', LEAD), ('p', P2), ('h', SUB1), ('p', P3), ('p', P4), ('h', SUB2), ('p', P5), ('p', P6)]
    yl, yr = top, slot[3] + 58
    bottom = 1446
    col, x, yy = 'l', xl, yl
    left_end = 0
    first_para = True
    for kind, text in paras:
        if kind == 'h':
            if yy + lead * 3.6 > bottom and col == 'l':   # a subhead takes two lines with it
                left_end = yy
                col, x, yy = 'r', xr, yr
            d.text((x + colw / 2, yy + lead * 0.7), text, font=BOLD, fill=255, anchor='mm')
            yy += int(lead * 1.5)
            continue
        # the first line indented: wrapped narrower, the rest to the column
        text = curly(text)
        words = text.split()
        first = wrap(d, text, BODY, colw - INDENT)[0]
        rest = words[len(first.split()):]
        ls = [first] + (wrap(d, ' '.join(rest), BODY, colw) if rest else [])
        for k, line in enumerate(ls):
            if yy + lead > bottom and col == 'l':
                left_end = yy
                col, x, yy = 'r', xr, yr
            ind = INDENT if k == 0 else 0
            line_out(d, yy, x + ind, colw - ind, line, BODY, k < len(ls) - 1, 2 if first_para and k == 0 else 0)
            yy += lead
        first_para = False
        yy += 4
    end_y = max(yy, left_end if col == 'r' else yy)
    # the hairline between the columns
    gx = xl + colw + GUT // 2
    d.line([(gx, top + 4), (gx, end_y - 8)], fill=255, width=1)

    # the cut: scissors along the page, a little crooked; the bottom where the story was cut
    # off from its continuation
    cut_bottom = min(H - 20, end_y + 26)
    rng = np.random.default_rng(1993)
    mask = Image.new('L', (W, H), 0)
    md = ImageDraw.Draw(mask)
    pts = []
    corners = [(10, 10), (W - 12, 6), (W - 6, cut_bottom - 4), (14, cut_bottom)]
    for a, b in zip(corners, corners[1:] + corners[:1]):
        n = 18
        for k in range(n):
            t = k / n
            px = a[0] + (b[0] - a[0]) * t + rng.normal(0, 0.9)
            py = a[1] + (b[1] - a[1]) * t + rng.normal(0, 0.9)
            pts.append((px, py))
    md.polygon(pts, fill=255)
    # six years in a pocket: where the folds meet the edge the paper has split a little, and
    # a corner has gone
    fold_y, fold_x = cut_bottom * 0.5, W * 0.5
    for (cx, cy, dx, dy, w_, l_) in ((10, fold_y, 1, 0, 7, 30), (W - 6, fold_y + 2, -1, 0, 6, 22),
                                     (fold_x, 7, 0, 1, 5, 18), (fold_x + 3, cut_bottom - 2, 0, -1, 7, 26)):
        md.polygon([(cx - dy * w_ - dx * 4, cy - dx * w_ - dy * 4), (cx + dy * w_ - dx * 4, cy + dx * w_ - dy * 4),
                    (cx + dx * l_, cy + dy * l_)], fill=0)
    md.polygon([(W - 6, cut_bottom - 42), (W - 6, cut_bottom + 4), (W - 62, cut_bottom + 4), (W - 44, cut_bottom - 16), (W - 26, cut_bottom - 22)], fill=0)
    m = np.asarray(mask, float) / 255
    # worn edges: nibbled at the scale of a thumbnail, mostly a little, here and there a bite
    edge0 = ndimage.distance_transform_edt(m > 0.5)
    nib = fbm(H, W, 70, 21, 3) ** 3
    keep = edge0 - 11.0 * nib - 1.0 * fbm(H, W, 220, 22, 2) > 0
    m = ndimage.gaussian_filter(keep.astype(float), 0.7)

    # newsprint: yellowed six years, each of the folded panels its own tone (the outside ones
    # handled more), darker toward the cut edges
    hgt, wid = H, W
    yy_, xx_ = np.mgrid[0:hgt, 0:wid]
    base = np.array([224, 209, 172], float) / 255
    n1 = fbm(hgt, wid, 6, 7)
    n2 = fbm(hgt, wid, 40, 8, 3)
    paper = base[None, None, :] * (0.91 + 0.1 * n1[..., None]) * (0.97 + 0.04 * n2[..., None])
    panel = np.where(xx_ < fold_x, 1.0, 0.965) * np.where(yy_ < fold_y, 0.97, 1.0)
    paper *= panel[..., None]
    edge = ndimage.distance_transform_edt(m > 0.5)
    near = (0.42 * np.exp(-edge / 14.0) + 0.3 * np.exp(-edge / 60.0))[..., None]
    paper *= 1 - near * np.array([0.14, 0.2, 0.34])[None, None, :]      # browner toward the cut

    # a damp tide mark across one corner: a soft stain with a darker rim
    tide = np.hypot((xx_ - W * 0.97) / 430.0, (yy_ - cut_bottom * 0.02) / 520.0) + 0.16 * fbm(hgt, wid, 9, 31, 3)
    paper *= 1 - (0.05 * (tide < 1.02) + 0.13 * np.exp(-((tide - 1.02) / 0.012) ** 2))[..., None] * np.array([0.8, 1.1, 1.8])[None, None, :]
    # foxing: small brown spots, clustered
    r2 = np.random.default_rng(1414)
    fox = np.zeros((hgt, wid))
    px_, py_ = r2.integers(0, wid, 170), r2.integers(0, hgt, 170)
    density = fbm(hgt, wid, 5, 33, 2)
    for x_, y_ in zip(px_, py_):
        if density[y_, x_] > 0.45: fox[y_, x_] = r2.uniform(0.4, 1.0)
    fox = ndimage.gaussian_filter(fox, 2.6) * 42
    paper *= 1 - np.clip(fox, 0, 1)[..., None] * np.array([0.1, 0.2, 0.34])[None, None, :]

    # the folds: a pale cracked line where the fibres broke, shaded either side, the ink rubbed
    # off along them; the across fold deeper (it was folded first)
    ragged = fbm(hgt, wid, 120, 41, 2)
    dy_ = (yy_ - fold_y) + 2.2 * (fbm(hgt, wid, 14, 42, 2) - 0.5)
    dx_ = (xx_ - fold_x) + 2.2 * (fbm(hgt, wid, 14, 43, 2) - 0.5)
    crack = np.maximum(np.exp(-(dy_ / 1.7) ** 2) * (0.55 + 0.6 * ragged), 0.8 * np.exp(-(dx_ / 1.5) ** 2) * (0.4 + 0.7 * ragged))
    shade = np.maximum(0.14 * np.exp(-((dy_ - 5) / 9.0) ** 2), 0.09 * np.exp(-((dx_ + 5) / 9.0) ** 2))
    paper *= (1 - shade)[..., None]
    paper = paper * (1 - 0.6 * np.clip(crack, 0, 1)[..., None]) + np.array([0.93, 0.89, 0.78])[None, None, :] * 0.6 * np.clip(crack, 0, 1)[..., None]
    rub = np.maximum(np.exp(-(dy_ / 8.0) ** 2), 0.8 * np.exp(-(dx_ / 7.0) ** 2)) * smooth01(ragged, 0.3, 0.75)

    ink_a = np.asarray(ink.filter(ImageFilter.GaussianBlur(0.65)), float) / 255
    ink_a *= 0.84 + 0.16 * fbm(hgt, wid, 60, 9, 2)
    # dry patches of the press, the ink worn thin toward the edges and off along the folds
    ink_a *= 1 - 0.3 * smooth01(fbm(hgt, wid, 340, 44, 2), 0.6, 0.8)
    ink_a *= 1 - 0.28 * np.exp(-edge / 30.0)
    ink_a *= 1 - 0.62 * rub
    # a faint ghost of the other side's type, mirrored, through the thin paper
    ghost = np.asarray(ink.transpose(Image.FLIP_LEFT_RIGHT).filter(ImageFilter.GaussianBlur(2.4)), float) / 255
    ink_a = np.maximum(ink_a, ghost * 0.03)
    inkc = np.array([34, 28, 25], float) / 255
    rgb = paper * (1 - ink_a[..., None]) + inkc[None, None, :] * ink_a[..., None]

    out = np.dstack([rgb, m]) * 255
    Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), 'RGBA').save(os.path.join(OUT, 'newspaper_cutting.png'))
    with open(os.path.join(OUT, 'newspaper_cutting.json'), 'w') as fp:
        json.dump({'w': W, 'h': H, 'photo': list(slot), 'bottom': cut_bottom}, fp, indent=1)
    print('newspaper_cutting', W, H, 'photo', slot, 'bottom', cut_bottom, 'end_y', end_y, 'headline', size)


if __name__ == '__main__':
    main()
