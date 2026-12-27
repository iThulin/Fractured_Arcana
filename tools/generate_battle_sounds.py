#!/usr/bin/env python3
"""
generate_battle_sounds.py: makes every battle sound effect from maths alone.

No recordings go in, so nothing here has a licence to track. The game plays
    Assets/Audio/Battle/<cue>_<take>.wav
(Scripts/Systems/Audio/SoundManager.cs) and picks a take at random. To replace
a sound with a recorded one, put a .wav or .ogg of the same name in that folder,
then add the cue to RECORDED below so this script leaves it alone.

Run from the project root (needs numpy):
    python3 tools/generate_battle_sounds.py                 # write every sound
    python3 tools/generate_battle_sounds.py --only hit step # just these cues
    python3 tools/generate_battle_sounds.py --report        # measure, write nothing

The same script always writes the same files. Loudness is set per cue in CUES as
the loudest 50 ms, A-weighted, so a footstep stays under a spell whatever its
waveform looks like. See docs/battle_sound_v1.md.
"""
import argparse
import math
import os
import sys
import wave
import zlib

try:
    import numpy as np
except ImportError:  # pragma: no cover
    print("numpy is required: pip install numpy", file=sys.stderr)
    sys.exit(1)

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT_DIR = os.path.join(ROOT, "Assets", "Audio", "Battle")
RATE = 44100
PEAK_CEILING = 10 ** (-1.0 / 20)

# Cues whose files are recordings. Listed here, they are never overwritten.
RECORDED = set()


# ── Building blocks ─────────────────────────────────────────────────────────

def count(seconds):
    return int(round(seconds * RATE))


def times(seconds):
    return np.arange(count(seconds)) / RATE


def noise(rng, seconds):
    return rng.standard_normal(count(seconds))


def swell(seconds, attack, decay, hold=0.0):
    """Rises over `attack`, stays for `hold`, then falls to 1/e every `decay` seconds."""
    t = times(seconds)
    rise = np.sin(np.clip(t / max(attack, 1e-4), 0, 1) * math.pi / 2) ** 2
    return rise * np.exp(-np.clip(t - attack - hold, 0, None) / decay)


def bell_curve(seconds, middle, width):
    return np.exp(-0.5 * ((times(seconds) - middle) / width) ** 2)


def glide(seconds, start, end, settle):
    """A frequency that starts at `start` and settles on `end`."""
    return end + (start - end) * np.exp(-times(seconds) / settle)


def tone(freq, seconds=None, phase=0.0):
    f = np.full(count(seconds), float(freq)) if np.isscalar(freq) else freq
    return np.sin(2 * math.pi * np.cumsum(f) / RATE + phase)


def sweep_filter(x, cutoff, resonance=0.7, kind="low"):
    """State variable filter whose cutoff may move, sample by sample."""
    f = np.broadcast_to(np.asarray(cutoff, dtype=float), x.shape)
    g = np.tan(math.pi * np.clip(f, 20, RATE * 0.45) / RATE)
    k = 1.0 / resonance
    a1 = 1.0 / (1.0 + g * (g + k))
    a2 = g * a1
    a3 = g * a2
    s1 = s2 = 0.0
    out = np.empty(len(x))
    xs, l1, l2, l3 = x.tolist(), a1.tolist(), a2.tolist(), a3.tolist()
    for i, v0 in enumerate(xs):
        v3 = v0 - s2
        v1 = l1[i] * s1 + l2[i] * v3
        v2 = s2 + l2[i] * s1 + l3[i] * v3
        s1 = 2 * v1 - s1
        s2 = 2 * v2 - s2
        out[i] = v2 if kind == "low" else (v1 * k if kind == "band" else v0 - k * v1 - v2)
    return out


def low(x, f, q=0.7):
    return sweep_filter(x, f, q, "low")


def high(x, f, q=0.7):
    return sweep_filter(x, f, q, "high")


def band(x, f, q=2.0):
    return sweep_filter(x, f, q, "band")


