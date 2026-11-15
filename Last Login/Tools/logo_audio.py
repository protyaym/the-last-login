"""The IlluminatiGames logo's sound (user, 2026-11-13: "use this audio to compose the sound for the
Illuminati games logo ... act like an audio producer"): the 38 s cue `SFX_Last Login/Illuminati
logo.mp3` cut to the 8.6 s logo (Assets/Logos/IlluminatiGames_Logo_4x3_1080p60.mp4) and its fade
to black, its events on the picture's:

  picture (video s)                      sound (cue s -> where it lands)
  0.5-1.25 a wireframe draws itself      the cue's opening Eb pad, faded up (from 1.15)
  1.35     the solid eye snaps in        the big low entry (2.50) -- lands on the snap
  2.1      the iris forms                (the low cluster carries on, settling back 5 dB)
  3.0-5.5  rings ripple outward          the low cluster, held under them, eased off into the swell
  5.70     white flash                   a reverse swell of the bright hit (7.67) into the hit, the low
                                           entry again under it for weight
  6.10     cut to dark                   all of it dropped away: a breath of near-silence
  6.20     ILLUMINATI GAMES revealed     the cue's closing double accent (30.60) -- the loudest
                                           moment -- with its other low entry (28.55) as a boom,
  6.2-8.58 the logo holds                  ringing out (to 33.9) over the plain Eb drone (34.6-)
  8.58-9.68 LogoIntro fades it to black   everything fades out with the picture

The whole cue sits on one Eb drone (~78 Hz; the low entries add a dark cluster round it), so the
splices stay in key. Peak -1 dBFS. Writes Assets/LastLogin/Resources/Sfx/logo_illuminati.wav
(LogoIntro plays it with the first logo, in step with the video) and a preview with the picture,
Snapshots/logo_illuminati_preview.mp4. Run with Blender's Python (audaspace reads the mp3):
    "C:/Program Files/Blender Foundation/Blender 5.0/blender.exe" -b --factory-startup --python Tools/logo_audio.py
"""
import os, wave
import numpy as np
import aud

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "SFX_Last Login", "Illuminati logo.mp3")
VIDEO = os.path.join(ROOT, "Assets", "Logos", "IlluminatiGames_Logo_4x3_1080p60.mp4")
OUT = os.path.join(ROOT, "Assets", "LastLogin", "Resources", "Sfx", "logo_illuminati.wav")
PREVIEW = os.path.join(ROOT, "Snapshots", "logo_illuminati_preview.mp4")

s = aud.Sound(SRC)
R = int(s.specs[0])
src = np.asarray(s.data(), dtype=np.float32)
if src.ndim == 1: src = np.repeat(src[:, None], 2, axis=1)

LENGTH = 9.8                       # the logo, its fade to black (1.1 s) and the black after it (0.3)
mix = np.zeros((int(LENGTH * R), 2), np.float32)


def seg(t0, t1):
    return src[int(t0 * R):int(t1 * R)].copy()


def ramp(n, up=True, curve=2.0):
    k = np.linspace(0, 1, n) if up else np.linspace(1, 0, n)
    return (k ** curve)[:, None]


def fade(x, fin=0.0, fout=0.0, cin=2.0, cout=2.0):
    a, b = int(fin * R), int(fout * R)
    if a: x[:a] *= ramp(a, True, cin)
    if b: x[-b:] *= ramp(b, False, cout)
    return x


def place(x, at, gain_db=0.0):
    i = int(at * R)
    n = min(len(x), len(mix) - i)
    mix[i:i + n] += x[:n] * (10 ** (gain_db / 20))


def automate(x, start_v, points):
    """Gain automation on a placed clip: (video s, dB) points, linear in dB between them."""
    t = start_v + np.arange(len(x)) / R
    tv, dv = zip(*points)
    g = 10 ** (np.interp(t, tv, dv) / 20)
    return x * g[:, None].astype(np.float32)


# The cue's attacks, measured in 10 ms steps: the low entry swells in at 2.50 (+9 dB in 50 ms; a
# brighter accent rides it at 2.80); the bright hit is a ~30 ms click at 7.67; the closing accent
# is a double hit at 30.60 / 30.72; a second low entry at 28.55.
# The shape (a sting builds to its last moment): the snap lands hard, the rings sit back under the
# picture, the flash hits with weight, and the reveal is the loudest thing, ringing out.

