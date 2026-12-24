#!/usr/bin/env python3
"""Builds the trailer soundtrack offline: an original score, sound design and the voice lines, placed from timeline.json."""
import argparse, os, subprocess
import numpy as np
from scipy.signal import butter, sosfilt, fftconvolve
from common import load, voice_cues

SR = 48000
rng = np.random.default_rng(7)
SFX_DIR = None

def secs(d): return int(d * SR)
def tt(d): return np.arange(secs(d)) / SR
def noise(d): return rng.standard_normal(secs(d))
def filt(x, f, kind="lowpass", order=2): return sosfilt(butter(order, f, kind, fs=SR, output="sos"), x)
def norm(x, peak=1.0): return x * (peak / (np.max(np.abs(x)) + 1e-9))
def sine(f, d, phase=0.0): return np.sin(2 * np.pi * f * tt(d) + phase)
def sweep(f0, f1, d):
    f = f0 * (f1 / f0) ** (tt(d) / d)
    return np.sin(2 * np.pi * np.cumsum(f) / SR)
def saw(f, d, detune=0.006, voices=3):
    t, out = tt(d), 0
    for k in range(voices):
        g = f * (1 + detune * (k - (voices - 1) / 2))
        out = out + 2 * ((t * g + rng.random()) % 1.0) - 1
    return out / voices
def env(d, a=0.01, r=0.1):
    e = np.ones(secs(d))
    na, nr = min(secs(a), len(e)), min(secs(r), len(e))
    e[:na] *= np.linspace(0, 1, na)
    e[len(e) - nr:] *= np.linspace(1, 0, nr)
    return e
def decay(d, rate): return np.exp(-tt(d) * rate) * env(d, 0.003, 0.02)

class Bus:
    def __init__(self, length): self.x = np.zeros((secs(length + 4), 2))
    def add(self, sig, at, vol=1.0, pan=0.0):
        i = max(0, secs(at))
        n = min(len(sig), len(self.x) - i)
        if n <= 0: return
        if sig.ndim == 1:
            l, r = np.cos((pan + 1) * np.pi / 4) * 1.414, np.sin((pan + 1) * np.pi / 4) * 1.414
            self.x[i:i + n, 0] += sig[:n] * vol * l
            self.x[i:i + n, 1] += sig[:n] * vol * r
        else:
            self.x[i:i + n] += sig[:n] * vol

def reverb(x, length, wet, tone=4200):
    out = x.copy()
    for c in range(2):
        ir = filt(noise(length), tone) * np.exp(-tt(length) * (5.5 / length))
        ir[:secs(0.018)] = 0
        ir /= np.sqrt(np.sum(ir ** 2))
        out[:, c] += wet * fftconvolve(x[:, c], ir)[:len(x)]
    return out

# ------------------------------------------------------------------ sound effects
def bell(f=196.0, d=5.0):
    out = 0
    for ratio, amp, dec in ((0.5, .5, .6), (1, 1, .8), (1.19, .6, 1.0), (1.56, .4, 1.3), (2.0, .5, 1.5), (2.66, .3, 2.2), (4.1, .2, 3.5)):
        out = out + amp * sine(f * ratio, d, rng.random() * 6) * decay(d, dec)
    return norm(out, 0.6)
def impact():
    d = 3.0
    x = sweep(90, 28, d) * decay(d, 1.6) + filt(noise(d), 900) * decay(d, 7) * 0.7
    return norm(np.tanh(x * 2.2), 0.95)
def thud(): return norm(sweep(110, 45, 0.9) * decay(0.9, 6) + filt(noise(0.9), 500) * decay(0.9, 18), 0.8)
def hit():
    d = 1.4
    x = sweep(150, 52, d) * decay(d, 5) + filt(noise(d), [180, 2600], "bandpass") * decay(d, 16) * 0.8 + sine(41, d) * decay(d, 3) * 0.6
    return norm(np.tanh(x * 2), 0.9)
def braam(d=3.4):
    x = saw(36.7, d, .012, 5) + saw(73.4, d, .008, 5) * .8 + saw(110, d, .006, 3) * .35 + saw(77.8, d, .006, 3) * .25
    open_ = np.clip(tt(d) / 0.5, 0, 1) * np.exp(-np.maximum(tt(d) - 0.5, 0) * 1.1)
    x = filt(x, 260) * 1.0 + filt(x, 1500) * open_ * 0.8
    return norm(np.tanh(norm(x) * 2.4) * env(d, 0.08, 1.8), 0.85)