def struck(seconds, partials):
    """A struck object: (frequency, level, decay seconds) for each way it rings."""
    t = times(seconds)
    out = np.zeros(len(t))
    for freq, level, decay in partials:
        if freq < RATE * 0.45:
            out += level * np.sin(2 * math.pi * freq * t) * np.exp(-t / decay)
    fade_in = count(0.0008)
    out[:fade_in] *= np.linspace(0, 1, fade_in)
    return out


def grains(rng, seconds, rate, length, freq_range, density=None):
    """Many tiny filtered clicks: crackle, ice, gravel. `density` maps 0..1 through
    the sound to how likely a grain is there."""
    out = np.zeros(count(seconds))
    for _ in range(int(rate * seconds)):
        at = rng.random()
        if density is not None and rng.random() > density(at):
            continue
        n = max(8, int(count(length) * rng.uniform(0.4, 1.6)))
        f = math.exp(rng.uniform(math.log(freq_range[0]), math.log(freq_range[1])))
        t = np.arange(n) / RATE
        grain = (np.sin(2 * math.pi * f * t + rng.uniform(0, 6.28)) + 0.5 * rng.standard_normal(n))
        grain *= np.exp(-t / (n / RATE / 4)) * rng.uniform(0.2, 1.0) ** 2
        grain *= np.clip(t / (0.08 * n / RATE), 0, 1)   # no click at the start of a long grain
        start = int(at * (len(out) - n))
        if start >= 0:
            out[start:start + n] += grain
    return out


def place(total, *layers):
    """Mix (start seconds, level, samples) into one buffer of `total` seconds."""
    out = np.zeros(count(total))
    for start, level, x in layers:
        i = count(start)
        n = min(len(x), len(out) - i)
        if n > 0:
            out[i:i + n] += level * x[:n]
    return out


def room(rng, x, seconds=0.5, wet=0.2, dark=3500):
    """A short, dim echo of a hall, so nothing sounds as if it were made in a box."""
    n = count(seconds)
    t = np.arange(n) / RATE
    tail = low(rng.standard_normal(n), dark) * np.exp(-t / (seconds / 5))
    tail[:count(0.008)] = 0
    tail /= np.sqrt(np.sum(tail ** 2))
    size = len(x) + n
    fft = 1 << (size - 1).bit_length()
    echo = np.fft.irfft(np.fft.rfft(x, fft) * np.fft.rfft(tail, fft), fft)[:size]
    out = np.zeros(size)
    out[:len(x)] = x
    return out + wet * echo


def drive(x, amount):
    """Soft clipping: adds weight to a hit."""
    peak = np.max(np.abs(x)) + 1e-9
    return np.tanh(x / peak * amount)


# ── Cards ───────────────────────────────────────────────────────────────────

def card_draw(rng):
    # Paper sliding off a pile, with a small snap as it leaves.
    d = 0.17
    slide = band(noise(rng, d), glide(d, 1900, 4600 * rng.uniform(0.9, 1.1), 0.05), 0.9)
    snap = high(noise(rng, 0.02), 2500) * swell(0.02, 0.0005, 0.003)
    return place(0.2, (0, 0.8, slide * swell(d, 0.045, 0.028)), (0.085, 0.55, snap))


def card_pick(rng):
    # One quick flick of a card edge.
    d = 0.09
    flick = band(noise(rng, d), glide(d, 5200, 2600, 0.02), 1.0) * swell(d, 0.006, 0.014)
    return place(0.1, (0, 0.9, flick), (0, 0.25, struck(0.05, [(620, 1, 0.01)])))


def card_play(rng):
    # The card put down flat on wood: a slap and a short knock under it.
    slap = low(noise(rng, 0.06), 5200) * swell(0.06, 0.001, 0.009)
    knock = struck(0.18, [(178, 1.0, 0.035), (331, 0.5, 0.022), (612, 0.25, 0.012)])
    rush = band(noise(rng, 0.08), glide(0.08, 2500, 4200, 0.04), 0.9) * swell(0.08, 0.05, 0.012)
    return room(rng, place(0.26, (0, 0.35, rush), (0.055, 0.6, slap), (0.055, 0.9, knock)), 0.3, 0.12)


