"""The Last Login logo's sound (user, 2026-11-13: "use these two ... to compose the SFX for The Last
Login logo. Act like a sound composer"): built from `SFX_Last Login/Techno Buzzing.mp3` (a steady
electrical buzz: hiss on top, 60 Hz mains hum under it) and `SFX_Last Login/Keyboard typing -
Logo.mp3` (keystrokes, a few heavy ones), on the logo's picture
(Assets/Logos/TheLastLogin_MotionLogo_4x3_clean_1440x1080p60.mp4, the revised clean cut), which LogoIntro stops at 7.0 s and
keeps as the title. The beats, read off its frames:

  0.50       a cursor blinks on                  a soft key tick; the hum wakes, muffled
  0.60-0.95  it stretches to a line, the box     the buzz opens up (low-pass -> full), rising
             opens
  1.00-1.43  THE LAST types on, fast             eight light keystrokes, on the letters
  1.67-2.33  L, O, G, I, N -- one a 1/6 s         five heavy keystrokes, one a letter
  2.50       the last step                       ENTER: the heaviest key
  2.5-3.4    it holds                            the buzz, steady
  3.43-5.17  eight one-frame glitches            a stuttered burst of the buzz on each, pitched up
  5.55-5.81  the big glitch: copies smear, the   the buzz chopped at 30 Hz, its pitch jumping,
             coloured bars form                  rising -- then a hard cut
  5.84       settled                             the buzz an octave and more down, an impact
                                                 ringing out: the power settling
  7.0-       the title holds (START comes up)    a quiet muffled hum, fading out by ~12 s (the
                                                 rain comes back over it)

Writes Assets/LastLogin/Resources/Sfx/logo_lastlogin.wav (LogoIntro plays it with the logo) and
Snapshots/logo_lastlogin_preview.mp4 (the picture, held from 7.0 s as in the game, with the sound).
Run with Blender's Python (audaspace reads the mp3s, does the filters):
    "C:/Program Files/Blender Foundation/Blender 5.0/blender.exe" -b --factory-startup --python Tools/logo_audio_lastlogin.py
"""
import os, wave
import numpy as np
import aud

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SFX = os.path.join(ROOT, "SFX_Last Login")
VIDEO = os.path.join(ROOT, "Assets", "Logos", "TheLastLogin_MotionLogo_4x3_clean_1440x1080p60.mp4")   # (the revised cut: same timing)
OUT = os.path.join(ROOT, "Assets", "LastLogin", "Resources", "Sfx", "logo_lastlogin.wav")
PREVIEW = os.path.join(ROOT, "Snapshots", "logo_lastlogin_preview.mp4")
R = 48000
LENGTH = 12.5
HOLD_AT = 7.0
rng = np.random.default_rng(1993)


def load(name, process=None):
    s = aud.Sound(os.path.join(SFX, name)).rechannel(1).resample(R, False)
    if process: s = process(s)
    return np.asarray(s.data(), dtype=np.float32)[:, 0]


buzz = load("Techno Buzzing.mp3")
buzz_lp = load("Techno Buzzing.mp3", lambda s: s.lowpass(260, 0.7))       # the hum, muffled
buzz_deep = load("Techno Buzzing.mp3", lambda s: s.lowpass(900, 0.7))     # for the impact (pitched down)
keys = load("Keyboard typing - Logo.mp3")
# the buzz is nearly all hiss (its centre ~8 kHz): low-passed, almost nothing is left -- the muffled
# layers are brought up to the full buzz's level, so the hum is heard where it's used
def rms(x): return float(np.sqrt((x[int(1 * R):int(13 * R)] ** 2).mean()))
buzz_lp *= rms(buzz) / rms(buzz_lp)
buzz_deep *= rms(buzz) / rms(buzz_deep)

mix = np.zeros(int(LENGTH * R), np.float32)


def db(x): return 10 ** (x / 20)


def place(x, at, gain=0.0):
    i = int(round(at * R))
    if i < 0: x, i = x[-i:], 0
    n = min(len(x), len(mix) - i)
    if n > 0: mix[i:i + n] += x[:n] * db(gain)


def env(points, n, t0=0.0):
    """Gain in dB at (s, dB) points -> a curve n samples long from t0."""
    t = t0 + np.arange(n) / R
    tv, dv = zip(*points)
    return db(np.interp(t, tv, dv)).astype(np.float32)


def edges(x, a=0.003, b=0.003):
    x = x.copy(); na, nb = int(a * R), int(b * R)
    if na: x[:na] *= np.linspace(0, 1, na)
    if nb: x[-nb:] *= np.linspace(1, 0, nb)
    return x


