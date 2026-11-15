"""Route B, "What Dad knew": the backstory of the main route's talk with Ren (Terminal.Talk in the
main game), as four things Chiro finds in Dad's basement workshop. Each says one thing, in a few
large lines, and leaves the rest to the player (and to the talk with Ren that follows):

  print_ren_note        Ren to Dad, 7/13/92: "Full session tonight. ... Don't tell Mom." (what he did)
  print_dad_statement   Dad to the sheriff: "I believe he ran away." struck through; in pencil:
                        "He never left the house." (what Dad knew)
  print_repair_log      July 14, every year: "No answer." The cursor moved once; the drive is dying.
                        "His clock still says July 13." (why, for Ren, it's still that night)
  print_ui_null_modem   Dad's beige serial cable (the user's photo), tagged "For Chi." (what to do)
  print_tag_chi         the tag itself, for the 3D cable

Everything is fictional. Uses macOS fonts (prints.py was written against Windows fonts).
Run with a Python that has numpy, Pillow and scipy:  python3 Tools/prints_routeb.py
"""
import os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

sys.path.insert(0, os.path.dirname(__file__))
from texlib import save_print, write_manifest
from prints import paper, ink_blend, crease, age

SUP = '/System/Library/Fonts/Supplemental/'
SYS = '/System/Library/Fonts/'


def font(path, size, index=0):
    return ImageFont.truetype(path, size, index=index)


TYPE = lambda s: font(SUP + 'Courier New.ttf', s)
TYPE_B = lambda s: font(SUP + 'Courier New Bold.ttf', s)
DAD = lambda s: font(SUP + 'Bradley Hand Bold.ttf', s)       # Dad's hand: upright, blunt
PENCIL = lambda s: font(SYS + 'Noteworthy.ttc', s)           # his later pencil notes


def dad_statement():
    """A carbon copy of a sheriff's witness statement: a few typed lines, the last one struck
    through, and Dad's pencil line beside it."""
    W, H = 1020, 1320
    img = paper(W, H, (240, 236, 222), yellow=0.45, seed=301)
    d = ImageDraw.Draw(img)
    form = (95, 105, 140)   # the form's printed rules, a faded blue
    d.rectangle([60, 60, W - 60, H - 60], outline=form, width=3)
    d.line([(60, 250), (W - 60, 250)], fill=form, width=2)
    for y in range(400, 1060, 64):   # statement lines
        d.line([(90, y), (W - 90, y)], fill=(185, 190, 205), width=1)

    ink = Image.new('L', (W, H), 0); hd = ImageDraw.Draw(ink)
    hd.text((W / 2, 112), "ALDER COUNTY SHERIFF'S DEPARTMENT", font=TYPE_B(34), fill=255, anchor='mm')
    hd.text((W / 2, 160), 'WITNESS STATEMENT', font=TYPE(30), fill=255, anchor='mm')
    hd.text((W / 2, 205), 'K. SATO, FATHER   -   JULY 15, 1992', font=TYPE(26), fill=255, anchor='mm')
    typed = TYPE_B(40)
    body = ['My son Ren was in his room', 'on the night of July 13.', 'In the morning he was gone.', '', 'I believe he ran away.']
    for i, l in enumerate(body):
        hd.text((100, 300 + i * 64), l, font=typed, fill=255)
    hd.text((80, 1150), 'SIGNATURE', font=TYPE(20), fill=255)
    ink = ink.filter(ImageFilter.GaussianBlur(0.7))
    img = ink_blend(img, ink, (40, 45, 70), 0.88)   # carbon copy: soft blue-black

    sig = Image.new('L', (W, H), 0); sd = ImageDraw.Draw(sig)
    sd.text((330, 1110), 'K. Sato', font=DAD(70), fill=255)
    sig = sig.filter(ImageFilter.GaussianBlur(0.6))
    img = ink_blend(img, sig, (20, 30, 110), 0.92)

    # later, in pencil, pressed hard: the line struck out, and what he couldn't say to them
    pen = Image.new('L', (W, H), 0); pd = ImageDraw.Draw(pen)
    y = 300 + 4 * 64 + 26
    pd.line([(92, y + 2), (640, y - 4)], fill=255, width=7)
    pd.line([(96, y + 10), (630, y + 4)], fill=255, width=4)
    note = Image.new('L', (900, 150), 0); nd = ImageDraw.Draw(note)
    nd.text((10, 10), 'He never left the house.', font=PENCIL(72), fill=255)
    note = note.rotate(3, resample=Image.BICUBIC, expand=True)
    pen.paste(note, (90, 700), note)
    pen = pen.filter(ImageFilter.GaussianBlur(0.9))
    img = ink_blend(img, pen, (60, 60, 66), 0.86)
    img = crease(img, 2, 307, vertical=False)
    img = age(img, 309, 0.45)
    save_print('print_dad_statement', img, (0.216, 0.279), smooth=0.1)


