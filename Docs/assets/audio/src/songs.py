"""Ten Days to Sundown: background music v1. Five original loops written for the game's moods
(from the team's notes in 10_Sound_Mood/LINKS.txt):
  menu     "Silong"     sad-ish, with a beat, pre-war         (menu + lobby)
  day      "Scavenge"   steady, quietly driving (v2)           (Day phase)
  night    "Vigil"      poetic, thematic, quiet                (Night phase)
  pressure "Last Days"  pressure and stress                    (last 3 Days, disasters)
  sundown  "Sundown"    bittersweet, a little epic (v2)        (results)
Rendered with GeneralUser GS (free for commercial music)."""
import os, sys
import numpy as np
from engine import *

OUT = "/home/claude/music/out/"
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(7)

def hv(v, spread=8):  # humanized velocity
    return int(v + rng.integers(-spread, spread + 1))

def bars(prog_str):
    return prog_str.split()

def melody(song, ch, start_bar, phrase, octave_shift=0, vel=78, tremolo=None):
    """phrase: list of bars; each bar a list of (beat, note-name+octave, dur). tremolo = repeat step in beats."""
    for bi, bar in enumerate(phrase):
        for beat, name, dur in bar:
            nn = n(name[:-1], int(name[-1])) + 12 * octave_shift
            t = (start_bar + bi) * 4 + beat
            if tremolo and dur > tremolo * 1.5:
                k = 0
                while k * tremolo < dur - 0.01:
                    song.note(t + k * tremolo, ch, nn, hv(vel if k % 2 == 0 else vel - 14, 4), tremolo * 0.95)
                    k += 1
            else:
                song.note(t, ch, nn, hv(vel, 4), dur * 0.95)

# ---------------------------------------------------------------- MENU: Silong
def menu():
    s = Song(84, 64)
    s.prog(0, 24)           # nylon guitar
    s.prog(1, 25)           # steel guitar, played tremolo like a rondalla bandurria
    s.prog(2, 32)           # acoustic bass
    s.prog(3, 49)           # slow strings
    s.prog(DRUMS, 40, 128)  # brush kit
    prog = bars("Am F C G Am F E E Dm Am F C Dm Am E E")
    for b, sym in enumerate(prog):
        notes, root = chord_notes(sym, 3)
        t = b * 4
        # guitar arpeggio, 8ths: low root, 5th, octave, 3rd up, octave, 5th, 3rd, octave
        low = root - 12
        third = notes[1] + 12
        fifth = notes[2]
        pat = [low, fifth, root + 12, third, root + 12, fifth, third, root + 12]
        for i, p in enumerate(pat):
            s.note(t + i * 0.5, 0, p, hv(62 if i % 2 == 0 else 50), 1.4)
        # bass: root on 1, fifth on 3 (and a pickup)
        s.note(t, 2, root - 12, hv(82), 1.8)
        s.note(t + 2, 2, root - 5, hv(70), 1.4)
        s.note(t + 3.5, 2, root - 12, hv(58), 0.45)
        # strings swell in the second half
        if b >= 8:
            s.chord(t, 3, [x + 12 for x in notes[:3]], hv(42, 4), 3.9)
        # brush beat: kick 1 and the & of 2, brush snare on 2 and 4, soft hats
        s.note(t, DRUMS, 36, hv(78), 0.3)
        s.note(t + 1.5, DRUMS, 36, hv(60), 0.3)
        s.note(t + 1, DRUMS, 38, hv(58), 0.3)
        s.note(t + 3, DRUMS, 38, hv(62), 0.3)
        for i in range(8):
            s.note(t + i * 0.5 + (0.06 if i % 2 else 0), DRUMS, 42, hv(36 if i % 2 == 0 else 26, 4), 0.2)
    A = [[(0, "E5", 1.5), (1.5, "D5", 0.5), (2, "C5", 1), (3, "B4", 1)],
         [(0, "A4", 2), (2, "C5", 1), (3, "A4", 1)],
         [(0, "G#4", 1.5), (1.5, "A4", 0.5), (2, "B4", 2)],
         [(0, "E4", 3)]]
    B = [[(0, "F5", 1.5), (1.5, "E5", 0.5), (2, "D5", 1), (3, "A4", 1)],
         [(0, "C5", 1), (1, "B4", 0.5), (1.5, "A4", 0.5), (2, "E5", 2)],
         [(0, "F5", 1), (1, "E5", 1), (2, "C5", 1), (3, "A4", 1)],
         [(0, "G4", 1.5), (1.5, "A4", 0.5), (2, "C5", 2)],
         [(0, "D5", 1), (1, "F5", 1), (2, "A5", 1.5), (3.5, "G5", 0.5)],
         [(0, "E5", 2), (2, "C5", 1), (3, "A4", 1)],
         [(0, "B4", 1), (1, "G#4", 1), (2, "B4", 1), (3, "D5", 1)],
         [(0, "E5", 3)]]
    melody(s, 1, 4, A, vel=70, tremolo=0.25)
    melody(s, 1, 8, B, vel=74, tremolo=0.25)
    a = render(s, gain=0.6)
    a += looped(crackle, len(a), 0.010)
    return a