def refused(rng):
    # Two dull low knocks, falling: no.
    def knock(f):
        return low(struck(0.16, [(f, 1, 0.045), (f * 2.02, 0.35, 0.025), (f * 3.1, 0.15, 0.015)]), 1800)
    return place(0.34, (0, 0.9, knock(247)), (0.115, 1.0, knock(185)))


# ── Moving ──────────────────────────────────────────────────────────────────

def step(rng):
    # Boot on turf: a soft thud and a little grit.
    pitch = rng.uniform(0.9, 1.12)
    thud = tone(glide(0.09, 135 * pitch, 72 * pitch, 0.018)) * swell(0.09, 0.003, 0.02)
    grit = band(noise(rng, 0.09), 1100 * pitch, 0.6) * swell(0.09, 0.008, 0.018)
    crumbs = grains(rng, 0.09, 240, 0.004, (1400, 4200), lambda u: 1 - u)
    return place(0.13, (0, 0.8, thud), (0.002, 0.55, grit), (0.01, 0.18, crumbs))


def shove(rng):
    # Dragged over ground, then a stop.
    d = 0.24
    drag = low(noise(rng, d), glide(d, 1500, 480, 0.1), 0.8) * swell(d, 0.02, 0.075)
    stones = grains(rng, d, 170, 0.006, (900, 3000), lambda u: 1 - 0.7 * u)
    bump = tone(glide(0.16, 120, 58, 0.03)) * swell(0.16, 0.002, 0.04)
    return place(0.36, (0, 0.9, drag), (0, 0.22, stones), (0.15, 0.8, bump))


def blink(rng):
    # Air closing on the place someone left: a rise that is cut off.
    d = 0.32
    u = times(d) / d
    air = band(noise(rng, d), 500 * 2 ** (3.2 * u), 2.2) * u ** 2
    hum = tone(260 * 2 ** (1.6 * u)) * u ** 2.5
    pop = tone(glide(0.12, 420, 150, 0.02)) * swell(0.12, 0.001, 0.025)
    return room(rng, place(0.46, (0, 0.9, air), (0, 0.22, hum), (0.315, 0.6, pop)), 0.45, 0.2)


# ── Weapons and wounds ──────────────────────────────────────────────────────

def swing(rng):
    # A blade through air. The hit itself is a separate sound.
    d = 0.24
    peak = rng.uniform(0.09, 0.115)
    path = 700 + 2300 * rng.uniform(0.85, 1.15) * bell_curve(d, peak, 0.045)
    air = band(noise(rng, d), path, 1.6) * bell_curve(d, peak, 0.036)
    edge = band(noise(rng, d), path * 2.3, 5) * bell_curve(d, peak, 0.024)
    return place(d, (0, 1.0, air), (0, 0.3, edge))


def shoot(rng):
    # A bowstring let go, then the shaft leaving.
    f = 148 * rng.uniform(0.95, 1.06)
    string = struck(0.22, [(f * k, 1.0 / k ** 1.1, 0.055 / k ** 0.6) for k in range(1, 9)])
    snap = high(noise(rng, 0.03), 1600) * swell(0.03, 0.0005, 0.005)
    d = 0.22
    flight = band(noise(rng, d), glide(d, 3800, 1500, 0.07), 1.8) * swell(d, 0.03, 0.045)
    return place(0.32, (0, 0.6, string), (0, 0.5, snap), (0.012, 0.6, flight))


