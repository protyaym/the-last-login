"""The cab (Chapter 1's opening): textures for the Peugeot 504 model, repainted as an American taxi.

Source: Downloads/peugeot_504.glb ("Peugeot 504" by 3d_engineer, Sketchfab, CC-BY-4.0) -- an
Egyptian taxi in red with white quarters. Its red and white paint become taxi yellow (the paint's
own shading, dirt and rust kept: the new colour is scaled by the old brightness), the Egyptian
number plate becomes a plain US taxi plate, and the roof sign's face is drawn. The geometry is
converted by Tools/car_convert.py (Blender). Run in a venv with pillow, numpy, scipy:

    python Tools/car_taxi.py [path/to/peugeot_504.glb]

-> Assets/LastLogin/Models/Peugeot504/cab_*.png
"""
import io, json, os, struct, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', 'Assets', 'LastLogin', 'Models', 'Peugeot504')
GLB = sys.argv[1] if len(sys.argv) > 1 else os.path.expanduser('~/Downloads/peugeot_504.glb')
YELLOW = np.array([0.93, 0.70, 0.12])        # taxi yellow (sRGB), at the paint's own brightness
FONT = '/System/Library/Fonts/Supplemental/Arial Bold.ttf'


def images():
    """The glb's embedded images, by index."""
    with open(GLB, 'rb') as f:
        f.read(12)
        n, _ = struct.unpack('<II', f.read(8)); j = json.loads(f.read(n))
        n, _ = struct.unpack('<II', f.read(8)); data = f.read(n)
    out = []
    for im in j['images']:
        bv = j['bufferViews'][im['bufferView']]; o = bv.get('byteOffset', 0)
        out.append(Image.open(io.BytesIO(data[o:o + bv['byteLength']])))
    return out


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def repaint(im, white=False, keep=None, ref=None, paint=YELLOW):
    """Red paint (and, on the body, the white quarters) -> taxi yellow. `ref`: the paint's
    brightness that maps to the full yellow -- the body's, for the doors too (each door texture's
    own median came out darker and its door painted brighter than the body)."""
    rgba = np.asarray(im.convert('RGBA'), dtype=np.float64) / 255
    rgb, a = rgba[..., :3], rgba[..., 3]
    mx, mn = rgb.max(-1), rgb.min(-1)
    v = mx; s = np.where(mx > 1e-4, (mx - mn) / np.maximum(mx, 1e-4), 0)
    redness = (rgb[..., 0] - np.maximum(rgb[..., 1], rgb[..., 2])) / np.maximum(mx, 1e-4)
    w = smooth(0.35, 0.6, redness) * smooth(0.05, 0.15, v) * smooth(0.3, 0.5, s)
    if ref is None: ref = np.median(v[w > 0.9]) if (w > 0.9).any() else 0.7
    repaint.ref = ref
    new = paint * np.clip(v / ref, 0, 1.15)[..., None]
    if white:
        ww = smooth(0.5, 0.68, v) * (1 - smooth(0.12, 0.22, s))
        wref = np.median(v[ww > 0.9]) if (ww > 0.9).any() else 0.85
        neww = paint * np.clip(v / wref, 0, 1.12)[..., None]
        new = np.where((ww > w)[..., None], neww, new); w = np.maximum(w, ww)
    w = w * smooth(0.55, 0.75, a)                     # never the glass
    if keep is not None: w[keep] = 0
    rgb = rgb * (1 - w[..., None]) + np.clip(new, 0, 1) * w[..., None]
    return Image.fromarray((np.dstack([rgb, a]) * 255 + 0.5).astype(np.uint8), 'RGBA')


def plate(top='TAXICAB', number='T 4127'):
    """A plain US plate, 172 x 70 px (the texture's slot), white with dark blue letters."""
    p = Image.new('RGB', (172, 70), (236, 232, 218))
    d = ImageDraw.Draw(p)
    d.rectangle((1, 1, 170, 68), outline=(40, 52, 96), width=2)
    small = ImageFont.truetype(FONT, 11); big = ImageFont.truetype(FONT, 38)
    d.text((86, 10), top, font=small, fill=(150, 30, 30), anchor='mm')
    d.text((86, 42), number, font=ImageFont.truetype(FONT, 38 if len(number) < 7 else 32), fill=(30, 42, 90), anchor='mm')
    for x in (12, 160): d.ellipse((x - 3, 7, x + 3, 13), fill=(190, 180, 150))
    return p


def sign():
    """The roof sign's face: TAXI in dark letters on a warm lit panel (its emission map too)."""
    s = Image.new('RGB', (512, 160), (250, 226, 150))
    d = ImageDraw.Draw(s)
    d.rectangle((0, 0, 511, 159), outline=(60, 45, 20), width=10)
    d.text((256, 84), 'TAXI', font=ImageFont.truetype(FONT, 118), fill=(40, 30, 18), anchor='mm')
    return s


def main():
    os.makedirs(OUT, exist_ok=True)
    im = images()
    save = lambda img, name: img.save(os.path.join(OUT, name + '.png'))
    # the body: red and white paint, then the plate (front and rear share its slot, transposed)
    body = im[21].convert('RGBA')
    keep = np.zeros((body.height, body.width), bool); keep[645:827, 888:968] = True
    body = repaint(body, white=True, keep=keep)
    ref = repaint.ref
    body.paste(plate().transpose(Image.TRANSPOSE), (893, 650))
    save(body, 'cab_body')
    save(repaint(im[9], ref=ref), 'cab_door_front')
    save(repaint(im[6], ref=ref), 'cab_door_back')
    save(im[15].convert('RGBA'), 'cab_ext')          # lights, grille, bumpers: as they were
    save(im[0].convert('RGBA'), 'cab_dash')
    save(im[12].convert('RGB'), 'cab_seat_front')
    save(im[3].convert('RGB'), 'cab_seat_back')
    save(im[18].convert('RGB'), 'cab_tyre')
    save(sign(), 'cab_sign')
    # the neighbours' cars, parked along the street: the same car in family paint, at half the
    # size (they're never seen close) -- not a cab: an ordinary plate
    for name, paint, number in (('green', np.array([0.27, 0.36, 0.28]), 'ALD 318'),
                                ('blue', np.array([0.33, 0.43, 0.56]), 'KRV 744'),
                                ('maroon', np.array([0.42, 0.15, 0.14]), 'BNT 206')):
        b2 = repaint(im[21].convert('RGBA'), white=True, keep=keep, paint=paint)
        b2.paste(plate('ALDER COUNTY', number).transpose(Image.TRANSPOSE), (893, 650))
        save(b2.resize((512, 512), Image.LANCZOS), 'cab_body_' + name)
        save(repaint(im[9], ref=ref, paint=paint).resize((512, 512), Image.LANCZOS), 'cab_door_front_' + name)
        save(repaint(im[6], ref=ref, paint=paint).resize((512, 512), Image.LANCZOS), 'cab_door_back_' + name)
    print('written to', os.path.normpath(OUT))


if __name__ == '__main__':
    main()