# ---------------------------------------------------------------- DAY: Scavenge (v2: steady, not bouncy)
def day():
    """v2 (Andre: v1 was too bouncy). Slower, even 8ths with no accents, kick only on 1 and 3,
    soft rim clicks, long bass notes, a quiet pad, and the menu's tremolo guitar coming back in bar 9."""
    s = Song(100, 64)
    s.prog(0, 27)            # clean electric guitar, muted arpeggio
    s.prog(1, 33)            # fingered bass
    s.prog(2, 89)            # warm pad
    s.prog(3, 25)            # steel guitar tremolo (the menu's bandurria sound)
    s.prog(DRUMS, 0, 128)    # standard kit, played soft
    prog = bars("Em C G D Em C D B C G D Em C G B B")
    for b, sym in enumerate(prog):
        notes, root = chord_notes(sym, 3)
        t = b * 4
        pat = [notes[0], notes[2], notes[0] + 12, notes[1] + 12, notes[2] + 12, notes[1] + 12, notes[0] + 12, notes[2]]
        for i, p in enumerate(pat):
            s.note(t + i * 0.5, 0, p, hv(56, 4), 0.42)
        s.note(t, 1, root - 12, hv(70, 4), 1.9)
        s.note(t + 2, 1, root - 12 + (7 if b % 2 else 0), hv(62, 4), 1.9)
        s.chord(t, 2, [x + 12 for x in notes[:3]], hv(36, 3), 3.95)
        s.note(t, DRUMS, 36, hv(70, 4), 0.2)
        s.note(t + 2, DRUMS, 36, hv(64, 4), 0.2)
        s.note(t + 1, DRUMS, 37, hv(46, 4), 0.2)
        s.note(t + 3, DRUMS, 37, hv(50, 4), 0.2)
        for i in range(4):
            s.note(t + i, DRUMS, 70, hv(34, 4), 0.2)   # maracas on the beat
    tune = [[(0, "B4", 1.5), (1.5, "A4", 0.5), (2, "G4", 2)],
            [(0, "E4", 3)],
            [(0, "F#4", 1), (1, "A4", 1), (2, "B4", 2)],
            [(0, "E4", 3)],
            [(0, "G4", 1.5), (1.5, "A4", 0.5), (2, "B4", 1), (3, "D5", 1)],
            [(0, "B4", 3)],
            [(0, "D#5", 2), (2, "F#5", 1), (3, "D#5", 1)],
            [(0, "B4", 4)]]
    melody(s, 3, 8, tune, vel=60, tremolo=0.25)
    return render(s, gain=0.55, reverb=(0.6, 0.4, 0.6, 0.35))

# ---------------------------------------------------------------- NIGHT: Vigil
def night():
    s = Song(66, 48)
    s.prog(0, 89)    # warm pad
    s.prog(1, 10)    # music box
    s.prog(2, 108)   # kalimba, played like a quiet gong-chime row
    s.prog(3, 33)    # fingered bass
    prog = bars("Dm Bb F C Dm Gm Bb A Dm Bb Gm A")
    for b, sym in enumerate(prog):
        notes, root = chord_notes(sym, 3)
        t = b * 4
        s.chord(t, 0, notes[:3], hv(52, 4), 3.95)
        s.note(t, 3, root - 12, hv(60, 4), 3.6)
        if b >= 4:
            pat = [root, root + 7, root + 3 if "m" in sym else root + 4, root + 7]
            for i in range(8):
                s.note(t + i * 0.5, 2, pat[i % 4] + 12, hv(40 if i % 4 == 0 else 30, 4), 0.45)
    tune = [[(0, "A5", 1.5), (2, "F5", 1)],
            [(0, "D5", 2), (2.5, "F5", 0.5), (3, "G5", 1)],
            [(0, "A5", 2), (2, "C6", 2)],
            [(0, "G5", 3)],
            [(0, "A5", 1), (1, "F5", 1), (2, "D5", 2)],
            [(0, "G5", 1.5), (1.5, "F5", 0.5), (2, "D5", 2)],
            [(0, "F5", 2), (2, "D5", 1), (3, "F5", 1)],
            [(0, "E5", 3)],
            [(0, "A5", 1.5), (2, "D6", 2)],
            [(0, "C6", 1), (1, "A5", 1), (2, "F5", 2)],
            [(0, "G5", 1.5), (1.5, "A5", 0.5), (2, "Bb5", 2)],
            [(0, "A5", 2), (2, "C#5", 2)]]
    melody(s, 1, 0, tune, vel=58)
    a = render(s, gain=0.6, reverb=(0.9, 0.3, 0.9, 0.7))
    a += looped(crickets, len(a), 0.012)
    return a