def body_blow(rng, weight):
    d = 0.18 + 0.14 * weight
    low_f = 86 - 24 * weight
    thump = tone(glide(d, low_f * 2.6, low_f, 0.016 + 0.01 * weight)) * swell(d, 0.0015, 0.035 + 0.045 * weight)
    smack = low(noise(rng, 0.07), glide(0.07, 4200, 700, 0.014), 0.8) * swell(0.07, 0.0008, 0.013)
    cloth = band(noise(rng, 0.09), 1500, 0.8) * swell(0.09, 0.004, 0.02)
    return place(d + 0.05, (0, 1.0, thump), (0, 0.75, smack), (0.004, 0.3, cloth))


def hit(rng):
    return drive(body_blow(rng, 0.15 + 0.2 * rng.random()), 1.8)


def hit_heavy(rng):
    # The same blow with more weight and something giving way in it.
    crack = grains(rng, 0.09, 420, 0.004, (700, 2600), lambda u: (1 - u) ** 2)
    x = place(0.5, (0, 1.0, body_blow(rng, 1.0)), (0.003, 0.4, crack))
    return room(rng, drive(x, 2.8), 0.5, 0.16, 1800)


def metal(rng, base, seconds, ring):
    ratios = [1.0, 1.47, 2.09, 2.56, 3.39, 4.08, 5.21, 6.34]
    return struck(seconds, [(base * r * rng.uniform(0.985, 1.015), 0.9 ** i * rng.uniform(0.5, 1.0),
                             ring / (1 + 0.45 * i)) for i, r in enumerate(ratios)])


def hit_armor(rng):
    # Steel on plate: bright, short, damped by the body behind it.
    clang = metal(rng, 690 * rng.uniform(0.92, 1.1), 0.34, 0.075)
    tick = high(noise(rng, 0.02), 3000) * swell(0.02, 0.0004, 0.003)
    thud = tone(glide(0.1, 210, 110, 0.02)) * swell(0.1, 0.001, 0.025)
    return room(rng, place(0.36, (0, 0.45, clang), (0, 0.5, tick), (0, 0.8, thud)), 0.35, 0.12)


def hit_shield(rng):
    # A blow stopped by magic: a glassy knock that hums and dies away.
    f = 392 * rng.uniform(0.97, 1.04)
    glass = struck(0.5, [(f, 0.8, 0.12), (f * 1.5, 0.55, 0.1), (f * 2.76, 0.35, 0.06), (f * 4.1, 0.15, 0.03)])
    ripple = 1 + 0.35 * np.sin(2 * math.pi * 23 * times(0.5))
    knock = low(noise(rng, 0.05), 1400) * swell(0.05, 0.001, 0.01)
    return room(rng, place(0.5, (0, 0.7, glass * ripple), (0, 0.8, knock)), 0.5, 0.25)


def death(rng):
    # A fall: breath out, knees, then the body.
    d = 0.3
    breath = band(noise(rng, d), glide(d, 950 * rng.uniform(0.9, 1.1), 380, 0.14), 1.3) * swell(d, 0.05, 0.09)
    knees = tone(glide(0.12, 130, 75, 0.02)) * swell(0.12, 0.002, 0.03)
    fall = tone(glide(0.32, 108, 44, 0.04)) * swell(0.32, 0.002, 0.085)
    dust = low(noise(rng, 0.3), 900) * swell(0.3, 0.01, 0.07)
    x = place(0.85, (0, 0.75, breath), (0.2, 0.45, knees), (0.36, 1.0, fall), (0.365, 0.45, dust))
    return room(rng, x, 0.6, 0.18, 1500)


# ── Spells, one for each kind of magic ──────────────────────────────────────

def spell_fire(rng):
    d = 0.85
    flutter = 1 + 0.45 * low(noise(rng, d), 14) / 0.02
    body = low(noise(rng, d), 260 + 1900 * swell(d, 0.07, 0.2), 0.9)
    roar = body * np.clip(flutter, 0.25, 1.9) * swell(d, 0.06, 0.2)
    whump = tone(glide(0.35, 150, 48, 0.06)) * swell(0.35, 0.008, 0.09)
    crackle = grains(rng, d, 120, 0.003, (1500, 6000), lambda u: 1 - u)
    return room(rng, place(d, (0, 1.0, roar), (0.01, 0.75, whump), (0.05, 0.3, crackle)), 0.5, 0.12)