def riser(d=3.6):
    t = tt(d) / d
    x = filt(noise(d), [400, 6000], "bandpass") * t ** 2.5 + sweep(110, 880, d) * t ** 2 * 0.35 + sweep(117, 935, d) * t ** 2 * 0.3
    return norm(x * env(d, 0.05, 0.02), 0.6)
def sting():
    d = 2.2
    x = sum(saw(f, d, .004, 2) for f in (587, 622, 880, 932, 1245)) / 5
    x = filt(x, 500, "highpass") * decay(d, 2.0) + filt(noise(d), 1800, "highpass") * decay(d, 14) * 0.6
    return norm(x + sweep(80, 35, d) * decay(d, 3) * 0.8, 0.85)
def swell(d=3.0):
    t = tt(d) / d
    x = filt(noise(d), 700) * np.sin(np.pi * t) ** 2 + sine(55, d) * np.sin(np.pi * t) ** 2 * 0.5
    return norm(x, 0.55)
def heart():
    x = np.zeros(secs(0.9))
    for at, a in ((0.0, 1.0), (0.26, 0.7)):
        b = sweep(75, 38, 0.3) * decay(0.3, 14) * a
        x[secs(at):secs(at) + len(b)] += b
    return norm(x, 0.85)
def snuff(): return norm(filt(noise(0.7), [500, 5000], "bandpass") * decay(0.7, 9), 0.6)
def ignite():
    x = filt(noise(1.0), 1800) * decay(1.0, 4) * env(1.0, 0.08, 0.3) + filt(noise(1.0), 4000, "highpass") * decay(1.0, 25)
    return norm(x, 0.45)
def creak(d=1.3):
    rate = 24 + 18 * np.sin(2 * np.pi * 0.7 * tt(d))
    pulses = (np.diff(np.floor(np.cumsum(rate) / SR), prepend=0) > 0).astype(float)
    x = filt(pulses * (1 + 0.5 * noise(d)), [350, 1500], "bandpass") + filt(pulses, [1900, 2600], "bandpass") * 0.5
    return norm(x * env(d, 0.2, 0.4), 0.45)
def chain():
    x = np.zeros(secs(1.2))
    for _ in range(26):
        at = rng.random() ** 1.6 * 0.9
        c = bell(900 + rng.random() * 1400, 0.25) * decay(0.25, 22) * (0.3 + rng.random())
        x[secs(at):secs(at) + len(c)] += c
    return norm(x, 0.5)
def oar():
    x = filt(noise(1.4), [250, 2200], "bandpass") * decay(1.4, 3.2) * env(1.4, 0.25, 0.4)
    return norm(x + creak(1.4) * 0.35, 0.4)
def step(wood):
    d = 0.3
    x = filt(noise(d), [120, 900] if wood else [700, 4200], "bandpass") * decay(d, 24)
    if wood: x = x + sine(130, d) * decay(d, 30) * 0.6
    return norm(x, 0.45)
def tins():
    x = np.zeros(secs(4.5))
    for i in range(7):
        c = bell(1500 + rng.random() * 700, 0.2) * decay(0.2, 30)
        at = i * 0.62 + rng.random() * 0.12
        x[secs(at):secs(at) + len(c)] += c
    return norm(x + filt(noise(4.5), 180) * 2 * env(4.5, 0.5, 0.8), 0.35)
def whisper():
    d = 2.2
    syll = np.clip(np.sin(2 * np.pi * 3.3 * tt(d) + 2 * np.sin(2 * np.pi * 0.9 * tt(d))), 0, 1) ** 0.6
    x = filt(noise(d), [1400, 3400], "bandpass") + filt(noise(d), [600, 1000], "bandpass") * 0.6
    return norm(x * syll * env(d, 0.3, 0.6), 0.3)
def sea_bed(d):
    wave = 0.6 + 0.4 * np.sin(2 * np.pi * tt(d) / 7.3) * np.sin(2 * np.pi * tt(d) / 4.1 + 1)
    l = filt(noise(d), 520) * wave + filt(noise(d), [900, 3000], "bandpass") * wave ** 3 * 0.12
    r = filt(noise(d), 520) * wave + filt(noise(d), [900, 3000], "bandpass") * wave ** 3 * 0.12
    return norm(np.stack([l, r], 1) * env(d, 2.0, 1.5)[:, None], 0.22)

MAKERS = dict(bell=bell, impact=impact, thud=thud, hit=hit, braam=braam, riser=riser, riser_short=lambda: riser(1.4), sting=sting,
              swell=swell, heart=heart, snuff=snuff, ignite=ignite, creak=creak, chain=chain, oar=oar, tins=tins, whisper=whisper,
              step_wood=lambda: step(True), step_gravel=lambda: step(False))
