"""Chiro's voice-over for the talk on Ren's computer (user, 2026-11-14: "act like an audio designer
and dubbing director ... make the audio cleaner"). The recordings (Assets/Audio/*.aac, mono saved as
identical stereo, 48 kHz, several takes per file with gated silence between) are decoded by
Blender's audaspace, cut into takes (TAKES: start/end of the speech, seconds), cleaned the same
way, and written as 48 kHz mono 16-bit WAVs:
  1. mono; an 80 Hz high-pass (zero-phase, in the spectrum) -- handling and desk rumble
  2. de-esser: in 20 ms windows where 4.5-10 kHz carries too much of the energy, those bins come
     down (up to 9 dB, smoothed) -- four of the files hiss on their s's
  3. light noise reduction: a per-bin noise print from the quiet frames, the bins near it lowered
     (never below -10 dB, smoothed) -- no watery artefacts on a gated recording
  4. gentle compression (2.5:1 over -24 dBFS, 5 ms / 120 ms) for an even delivery
  5. the level of the clips already in the game: active speech at -15 dBFS RMS, peaks under -2
  6. trimmed close: 80 ms before the first word, 250 ms after the last, 10 ms / 60 ms fades; the
     breath before a take is left out
Run with Blender's Python (audaspace reads AAC):
  "C:/Program Files/Blender Foundation/Blender 5.0/blender.exe" -b --factory-startup --python Tools/vo_clean.py -- <out dir>
"""
import os, sys, json, wave
import numpy as np
import aud

SRC = r"D:\Illuminati\Last Login\Assets\Audio"
SR = 48000

# file -> (game id it can be, the line, [takes as (start, end) of the speech in seconds])
TAKES = {
    "Talk_00":        ("talk_00", "Ren? It's Chiro. Where are you?", [(1.01, 3.64), (5.79, 9.23)]),
    "Talk_03":        ("talk_03", "No, Ren. It's 1999.", [(1.14, 3.68), (5.16, 7.97), (9.24, 11.67)]),
    "Talk_05":        ("talk_05", "You've been gone for seven years.", [(1.80, 4.99), (7.21, 10.96), (12.76, 14.80)]),
    "Talk_07":        ("talk_07", "You tell me. What do you remember?", [(1.55, 4.10), (5.64, 8.02), (9.51, 12.06)]),
    "Talk_11":        ("talk_11", "Can you get out?", [(2.32, 2.96), (4.50, 5.22), (6.29, 7.72)]),
    "Talk_13":        ("talk_13", "(Yeah,) I think I know what to do.", [(1.16, 2.90), (4.13, 7.22), (8.17, 10.24), (11.25, 12.97)]),
    "Talk_13_1":      ("talk_13", "Yeah, I know what to do.", [(1.46, 2.78), (4.28, 5.61), (6.86, 8.33)]),
    "Thought_0":      ("thought_0", "It can't be him.", [(2.69, 4.42), (7.60, 8.45), (11.30, 12.12)]),
    "Thought_01":     ("thought_0", "It can't be him.", [(1.61, 2.45), (5.97, 6.82), (9.81, 10.51)]),
    "Thought_3":      ("thought_3", "He doesn't know. How can he not know?", [(1.85, 3.83), (5.53, 7.58), (9.08, 10.71)]),
    "Thought_5":      ("thought_5", "A few hours. I counted every day of it.", [(1.37, 5.10), (7.97, 10.72)]),
    "Thought_7":      ("thought_7", "That's what they all asked me.", [(2.21, 3.83), (5.64, 6.98)]),
    "Thought_11":     ("thought_11", "Not again. I'm not losing him twice.", [(1.34, 3.63), (4.87, 7.13), (8.69, 10.79)]),
    "Thought_13 alt": ("thought_13", "(a thought before line 13 -- not used now)", [(0.65, 2.64), (3.97, 6.69), (8.29, 10.45)]),
}

TARGET_RMS, PEAK, PRE, POST = -15.0, -2.0, 0.08, 0.25


def db(x): return 20 * np.log10(np.maximum(x, 1e-9))


def highpass(x, fc=80.0):
    n = len(x); N = 1 << int(np.ceil(np.log2(n + 4096)))
    X = np.fft.rfft(x, N); f = np.fft.rfftfreq(N, 1 / SR)
    H = 1 / np.sqrt(1 + (fc / np.maximum(f, 1e-3)) ** 4)
    return np.fft.irfft(X * H, N)[:n]


def stft(x, n=1024, hop=256):
    w = np.hanning(n); pad = np.concatenate([np.zeros(n), x, np.zeros(n)])
    frames = (len(pad) - n) // hop + 1
    return np.array([np.fft.rfft(pad[i * hop:i * hop + n] * w) for i in range(frames)]), w, len(x)