def spell_ice(rng):
    d = 0.8
    chimes = np.zeros(count(d))
    for i in range(9):
        f = 1750 * 2 ** (rng.uniform(0, 1.7))
        chimes += place(d, (0.02 + 0.03 * i + rng.uniform(0, 0.02), rng.uniform(0.35, 0.9),
                            struck(0.35, [(f, 1, 0.07), (f * 2.71, 0.3, 0.03)])))
    frost = band(noise(rng, d), glide(d, 7500, 3200, 0.2), 1.0) * swell(d, 0.03, 0.12)
    crack = grains(rng, 0.2, 260, 0.003, (1800, 6500), lambda u: 1 - u)
    base = tone(glide(0.2, 240, 120, 0.03)) * swell(0.2, 0.002, 0.04)
    return room(rng, place(d, (0, 0.5, chimes), (0, 0.55, frost), (0, 0.5, crack), (0, 0.4, base)), 0.7, 0.25, 7000)


def spell_storm(rng):
    d = 0.95
    snap = high(noise(rng, 0.05), 1100) * swell(0.05, 0.0006, 0.009)
    arcs = np.zeros(count(0.3))
    for i in range(7):
        arcs += place(0.3, (0.018 * i + rng.uniform(0, 0.014), 0.75 ** i,
                            high(noise(rng, 0.03), 1800) * swell(0.03, 0.0006, 0.005)))
    buzz = np.sign(tone(118 + 9 * np.sin(2 * math.pi * 31 * times(0.25)))) * swell(0.25, 0.003, 0.06)
    rumble = low(noise(rng, d), glide(d, 480, 90, 0.2), 0.8) * swell(d, 0.03, 0.26)
    return room(rng, place(d, (0, 0.9, snap), (0.01, 0.6, arcs), (0.004, 0.14, high(buzz, 500)),
                           (0.02, 2.4, rumble)), 0.7, 0.18, 2500)


def spell_earth(rng):
    d = 0.9
    thud = tone(glide(0.5, 112, 38, 0.06)) * swell(0.5, 0.004, 0.13)
    grind = low(noise(rng, d), 620, 1.0) * swell(d, 0.05, 0.17)
    stones = grains(rng, d, 95, 0.018, (260, 1500), lambda u: (1 - u) ** 3)
    return room(rng, drive(place(d, (0, 1.0, thud), (0.01, 0.9, grind), (0.02, 0.75, stones)), 1.7), 0.5, 0.14, 1500)


def bells(rng, freqs, gap, decay, seconds, shimmer=0.0):
    out = np.zeros(count(seconds))
    for i, f in enumerate(freqs):
        note = struck(seconds, [(f, 1.0, decay), (f * 2.0, 0.35, decay * 0.6), (f * 3.01, 0.14, decay * 0.35)])
        if shimmer:
            note = note * (1 + shimmer * np.sin(2 * math.pi * rng.uniform(5, 8) * times(seconds)))
        out += place(seconds, (i * gap, 1.0, note))
    return out


def spell_arcane(rng):
    # Wavering bells over a rising rush.
    d = 0.8
    chord = bells(rng, [523.25, 698.46, 932.33], 0.035, 0.16, d, 0.4)
    u = np.clip(times(0.3) / 0.3, 0, 1)
    rush = band(noise(rng, 0.3), 700 * 2 ** (2.2 * u), 2.0) * np.sin(math.pi * u) ** 2
    return room(rng, place(d, (0.04, 0.4, chord), (0, 0.9, rush)), 0.7, 0.28)


