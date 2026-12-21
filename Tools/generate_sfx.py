"""Synthesizes the game's sound effects (pure DSP, no samples, no licences).

Run: python Tools/generate_sfx.py   -> writes WAVs to Assets/_Project/Audio/
Deterministic (fixed seed), so re-running produces identical files.
"""
import os
import wave

import numpy as np

RATE = 44100
OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "_Project", "Audio")
rng = np.random.default_rng(7)


def t_axis(seconds):
    return np.arange(int(RATE * seconds)) / RATE


def env(n, attack, release_power=1.0):
    """Linear attack, then power-curve decay to zero."""
    e = np.ones(n)
    a = max(1, int(RATE * attack))
    e[:a] = np.linspace(0.0, 1.0, a)
    e[a:] = np.linspace(1.0, 0.0, n - a) ** release_power
    return e


def sweep(f0, f1, seconds, shape=np.sin):
    """Exponential frequency sweep (phase-integrated, click-free)."""
    t = t_axis(seconds)
    f = f0 * (f1 / f0) ** (t / seconds)
    return shape(2 * np.pi * np.cumsum(f) / RATE)


def lowpass(x, cutoff):
    """One-pole low-pass."""
    a = np.exp(-2 * np.pi * cutoff / RATE)
    y = np.empty_like(x)
    acc = 0.0
    for i, v in enumerate(x):
        acc = (1 - a) * v + a * acc
        y[i] = acc
    return y


def bandpass(x, low, high):
    return lowpass(x, high) - lowpass(x, low)


def tone(freq, seconds, harmonics=(1.0, 0.35, 0.15)):
    t = t_axis(seconds)
    return sum(a * np.sin(2 * np.pi * freq * (k + 1) * t) for k, a in enumerate(harmonics))


def write(name, x, peak=0.85):
    x = np.asarray(x, dtype=np.float64)
    x = x / (np.max(np.abs(x)) + 1e-9) * peak
    fade = min(len(x), int(RATE * 0.004))
    x[-fade:] *= np.linspace(1, 0, fade)  # no click at the end
    data = (x * 32767).astype(np.int16)
    with wave.open(os.path.join(OUT, name), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(data.tobytes())
    print(f"{name}: {len(x) / RATE:.2f}s")


def eat():
    # Soft "bloop": falling sine with a touch of 2nd harmonic. Pitch is raised at runtime with the combo.
    d = 0.09
    s = sweep(880, 420, d) + 0.25 * sweep(1760, 840, d)
    return s * env(len(s), 0.003, 2.0)


def detach():
    # Dry crack: short band-passed noise burst + tiny tick.
    d = 0.05
    n = rng.standard_normal(int(RATE * d))
    s = bandpass(n, 900, 5000) * env(len(n), 0.001, 3.0)
    s[:60] += np.linspace(0.6, 0, 60)
    return s


def obstacle_break():
    # Low thud + crumble.
    d = 0.28
    thud = sweep(140, 55, d) * env(int(RATE * d), 0.002, 3.0)
    n = rng.standard_normal(int(RATE * d))
    crumble = bandpass(n, 300, 2500) * env(len(n), 0.005, 2.0) * 0.6
    return thud + crumble


def combo():
    # Bright two-note chime (major third up), bell-like decay.
    d = 0.32
    a = tone(1046.5, d, (1.0, 0.3, 0.1)) * env(int(RATE * d), 0.002, 2.5)
    b = tone(1318.5, d, (1.0, 0.3, 0.1)) * env(int(RATE * d), 0.002, 2.5)
    gap = int(RATE * 0.07)
    out = np.zeros(gap + len(b))
    out[: len(a)] += a
    out[gap:] += b
    return out


def balloon_pop():
    # Sharp noise crack with fast decay + low body + rubbery flap.
    d = 0.35
    n = rng.standard_normal(int(RATE * d))
    crack = lowpass(n, 6000) * env(len(n), 0.0005, 6.0)
    body = sweep(220, 60, d) * env(int(RATE * d), 0.001, 4.0) * 0.8
    flap = np.sin(2 * np.pi * 35 * t_axis(d)) * bandpass(rng.standard_normal(int(RATE * d)), 200, 900) * env(int(RATE * d), 0.02, 2.0) * 0.4
    return crack + body + flap


def win():
    # Rising major arpeggio + held chord.
    notes = [523.25, 659.25, 783.99, 1046.5]
    step = 0.1
    total = step * len(notes) + 0.7
    out = np.zeros(int(RATE * total))
    for i, f in enumerate(notes):
        d = total - i * step
        s = tone(f, d, (1.0, 0.4, 0.2, 0.08)) * env(int(RATE * d), 0.005, 1.6)
        start = int(RATE * i * step)
        out[start : start + len(s)] += s[: len(out) - start]
    return out


def burner():
    # Gas burner whoosh: low-passed noise swelling in, then out.
    d = 0.55
    n = rng.standard_normal(int(RATE * d))
    s = bandpass(n, 150, 1400)
    t = t_axis(d)
    shape = np.sin(np.pi * t / d) ** 1.5
    return s * shape


def wind_loop():
    # Ambient wind, seamless loop: slowly modulated band noise, ends cross-faded into the start.
    d = 6.0
    fade = int(RATE * 0.5)
    n = rng.standard_normal(int(RATE * d) + fade)
    s = lowpass(lowpass(n, 500), 900)
    t = np.arange(len(s)) / RATE
    gust = 0.55 + 0.25 * np.sin(2 * np.pi * t / d) + 0.2 * np.sin(2 * np.pi * 3 * t / d + 1.0)
    s *= gust
    body, tail = s[:-fade].copy(), s[-fade:]
    ramp = np.linspace(0, 1, fade)
    body[:fade] = body[:fade] * ramp + tail * (1 - ramp)
    return body


def main():
    os.makedirs(OUT, exist_ok=True)
    write("Eat.wav", eat(), 0.7)
    write("Detach.wav", detach(), 0.5)
    write("Break.wav", obstacle_break(), 0.8)
    write("Combo.wav", combo(), 0.6)
    write("BalloonPop.wav", balloon_pop(), 0.9)
    write("Win.wav", win(), 0.7)
    write("Burner.wav", burner(), 0.5)
    write("WindLoop.wav", wind_loop(), 0.35)


if __name__ == "__main__":
    main()
