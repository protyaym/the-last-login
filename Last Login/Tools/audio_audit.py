"""Reads an audio audit (Scripts/AudioAudit.cs: journey.wav + events.tsv + layers.tsv, recorded
while its AuditPlayer played the chapter) and writes <dir>/report.md: per beat of the chapter, how
loud the mix was, what fired and which layers played; and the problems -- silent stretches, beats
whose expected sounds never fired, anything louder than the dialogue may be.

Ported from the sound pack's tools/audio_audit.py (2026-11-14) to numpy alone (this PC has no
scipy or soundfile; Blender's bundled Python has numpy):

    "C:/Program Files/Blender Foundation/Blender 5.0/5.0/python/bin/python.exe" -I Tools/audio_audit.py <dir>

The ITU-R BS.1770 K-weighting (the same two biquads as the pack's mastering) is applied by FFT,
overlap-add, with the filters' own frequency response: their impulse responses die out in well
under the 0.7 s tail allowed for each block.
"""
import os, sys, csv, math, wave
from collections import OrderedDict, Counter
import numpy as np

# what each beat should at least let the player hear (a cue's start is enough: step_ = any step)
EXPECT = {
    'Title': ['amb_rain_out', 'music_calm'],
    'Taxi door': ['taxi_door_close'],
    'Step away': ['step_', 'car_away'],
    'Bag on the street': ['bag_flap'],
    'Cutting': ['paper_unfold'],
    'Fold': ['paper_fold'],
    'Front path': ['step_'],
    'Front door': ['door_front_open'],
    'Torch': ['torch_click'],
    'Threshold': ['step_', 'amb_rain_in'],
    'Close the door': ['door_creak_close', 'door_latch'],
    'Fuse box': ['fusebox_open', 'fuse_insert', 'breaker_on', 'meter_tick', 'spark'],
    'Power': ['elec_crackle', 'elec_buzz', 'bulb_hum', 'amb_house', 'chime_done'],
    'Close fuse box': ['fusebox_close'],
    'Family photo': ['photo_pickup', 'glass_wipe', 'photo_putdown'],
    'Stairs': ['step_stairs', 'elec_'],
    'Landing': ['door_creak_open'],
    "Into Ren's room": ['step_'],
    "Ren's note": ['paper_pickup', 'bag_stow'],
    'The book': ['book_open'],
    'Headset': ['photo_pickup'],
    'Drawing': ['paper_pickup'],
    "Ren's chair": ['chair_roll', 'chair_sit', 'bag_set_down'],
    'Computer': ['pc_power_on', 'hdd_boot', 'crt_on', 'pc_fan', 'chime_done'],
    'Blackout': ['elec_crackle', 'breaker_on'],
    'Ren': ['key_far', 'voice:'],
    'Conversation': ['key', 'key_far', 'voice:'],
    'Failing': ['disk_click', 'disk_clunk', 'arc'],
    'Reply': ['ui_confirm'],
    'Bag': ['torch_click', 'bag_zip'],
    'Laptop out': ['laptop_set_down', 'laptop_lid'],
    'Laptop': ['cable_handle', 'plug_bump', 'plug_insert', 'chime_done'],
    "Dad's cable": ['cable_handle'],
    'Copying': ['hdd_access', 'chime_done'],
    'Ren on the laptop': ['key_far', 'music_resolve'],
    'Basement door': ['door_creak_open'],
    'Down the stairs': ['step_stairs'],
    "Dad's workshop": ['amb_boiler', 'music_dark'],
    'The note': ['paper_pickup', 'bag_stow'],
    'The statement': ['paper_pickup', 'bag_stow'],
    'The repair log': ['paper_pickup', 'bag_stow'],
    'The cable': ['cable_handle', 'bag_stow'],
}


def _biquad_response(b, a, w):
    z = np.exp(-1j * w)
    return (b[0] + b[1] * z + b[2] * z * z) / (a[0] + a[1] * z + a[2] * z * z)


def kweight(x, sr):
    """x (mono float) through the BS.1770 pre-filter (high shelf) and RLB high-pass."""
    f0, G, Q = 1681.974450955533, 3.999843853973347, 0.7071752369554196
    K = math.tan(math.pi * f0 / sr); Vh = 10 ** (G / 20); Vb = Vh ** 0.4996667741545416
    a0 = 1 + K / Q + K * K
    b1 = [(Vh + Vb * K / Q + K * K) / a0, 2 * (K * K - Vh) / a0, (Vh - Vb * K / Q + K * K) / a0]
    a1 = [1, 2 * (K * K - 1) / a0, (1 - K / Q + K * K) / a0]
    f0, Q = 38.13547087602444, 0.5003270373238773
    K = math.tan(math.pi * f0 / sr); a0 = 1 + K / Q + K * K
    b2 = [1, -2, 1]
    a2 = [1, 2 * (K * K - 1) / a0, (1 - K / Q + K * K) / a0]
    L, tail = 1 << 18, 1 << 15
    N = L + tail
    w = 2 * np.pi * np.fft.rfftfreq(N)
    H = _biquad_response(b1, a1, w) * _biquad_response(b2, a2, w)
    y = np.zeros(len(x) + N)
    for i in range(0, len(x), L):
        blk = x[i:i + L]
        y[i:i + N] += np.fft.irfft(np.fft.rfft(blk, N) * H, N)
    return y[:len(x)]