def spell_spirit(rng):
    # A breath with a voice almost in it.
    d = 1.0
    env = np.sin(math.pi * np.clip(times(d) / d, 0, 1)) ** 1.6
    drift = 1 + 0.018 * np.sin(2 * math.pi * 4.6 * times(d))
    source = sum(tone(146.8 * drift * k * r) / k for k in range(1, 12) for r in (1.0, 1.007))
    voice = band(source, glide(d, 420, 720, 0.4), 4) + 0.6 * band(source, 1150, 6)
    air = band(noise(rng, d), glide(d, 1300, 520, 0.4), 2.5)
    return room(rng, place(d, (0, 0.55, voice * env), (0, 1.1, air * env)), 0.9, 0.4, 2200)


def spell_nature(rng):
    # Leaves and wood: rustling, two creaks, a warm knock.
    d = 0.8
    leaves = grains(rng, d, 620, 0.006, (2200, 6500), lambda u: math.sin(math.pi * min(1, u * 1.25 + 0.05)) ** 2 if u < 0.76 else 0)
    hush = band(noise(rng, d), 2800, 0.7) * bell_curve(d, 0.26, 0.12)
    wood = place(d, (0.0, 1.0, struck(0.3, [(294, 1, 0.06), (587, 0.35, 0.04), (905, 0.2, 0.02)])),
                 (0.1, 0.8, struck(0.3, [(392, 1, 0.06), (784, 0.35, 0.04), (1190, 0.15, 0.02)])))
    return room(rng, place(d, (0, 0.5, leaves), (0, 0.5, hush), (0.02, 0.6, wood)), 0.5, 0.18)


def spell_time(rng):
    # A swell played backwards into two clock ticks.
    d = 0.42
    back = (bells(rng, [659.25, 987.77], 0.0, 0.14, d, 0.0) + 0.5 * band(noise(rng, d), 2400, 1.5) * swell(d, 0.001, 0.12))[::-1]
    tick = struck(0.08, [(2350, 1, 0.006), (3900, 0.6, 0.004), (980, 0.5, 0.01)])
    tock = struck(0.1, [(1760, 1, 0.008), (3100, 0.5, 0.005), (740, 0.6, 0.012)])
    return room(rng, place(0.8, (0, 0.6, back), (0.42, 1.0, tick), (0.57, 0.8, tock)), 0.5, 0.25)


def spell_light(rng):
    # A clear open chord, like a small choir bell.
    return room(rng, place(0.95, (0, 1.0, bells(rng, [587.33, 880.0, 1174.66, 1760.0], 0.025, 0.24, 0.95, 0.12))),
                1.0, 0.35, 6000)


def spell_plain(rng):
    # Magic of no named kind: a push of air with a low tone in it.
    d = 0.5
    air = band(noise(rng, d), 450 + 1100 * bell_curve(d, 0.13, 0.08), 1.2) * swell(d, 0.09, 0.09)
    hum = tone(glide(d, 196, 294, 0.12)) * swell(d, 0.08, 0.1)
    return room(rng, place(d, (0, 1.0, air), (0, 0.35, hum)), 0.5, 0.2)


# ── Help, and the shape of the fight ────────────────────────────────────────

def heal(rng):
    # Three soft notes going up.
    notes = bells(rng, [392.0, 493.88, 587.33], 0.075, 0.17, 0.8, 0.0)
    warm = low(notes, 1700)
    return room(rng, place(0.8, (0, 1.0, warm)), 0.7, 0.25, 3000)


def guard(rng):
    # A shield brought up: a leather creak's worth of air, then a firm, low ring.
    lift = band(noise(rng, 0.12), glide(0.12, 700, 1700, 0.06), 1.3) * swell(0.12, 0.07, 0.015)
    ring = struck(0.4, [(330, 1, 0.075), (497, 0.6, 0.06), (815, 0.3, 0.035), (1290, 0.12, 0.02)])
    set_down = low(noise(rng, 0.05), 900) * swell(0.05, 0.001, 0.012)
    return room(rng, place(0.55, (0, 0.6, lift), (0.085, 0.6, ring), (0.085, 0.9, set_down)), 0.4, 0.18)