# ---------------------------------------------------------------- PRESSURE: Last Days
def pressure():
    s = Song(132, 64)
    s.prog(0, 48)            # strings (staccato ostinato)
    s.prog(1, 48)            # strings (low sustain)
    s.prog(2, 61)            # brass section
    s.prog(3, 47)            # timpani
    s.prog(DRUMS, 48, 128)   # orchestra kit
    prog = bars("Cm Cm Ab Ab Fm Fm G G Cm Cm Ab Ab Fm Fm G G")
    for b, sym in enumerate(prog):
        notes, root = chord_notes(sym, 4)
        t = b * 4
        third = 3 if "m" in sym else 4
        pat = [0, 0, third, 0, 7, 0, 8, 7]
        for i, p in enumerate(pat):
            s.note(t + i * 0.5, 0, root + p, hv(70 if i % 2 == 0 else 58), 0.3)
        if b % 2 == 0:
            s.note(t, 1, root - 24, hv(66, 4), 7.8)
            s.note(t, 1, root - 12, hv(54, 4), 7.8)
            s.note(t, 3, root - 24, hv(96), 1.0)
        if b >= 8 and b % 2 == 0:
            s.chord(t, 2, [x - 12 for x in notes[:3]], hv(62, 4), 7.6)
        # heartbeat: lub-dub every two beats
        for k in (0, 2):
            s.note(t + k, DRUMS, 36, hv(88), 0.2)
            s.note(t + k + 0.35, DRUMS, 36, hv(62), 0.2)
        if b == 15:
            for i in range(16):
                s.note(t + i * 0.25, 3, n("G", 2), 60 + i * 3, 0.24)
    a = render(s, gain=0.55, reverb=(0.6, 0.4, 0.6, 0.4))
    a += looped(ticks, len(a), 132, 1.0, 0.05, fade=0.002)
    return a

# ---------------------------------------------------------------- SUNDOWN: results (v2: less epic)
def sundown():
    """v2 (Andre: fun but too epic). Same tune, now bittersweet: soft choir and strings, nylon guitar,
    the tune on tremolo steel guitar and a gentle horn; no timpani hits, toms or crashes."""
    s = Song(72, 32)
    s.prog(0, 52)            # choir aahs, soft
    s.prog(1, 25)            # steel guitar tremolo (tune)
    s.prog(2, 49)            # slow strings
    s.prog(3, 24)            # nylon guitar arpeggio
    s.prog(4, 60)            # french horn, answering
    s.prog(DRUMS, 40, 128)   # brush kit
    prog = bars("Am F C G Am F Dm E")
    for b, sym in enumerate(prog):
        notes, root = chord_notes(sym, 4)
        t = b * 4
        s.chord(t, 0, notes[:3], hv(44, 4), 3.95)
        s.chord(t, 2, [root - 12, notes[1] - 12, notes[2] - 12], hv(48, 4), 3.95)
        s.note(t, 2, root - 24, hv(54, 4), 3.95)
        low = root - 24
        pat = [low, notes[2] - 12, root - 12, notes[1], root - 12, notes[2] - 12, notes[1], root - 12]
        for i, p in enumerate(pat):
            s.note(t + i * 0.5, 3, p, hv(54 if i % 2 == 0 else 44, 4), 1.2)
        s.note(t, DRUMS, 36, hv(56, 4), 0.3)
        s.note(t + 1, DRUMS, 38, hv(42, 4), 0.3)
        s.note(t + 2.5, DRUMS, 36, hv(46, 4), 0.3)
        s.note(t + 3, DRUMS, 38, hv(46, 4), 0.3)
        if b in (3, 7):
            s.note(t + 2, 4, notes[2] - 12, hv(52, 4), 2.0)
    tune = [[(0, "A4", 2), (2, "C5", 1), (3, "E5", 1)],
            [(0, "F5", 3), (3, "E5", 1)],
            [(0, "E5", 2), (2, "D5", 1), (3, "C5", 1)],
            [(0, "D5", 3), (3, "B4", 1)],
            [(0, "C5", 2), (2, "E5", 1), (3, "A5", 1)],
            [(0, "A5", 2), (2, "G5", 1), (3, "F5", 1)],
            [(0, "F5", 2), (2, "E5", 1), (3, "D5", 1)],
            [(0, "E5", 4)]]
    melody(s, 1, 0, tune, vel=70, tremolo=0.25)
    return render(s, gain=0.55, reverb=(0.8, 0.35, 0.8, 0.5))

TRACKS = {"menu_silong": menu, "day_scavenge": day, "night_vigil": night, "pressure_lastdays": pressure, "sundown_results": sundown}
LEVEL = {"menu_silong": -20, "day_scavenge": -22, "night_vigil": -22, "pressure_lastdays": -20, "sundown_results": -20}

if __name__ == "__main__":
    which = sys.argv[1:] or list(TRACKS)
    for name in which:
        a = master(TRACKS[name](), LEVEL[name])
        path = save(a, OUT + name)
        print(name, f"{len(a)/SR:.1f}s", "peak", round(float(np.abs(a).max()), 3), path)
