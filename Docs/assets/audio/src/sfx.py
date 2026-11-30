"""Ten Days to Sundown: subtle sound effects v1, all synthesized here (no outside samples), except the
morning birds and the two chimes, which use GeneralUser GS through FluidSynth.
One-shots are mono; ambience beds are stereo seamless loops. Levels are set low on purpose:
they sit under the music and the game plays them quieter still (Settings > Sound)."""
import os, sys
import numpy as np
from scipy.signal import butter, sosfilt
from engine import SR, Song, render, n, save, looped

OUT = "/home/claude/music/sfx/"
os.makedirs(OUT, exist_ok=True)
R = np.random.default_rng(11)

def t_(sec): return np.arange(int(sec * SR)) / SR
def noise(sec): return R.normal(0, 1, int(sec * SR))
def filt(x, kind, f, order=2):
    w = [v / (SR / 2) for v in f] if isinstance(f, (list, tuple)) else f / (SR / 2)
    return sosfilt(butter(order, w, btype=kind, output="sos"), x)
def env_exp(sec, decay, attack=0.002):
    t = t_(sec); a = np.minimum(1, t / attack); return a * np.exp(-t / decay)
def env_ar(sec, attack, release):
    t = t_(sec); return np.minimum(1, t / attack) * np.clip((sec - t) / release, 0, 1)
def norm(x, peak_db):
    x = x - x.mean(); return x / (np.abs(x).max() + 1e-9) * 10 ** (peak_db / 20)
def pad(x, sec):  # place at start of a buffer of length sec
    out = np.zeros(int(sec * SR)); out[:min(len(x), len(out))] += x[:len(out)]; return out
def at(buf, x, sec):
    i = int(sec * SR); j = min(len(buf), i + len(x)); buf[i:j] += x[: j - i]; return buf
def echo(x, delay=0.06, fb=0.3, taps=4):
    out = x.copy()
    for k in range(1, taps + 1):
        d = int(delay * k * SR)
        if d < len(x): out[d:] += x[:-d] * fb ** k
    return out
def mix(*xs):
    """Adds sounds of different lengths (shorter ones padded with silence)."""
    L = max(len(x) for x in xs); out = np.zeros(L)
    for x in xs: out[:len(x)] += x
    return out
def tail(x, sec=0.35):
    """Short soft room so dry synth clicks sit in the space."""
    ir = R.normal(0, 1, int(sec * SR)) * np.exp(-t_(sec) / (sec / 5))
    ir = filt(ir, "low", 3500) * 0.05
    y = np.convolve(x, ir)[: len(x) + len(ir)]
    return np.concatenate([x, np.zeros(len(ir))])[: len(y)] + y

S = {}

# ---------------- UI
S["ui_hover"] = norm(filt(noise(0.03), "band", [2000, 6000]) * env_exp(0.03, 0.005), -22)
def thock(f0=170, f1=120, sec=0.12, click=0.4):
    t = t_(sec); f = np.linspace(f0, f1, len(t))
    body = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / 0.035)
    c = filt(noise(sec), "band", [900, 3500]) * np.exp(-t / 0.006) * click
    return body + c
S["ui_click"] = norm(tail(thock()), -10)
S["ui_back"] = norm(tail(np.concatenate([thock(150, 110, 0.07), thock(120, 90, 0.12)])), -11)
S["ui_stamp"] = norm(tail(mix(thock(110, 70, 0.18, 0.9), filt(noise(0.18), "low", 900) * env_exp(0.18, 0.02) * 0.6)), -8)   # READY
S["ui_pin"] = norm(tail(mix(filt(noise(0.05), "band", [3000, 8000]) * env_exp(0.05, 0.004), thock(260, 200, 0.06, 0.2) * 0.5)), -12)

# ---------------- Cards and paper
def paper_slide(sec=0.18, lo=1500, hi=6500):
    x = filt(noise(sec), "band", [lo, hi]) * np.sin(np.pi * t_(sec) / sec) ** 1.5
    return x * (0.7 + 0.3 * R.random(len(x)))
S["card_draw"] = norm(tail(paper_slide(0.2)), -12)
S["card_play"] = norm(tail(mix(filt(noise(0.06), "band", [300, 3000]) * env_exp(0.06, 0.012), thock(95, 70, 0.1, 0) * 0.7, paper_slide(0.08) * 0.4)), -9)
S["card_flip"] = norm(tail(at(at(np.zeros(int(0.16 * SR)), paper_slide(0.05, 2500, 8000), 0), paper_slide(0.06, 2000, 7000), 0.07)), -14)
def rip(sec=0.42):
    x = filt(noise(sec), "band", [900, 7500])
    grains = (R.random(len(x)) < np.linspace(0.02, 0.08, len(x))).astype(float)
    grains = filt(grains, "low", 400) * 30
    return x * np.clip(grains, 0, 1.4) * np.minimum(1, t_(sec) / 0.05) * np.clip((sec - t_(sec)) / 0.08, 0, 1)