def drum(rng, f, seconds, decay):
    skin = tone(glide(seconds, f * 1.7, f, 0.03)) * swell(seconds, 0.002, decay)
    # Overtones and slap carry the drum on laptop speakers, which cannot play the low note.
    shell = struck(seconds, [(f * 2.3, 0.6, decay * 0.7), (f * 3.6, 0.4, decay * 0.5), (f * 5.1, 0.2, decay * 0.3)])
    slap = low(noise(rng, 0.06), 1500) * swell(0.06, 0.001, 0.012)
    return place(seconds, (0, 0.8, skin), (0, 0.8, shell), (0, 0.6, slap))


def horn(notes, seconds):
    """(start, length, frequency) of each note; brass opens up as it gets louder."""
    out = np.zeros(count(seconds))
    for start, length, f in notes:
        t = times(length)
        env = np.clip(t / 0.05, 0, 1) * np.clip((length - t) / 0.12, 0, 1)
        body = sum(np.sin(2 * math.pi * f * k * t * r) / k for k in range(1, 14) for r in (0.9985, 1.0015))
        out += place(seconds, (start, 1.0, low(body * env, 260 + f * 4.2 * env)))
    return out


def turn_player(rng):
    # A light drum and two rising horn notes: over to you.
    call = horn([(0.02, 0.2, 293.66), (0.2, 0.42, 440.0)], 0.75)
    return room(rng, place(0.75, (0, 0.8, drum(rng, 98, 0.35, 0.08)), (0, 0.32, call)), 0.8, 0.22, 2600)


def turn_enemy(rng):
    # Two low drums with no tune.
    x = place(0.8, (0, 1.0, drum(rng, 62, 0.5, 0.12)), (0.2, 0.85, drum(rng, 55, 0.55, 0.15)),
              (0, 0.18, horn([(0.0, 0.6, 73.42)], 0.8)))
    return room(rng, x, 0.8, 0.25, 1400)


def victory(rng):
    call = horn([(0.0, 0.2, 293.66), (0.17, 0.2, 369.99), (0.34, 0.2, 440.0), (0.51, 1.15, 587.33),
                 (0.51, 1.15, 440.0), (0.51, 1.15, 369.99)], 1.9)
    drums = place(1.9, (0, 0.7, drum(rng, 98, 0.35, 0.08)), (0.51, 1.0, drum(rng, 73, 0.6, 0.16)))
    light = bells(rng, [1174.66, 1479.98, 1760.0], 0.06, 0.35, 1.2, 0.1)
    return room(rng, place(1.9, (0, 0.34, call), (0, 0.8, drums), (0.55, 0.1, light)), 1.3, 0.3, 3500)


def defeat(rng):
    call = horn([(0.0, 0.5, 293.66), (0.45, 0.5, 261.63), (0.9, 1.3, 220.0), (0.9, 1.3, 174.61)], 2.4)
    drums = place(2.4, (0, 0.7, drum(rng, 62, 0.5, 0.12)), (0.9, 1.0, drum(rng, 49, 0.9, 0.25)))
    return room(rng, place(2.4, (0, 0.34, low(call, 900)), (0, 0.9, drums)), 1.4, 0.35, 1600)


# ── The list ────────────────────────────────────────────────────────────────