def pitch(x, k):
    """Resampled by k (k > 1 up, shorter)."""
    idx = np.arange(0, len(x) - 1, k)
    return np.interp(idx, np.arange(len(x)), x).astype(np.float32)


# ---- the keystrokes: sliced from the typing at its transients, sorted light and heavy
h = int(0.01 * R)
e = np.array([np.sqrt((keys[i:i + h] ** 2).mean()) for i in range(0, len(keys) - h, h)])
edb = 20 * np.log10(e + 1e-9)
base = np.convolve(edb, np.ones(15) / 15, "same")
on = [k for k in range(1, len(edb)) if edb[k] - base[k] > 6 and edb[k] > edb[k - 1] + 4 and edb[k] > -45]
ons = []
for k in on:
    if not ons or k - ons[-1] > 4: ons.append(k)
strokes = []
for j, k in enumerate(ons):
    t0 = k * 0.01 - 0.006
    nxt = ons[j + 1] * 0.01 - 0.006 if j + 1 < len(ons) else t0 + 0.12
    t1 = min(t0 + 0.11, nxt)
    if t1 - t0 < 0.04: continue
    x = keys[int(t0 * R):int(t1 * R)]
    x = edges(x, 0.002, min(0.03, (t1 - t0) / 3))
    strokes.append((float(edb[k]), x))
strokes.sort(key=lambda s: s[0])
heavy = [x for lv, x in strokes if lv >= -24]
light = [x for lv, x in strokes if -40 <= lv < -24]
print(f"keystrokes: {len(light)} light, {len(heavy)} heavy")


def norm(x, peak_db):
    return x * (db(peak_db) / (np.abs(x).max() + 1e-9))


def key(at, kind, gain=0.0, k=1.0):
    pool = heavy if kind == "heavy" else light
    x = pool[rng.integers(len(pool))]
    if k != 1.0: x = pitch(x, k)
    place(norm(x, -6 if kind == "heavy" else -10), at, gain)


# the cursor: a soft tick
key(0.50, "light", -8, 1.15)
# THE LAST, fast, on its letters (the picture adds them in steps)
for t in [1.00, 1.05, 1.10, 1.17, 1.22, 1.27, 1.33, 1.43]:
    key(t + rng.uniform(-0.006, 0.006), "light", rng.uniform(-3, 0), rng.uniform(0.96, 1.05))
# L O G I N: heavy, one a letter
for j, t in enumerate([1.67, 1.83, 2.00, 2.17, 2.33]):
    key(t, "heavy", -1.5 + j * 0.3, 1.0 - 0.015 * j)
# ENTER
enter = max(heavy, key=lambda x: np.abs(x).max())
place(norm(pitch(enter, 0.92), -3), 2.50)
place(norm(pitch(enter, 0.6), -9), 2.505)          # a little weight under it

# ---- the buzz bed: muffled as the cursor wakes, opening up as the line and box are drawn
B0 = 1.0                                          # (the buzz file's first second swells in)
n = len(mix)
bed_full = buzz[int(B0 * R):int(B0 * R) + n]
bed_lp = buzz_lp[int(B0 * R):int(B0 * R) + n]
if len(bed_full) < n:                             # (longer than the file: not needed at 12.5 s)
    bed_full = np.pad(bed_full, (0, n - len(bed_full))); bed_lp = np.pad(bed_lp, (0, n - len(bed_lp)))
lp_gain = env([(0.0, -60), (0.45, -22), (0.6, -14), (1.0, -16), (2.6, -16), (5.5, -16), (5.55, -40),
               (5.84, -40), (5.91, -12), (6.6, -14), (HOLD_AT, -17), (9.0, -22), (LENGTH - 0.3, -60)], n)
full_gain = env([(0.0, -60), (0.55, -40), (0.95, -14), (1.0, -16), (2.45, -18), (2.6, -12), (3.4, -13),
                 (5.25, -12), (5.5, -10), (5.55, -60), (5.84, -60), (5.91, -24), (6.8, -40), (HOLD_AT, -60)], n)
# ducked a little under each keystroke run (the typing on top)
duck = env([(0, 0), (0.98, 0), (1.0, -4), (1.45, -4), (1.6, -2), (2.4, -3), (2.6, 0), (LENGTH, 0)], n)
mix += (bed_lp * lp_gain + bed_full * full_gain) * duck

