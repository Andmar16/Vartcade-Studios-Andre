"""A 14 s preview of the live main-menu street (same layers, timings and sounds as StreetBackdrop.cs), for review.
Writes /home/claude/envd/menu_street_preview.mp4 (1280 x 720, 30 fps, with sound)."""
import math, os, subprocess, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
import soundfile as sf

S3 = "/home/claude/vartcade-studios-andre/Assets/_Project/Resources/StreetV3/"
SFX = "/home/claude/music/sfx/"
OUT = "/home/claude/envd/menu_street_preview.mp4"
TMP = "/tmp/menuprev/"; os.makedirs(TMP, exist_ok=True)
FPS, T, SC = 30, 14.0, 1280 / 1920
R = random.Random(4)

def L(n): return Image.open(S3 + n).convert("RGBA")
base = L("street_base_live.jpg"); clouds = L("street_clouds.png"); crows = L("street_crows.png"); laundry = L("street_laundry.png")
jeep = L("street_jeepney.png"); wheel = L("street_wheel.png"); rooster = L("street_rooster.png")
cat = L("street_cat.png"); eyes = L("street_cat_eyes.png"); tail = L("street_cat_tail.png"); led = L("street_led.png")
frame = L("../UI3/screen_frame.png")

def ease_out(k): return 1 - (1 - k) ** 2
def ease_in(k): return k * k

# the jeepney's x offset over time: parked 0-5 s, leaves 5-9.2, gone, arrives 10-13.8, parked
def jeep_x(t):
    if t < 5: return 0
    if t < 9.2: return -1700 * ease_in((t - 5) / 4.2)
    if t < 10: return -1700
    if t < 13.8: return 1500 * (1 - ease_out((t - 10) / 3.8))
    return 0

def paste_rot(dst, im, box_xy, pivot, ang):
    """Pastes im (whose top-left would be box_xy) rotated by ang degrees about pivot (frame coords)."""
    px_, py_ = pivot[0] - box_xy[0], pivot[1] - box_xy[1]
    big = Image.new("RGBA", (im.width * 3, im.height * 3), (0, 0, 0, 0)); big.alpha_composite(im, (im.width, im.height))
    big = big.rotate(ang, resample=Image.BICUBIC, center=(px_ + im.width, py_ + im.height))
    dst.alpha_composite(big, (int(box_xy[0] - im.width), int(box_xy[1] - im.height)))

