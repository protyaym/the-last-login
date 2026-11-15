"""The game's sound effects from the user's SFX library (SFX_Last Login/*.mp3, left untouched):
trimmed, faded, looped and sliced into Assets/LastLogin/Resources/Sfx/*.wav, which Scripts/Sfx.cs
plays by name.

No ffmpeg or numpy on this PC: run it with Blender's Python (audaspace decodes the mp3s):
    "C:/Program Files/Blender Foundation/Blender 5.0/blender.exe" --background --factory-startup --python Tools/sfx_prepare.py
"""
import os, wave
import numpy as np
import aud

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "SFX_Last Login")
OUT = os.path.join(ROOT, "Assets", "LastLogin", "Resources", "Sfx")
os.makedirs(OUT, exist_ok=True)


def load(name):
    s = aud.Sound(os.path.join(SRC, name))
    a = np.asarray(s.data(), dtype=np.float32)
    if a.ndim == 1:
        a = a[:, None]
    return a, int(s.specs[0])


def cut(a, rate, t0, t1=None):
    return a[int(t0 * rate): (len(a) if t1 is None else int(t1 * rate))].copy()


def fade(a, rate, fin=0.005, fout=0.02):
    n_in, n_out = int(fin * rate), int(fout * rate)
    if n_in:
        a[:n_in] *= np.linspace(0, 1, n_in)[:, None]
    if n_out:
        a[-n_out:] *= np.linspace(1, 0, n_out)[:, None] ** 2
    return a


def peak(a, db=-1.0):
    """Normalised to `db` dBFS peak (the library's levels are all over the place; Sfx.cs sets each one's level)."""
    m = np.abs(a).max()
    return a * (10 ** (db / 20) / m) if m > 0 else a


def loop(a, rate, xfade):
    """A seamless loop: its last `xfade` seconds crossfaded (equal power) into its first."""
    n = int(xfade * rate)
    head, body, tail = a[:n], a[n:-n], a[-n:]
    k = np.linspace(0, 1, n)[:, None]
    return np.concatenate([body, tail * np.cos(k * np.pi / 2) + head * np.sin(k * np.pi / 2)])


def write(name, a, rate):
    a = np.clip(a, -1, 1)
    pcm = (a * 32767).astype("<i2")
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(a.shape[1]); w.setsampwidth(2); w.setframerate(rate)
        w.writeframes(pcm.tobytes())
    print(f"  {name}.wav  {len(a) / rate:.2f}s  {a.shape[1]}ch  {rate}Hz")


def steps(name, out, rel_db, min_gap, max_len, pre=0.015):
    """Single footsteps sliced at their onsets (an envelope over 10 ms frames rising `rel_db` above
    the file's quiet floor), each up to `max_len` s, faded out: Footsteps.cs plays one per stride."""
    a, rate = load(name)
    mono = np.abs(a).mean(axis=1)
    hop = int(0.01 * rate)
    env = np.array([np.sqrt((mono[i:i + hop] ** 2).mean()) for i in range(0, len(mono) - hop, hop)])
    db = 20 * np.log10(env + 1e-9)
    floor = max(np.percentile(db, 30), -70.0)
    onsets, last = [], -1e9
    for i in range(1, len(db)):
        t = i * 0.01
        if db[i] > floor + rel_db and db[i - 1] <= floor + rel_db and t - last >= min_gap:
            onsets.append(t); last = t
    count = 0
    for j, t in enumerate(onsets):
        t0 = max(0.0, t - pre)
        t1 = min(t0 + max_len, onsets[j + 1] - pre if j + 1 < len(onsets) else len(a) / rate)
        s = cut(a, rate, t0, t1)
        if len(s) < 0.08 * rate:
            continue
        count += 1
        write(f"{out}_{count}", peak(fade(s, rate, 0.003, min(0.08, (t1 - t0) / 2))), rate)
    print(f"  {name}: {count} steps (floor {floor:.0f} dB)")


print("SFX ->", OUT)

# the rain and wind, the street's (and, muffled, the house's) ambience: the whole 3:16, looped
a, r = load("Rain + Wind.mp3")
write("rain_wind", peak(loop(cut(a, r, 0.0, 195.5), r, 4.0), -3), r)

# the cab pulling away from the kerb
a, r = load("Car driving away.mp3")
write("cab_away", peak(fade(a, r, 0.01, 0.6)), r)

# a door opening (the front door, Ren's, the basement's)
a, r = load("Door Opening.mp3")
write("door_open", peak(fade(a, r, 0.003, 0.3)), r)

# the newspaper cutting opening and folding; notes and sheets of paper
a, r = load("Paper folding.mp3")
write("paper", peak(fade(cut(a, r, 0.03, 0.9), r, 0.003, 0.15)), r)

# a book (Theory of Digitization, Dad's log)
a, r = load("Book Opening.mp3")
write("book_open", peak(fade(cut(a, r, 0.12), r, 0.003, 0.1)), r)
a, r = load("Book Closing.mp3")
write("book_close", peak(fade(cut(a, r, 0.03, 0.55), r, 0.003, 0.15)), r)