REN = lambda s: font(SYS + 'MarkerFelt.ttc', s)            # Ren's hand: quick, red ballpoint


def ren_note():
    """A page torn out of a spiral pad, in Ren's red ballpoint, left for Dad on the pegboard: a
    few lines and a doodle of the headset."""
    W, H = 700, 900
    img = paper(W, H, (244, 241, 228), yellow=0.3, seed=411)
    d = ImageDraw.Draw(img)
    for y in range(120, H - 20, 64):
        d.line([(0, y), (W, y)], fill=(165, 188, 215), width=2)
    rng = np.random.default_rng(413)   # the torn top edge
    edge = [(x, 18 + int(rng.integers(0, 14))) for x in range(0, W + 20, 20)]
    d.polygon([(0, 0), (W, 0)] + edge[::-1], fill=(30, 26, 24))
    ink = Image.new('L', (W, H), 0); hd = ImageDraw.Draw(ink)
    f = REN(52)
    lines = [(50, 'Dad --'), (50, 'Full session tonight.'), (50, "If it works, you're"), (50, 'the first to see.'), (50, ''), (50, "Don't tell Mom.")]
    for k, (x, l) in enumerate(lines):
        hd.text((x, 76 + k * 64), l, font=f, fill=255)
    hd.line([(50, 76 + 1 * 64 + 56), (470, 76 + 1 * 64 + 52)], fill=255, width=3)   # "tonight" underlined
    hd.text((420, 520), '-- R.  7/13', font=REN(44), fill=255)
    # the doodle: his helmet, wires up out of the crown, an arrow into a little box (the PC)
    cx, cy = 200, 700
    hd.arc([cx - 90, cy - 80, cx + 90, cy + 100], 180, 360, fill=255, width=5)
    hd.line([(cx - 90, cy + 10), (cx + 90, cy + 10)], fill=255, width=5)
    hd.rectangle([cx - 60, cy + 10, cx + 60, cy + 40], outline=255, width=4)   # visor
    for k in range(5):
        x0 = cx - 50 + k * 25
        hd.line([(x0, cy - 70 + abs(k - 2) * 8), (x0 + 10, cy - 110), (x0 - 5, cy - 130)], fill=255, width=3)
    hd.line([(cx + 110, cy), (cx + 230, cy)], fill=255, width=4)
    hd.polygon([(cx + 230, cy - 14), (cx + 258, cy), (cx + 230, cy + 14)], fill=255)
    hd.rectangle([cx + 275, cy - 50, cx + 395, cy + 40], outline=255, width=4)
    hd.rectangle([cx + 290, cy - 36, cx + 380, cy + 18], outline=255, width=3)
    ink = ink.rotate(-1.2, resample=Image.BICUBIC, fillcolor=0).filter(ImageFilter.GaussianBlur(0.6))
    img = ink_blend(img, ink, (175, 30, 30), 0.92)
    img = crease(img, 1, 417, vertical=False)
    img = age(img, 419, 0.35)
    save_print('print_ren_note', img, (0.14, 0.18), smooth=0.1)


