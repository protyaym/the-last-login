"""The inventory's and viewer's titles, lettered in the Gazette's face instead of the engine's plain
sans (instructions P6a): Assets/LastLogin/Resources/UiLabels/<slug>.png, each 1024 x 128 (a fixed
shape: the importer may rescale a texture, this keeps the aspect), cream on a soft dark halo. A
name with no picture falls back to plain text (Inventory.TitleArt).

    python Tools/ui_labels.py        (a venv with pillow; macOS for the font)
"""
import os, re
from PIL import Image, ImageDraw, ImageFont, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', 'Assets', 'LastLogin', 'Resources', 'UiLabels')
FACE = '/System/Library/Fonts/Supplemental/Hoefler Text.ttc'
if not os.path.exists(FACE): FACE = '/System/Library/Fonts/Hoefler Text.ttc'
NAMES = ['The Last Login', 'Torch', "Ren's Note", 'Theory of Digitization', "Ren's Headset", 'Headset Drawing', 'Family Photo',
         'Fuse Box', 'Connect the laptop', 'Paused', 'Settings']
W, H = 1024, 128


def slug(name):
    return re.sub(r'[^a-z0-9]+', '_', name.lower()).strip('_')


def main():
    os.makedirs(OUT, exist_ok=True)
    for name in NAMES:
        text = name.replace("'", '’')
        size = 96
        font = ImageFont.truetype(FACE, size, index=1)
        probe = ImageDraw.Draw(Image.new('L', (W, H)))
        while probe.textlength(text, font=font) > W - 60:
            size -= 2
            font = ImageFont.truetype(FACE, size, index=1)
        a = Image.new('L', (W, H), 0)
        ImageDraw.Draw(a).text((W / 2, H / 2 - 2), text, font=font, fill=255, anchor='mm')
        halo = a.filter(ImageFilter.GaussianBlur(7)).point(lambda v: min(255, int(v * 1.5)))
        im = Image.new('RGBA', (W, H), (20, 12, 16, 0))
        im.putalpha(halo.point(lambda v: int(v * 0.72)))
        ink = Image.new('RGBA', (W, H), (243, 231, 201, 255))
        ink.putalpha(a)
        im.alpha_composite(ink)
        im.save(os.path.join(OUT, slug(name) + '.png'))
    print(len(NAMES), 'labels')


if __name__ == '__main__':
    main()