S["calendar_tear"] = norm(tail(rip()), -9)
S["paper_whoosh"] = norm(filt(noise(0.35), "low", 1800) * np.sin(np.pi * t_(0.35) / 0.35) ** 2, -18)

# ---------------- Day / night dial, Rondo wheel
def ratchet_click(): return filt(noise(0.02), "band", [2500, 7000]) * env_exp(0.02, 0.003) + np.sin(2 * np.pi * 2200 * t_(0.02)) * env_exp(0.02, 0.004) * 0.3
d = np.zeros(int(1.3 * SR))
times = np.cumsum(np.linspace(0.06, 0.13, 10))
for k, tm in enumerate(times):
    at(d, ratchet_click() * (1 - k * 0.05), tm)
S["dial_turn"] = norm(tail(d), -14)
S["rondo_tick"] = norm(filt(noise(0.025), "band", [1800, 6000]) * env_exp(0.025, 0.004) + np.sin(2 * np.pi * 1250 * t_(0.025)) * env_exp(0.025, 0.006) * 0.4, -14)
spin = filt(noise(1.2), "band", [150, 900]) * np.sin(np.pi * t_(1.2) / 1.2) ** 0.7 * (0.6 + 0.4 * np.sin(2 * np.pi * 9 * t_(1.2)))
S["rondo_spin"] = norm(spin, -18)
def bell(f, sec=1.6, decay=0.5, ratio=3.5, index=2.0):
    t = t_(sec); I = index * np.exp(-t / 0.25)
    return np.sin(2 * np.pi * f * t + I * np.sin(2 * np.pi * f * ratio * t)) * np.exp(-t / decay)
S["rondo_land"] = norm(tail(mix(thock(120, 80, 0.2, 0.6), bell(1318, 1.2, 0.35) * 0.35)), -9)
def gong(f=98, sec=3.0):
    t = t_(sec); parts = [(1, 1), (2.41, 0.5), (3.9, 0.3), (5.3, 0.15)]
    g = sum(a * np.sin(2 * np.pi * f * r * t * (1 - 0.01 * np.exp(-t))) * np.exp(-t / (1.2 / r ** 0.5)) for r, a in parts)
    return g * np.minimum(1, t / 0.01)
S["night_gong"] = norm(gong(), -12)

# ---------------- Street life
def caw(f0=560, sec=0.32):
    t = t_(sec); f = f0 * (1 - 0.25 * t / sec) * (1 + 0.02 * R.normal(0, 1, len(t)).cumsum() / np.sqrt(len(t)))
    saw = 2 * ((np.cumsum(f) / SR) % 1) - 1
    v = filt(saw, "band", [900, 1300]) + 0.7 * filt(saw, "band", [1700, 2300]) + 0.2 * filt(noise(sec), "band", [1000, 3000])
    return v * np.sin(np.pi * t / sec) ** 0.6
def crow(n_caws, f0):
    out = np.zeros(int((0.45 * n_caws + 0.6) * SR))
    for k in range(n_caws):
        at(out, caw(f0 * (1 - 0.04 * k), 0.28 + 0.05 * R.random()), k * 0.42)
    return filt(echo(out, 0.11, 0.25), "low", 3200)
S["crow_caw_1"] = norm(crow(2, 560), -16)
S["crow_caw_2"] = norm(crow(3, 600), -17)
def flap(sec=0.55):
    t = t_(sec); am = 0.5 + 0.5 * np.sign(np.sin(2 * np.pi * (14 + 6 * R.random()) * t + 3 * np.sin(2 * np.pi * 2 * t)))
    return filt(noise(sec), "low", 1400) * am * np.sin(np.pi * t / sec)
