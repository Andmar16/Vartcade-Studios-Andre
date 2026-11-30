"""Tiny sequencer: notes in beats -> FluidSynth (GeneralUser GS) -> numpy, plus a few synthesized
layers (vinyl crackle, crickets, clock tick) and loop-safe mastering. Output: seamless OGG loops."""
import subprocess
import numpy as np
import fluidsynth
from scipy.io import wavfile
from scipy.signal import butter, sosfilt

SR = 44100
SF2 = "/home/claude/music/gugs/GeneralUser-GS.sf2"
DRUMS = 9

class Song:
    def __init__(self, bpm, beats):
        self.bpm, self.beats = bpm, beats
        self.ev = []           # (beat, chan, note, vel, dur_beats)
        self.programs = {}     # chan -> (bank, preset)
        self.cc = []           # (beat, chan, ctrl, value)

    def prog(self, chan, preset, bank=0):
        self.programs[chan] = (bank, preset)

    def note(self, beat, chan, note, vel, dur):
        if 0 <= beat < self.beats:
            self.ev.append((beat, chan, int(note), int(max(1, min(127, vel))), dur))

    def chord(self, beat, chan, notes, vel, dur, strum=0.0):
        for i, n in enumerate(notes):
            self.note(beat + i * strum, chan, n, vel, dur)

    def control(self, beat, chan, ctrl, value):
        self.cc.append((beat, chan, ctrl, value))

    @property
    def seconds(self):
        return self.beats * 60.0 / self.bpm

def render(song, passes=3, gain=0.55, reverb=(0.72, 0.35, 0.6, 0.45), chorus=True):
    """Plays the song three times in a row and keeps the middle pass, so the end's release and reverb
    tails are already ringing at the start. The first 60 ms are blended with the start of the next pass
    (what really follows the loop's end), so the reverb and chorus drift between passes can't click."""
    fs = fluidsynth.Synth(samplerate=float(SR), gain=gain)
    fs.setting("synth.reverb.active", 1)
    fs.setting("synth.chorus.active", 1 if chorus else 0)
    sfid = fs.sfload(SF2)
    for ch, (bank, preset) in song.programs.items():
        fs.program_select(ch, sfid, bank, preset)
    try:
        fs.set_reverb(roomsize=reverb[0], damping=reverb[1], width=reverb[2], level=reverb[3])
    except Exception:
        pass
    spb = 60.0 / song.bpm
    loop_s = int(round(song.seconds * SR))
    events = []
    for p in range(passes):
        off = p * loop_s
        for b, ch, n, v, d in song.ev:
            events.append((off + int(b * spb * SR), 1, ch, n, v))
            events.append((off + int((b + d) * spb * SR), 0, ch, n, 0))
        for b, ch, c, val in song.cc:
            events.append((off + int(b * spb * SR), 2, ch, c, val))
    events.sort(key=lambda e: (e[0], e[1]))   # note-offs before note-ons at the same sample
    total = passes * loop_s
    out, pos = [], 0
    for t, kind, ch, n, v in events:
        t = min(t, total)
        if t > pos:
            out.append(np.asarray(fs.get_samples(t - pos), dtype=np.int16))
            pos = t
        if kind == 1: fs.noteon(ch, n, v)
        elif kind == 0: fs.noteoff(ch, n)
        else: fs.cc(ch, n, v)
    if total > pos:
        out.append(np.asarray(fs.get_samples(total - pos), dtype=np.int16))
    fs.delete()
    a = np.concatenate(out).astype(np.float32).reshape(-1, 2) / 32768.0
    loop = a[loop_s: 2 * loop_s].copy()
    K = int(0.06 * SR)
    w = np.linspace(0.0, 1.0, K)[:, None]
    loop[:K] = a[2 * loop_s: 2 * loop_s + K] * (1 - w) + loop[:K] * w
    return loop

# ---------- Synthesized layers (all loop-safe: they wrap) ----------

def _bp(x, lo, hi):
    sos = butter(2, [lo / (SR / 2), hi / (SR / 2)], btype="band", output="sos")
    return sosfilt(sos, x)

def crackle(n, amount=0.012, seed=1):
    rng = np.random.default_rng(seed)
    x = np.zeros(n, np.float32)
    idx = rng.integers(0, n, int(n / SR * 22))
    x[idx] = rng.uniform(-1, 1, len(idx)) * rng.uniform(0.3, 1.0, len(idx))
    x = _bp(x, 900, 7000) * 3.0
    hiss = _bp(rng.normal(0, 1, n), 2000, 9000) * 0.05
    s = (x + hiss) * amount * 8
    return np.stack([s, np.roll(s, 37)], 1).astype(np.float32)