# an object picked up (the family photo, the headset, the cable) or set down again
a, r = load("Picking up Object (Photo Frame).mp3")
write("pickup", peak(fade(cut(a, r, 0.28, 1.3), r, 0.003, 0.3)), r)

# the torch coming to hand: 7 s of silence first, a click at 8.5 s (not wanted: it isn't switched on)
a, r = load("Picking up a flashlight (cut short).mp3")
write("torch_take", peak(fade(cut(a, r, 6.92, 8.42), r, 0.01, 0.12)), r)

# a switch: the torch's, Ren's PC's power button, the fuse box's levers
a, r = load("Turn on Turn off.mp3")
write("switch", peak(fade(cut(a, r, 0.04, 0.55), r, 0.002, 0.08)), r)

# the house's lights coming back on (the fuse box): switches and a stutter, ~2.5 s
a, r = load("Turning on and turning off lights.mp3")
write("lights_on", peak(fade(cut(a, r, 0.08), r, 0.003, 0.3)), r)

# the power giving out as Ren's PC boots: the buzz builds (6.5-8.5 s), the pop at 8.75 s comes
# when the lights die (HouseLights.PowerFail's 2.3 s), the wiring crackles on, fades by 8 s
a, r = load("Electricity failure.mp3")
write("power_fail", peak(fade(cut(a, r, 6.45, 14.5), r, 0.4, 1.6)), r)

# Ren's PC: its boot (0-12 s) runs on into a hum that loops (12-78 s; the file winds down after).
# The hum's loop starts where the boot file ends, so the two play back to back seamlessly.
a, r = load("Compuer Sounds.mp3")
X = 3.0
boot = cut(a, r, 0.0, 12.0 + X)
hum = cut(a, r, 12.0, 78.0)
n = int(X * r)
k = np.linspace(0, 1, n)[:, None]
hum_loop = np.concatenate([hum[n:-n], hum[-n:] * np.cos(k * np.pi / 2) + hum[:n] * np.sin(k * np.pi / 2)])
g = 10 ** (-1 / 20) / max(np.abs(boot).max(), np.abs(hum_loop).max())
write("computer_boot", fade(boot * g, r, 0.02, 0.0), r)
write("computer_hum", hum_loop * g, r)

# the machine failing on the screen (the surge, the picture going unsteady)
a, r = load("Computer glitching.mp3")
write("glitch", peak(fade(cut(a, r, 0.18), r, 0.003, 0.2)), r)

# Chiro typing her lines on Ren's keyboard (looped while she types)
a, r = load("Typing sound.mp3")
write("typing", peak(loop(cut(a, r, 0.2, 7.85), r, 0.25)), r)

# her bag's flap (on the street, and by Ren's desk)
a, r = load("Backpack opening  closing.mp3")
write("bag", peak(fade(a, r, 0.003, 0.08)), r)

# the chime as a task is done (the long tail faded by 7 s)
a, r = load("After task is complete.mp3")
write("task_done", peak(fade(cut(a, r, 0.27, 7.5), r, 0.005, 2.5)), r)

# Ren's PC failing (user, 2026-11-13: realistic, concerning -- no sparks): the drive's own head
# seeks from the PC recording (sharp ~2 kHz ticks dying in ~20 ms), high-passed off its fan;
# a heavier mechanical clunk; an arc's sputtering crackle and a small one from the electricity recording
def slice_hp(name, t0, t1, hp, gain_db=-1.0, fin=0.002, fout=0.02):
    s = aud.Sound(os.path.join(SRC, name)).highpass(hp, 0.7)
    rate = int(s.specs[0])
    a = np.asarray(s.data(), dtype=np.float32)
    if a.ndim == 1: a = a[:, None]
    return peak(fade(cut(a, rate, t0, t1), rate, fin, fout), gain_db), rate
for j, t in enumerate([16.21, 20.85, 27.29, 28.285, 39.595, 42.46, 48.82, 51.82, 57.085, 3.69, 3.795, 74.565]):
    x, r = slice_hp("Compuer Sounds.mp3", t - 0.004, t + 0.07, 350, fout=0.035)
    write(f"disk_click_{j + 1}", x, r)
x, r = slice_hp("Compuer Sounds.mp3", 76.575 - 0.004, 76.575 + 0.12, 200, fout=0.06)
write("disk_clunk", x, r)
x, r = slice_hp("Electricity failure.mp3", 12.595, 13.06, 120, fout=0.05)
write("arc", x, r)
x, r = slice_hp("Electricity failure.mp3", 19.055, 19.16, 150, fout=0.03)
write("arc_small", x, r)

# footsteps: single steps, one per stride
steps("Walking on Wooden Floor.mp3", "step_wood", rel_db=25, min_gap=0.3, max_len=0.45)
steps("Walking (soft).mp3", "step_soft", rel_db=6, min_gap=0.35, max_len=0.42)
print("done")