S["laundry_flap"] = norm(filt(flap(), "high", 120), -22)
def jeepney(sec=6.0):
    t = t_(sec); f = 46 * (1 + 0.04 * np.sin(2 * np.pi * 0.3 * t)) * np.where(t < sec / 2, 1.03, 0.97)
    ph = np.cumsum(f) / SR
    eng = sum(np.sin(2 * np.pi * ph * k) / k for k in range(1, 9)) + filt(noise(sec), "low", 300) * 0.8
    swell = np.exp(-((t - sec / 2) / (sec / 4)) ** 2)
    horn = np.zeros(len(t))
    for st in (2.4, 2.75):
        h = t_(0.22); tone = np.sign(np.sin(2 * np.pi * 415 * h)) + np.sign(np.sin(2 * np.pi * 523 * h))
        at(horn, filt(tone, "band", [300, 2500]) * env_ar(0.22, 0.01, 0.05) * 0.35, st)
    mono = filt(eng * swell * 0.6 + horn, "low", 1800)
    pan = np.clip(t / sec, 0, 1)
    return np.stack([mono * (1 - pan), mono * pan], 1)
S["jeepney_far"] = jeepney()
S["jeepney_far"] = S["jeepney_far"] / np.abs(S["jeepney_far"]).max() * 10 ** (-20 / 20)
def creak(sec=0.7):
    t = t_(sec); rate = 38 + 20 * np.sin(np.pi * t / sec)
    pulses = (np.diff(np.floor(np.cumsum(rate) / SR), prepend=0) > 0).astype(float)
    return filt(pulses, "band", [500, 1600]) * np.sin(np.pi * t / sec) ** 0.5 * 4
S["lamp_creak"] = norm(tail(creak()), -24)


# ---------------- The live menu street (v1.2, Nov 30): the jeepney stops by, the rooster, the cat, the lamp
def diesel(sec, f_curve, load):
    """A tired diesel: a stack of harmonics on a wobbling firing rate, rattle noise, all following the curves."""
    t = t_(sec); f = f_curve(t) * (1 + 0.015 * np.sin(2 * np.pi * 7 * t))
    ph = np.cumsum(f) / SR
    eng = sum(np.sin(2 * np.pi * ph * k + k) / k ** 0.9 for k in range(1, 12))
    knock = filt((np.diff(np.floor(ph * 2), prepend=0) > 0).astype(float), "band", [600, 2400]) * 3
    rumble = filt(noise(sec), "low", 260)
    return (eng * 0.6 + knock * 0.35 + rumble * 0.6) * load(t)
def honk(sec=0.2):
    h = t_(sec); tone = np.sign(np.sin(2 * np.pi * 415 * h)) + np.sign(np.sin(2 * np.pi * 523 * h))
    return filt(tone, "band", [300, 2800]) * env_ar(sec, 0.01, 0.05)
def squeal(sec=0.6):
    t = t_(sec); f = 2600 - 500 * t / sec
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.sin(np.pi * t / sec) * 0.25 + filt(noise(sec), "band", [2000, 5000]) * 0.15 * np.sin(np.pi * t / sec)
arrive = diesel(4.2, lambda t: 62 - 22 * np.clip(t / 3.6, 0, 1), lambda t: np.clip(t / 1.2, 0, 1) ** 1.5 * (1 - 0.35 * np.clip((t - 3.2) / 0.8, 0, 1)))
at(arrive, squeal(0.7), 3.2)                                                                  # brakes
S["jeep_arrive"] = norm(filt(arrive, "low", 2200), -15)
S["jeep_idle"] = norm(filt(diesel(5.0, lambda t: 38 + 0 * t, lambda t: np.minimum(1, t / 0.2) * np.clip((5.0 - t) / 0.3, 0, 1) * 0.8), "low", 1600), -19)
S["jeep_horn"] = norm(at(at(np.zeros(int(0.7 * SR)), honk(0.16), 0), honk(0.3), 0.24), -14)
leave = diesel(4.0, lambda t: 40 + 40 * np.clip(t / 2.5, 0, 1) ** 0.7, lambda t: np.minimum(1, t / 0.1) * (1 - np.clip((t - 1.5) / 2.5, 0, 1)) ** 1.2)
S["jeep_leave"] = norm(filt(leave, "low", 2400), -14)

def voice(f_pts, sec, formants, breath=0.15):
    """A glide through (time, pitch) points, shaped by formant bands: animal calls."""
    t = t_(sec); f = np.interp(t, [p[0] for p in f_pts], [p[1] for p in f_pts])
    f = f * (1 + 0.012 * np.sin(2 * np.pi * 6 * t))
    saw = 2 * ((np.cumsum(f) / SR) % 1) - 1
    v = sum(a * filt(saw, "band", [lo, hi]) for (lo, hi), a in formants) + breath * filt(noise(sec), "band", [1500, 4000])
    return v