# A: the opening pad into the low entry, synced on the eye's snap (cue 2.50 -> video 1.35)
A0 = 2.50 - 1.35
a = fade(seg(A0, A0 + 5.75), fin=0.7, fout=0.35, cin=1.5, cout=1.5)            # video 0 -> 5.75
a = automate(a, 0.0, [(0, 0), (1.45, 0), (2.6, -5), (4.9, -5), (5.45, -12), (5.68, -32)])   # the rings run to 5.5
place(a, 0.0)
# the cue's first low section ends at video ~4.6 while the rings still run: its second one (cue 9.2-,
# the same chord) crossfaded in under them, carrying into the swell
a2 = fade(seg(9.2, 9.2 + 1.5), fin=0.45, fout=0.2, cin=1.0)
a2 = automate(a2, 4.25, [(4.25, -6), (4.95, -6), (5.45, -13), (5.68, -32)])
place(a2, 4.25)

# B: the flash (video 5.70). A reverse swell of the bright hit's ring building into it, the hit
# (cue 7.67) and under it the low entry again (cue 2.50) for weight; all cut away on the dark (6.10)
hit_at = 5.70
ring = seg(7.69, 8.60)[::-1].copy()
ring = fade(ring, fin=0.55, fout=0.0, cin=2.5)
place(ring, hit_at - len(ring) / R, -1.0)
b = fade(seg(7.64, 8.60), fin=0.004, fout=0.15)
b = automate(b, hit_at - 0.03, [(5.67, 2), (6.08, 2), (6.14, -18), (6.6, -40)])
place(b, hit_at - 0.03)
lo = fade(seg(2.48, 3.40), fin=0.004, fout=0.05)
lo = automate(lo, hit_at - 0.02, [(5.68, -1), (6.06, -3), (6.13, -30), (6.6, -45)])
place(lo, hit_at - 0.02)

# C: the reveal -- the cue's closing double accent on ILLUMINATI GAMES (cue 30.60 -> video 6.20),
# ringing out; under it the cue's other low entry (cue 28.55) for the boom, dying away
C0 = 30.60 - 6.20
c = fade(seg(30.57, 33.90), fin=0.01, fout=0.0)
start_c = 30.57 - C0
c = automate(c, start_c, [(start_c, 4), (6.7, 3), (8.5, 3), (9.6, -45)])     # out with the picture
place(c, start_c)
boom = fade(seg(28.53, 30.40), fin=0.004, fout=0.6)
boom = automate(boom, 6.18, [(6.18, -2), (6.9, -8), (7.9, -20), (8.05, -45)])
place(boom, 6.18)

# D: the plain Eb drone under the hold, from the cue's last bars, so the ring-out isn't thin
d = fade(seg(34.6, 34.6 + 3.4), fin=0.9, fout=0.0, cin=1.5)
d = automate(d, 6.5, [(6.5, -5), (8.5, -5), (9.6, -45)])
place(d, 6.5)

# master: no DC, a soft limit, peak at -1 dBFS, the very end silent
mix -= mix.mean(axis=0)
mix = np.tanh(mix * 1.15) / np.tanh(1.15)
mix *= 10 ** (-1 / 20) / np.abs(mix).max()
mix[-int(0.15 * R):] *= ramp(int(0.15 * R), False, 1.0)
os.makedirs(os.path.dirname(OUT), exist_ok=True)
with wave.open(OUT, "wb") as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(R)
    w.writeframes((np.clip(mix, -1, 1) * 32767).astype("<i2").tobytes())
rms = 20 * np.log10(np.sqrt((mix ** 2).mean()) + 1e-9)
print(f"wrote {OUT}  {len(mix) / R:.2f}s  rms {rms:.1f} dB")

# a preview with the picture, to listen to it in sync (the logo, then black for the fade's length)
try:
    import bpy
    sc = bpy.context.scene
    sc.render.fps = 60
    sc.render.resolution_x, sc.render.resolution_y = 1440, 1080
    sc.render.resolution_percentage = 50
    se = sc.sequence_editor_create()
    coll = se.strips if hasattr(se, "strips") else se.sequences
    for old in list(coll): coll.remove(old)
    coll.new_movie("logo", VIDEO, 1, 1)
    coll.new_sound("sound", OUT, 2, 1)
    sc.frame_start, sc.frame_end = 1, int(LENGTH * 60)
    if hasattr(sc.render.image_settings, "media_type"): sc.render.image_settings.media_type = "VIDEO"   # (Blender 5)
    sc.render.image_settings.file_format = "FFMPEG"
    sc.render.ffmpeg.format = "MPEG4"
    sc.render.ffmpeg.codec = "H264"
    sc.render.ffmpeg.audio_codec = "AAC"
    sc.render.ffmpeg.audio_bitrate = 192
    sc.render.ffmpeg.audio_channels = "STEREO"
    sc.render.filepath = PREVIEW
    bpy.ops.render.render(animation=True)
    print("preview", PREVIEW)
except Exception as e:
    print("no preview:", e)
