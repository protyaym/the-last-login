"""PLACEHOLDER sound (instructions P2a: use a placeholder until the final SFX): a car door shutting,
synthesized -- the low thump of the door in its frame, the latch's click on top, a little rattle
after. Replace Assets/LastLogin/Audio/taxi_door_close.wav with a real recording (same name, any
length): nothing else needs to change.

    python Tools/sfx_placeholder.py     (numpy)
"""
import os, wave
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', 'Assets', 'LastLogin', 'Audio')
RATE = 44100


def smooth_noise(n, cut, rng):
    """White noise low-passed at about `cut` Hz."""
    k = max(1, int(RATE / cut))
    return np.convolve(rng.standard_normal(n), np.hanning(k) / np.hanning(k).sum(), 'same')


def door():
    rng = np.random.default_rng(504)
    n = int(RATE * 0.6)
    t = np.arange(n) / RATE
    # the door's mass arriving: a falling low tone, gone in a tenth of a second
    freq = 62 + 46 * np.exp(-t / 0.03)
    thump = np.sin(2 * np.pi * np.cumsum(freq) / RATE) * np.exp(-t / 0.075)
    # the panel's knock: band-limited noise, shorter
    knock = smooth_noise(n, 900, rng); knock = knock / np.abs(knock).max() * np.exp(-t / 0.022)
    # the latch: two metal ticks, 6 ms apart, just after the first contact
    tick = np.zeros(n)
    for at, a in ((0.004, 1.0), (0.010, 0.6)):
        i = int(at * RATE)
        m = int(0.004 * RATE)
        hi = rng.standard_normal(m) - smooth_noise(m, 2500, rng)
        tick[i:i + m] += a * hi * np.exp(-np.arange(m) / (0.0012 * RATE))
    tick = tick / np.abs(tick).max()
    # the glass and the trim settling a moment later
    rattle = smooth_noise(n, 2200, rng); rattle = rattle / np.abs(rattle).max()
    rattle *= 0.5 * np.exp(-((t - 0.11) / 0.03) ** 2) + 0.25 * np.exp(-((t - 0.19) / 0.025) ** 2)
    x = 1.0 * thump + 0.5 * knock + 0.16 * tick + 0.05 * rattle
    # no click at the very start or end
    x *= np.minimum(1, t / 0.0008) * np.minimum(1, (t[-1] - t) / 0.05)
    return 0.8 * x / np.abs(x).max()


def grind():
    """PLACEHOLDER (instructions P23b): a hard disk failing, for a seamless loop -- the head chattering
    in irregular bursts of ticks over a dry scrape. No tone in it: the synthesized whine was the
    part the user hated. Replace Assets/LastLogin/Audio/disk_grind.wav with a recording."""
    rng = np.random.default_rng(1992)
    n = RATE * 6
    t = np.arange(n) / RATE
    # the scrape: band-limited noise, its loudness wandering
    band = smooth_noise(n, 1400, rng) - smooth_noise(n, 240, rng)
    band /= np.abs(band).max()
    slow = np.interp(t, np.linspace(0, 6, 25), rng.uniform(0.15, 1.0, 25))
    # the chatter: bursts of short ticks, each a tiny knock
    ticks = np.zeros(n)
    at = 0.05
    while at < 5.9:
        for _ in range(rng.integers(3, 16)):
            i = int(at * RATE); m = int(0.003 * RATE)
            if i + m >= n: break
            ticks[i:i + m] += rng.uniform(0.4, 1.0) * rng.standard_normal(m) * np.exp(-np.arange(m) / (0.0007 * RATE))
            at += rng.uniform(0.012, 0.05)
        at += rng.uniform(0.05, 0.5)
    ticks = smooth_noise(n, 5000, rng) * 0 + np.convolve(ticks, np.hanning(9) / np.hanning(9).sum(), 'same')
    ticks /= np.abs(ticks).max()
    x = 0.32 * band * slow + 0.75 * ticks
    # a loop: the last half second crossfaded into the first
    f = RATE // 2
    k = np.linspace(0, 1, f)
    x[:f] = x[:f] * k + x[-f:] * (1 - k)
    x = x[:-f]
    return 0.7 * x / np.abs(x).max()


def save(name, x):
    pcm = (x * 32767).astype(np.int16)
    with wave.open(os.path.join(OUT, name + '.wav'), 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE); w.writeframes(pcm.tobytes())
    print(name, len(pcm) / RATE, 's, peak', np.abs(pcm).max())


def main():
    os.makedirs(OUT, exist_ok=True)
    save('taxi_door_close', door())
    save('disk_grind', grind())


if __name__ == '__main__':
    main()