# cue: (maker, takes, loudest 50 ms in dB A-weighted). The levels leave room above
# them for several sounds at once, and for music later.
CUES = {
    "card_draw": (card_draw, 3, -35),
    "card_pick": (card_pick, 2, -36),
    "card_play": (card_play, 2, -31),
    "refused": (refused, 1, -32),
    "step": (step, 4, -37),
    "shove": (shove, 2, -32),
    "blink": (blink, 1, -31),
    "swing": (swing, 3, -33),
    "shoot": (shoot, 2, -31),
    "hit": (hit, 3, -28),
    "hit_heavy": (hit_heavy, 2, -25),
    "hit_armor": (hit_armor, 3, -28),
    "hit_shield": (hit_shield, 2, -29),
    "death": (death, 2, -28),
    "spell_fire": (spell_fire, 2, -27),
    "spell_ice": (spell_ice, 2, -28),
    "spell_storm": (spell_storm, 2, -26),
    "spell_earth": (spell_earth, 2, -27),
    "spell_arcane": (spell_arcane, 2, -28),
    "spell_spirit": (spell_spirit, 2, -28),
    "spell_nature": (spell_nature, 2, -28),
    "spell_time": (spell_time, 2, -28),
    "spell_light": (spell_light, 1, -28),
    "spell_plain": (spell_plain, 2, -30),
    "heal": (heal, 1, -30),
    "guard": (guard, 2, -31),
    "turn_player": (turn_player, 1, -29),
    "turn_enemy": (turn_enemy, 1, -32),
    "victory": (victory, 1, -25),
    "defeat": (defeat, 1, -26),
}


# ── Measuring and writing ───────────────────────────────────────────────────

def a_weighted(x):
    f = np.fft.rfftfreq(len(x), 1 / RATE)
    f2 = f ** 2
    gain = (12194 ** 2 * f2 ** 2) / ((f2 + 20.6 ** 2) * np.sqrt((f2 + 107.7 ** 2) * (f2 + 737.9 ** 2))
                                     * (f2 + 12194 ** 2)) * 1.2589
    return np.fft.irfft(np.fft.rfft(x) * gain, len(x))


def loudest(x, window=0.05):
    """Loudest 50 ms, A-weighted, in dB below full scale."""
    n = count(window)
    padded = np.concatenate([a_weighted(x), np.zeros(n)])
    total = np.cumsum(padded ** 2)
    return 10 * math.log10(np.max(total[n:] - total[:-n]) / n + 1e-12)


def make(cue, take):
    maker, _, target = CUES[cue]
    rng = np.random.default_rng(zlib.crc32(f"{cue}/{take}".encode()))
    x = maker(rng)
    x = high(x, 32)                                     # nothing a speaker only wastes effort on
    quiet = np.max(np.abs(x)) * 10 ** (-56 / 20)
    x = x[:np.flatnonzero(np.abs(x) > quiet)[-1] + 1]   # cut the silent end
    fade = min(count(0.02), len(x) // 4)
    x[-fade:] *= np.linspace(1, 0, fade)
    x *= 10 ** ((target - loudest(x)) / 20)
    peak = np.max(np.abs(x))
    return x if peak <= PEAK_CEILING else x * PEAK_CEILING / peak


def write(path, x):
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes((np.clip(x, -1, 1) * 32767).astype("<i2").tobytes())


def main():
    ap = argparse.ArgumentParser(description="Make the battle sounds.")
    ap.add_argument("--only", nargs="*", choices=sorted(CUES), help="just these cues")
    ap.add_argument("--report", action="store_true", help="measure without writing")
    ap.add_argument("--out", default=OUT_DIR)
    args = ap.parse_args()
    os.makedirs(args.out, exist_ok=True)

    print(f"{'file':<18}{'seconds':>8}{'peak dB':>9}{'loudest':>9}{'centre Hz':>11}")
    for cue in args.only or CUES:
        if cue in RECORDED:
            print(f"{cue}: recorded, left alone")
            continue
        for take in range(1, CUES[cue][1] + 1):
            x = make(cue, take)
            power = np.abs(np.fft.rfft(x)) ** 2
            centre = float(np.sum(np.fft.rfftfreq(len(x), 1 / RATE) * power) / np.sum(power))
            print(f"{cue}_{take:<{17 - len(cue)}}{len(x) / RATE:>8.2f}"
                  f"{20 * math.log10(np.max(np.abs(x))):>9.1f}{loudest(x):>9.1f}{centre:>11.0f}")
            if not args.report:
                write(os.path.join(args.out, f"{cue}_{take}.wav"), x)


if __name__ == "__main__":
    main()
