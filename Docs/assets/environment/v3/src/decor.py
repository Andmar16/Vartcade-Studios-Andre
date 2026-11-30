"""v3.5 shop decor: avatar mirror frames and table mats (thumbnails + full-size mats for the table).
Drawn in the v3 style kit (ink lines, paper rim, grime and halftone)."""
import math, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
sys.path.insert(0, "/home/claude/envgen/v3")
OUT = "/home/claude/envd/project/v3/dress/"
INK = (30, 18, 14, 255)
ANTON = "/usr/share/fonts/truetype/google-fonts/ofl/anton/Anton-Regular.ttf"
R = np.random.default_rng(5)

def rim(img, px=4):
    from scipy import ndimage
    a = np.array(img); al = a[:, :, 3] > 128
    ring = ndimage.binary_dilation(al, iterations=px) & ~al
    a[ring] = (238, 229, 208, 235); return Image.fromarray(a)

def grain(img, amt=10):
    a = np.array(img).astype(int); n = R.integers(-amt, amt + 1, a.shape[:2])[..., None]
    a[:, :, :3] = np.clip(a[:, :, :3] + n, 0, 255); return Image.fromarray(a.astype(np.uint8))

# ---------------- frames: an oval mirror, 520 x 720 like UI3/mirror_frame, glass ellipse at (260, 410) 200 x 255
def frame(kind):
    W, H = 520, 720; cx, cy, rx, ry = 260, 410, 200, 255
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    def ring(col, out=52, inner=0):
        d.ellipse((cx - rx - out, cy - ry - out, cx + rx + out, cy + ry + out), fill=col, outline=INK, width=6)
        d.ellipse((cx - rx - inner, cy - ry - inner, cx + rx + inner, cy + ry + inner), fill=(0, 0, 0, 0), outline=INK, width=5)
    if kind == "capiz":     # pearly capiz shells, overlapping scallops round the glass
        ring((226, 222, 206, 255), 56)
        for k in range(30):
            t = k / 30 * 2 * math.pi; x = cx + (rx + 30) * math.cos(t); y = cy + (ry + 30) * math.sin(t)
            d.ellipse((x - 26, y - 26, x + 26, y + 26), fill=(240, 236, 224, 255) if k % 2 else (226, 230, 232, 255), outline=(120, 110, 100, 255), width=3)
            d.arc((x - 16, y - 16, x + 16, y + 16), 200, 340, fill=(200, 190, 210, 255), width=3)
    elif kind == "bamboo":  # bamboo poles lashed at the corners
        ring((196, 176, 92, 255), 46)
        for k in range(16):
            t = k / 16 * 2 * math.pi; x0 = cx + (rx + 2) * math.cos(t); y0 = cy + (ry + 2) * math.sin(t); x1 = cx + (rx + 44) * math.cos(t); y1 = cy + (ry + 44) * math.sin(t)
            d.line([(x0, y0), (x1, y1)], fill=(120, 100, 40, 255), width=5)
        for ang in (40, 140, 220, 320):
            t = math.radians(ang); x = cx + (rx + 23) * math.cos(t); y = cy + (ry + 23) * math.sin(t)
            for j in range(3): d.line([(x - 22, y - 10 + j * 8), (x + 22, y - 14 + j * 8)], fill=(110, 70, 40, 255), width=5)
    elif kind == "tin":     # rusty tin with rivets
        ring((150, 96, 64, 255), 44)
        for k in range(22):
            t = k / 22 * 2 * math.pi; x = cx + (rx + 22) * math.cos(t); y = cy + (ry + 22) * math.sin(t)
            d.ellipse((x - 7, y - 7, x + 7, y + 7), fill=(190, 170, 150, 255), outline=INK, width=2)
        a = np.array(im); m = (a[:, :, 3] > 0) & (R.random(a.shape[:2]) < 0.08)
        a[m, :3] = (110, 60, 36); im = Image.fromarray(a); d = ImageDraw.Draw(im)
    elif kind == "gold":    # carved gold with a crest
        ring((206, 160, 60, 255), 54)
        d.ellipse((cx - rx - 30, cy - ry - 30, cx + rx + 30, cy + ry + 30), outline=(150, 108, 30, 255), width=6)
        d.polygon([(cx - 70, cy - ry - 40), (cx, cy - ry - 120), (cx + 70, cy - ry - 40)], fill=(206, 160, 60, 255), outline=INK)
        d.ellipse((cx - 26, cy - ry - 96, cx + 26, cy - ry - 44), fill=(178, 40, 50, 255), outline=INK, width=4)
    elif kind == "parol":   # holiday: a five-point parol lantern on top, tassels at the sides
        ring((178, 40, 50, 255), 44)
        for k in range(24):
            t = k / 24 * 2 * math.pi; x = cx + (rx + 22) * math.cos(t); y = cy + (ry + 22) * math.sin(t)
            d.ellipse((x - 6, y - 6, x + 6, y + 6), fill=(244, 214, 90, 255) if k % 2 else (90, 170, 110, 255))
        sx, sy = cx, cy - ry - 70
        pts = [(sx + (64 if k % 2 == 0 else 26) * math.sin(k * math.pi / 5), sy - (64 if k % 2 == 0 else 26) * math.cos(k * math.pi / 5)) for k in range(10)]
        d.polygon(pts, fill=(244, 196, 48, 255), outline=INK); d.ellipse((sx - 16, sy - 16, sx + 16, sy + 16), fill=(178, 40, 50, 255), outline=INK, width=3)
        for s in (-1, 1): d.line([(sx + s * 20, sy + 40), (sx + s * 30, sy + 110)], fill=(244, 196, 48, 255), width=6)
    else:                   # default: the menu's carved vanity mirror (UI3)
        return Image.open("/home/claude/envd/project/v3/ui3/mirror_frame.png").convert("RGBA")
    return rim(grain(im))