def _ms(y, sr, win, hop):
    w, h = int(win * sr), int(hop * sr)
    if len(y) < w: return np.array([])
    c = np.concatenate([[0.0], np.cumsum(y * y)])
    starts = np.arange(0, len(y) - w + 1, h)
    return (c[starts + w] - c[starts]) / w


def momentary_max(y, sr):
    ms = _ms(y, sr, 0.4, 0.1)
    return float(-0.691 + 10 * np.log10(ms.max() + 1e-12)) if len(ms) else -99.0


def integrated(y, sr):
    ms = _ms(y, sr, 0.4, 0.1)
    if not len(ms): return -99.0
    ms = ms + 1e-12
    L = -0.691 + 10 * np.log10(ms)
    g = L > -70
    if not g.any(): return -99.0
    rel = -0.691 + 10 * np.log10(ms[g].mean()) - 10
    g2 = g & (L > rel)
    return float(-0.691 + 10 * np.log10(ms[g2].mean())) if g2.any() else -99.0


def short_term(y, sr, win=3.0, hop=0.5):
    """(times, short-term loudness LUFS) over `win` s windows of the K-weighted y."""
    ms = _ms(y, sr, win, hop)
    return [(i * hop + win / 2, float(-0.691 + 10 * np.log10(m + 1e-12))) for i, m in enumerate(ms)]


def read_wav(path):
    with wave.open(path, 'rb') as f:
        sr, n, ch = f.getframerate(), f.getnframes(), f.getnchannels()
        x = np.frombuffer(f.readframes(n), dtype=np.int16).astype(np.float64) / 32768.0
    if ch > 1: x = x.reshape(-1, ch).mean(axis=1)
    return x, sr


def main(d):
    x, sr = read_wav(os.path.join(d, 'journey.wav'))
    yk = kweight(x, sr)
    events = list(csv.DictReader(open(os.path.join(d, 'events.tsv'), encoding='utf-8'), delimiter='\t'))
    layers = list(csv.DictReader(open(os.path.join(d, 'layers.tsv'), encoding='utf-8'), delimiter='\t'))
    # beat spans from the per-second log
    order = []
    for row in layers:
        t, b = float(row['t']), row['beat']
        if not order or order[-1][0] != b: order.append([b, t, t + 1])
        else: order[-1][2] = t + 1
    lines = [f'# Audio audit -- {os.path.basename(os.path.normpath(d))}', '',
             f'{len(x) / sr:.0f} s recorded; whole mix integrated {integrated(yk, sr):.1f} LUFS, '
             f'loudest moment {momentary_max(yk, sr):.1f} LUFS (dialogue peaks ~ -14 .. -18).', '']
    problems = []
    lines += ['| beat | s | mix LUFS | loudest | sounds fired | loops (level) |', '|---|---|---|---|---|---|']
    seen_by_beat = {}
    for b, t0, t1 in order:
        seg = yk[int(t0 * sr):int(t1 * sr)]
        ev = [e for e in events if t0 - 0.5 <= float(e['t']) < t1 + 0.5]
        cues = Counter(e['cue'] for e in ev)
        lay = Counter()
        for row in layers:
            if t0 <= float(row['t']) < t1:
                for tok in row['layers'].split():
                    if ':' in tok and not tok.startswith('focus'):
                        k, v = tok.rsplit(':', 1); lay[k] = max(lay[k], float(v))
        seen = set(cues) | set(lay)
        seen_by_beat.setdefault(b, set()).update(seen)
        cue_txt = ', '.join(f'{c}x{n}' if n > 1 else c for c, n in cues.most_common(12))
        lay_txt = ', '.join(f'{k} {v:.2f}' for k, v in lay.most_common(6))
        I, M = integrated(seg, sr), momentary_max(seg, sr)
        lines.append(f'| {b} | {t1 - t0:.0f} | {I:.1f} | {M:.1f} | {cue_txt} | {lay_txt} |')
        if M > -12: problems.append(f'LOUD: "{b}" peaks at {M:.1f} LUFS momentary (over the dialogue)')
    for b, want in EXPECT.items():
        if b not in seen_by_beat: continue
        miss = [w for w in want if not any(s.startswith(w) for s in seen_by_beat[b])]
        if miss: problems.append(f'MISSING in "{b}": ' + ', '.join(miss))
    # silent stretches: 3 s windows quieter than -55 LUFS (the logos and the end's black excepted)
    run = None
    for t, L in short_term(yk, sr):
        if L < -55:
            run = run or [t, t]
            run[1] = t
        elif run:
            if run[1] - run[0] >= 2.5:
                b = next((o[0] for o in order if o[1] <= run[0] < o[2]), '?')
                if b not in ('Logos', 'The end'): problems.append(f'SILENT {run[0]:.0f}-{run[1]:.0f} s in "{b}"')
            run = None
    lines += ['', '## Problems', ''] + ([f'- {p}' for p in problems] or ['- none found'])
    out = os.path.join(d, 'report.md')
    open(out, 'w', encoding='utf-8').write('\n'.join(lines) + '\n')
    print('\n'.join(lines[-(len(problems) + 3):]))
    print('->', out)


if __name__ == '__main__':
    main(sys.argv[1])