FROM_GAME = dict(snuff="snuff", ignite="ignite", creak="creak", step_wood="step_wood", step_gravel="step_gravel", whisper="whisper0")

def decode(path):
    raw = subprocess.check_output(["ffmpeg", "-v", "error", "-i", path, "-f", "f32le", "-ac", "1", "-ar", str(SR), "-"])
    return np.frombuffer(raw, np.float32).astype(np.float64)

def effect(name):
    """The game's own sound when the render exported it, otherwise the synthesised one."""
    if SFX_DIR and name in FROM_GAME:
        p = os.path.join(SFX_DIR, FROM_GAME[name] + ".wav")
        if os.path.exists(p):
            return norm(decode(p), 0.6)
    return MAKERS[name]()

# ------------------------------------------------------------------ score (D minor, 72 bpm)
BEAT = 60 / 72
def note(m): return 440 * 2 ** ((m - 69) / 12)
def music_box(m, d=2.4):
    f = note(m)
    return (sine(f, d) + 0.4 * sine(f * 2.0, d) * decay(d, 3) + 0.18 * sine(f * 5.4, d) * decay(d, 9)) * decay(d, 1.9) * 0.3
def pad(ms, d, bright=900):
    x = sum(saw(note(m), d, .007, 4) for m in ms) / len(ms)
    return filt(x, bright, order=3) * env(d, min(1.2, d / 3), min(1.4, d / 3))
CHORDS = [(38, 50, 57, 62, 65), (34, 46, 53, 62, 65), (31, 43, 55, 58, 62), (33, 45, 52, 57, 61)]
THEME = [(0, 74), (1.5, 77), (2, 76), (3, 69), (4, 74), (5.5, 72), (6, 70), (7, 69), (8, 67), (9.5, 70), (10, 74), (12, 73), (14, 69)]