puffs = []
def frame_at(t, i):
    f = base.copy()
    f.alpha_composite(clouds, (int(math.sin(t * 0.05) * 45), 89))
    c = -(t * 22) % 360
    f.alpha_composite(crows, (int(298 + c), int(87 + c * 0.12)))
    paste_rot(f, laundry, (1458, 356), (1458 + 283 / 2, 356), math.sin(t * 1.7) * 1.4)
    f.alpha_composite(cat, (1598, 266))
    paste_rot(f, tail, (1638, 276), (1640, 304), math.sin(t * 1.3) * 14 + math.sin(t * 3.1) * 4)
    if not (2.0 < t % 4.3 < 2.14): f.alpha_composite(eyes, (1611, 283))
    if not (t % 2.2 > 1.95): f.alpha_composite(led, (379, 478))
    # hatch lamp glow (flickers at 11 s)
    g = Image.new("RGBA", f.size, (0, 0, 0, 0)); a = 0.33 if not (11.0 < t < 11.5 and int(t * 20) % 2) else 0.08
    ImageDraw.Draw(g).ellipse((1520 - 130, 774 - 130, 1520 + 130, 774 + 130), fill=(255, 210, 115, int(255 * a)))
    f.alpha_composite(g.filter(ImageFilter.GaussianBlur(40)))
    # rooster: pecks at 2 s, crows at 7 s
    ang = 0
    if 2.0 < t < 2.6: ang = -22 * abs(math.sin((t - 2.0) / 0.6 * 3 * math.pi))
    if 7.0 < t < 8.85: ang = 12 * min(1, (t - 7) / 0.25, (8.85 - t) / 0.3)
    paste_rot(f, rooster, (495, 647), (553, 768), ang)
    # jeepney, wheels turning, idle shake and road bumps, exhaust puffs
    x = jeep_x(t)
    moving = 5 < t < 9.2 or 10 < t < 13.8
    y = math.sin(t * 95) * 1.2 if not moving else abs(math.sin(t * 22)) * 2
    if (t < 5 or t > 13.8) and R.random() < 2.2 / FPS: puffs.append([t, 1420 + x, 812, False])
    if abs(t - 5.0) < 0.5 / FPS: puffs.extend([[t, 1420 + x, 812, True], [t, 1420 + x, 812, True]])
    pl = Image.new("RGBA", f.size, (0, 0, 0, 0)); d = ImageDraw.Draw(pl)
    for p in list(puffs):
        k = (t - p[0]) / (1.6 if p[3] else 1.1)
        if k > 1: puffs.remove(p); continue
        r = (90 if p[3] else 50) * (0.3 + 0.7 * math.sqrt(k)) / 2
        cx, cy = p[1] + 65 * k, p[2] - 45 * k
        d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=(90, 85, 82, int(140 * (1 - k))))
    f.alpha_composite(pl.filter(ImageFilter.GaussianBlur(6)))
    jl = Image.new("RGBA", f.size, (0, 0, 0, 0))
    jl.alpha_composite(jeep, (633, 585))
    spin = -(jeep_x(t) / 39) * 180 / math.pi
    for wx, wy in ((749.6, 808.4), (1251, 808.4)):
        paste_rot(jl, wheel, (905 + wx - 960, 485 + wy - 540), (wx, wy), spin)
    f.alpha_composite(jl, (int(x), int(y)))
    # litter blowing across, 6-11 s
    if 6 < t < 11:
        k = (t - 6) / 5; lx = -60 + 2040 * k + math.sin(k * 20) * 12; ly = 960 - abs(math.sin(k * 14)) * 26
        sc = Image.new("RGBA", (40, 28), (0, 0, 0, 0)); ImageDraw.Draw(sc).rounded_rectangle((1, 1, 38, 26), 4, fill=(191, 174, 134, 255), outline=(30, 20, 17, 255), width=2)
        sc = sc.resize((40, max(8, int(28 * (0.4 + 0.6 * abs(math.cos(k * 18))))))).rotate(k * 900, expand=True)
        f.alpha_composite(sc, (int(lx), int(ly)))
    f.alpha_composite(frame)
    f.convert("RGB").resize((1280, 720), Image.LANCZOS).save(f"{TMP}f{i:04d}.jpg", quality=90)

import sys
if sys.argv[1:]:   # check a few moments first: python3 menu_preview.py 1 7.5 11.6
    for k, ts in enumerate(sys.argv[1:]): frame_at(float(ts), 9000 + k)
    sys.exit()
n = int(T * FPS)
for i in range(n): frame_at(i / FPS, i)

# sound: the street bed plus each mover's sound on its beat
sr = 48000; mix = np.zeros((int(T * sr), 2), np.float32)
def add(name, at_s, vol):
    x, r = sf.read(SFX + name + ".wav", dtype="float32")
    if x.ndim == 1: x = np.stack([x, x], 1)
    if r != sr: x = np.interp(np.arange(int(len(x) * sr / r)) * r / sr, np.arange(len(x)), x[:, 0])[:, None].repeat(2, 1)
    i = int(at_s * sr); j = min(len(mix), i + len(x)); mix[i:j] += x[: j - i] * vol
bed, r = sf.read(SFX + "amb_street.wav", dtype="float32")
bed = np.resize(bed, (len(mix), 2)) if bed.ndim == 2 else np.stack([np.resize(bed, len(mix))] * 2, 1)
mix += bed * 0.8
add("jeep_idle", 0.0, 0.45); add("rooster_crow", 7.0, 0.55); add("jeep_horn", 3.9, 0.55); add("jeep_leave", 5.0, 0.6)
add("crow_caw_1", 2.8, 0.5); add("paper_rustle", 6.0, 0.5); add("cat_meow", 9.4, 0.45); add("lamp_buzz", 11.0, 0.4)
add("jeep_arrive", 10.0, 0.6); add("dog_far", 12.6, 0.5); add("laundry_flap", 1.2, 0.5)
mix = np.clip(mix * 0.8, -1, 1)
sf.write(TMP + "audio.wav", mix, sr)
subprocess.run(["ffmpeg", "-v", "error", "-y", "-framerate", str(FPS), "-i", TMP + "f%04d.jpg", "-i", TMP + "audio.wav",
                "-c:v", "libx264", "-preset", "veryfast", "-crf", "20", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "160k",
                "-shortest", "-movflags", "+faststart", OUT + ".tmp.mp4"], check=True)
os.replace(OUT + ".tmp.mp4", OUT)
print("preview ok", OUT)