def rooster_crow():
    out = np.zeros(int(2.4 * SR))
    syl = [(0.0, 0.16, [(0, 620), (0.16, 700)]), (0.2, 0.18, [(0, 760), (0.18, 820)]), (0.42, 0.22, [(0, 850), (0.22, 900)]),
           (0.7, 0.95, [(0, 900), (0.25, 980), (0.7, 820), (0.95, 560)])]
    for st, ln, pts in syl:
        v = voice(pts, ln, [((800, 1300), 1.0), ((1800, 2600), 0.6), ((3000, 3800), 0.25)], 0.2)
        at(out, v * np.sin(np.pi * t_(ln) / ln) ** 0.4, st)
    return filt(echo(out, 0.13, 0.22), "low", 4000)
S["rooster_crow"] = norm(rooster_crow(), -19)
def meow():
    ln = 0.75
    v = voice([(0, 520), (0.25, 760), (0.55, 700), (0.75, 480)], ln, [((600, 1100), 1.0), ((1300, 2200), 0.8), ((2800, 3600), 0.3)], 0.1)
    vow = np.interp(t_(ln), [0, 0.2, 0.5, ln], [0.3, 1, 0.9, 0.2])
    return v * vow * np.sin(np.pi * t_(ln) / ln) ** 0.5
S["cat_meow"] = norm(filt(echo(meow(), 0.09, 0.2), "low", 4200), -21)
def buzz(sec=0.6):
    t = t_(sec); hum = np.sign(np.sin(2 * np.pi * 120 * t)) * 0.4 + np.sin(2 * np.pi * 240 * t) * 0.3
    flick = (R.random(len(t)) < 0.002).astype(float)
    return filt(hum, "band", [100, 2500]) * (0.4 + 0.6 * np.abs(np.sin(2 * np.pi * 9 * t))) * np.sin(np.pi * t / sec) + filt(flick, "high", 2000) * 3
S["lamp_buzz"] = norm(buzz(), -27)
def rustle(sec=1.6):
    t = t_(sec); x = filt(noise(sec), "band", [1500, 7000])
    am = np.clip(filt((R.random(len(t)) < 0.004).astype(float), "low", 30) * 40, 0, 1)
    return x * (0.25 + am) * np.sin(np.pi * t / sec)
S["paper_rustle"] = norm(rustle(), -24)
def dog():
    out = np.zeros(int(1.6 * SR))
    for k, st in enumerate((0, 0.32, 0.9)):
        ln = 0.18
        v = voice([(0, 380), (0.05, 520), (ln, 300)], ln, [((400, 900), 1.0), ((1100, 1800), 0.7)], 0.35) * np.exp(-t_(ln) / 0.08)
        at(out, v * (1 - 0.2 * k), st)
    return filt(echo(out, 0.18, 0.35, 5), "low", 1500)
S["dog_far"] = norm(dog(), -26)
def tricycle(sec=5.0):
    t = t_(sec); f = 78 * (1 + 0.1 * np.sin(2 * np.pi * 0.4 * t))
    ph = np.cumsum(f) / SR
    eng = filt(np.sign(np.sin(2 * np.pi * ph)) + 0.5 * np.sign(np.sin(4 * np.pi * ph)), "band", [150, 1500])
    swell = np.exp(-((t - sec * 0.55) / (sec / 4)) ** 2)
    mono = eng * swell
    pan = np.clip(1 - t / sec, 0, 1)
    return np.stack([mono * (1 - pan), mono * pan], 1)
x = tricycle(); S["tricycle_far"] = x / np.abs(x).max() * 10 ** (-26 / 20)

# ---------------- Chimes and birds (soundfont)
def sf_one(prog, notes, sec, bpm=60, vel=70, bank=0):
    s = Song(bpm, sec * bpm / 60); s.prog(0, prog, bank)
    for beat, nn, dur in notes: s.note(beat, 0, nn, vel, dur)
    return render(s, passes=1 if False else 3, gain=0.6).mean(1)
def sf_shot(prog, notes, sec, vel=70):
    """One pass (not a loop): render 3 passes but keep the first by giving an empty pattern after it."""
    import fluidsynth
    from engine import SF2
    fs = fluidsynth.Synth(samplerate=float(SR), gain=0.6); sf = fs.sfload(SF2); fs.program_select(0, sf, 0, prog)
    total = int(sec * SR); evs = []
    for st, nn, dur in notes:
        evs += [(int(st * SR), 1, nn), (int((st + dur) * SR), 0, nn)]
    evs.sort(); pos = 0; out = []
    for tm, kind, nn in evs:
        if tm > pos: out.append(np.asarray(fs.get_samples(tm - pos), np.int16)); pos = tm
        fs.noteon(0, nn, vel) if kind else fs.noteoff(0, nn)
    out.append(np.asarray(fs.get_samples(total - pos), np.int16)); fs.delete()
    return np.concatenate(out).astype(np.float32).reshape(-1, 2).mean(1) / 32768