def crickets(n, amount=0.02, seed=3):
    rng = np.random.default_rng(seed)
    t = np.arange(n) / SR
    out = np.zeros((n, 2), np.float32)
    for k in range(3):
        f = rng.uniform(4300, 5200)
        chirp_rate = rng.uniform(2.2, 3.4)
        # chirps: bursts of 3 pulses at ~30 Hz, repeating
        phase = (t * chirp_rate + rng.random()) % 1.0
        burst = (phase < 0.12).astype(np.float32)
        pulses = (np.sin(2 * np.pi * 30 * t) > 0.2).astype(np.float32)
        swell = 0.5 + 0.5 * np.sin(2 * np.pi * t / rng.uniform(7, 11) + k)
        s = np.sin(2 * np.pi * f * t) * burst * pulses * swell
        pan = rng.uniform(0.2, 0.8)
        out[:, 0] += s * (1 - pan); out[:, 1] += s * pan
    return out * amount

def ticks(n, bpm, every_beats=1.0, amount=0.08, seed=5):
    """A dry clock tick on every beat (alternating tick / tock)."""
    out = np.zeros(n, np.float32)
    step = every_beats * 60.0 / bpm * SR
    rng = np.random.default_rng(seed)
    L = int(0.03 * SR)
    for i in range(int(n / step)):
        p = int(i * step)
        f = 2600 if i % 2 == 0 else 2100
        env = np.exp(-np.arange(L) / (0.004 * SR))
        click = np.sin(2 * np.pi * f * np.arange(L) / SR) * env + rng.normal(0, 0.3, L) * env
        out[p:p + L] += click[: max(0, min(L, n - p))]
    return np.stack([out * 0.9, out], 1) * amount

def looped(fn, n, *args, fade=0.08, **kw):
    """Renders a layer a little longer than the loop and blends its overhang into the start, so it wraps without a click."""
    K = int(fade * SR)
    x = fn(n + K, *args, **kw)
    out = x[:n].copy()
    w = np.linspace(0.0, 1.0, K)[:, None]
    out[:K] = x[n:n + K] * (1 - w) + x[:K] * w
    return out

# ---------- Mastering ----------

def master(a, target_rms_db=-19.0, peak_db=-1.0):
    a = a - a.mean(0)
    # gentle bus compression on the mid signal
    mid = np.abs(a).max(1)
    env = np.zeros_like(mid); att, rel = np.exp(-1 / (0.01 * SR)), np.exp(-1 / (0.25 * SR))
    e = 0.0
    for i in range(0, len(mid), 64):      # coarse, fast enough
        x = mid[i:i + 64].max()
        e = x if x > e else rel ** 64 * e + (1 - rel ** 64) * x
        env[i:i + 64] = e
    thr = 0.25
    gain = np.where(env > thr, (thr + (env - thr) * 0.4) / np.maximum(env, 1e-9), 1.0)
    a = a * gain[:, None]
    rms = np.sqrt((a ** 2).mean())
    a *= 10 ** (target_rms_db / 20) / max(rms, 1e-9)
    pk = np.abs(a).max()
    lim = 10 ** (peak_db / 20)
    if pk > lim:  # soft-clip the few peaks above the ceiling
        a = np.tanh(a / lim) * lim
    return a

def save(a, path_base, quality=6):
    wav = path_base + ".wav"
    wavfile.write(wav, SR, (np.clip(a, -1, 1) * 32767).astype(np.int16))
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", wav, "-c:a", "libvorbis", "-q:a", str(quality), path_base + ".ogg"], check=True)
    return path_base + ".ogg"

# ---------- Music helpers ----------

NOTE = {"C": 0, "C#": 1, "Db": 1, "D": 2, "D#": 3, "Eb": 3, "E": 4, "F": 5, "F#": 6, "Gb": 6, "G": 7, "G#": 8, "Ab": 8, "A": 9, "A#": 10, "Bb": 10, "B": 11}

def n(name, octave):
    return 12 * (octave + 1) + NOTE[name]

CHORDS = {"m": (0, 3, 7), "": (0, 4, 7), "7": (0, 4, 7, 10), "m7": (0, 3, 7, 10), "sus4": (0, 5, 7), "5": (0, 7, 12)}

def chord_notes(symbol, octave=3):
    root = symbol[:2] if len(symbol) > 1 and symbol[1] in "#b" else symbol[:1]
    q = symbol[len(root):]
    base = n(root, octave)
    return [base + i for i in CHORDS[q]], base