FRAMES = [("vanity", "Vanity Mirror", "FREE", 0), ("tin", "Rusty Tin", "NORMAL", 150), ("bamboo", "Bamboo", "NORMAL", 200),
          ("capiz", "Capiz Shells", "RARE", 350), ("gold", "Gold Crest", "RARE", 450), ("parol", "Parol", "HOLIDAY", 500)]

# ---------------- mats: what lies on the table (the banig's place, 900 x 260 seen in perspective)
def mat(kind, W=900, H=260):
    flat = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(flat)
    if kind == "banig":
        for y in range(0, H, 20):
            for x in range(0, W, 20):
                c = (206, 170, 110) if (x // 20 + y // 20) % 2 else (186, 148, 92)
                d.rectangle((x, y, x + 19, y + 19), fill=c + (255,))
        for y in (40, H - 40): d.rectangle((0, y, W, y + 14), fill=(170, 52, 56, 255))
    elif kind == "oilcloth":
        for y in range(0, H, 30):
            for x in range(0, W, 30):
                d.rectangle((x, y, x + 29, y + 29), fill=(196, 50, 52, 255) if (x // 30 + y // 30) % 2 else (236, 228, 214, 255))
    elif kind == "newspaper":
        d.rectangle((0, 0, W, H), fill=(222, 214, 190, 255))
        f = ImageFont.truetype(ANTON, 34)
        d.text((40, 20), "BALITA: 10 ARAW NA LANG", font=f, fill=(40, 34, 30, 255))
        for col in range(5):
            for row in range(9):
                y = 74 + row * 19; x = 30 + col * 175
                d.line([(x, y), (x + 150 - (row * 7) % 30, y)], fill=(90, 84, 76, 255), width=4)
        d.rectangle((560, 80, 840, 230), fill=(180, 172, 150, 255), outline=(60, 54, 48, 255), width=3)
    elif kind == "floral":
        d.rectangle((0, 0, W, H), fill=(232, 222, 196, 255))
        for _ in range(60):
            x, y = R.uniform(0, W), R.uniform(0, H); c = [(200, 70, 90), (230, 140, 60), (90, 140, 170)][R.integers(0, 3)]
            for k in range(6):
                t = k * math.pi / 3; d.ellipse((x + 12 * math.cos(t) - 9, y + 12 * math.sin(t) - 9, x + 12 * math.cos(t) + 9, y + 12 * math.sin(t) + 9), fill=c + (255,))
            d.ellipse((x - 6, y - 6, x + 6, y + 6), fill=(244, 214, 90, 255))
    elif kind == "map":
        d.rectangle((0, 0, W, H), fill=(196, 190, 150, 255))
        for k in range(14):
            y0 = R.uniform(0, H); pts = [(x, y0 + 18 * math.sin(x / 70 + k)) for x in range(0, W, 20)]
            d.line(pts, fill=(140, 130, 90, 255), width=2)
        d.polygon([(300, 60), (420, 40), (520, 120), (430, 200), (320, 180)], fill=(150, 170, 110, 255), outline=(80, 80, 50, 255))
        d.line([(120, 220), (300, 140), (470, 110), (760, 60)], fill=(178, 40, 50, 255), width=5)
        d.text((760, 40), "X", font=ImageFont.truetype(ANTON, 48), fill=(178, 40, 50, 255))
    elif kind == "fiesta":  # holiday: banderitas (little flags) along the edges
        d.rectangle((0, 0, W, H), fill=(240, 232, 210, 255))
        cols = [(200, 60, 70), (244, 196, 48), (60, 130, 170), (90, 160, 90), (230, 120, 50)]
        for row, y in enumerate((10, H - 50)):
            for i, x in enumerate(range(0, W, 40)):
                tri = [(x, y), (x + 36, y), (x + 18, y + 40)] if row == 0 else [(x, y + 40), (x + 36, y + 40), (x + 18, y)]
                d.polygon(tri, fill=cols[i % 5] + (255,), outline=INK)
    a = np.array(flat).astype(int); a[:, :, :3] = np.clip(a[:, :, :3] + R.integers(-10, 11, a.shape[:2])[..., None], 0, 255)
    flat = Image.fromarray(a.astype(np.uint8))
    # perspective: far edge narrower, like the table (TL 420 / TR 1500 at the edge, wider toward you)
    out = flat.transform((W, H), Image.PERSPECTIVE, coeffs(W, H), Image.BICUBIC)
    od = ImageDraw.Draw(out)
    od.polygon([(W * 0.12, 0), (W * 0.88, 0), (W, H - 1), (0, H - 1)], outline=INK, width=4)
    return rim(out, 3)

def coeffs(W, H):
    # maps the output trapezoid (far edge 12%-88%) to the flat rectangle
    import numpy.linalg as la
    src = [(W * 0.12, 0), (W * 0.88, 0), (W, H), (0, H)]; dst = [(0, 0), (W, 0), (W, H), (0, H)]
    A = []; B = []
    for (x, y), (u, v) in zip(src, dst):
        A += [[x, y, 1, 0, 0, 0, -u * x, -u * y], [0, 0, 0, x, y, 1, -v * x, -v * y]]; B += [u, v]
    return la.solve(np.array(A, float), np.array(B, float)).tolist()

MATS = [("banig", "Banig (woven mat)", "FREE", 0), ("newspaper", "Old Newspaper", "FREE", 0), ("oilcloth", "Checkered Oilcloth", "NORMAL", 150),
        ("floral", "Floral Mantel", "NORMAL", 200), ("map", "Survival Map", "RARE", 350), ("fiesta", "Fiesta Banderitas", "HOLIDAY", 400)]

if __name__ == "__main__":
    for k, *_ in FRAMES: frame(k).save(OUT + f"frame_{k}.png")
    for k, *_ in MATS: mat(k).save(OUT + f"mat_{k}.png")
    import json
    j = json.load(open(OUT + "items.json")); j["frames"] = FRAMES; j["mats"] = MATS
    json.dump(j, open(OUT + "items.json", "w"), indent=1)
    print("decor ok")