def repair_log():
    """One page of Dad's log: the same date every year, the same answer, and one last line."""
    W, H = 840, 1180
    img = paper(W, H, (242, 238, 220), yellow=0.4, seed=331)
    d = ImageDraw.Draw(img)
    for y in range(190, H - 20, 66):
        d.line([(0, y), (W, y)], fill=(160, 185, 215), width=2)
    d.line([(118, 0), (118, H)], fill=(215, 120, 120), width=3)
    for y in range(40, H, 70):   # spiral holes
        d.ellipse([22, y, 46, y + 24], fill=(70, 62, 55))
    ink = Image.new('L', (W, H), 0); hd = ImageDraw.Draw(ink)
    hd.text((150, 70), "Ren's PC", font=DAD(64), fill=255)
    hd.line([(150, 150), (430, 146)], fill=255, width=3)
    entries = [
        ('7/14/92', 'Typed his name.'),
        ('', 'No answer.'),
        ('7/14/93', 'No answer.'),
        ('7/14/94', 'No answer.'),
        ('7/14/95', 'The cursor moved.'),
        ('7/14/96', 'No answer.'),
        ('7/14/97', 'No answer.'),
        ('7/14/98', 'The drive is dying.'),
        ('', 'No answer.'),
    ]
    f = DAD(42)
    for i, (date, text) in enumerate(entries):
        y = 198 + i * 66
        if date:
            hd.text((140, y), date, font=f, fill=255)
        hd.text((340, y), text, font=f, fill=255)
    ink = ink.rotate(-0.6, resample=Image.BICUBIC, fillcolor=0).filter(ImageFilter.GaussianBlur(0.6))
    img = ink_blend(img, ink, (25, 30, 60), 0.93)
    # the last line apart, lower down, in pencil
    pen = Image.new('L', (W, H), 0); pd = ImageDraw.Draw(pen)
    pd.text((160, 880), 'His clock still says', font=PENCIL(56), fill=255)
    pd.text((300, 960), 'July 13.', font=PENCIL(64), fill=255)
    pen = pen.rotate(-1.5, resample=Image.BICUBIC, fillcolor=0).filter(ImageFilter.GaussianBlur(0.8))
    img = ink_blend(img, pen, (60, 60, 66), 0.86)
    img = age(img, 337, 0.35)
    save_print('print_repair_log', img, (0.15, 0.21), smooth=0.1)


TAG_BG = (232, 214, 160)


def tag_chi():
    """Dad's masking-tape tag, "For Chi.", for the 3D cable (lies on the JUNK box by it)."""
    W, H = 400, 160
    img = paper(W, H, TAG_BG, yellow=0.15, seed=441, grain=6)
    ink = Image.new('L', (W, H), 0); hd = ImageDraw.Draw(ink)
    hd.text((W / 2, H / 2), 'For Chi.', font=DAD(84), fill=255, anchor='mm')
    ink = ink.filter(ImageFilter.GaussianBlur(0.7))
    img = ink_blend(img, ink, (25, 25, 30), 0.95)
    save_print('print_tag_chi', img, (0.06, 0.024), smooth=0.1)


def null_modem_ui():
    """Dad's cable, for the viewer: the user's reference photo of a beige DB-9 serial cable
    (SourceArt/serial_cable_ref.png), warmed and softened toward the house's painted look, with
    his masking-tape tag on the loop: For Chi."""
    src = os.path.join(os.path.dirname(__file__), '..', 'SourceArt', 'serial_cable_ref.png')
    img = Image.open(src).convert('RGB').resize((900, 900), Image.LANCZOS)
    a = np.asarray(img, float) / 255
    a = a * np.array([1.0, 0.97, 0.9]) + np.array([0.02, 0.01, 0.0])   # warm, like the workshop lamp
    a = 0.5 + (a - 0.5) * 0.92
    img = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.ModeFilter(3))
    tape = Image.new('RGBA', (300, 120), TAG_BG + (255,))
    td = ImageDraw.Draw(tape)
    td.text((150, 60), 'For Chi.', font=DAD(64), fill=(25, 25, 30, 255), anchor='mm')
    tape = tape.rotate(-14, resample=Image.BICUBIC, expand=True)
    img.paste(tape, (500, 300), tape)   # wrapped round the right-hand loop
    img = age(img, 437, 0.2)
    save_print('print_ui_null_modem', img, (0.3, 0.3), smooth=0.1)


def main():
    ren_note()
    dad_statement()
    repair_log()
    tag_chi()
    null_modem_ui()
    write_manifest()


if __name__ == '__main__':
    main()