# ---- the glitches: a stuttered, pitched-up burst of the buzz on each one-frame glitch
for j, t in enumerate([3.43, 3.67, 3.93, 4.17, 4.43, 4.67, 4.93, 5.17]):   # (their frames, read at 1/30 s)
    length = rng.uniform(0.05, 0.085)
    src = int(rng.uniform(2, 12) * R)
    x = pitch(buzz[src:src + int(length * R * 2)], rng.uniform(1.25, 1.7))[:int(length * R)]
    gate = (np.sin(2 * np.pi * rng.uniform(55, 80) * np.arange(len(x)) / R) > -0.3).astype(np.float32)
    x = edges(x * gate, 0.002, 0.012)
    place(norm(x, -9 + j * 0.4), t - 0.01)
    # the bed dips for the burst, as if the power blinked
    i0, i1 = int((t - 0.01) * R), int((t + length) * R)
    mix[i0:i1] *= 0.6

# ---- the big glitch (5.55-5.81): the buzz chopped at 30 Hz, its pitch jumping, rising; a hard cut
t, end = 5.55, 5.81
while t < end:
    chop = 1 / 30
    on_len = chop * rng.uniform(0.45, 0.7)
    k = rng.uniform(0.7, 1.9) * (1 + 0.6 * (t - 5.55) / (end - 5.55))
    src = int(rng.uniform(2, 12) * R)
    x = pitch(buzz[src:src + int(on_len * R * 3)], k)[:int(on_len * R)]
    x = edges(x, 0.0015, 0.004)
    place(norm(x, -7 + 4 * (t - 5.55) / (end - 5.55)), t)
    t += chop
cut0, cut1 = int(end * R), int(5.84 * R)
mix[cut0:cut1] *= 0.0                              # the hard cut: a beat of nothing

# ---- settled (5.84): the buzz far down, an impact ringing out -- the power settling
imp = pitch(buzz_deep[int(3 * R):int(9 * R)], 0.42)[:int(2.4 * R)]
imp = edges(imp, 0.004, 0.2) * np.exp(-np.arange(len(imp)) / R / 0.55).astype(np.float32)
place(norm(imp, -4), 5.84)
sub = pitch(buzz_lp[int(3 * R):int(9 * R)], 0.5)[:int(1.6 * R)]
sub = edges(sub, 0.004, 0.3) * np.exp(-np.arange(len(sub)) / R / 0.4).astype(np.float32)
place(norm(sub, -8), 5.84)

# ---- master: no DC, a soft limit, peak -1 dBFS, silent at the very end
mix -= mix.mean()
mix = np.tanh(mix * 1.2) / np.tanh(1.2)
mix *= db(-1) / np.abs(mix).max()
mix[-int(0.3 * R):] *= np.linspace(1, 0, int(0.3 * R))
stereo = np.stack([mix, mix], axis=1)
os.makedirs(os.path.dirname(OUT), exist_ok=True)
with wave.open(OUT, "wb") as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(R)
    w.writeframes((np.clip(stereo, -1, 1) * 32767).astype("<i2").tobytes())
act = mix[:int(6.5 * R)]
print(f"wrote {OUT}  {len(mix) / R:.2f}s  rms (to 6.5 s) {20 * np.log10(np.sqrt((act ** 2).mean()) + 1e-9):.1f} dB")

# ---- a preview with the picture: the logo to 7.0 s, then held there as the game does
try:
    import bpy
    sc = bpy.context.scene
    sc.render.fps = 60
    sc.render.resolution_x, sc.render.resolution_y = 1440, 1080
    sc.render.resolution_percentage = 50
    se = sc.sequence_editor_create()
    coll = se.strips if hasattr(se, "strips") else se.sequences
    for old in list(coll): coll.remove(old)
    hold_f = int(HOLD_AT * 60)
    a = coll.new_movie("logo", VIDEO, 1, 1)
    a.frame_final_duration = hold_f
    b = coll.new_movie("held", VIDEO, 2, 1 + hold_f)
    b.frame_offset_start = hold_f                  # (its first frame: the held one)
    b.frame_final_duration = 1
    b.frame_final_end = int(LENGTH * 60)           # stretched: a still
    coll.new_sound("sound", OUT, 3, 1)
    sc.frame_start, sc.frame_end = 1, int(LENGTH * 60)
    if hasattr(sc.render.image_settings, "media_type"): sc.render.image_settings.media_type = "VIDEO"
    sc.render.image_settings.file_format = "FFMPEG"
    sc.render.ffmpeg.format = "MPEG4"; sc.render.ffmpeg.codec = "H264"
    sc.render.ffmpeg.audio_codec = "AAC"; sc.render.ffmpeg.audio_bitrate = 192; sc.render.ffmpeg.audio_channels = "STEREO"
    sc.render.filepath = PREVIEW
    bpy.ops.render.render(animation=True)
    print("preview", PREVIEW)
except Exception as ex:
    print("no preview:", ex)