S["turn_chime"] = norm(sf_shot(10, [(0, n("E", 6), 0.6), (0.14, n("B", 5), 1.0)], 2.0), -12)       # music box
S["morning_birds"] = norm(filt(sf_shot(123, [(0, 79, 0.5), (0.7, 84, 0.4), (1.6, 81, 0.5)], 3.0, 55), "high", 1500), -22)


# ---------------- The ending (v1.1): the Bunker Key moment, the hatch, counting cans
def sparkle(sec=1.4):
    out = np.zeros(int(sec * SR))
    for k in range(14):
        b = bell(R.uniform(2600, 5200), 0.4, 0.09, 2.0, 0.8) * R.uniform(0.15, 0.35)
        at(out, b, 0.15 + k * 0.06 + R.uniform(0, 0.03))
    return out
S["key_reveal"] = norm(tail(mix(
    sf_shot(9, [(0, n("C", 6), 0.3), (0.07, n("E", 6), 0.3), (0.14, n("G", 6), 0.3), (0.21, n("C", 7), 0.8)], 2.4, 90),  # glockenspiel run
    sf_shot(52, [(0.2, n("C", 4), 1.6), (0.2, n("G", 4), 1.6), (0.2, n("E", 5), 1.6)], 2.4, 80) * 0.7,              # a choir "aah"
    sparkle() * 0.6), 0.5), -8)
def clang(f=74, sec=1.6):
    t = t_(sec); parts = [(1, 1), (2.76, 0.6), (5.4, 0.35), (8.9, 0.2)]
    g = sum(a * np.sin(2 * np.pi * f * r * t) * np.exp(-t / (0.5 / r ** 0.4)) for r, a in parts)
    hit = filt(noise(sec), "band", [200, 2500]) * np.exp(-t / 0.03)
    return g * np.minimum(1, t / 0.003) + hit * 0.8
S["hatch_shut"] = norm(tail(mix(clang(), thock(90, 50, 0.35, 0.8) * 1.2), 0.6), -7)
S["can_tick"] = norm(mix(bell(2350, 0.18, 0.05, 2.7, 1.2), filt(noise(0.03), "high", 3000) * env_exp(0.03, 0.004) * 0.3), -16)

# ---------------- Ambience beds (stereo, seamless)
def room_tone(nlen, fan=True, hum=0.02):
    t = np.arange(nlen) / SR
    tone = filt(R.normal(0, 1, nlen), "low", 220) * 0.5
    out = tone + hum * (np.sin(2 * np.pi * 60 * t) + 0.5 * np.sin(2 * np.pi * 120 * t) + 0.25 * np.sin(2 * np.pi * 180 * t))
    if fan:  # blade swish at the speed the fan art spins (420 deg/s, 3 blades = 3.5 swishes/s)
        sw = filt(R.normal(0, 1, nlen), "band", [250, 1400]) * (0.55 + 0.45 * np.sin(2 * np.pi * 3.5 * t) ** 2) * 0.35
        out = out + sw
    return np.stack([out, np.roll(out, 211)], 1)
def street_bed(nlen):
    t = np.arange(nlen) / SR
    wind = filt(R.normal(0, 1, nlen), "band", [120, 900]) * (0.5 + 0.5 * np.sin(2 * np.pi * t / 9.0) ** 2) * 0.6
    traffic = filt(R.normal(0, 1, nlen), "low", 160) * 0.7
    out = wind + traffic
    return np.stack([out, np.roll(out, 557)], 1)
AMB = {
    "amb_room_day": (lambda k: room_tone(k, True, 0.02), 20, -36),
    "amb_room_night": (lambda k: room_tone(k, True, 0.03) * np.array([0.8, 0.8]), 20, -39),
    "amb_street": (street_bed, 24, -36),
}

def write_all(which=None):
    for name, x in S.items():
        if which and name not in which: continue
        save(np.asarray(x, np.float32), OUT + name, quality=4)
    for name, (fn, sec, rms_db) in AMB.items():
        if which and name not in which: continue
        a = looped(lambda k: fn(k), int(sec * SR), fade=0.5)
        a = a / (np.sqrt((a ** 2).mean()) + 1e-9) * 10 ** (rms_db / 20)
        save(a.astype(np.float32), OUT + name, quality=4)
    print("sfx", sorted(os.listdir(OUT)))

if __name__ == "__main__":
    write_all(sys.argv[1:] or None)