def istft(S, w, length, n=1024, hop=256):
    out = np.zeros(len(S) * hop + n); norm = np.zeros_like(out)
    for i, s in enumerate(S):
        out[i * hop:i * hop + n] += np.fft.irfft(s, n) * w; norm[i * hop:i * hop + n] += w ** 2
    out /= np.maximum(norm, 1e-6)
    return out[n:n + length]


def smooth_t(g, k=5):
    ker = np.ones(k) / k
    return np.apply_along_axis(lambda c: np.convolve(c, ker, 'same'), 0, g)


def deess_denoise(x):
    S, w, length = stft(x)
    mag = np.abs(S); f = np.fft.rfftfreq(1024, 1 / SR)
    band = (f >= 4500) & (f <= 10000)
    e_all = (mag ** 2).sum(1) + 1e-12; e_band = (mag[:, band] ** 2).sum(1)
    ratio = e_band / e_all
    lvl = db(np.sqrt(e_all / mag.shape[1]))
    # de-esser: where the s-band holds more than 22 % of the energy, pull it toward 22 % (max -9 dB)
    g_ess = np.ones(len(S))
    hot = (ratio > 0.22) & (lvl > lvl.max() - 40)
    g_ess[hot] = np.clip(np.sqrt(0.22 / ratio[hot]), 10 ** (-9 / 20), 1)
    g_ess = np.convolve(g_ess, np.ones(5) / 5, 'same')
    G = np.ones_like(mag); G[:, band] *= g_ess[:, None]
    # noise print: the quietest non-silent frames
    q = (lvl > lvl.max() - 75) & (lvl < np.percentile(lvl[lvl > lvl.max() - 75], 15))
    if q.sum() >= 4:
        noise = np.median(mag[q], 0) + 1e-9
        snr = mag / (noise * 2.0)
        Gn = np.clip(1 - 1 / np.maximum(snr, 1e-3) ** 2, 10 ** (-10 / 20), 1)
        G *= smooth_t(Gn, 5)
    return istft(S * G, w, length)


def compress(x, thr=-24.0, ratio=2.5):
    hop = 48; n = len(x) // hop + 1
    pad = np.concatenate([x, np.zeros(n * hop - len(x))])
    rms = np.sqrt((pad.reshape(n, hop) ** 2).mean(1)); lv = db(rms)
    gain_db = np.where(lv > thr, (thr - lv) * (1 - 1 / ratio), 0.0)
    # attack 5 ms, release 120 ms on the gain (per 1 ms step)
    a_att, a_rel = np.exp(-1 / 5), np.exp(-1 / 120); g = np.zeros(n); cur = 0.0
    for i in range(n):
        tgt = gain_db[i]; a = a_att if tgt < cur else a_rel
        cur = a * cur + (1 - a) * tgt; g[i] = cur
    gs = np.interp(np.arange(len(x)), np.arange(n) * hop + hop / 2, 10 ** (g / 20))
    return x * gs


def level(x):
    hop = 960; n = len(x) // hop
    r = np.sqrt((x[:n * hop].reshape(n, hop) ** 2).mean(1)); d = db(r)
    act = d > d.max() - 30
    rms = 10 * np.log10(np.mean(r[act] ** 2) + 1e-12)
    x = x * 10 ** ((TARGET_RMS - rms) / 20)
    pk = db(np.abs(x).max())
    if pk > PEAK:   # a soft knee over the last 3 dB, then the ceiling
        c = 10 ** (PEAK / 20); k = c * 10 ** (-3 / 20)
        a = np.abs(x); over = a > k
        a[over] = k + (c - k) * np.tanh((a[over] - k) / (c - k))
        x = np.sign(x) * a
    return x


def take(m, a, b):
    s0, s1 = int(max(0, a - PRE) * SR), int(min(len(m) / SR, b + POST) * SR)
    x = m[s0:s1].astype(np.float64)
    x = highpass(x); x = deess_denoise(x); x = compress(x); x = level(x)
    fi, fo = int(0.01 * SR), int(0.06 * SR)
    x[:fi] *= np.linspace(0, 1, fi); x[-fo:] *= np.linspace(1, 0, fo) ** 2
    return x


def write(path, x):
    with wave.open(path, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((np.clip(x, -1, 1) * 32767).astype('<i2').tobytes())


def main(out):
    os.makedirs(out, exist_ok=True)
    index = []
    for f, (gid, line, takes) in TAKES.items():
        s = aud.Sound(os.path.join(SRC, f + ".aac"))
        a = s.data(); m = a[:, 0] if a.ndim == 2 else a
        for k, (t0, t1) in enumerate(takes):
            x = take(m, t0, t1)
            name = f"{f.replace(' ', '_')}_take{k + 1}.wav"
            write(os.path.join(out, name), x)
            index.append(dict(file=f, id=gid, line=line, take=k + 1, wav=name, seconds=round(len(x) / SR, 2)))
            print(name, round(len(x) / SR, 2), 's')
    json.dump(index, open(os.path.join(out, "takes.json"), "w"), indent=1)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else "vo_clean")