def score(bus, cue, a, b):
    d = b - a
    if d <= 0: return
    if cue == "drone":
        lfo = 0.75 + 0.25 * np.sin(2 * np.pi * tt(d) / 9)
        x = filt(saw(note(26), d, .006, 4) + saw(note(38), d, .004, 3) * .6 + saw(note(45), d, .004, 2) * .2, 240, order=3) * lfo
        bus.add((norm(x, 0.2) + sine(note(26), d) * 0.08) * env(d, 3, 1.0), a)
    elif cue in ("theme", "finale"):
        for k, ch in enumerate(CHORDS * 6):
            at = a + k * 4 * BEAT
            if at >= b: break
            bus.add(pad(ch[1:], min(4 * BEAT + 0.8, b - at + 0.8), 700 if cue == "theme" else 1700), at, 0.16 if cue == "theme" else 0.32)
            bus.add(sine(note(ch[0]), min(4 * BEAT, b - at)) * env(min(4 * BEAT, b - at), .3, .5), at, 0.12)
        for beat, m in THEME:
            at = a + beat * BEAT * (1 if cue == "theme" else 0.5)
            if at < b: bus.add(music_box(m), at, 0.55, 0.25 if m > 72 else -0.2)
    elif cue == "pulse":
        k = 0
        while a + k * BEAT / 2 < b:
            at = a + k * BEAT / 2
            grow = 0.5 + 0.5 * (at - a) / d
            root = CHORDS[(k // 16) % 4][1]
            f = note(root + (12 if k % 4 == 2 else 7 if k % 8 == 5 else 0))
            bus.add(filt(saw(f, 0.4), 800) * decay(0.4, 10), at, 0.13 * grow, -0.3 if k % 2 else 0.3)
            if k % 4 == 0: bus.add(sweep(80, 40, 0.5) * decay(0.5, 8), at, 0.38 * grow)
            k += 1
    elif cue == "strings":
        trem = 0.7 + 0.3 * np.sin(2 * np.pi * 7.5 * tt(d))
        x = filt(saw(note(74), d, .005, 4) + saw(note(81), d, .005, 4) * .7 + saw(note(75), d, .005, 3) * .35, 3200)
        bus.add(x * trem * (tt(d) / d) ** 1.5 * env(d, 1, 0.3), a, 0.1)
    elif cue == "dread":
        t = tt(d) / d
        x = filt(saw(note(26), d, .01, 5) + saw(note(27), d, .01, 3) * .6 + saw(note(32), d, .008, 3) * .4, 330, order=3)
        bus.add(norm(x, 0.3) * (0.35 + 0.65 * t) * env(d, 0.3, 0.05), a)
        for m, g in ((86, .02), (87, .016), (92, .012)):
            bus.add(sine(note(m), d) * t ** 2 * env(d, 1, 0.05) * (1 + 0.5 * sine(5.1, d)), a, g, (m - 89) / 4)
        at, gap = a, BEAT * 2
        while at < b - 0.3:
            bus.add(heart(), at, 0.35)
            at += gap
            gap = max(BEAT * 0.55, gap * 0.9)
    elif cue == "drive":
        k = 0
        while a + k * 0.25 < b:
            at = a + k * 0.25
            bus.add(hit(), at, 0.18 + 0.2 * (at - a) / d + (0.15 if k % 3 == 0 else 0), -0.4 if k % 2 else 0.4)
            bus.add(pad((50, 53, 57, 62 + (k // 6)), 0.24, 2600), at, 0.2)
            k += 1
        bus.add(riser(d), a, 0.7)

def build(tl, out):
    length = tl["length"]
    start = {s["id"]: s["start"] for s in tl["shots"]}
    end = {s["id"]: s["start"] + s["dur"] for s in tl["shots"]}
    music, fx, voice = Bus(length), Bus(length), Bus(length)
    for m in tl["music"]:
        if m["frm"] not in start: continue
        a, b = start[m["frm"]], end.get(m["to"], length)
        score(music, m["cue"], a, b)
    for e in tl["sfx"]:
        if e["shot"] not in start: continue
        at = start[e["shot"]] + e["at"]
        if e["name"] == "sea_bed":
            fx.add(sea_bed(length), at, e["vol"])
        elif e["name"].startswith("riser"):
            x = effect(e["name"]); fx.add(x, at, e["vol"], e["pan"])
        else:
            fx.add(effect(e["name"]), at, e["vol"] * 0.8, e["pan"])

    duck = np.ones(len(music.x))
    for c in voice_cues(tl, verbose=True):
        x = decode(c["path"])
        x = filt(x, 80, "highpass")
        loud = np.sqrt(np.mean(x[np.abs(x) > 0.01] ** 2)) if np.any(np.abs(x) > 0.01) else 0.1
        x = np.tanh(x * (0.13 / loud) * 1.1) / 1.1
        if c["who"] == "hale":
            x = filt(x, [180, 5200], "bandpass") * 1.1
        stereo = np.stack([x, x], 1)
        stereo = reverb(np.pad(stereo, ((0, secs(1.5)), (0, 0))), 2.2 if c["who"] == "wren" else 1.1, 0.34 if c["who"] == "wren" else 0.13)
        voice.add(stereo, c["start"], 1.35)
        i, j = secs(c["start"] - 0.25), secs(c["start"] + c["dur"] + 0.45)
        i, j = max(0, i), min(len(duck), j)
        shape = np.full(j - i, 0.42)
        n = min(secs(0.25), len(shape) // 2)
        shape[:n] = np.linspace(1, 0.42, n)
        shape[-n:] = np.linspace(0.42, 1, n)
        duck[i:j] = np.minimum(duck[i:j], shape)

    mix = reverb(music.x, 3.0, 0.3) * duck[:, None] * 0.95 + reverb(fx.x, 2.4, 0.22) * (0.45 + 0.55 * duck)[:, None] * 0.8 + voice.x
    # Dead air right before the big moments makes them land.
    for sid, lead in (("count", 0.25), ("chairs_b", 0.4), ("figure", 0.12), ("title", 0.9), ("stinger", 2.0)):
        if sid in start:
            i, j = secs(start[sid] - lead), secs(start[sid])
            ramp = min(secs(0.08), j - i)
            gain = np.full(j - i, 0.04)
            gain[:ramp] = np.linspace(1, 0.04, ramp)
            mix[i:j] *= gain[:, None]
    mix = mix[:secs(length)]
    mix *= env(length, 0.3, 0.5)[:, None]
    mix = np.tanh(mix * 1.1) * 0.92
    tmp = out + ".raw.wav"
    subprocess.run(["ffmpeg", "-y", "-v", "error", "-f", "f32le", "-ar", str(SR), "-ac", "2", "-i", "-", tmp],
                   input=mix.astype(np.float32).tobytes(), check=True)
    subprocess.run(["ffmpeg", "-y", "-v", "error", "-i", tmp, "-af", "loudnorm=I=-14:TP=-1.2:LRA=14", "-ar", str(SR), out], check=True)
    os.remove(tmp)

if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default="trailer_audio.wav")
    ap.add_argument("--sfx", default="")
    ap.add_argument("--max-secs", type=float, default=0)
    a = ap.parse_args()
    SFX_DIR = a.sfx or None
    build(load(a.max_secs), a.out)
