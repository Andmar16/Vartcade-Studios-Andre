"""v3.4 lobby pieces: a barangay corkboard for public tables (after the zip's lobby carousel + framed panel refs),
paper notices pinned to it, a hanging header sign and a code tag. Drawn in the v3 style, saved as PNGs."""
import math, os, sys
import numpy as np
from PIL import Image, ImageFilter
sys.path.insert(0, "/home/claude/envgen/v3")
from style import *
from style import P as C
from uikit3 import finish, rivet, plate

OUT = "/home/claude/envd/project/v3/lobby/"
os.makedirs(OUT, exist_ok=True)

def corkboard(w=1560, h=700, t=44):
    """Wide wooden frame with brass corner plates around a cork panel."""
    rnd(81)
    b = box(10, 10, w - 20, h - 20, "#6b4630", 3.2, 1.4)                       # frame
    for k in range(3):                                                         # plank grain on the frame
        b += line([(30, 22 + k * 8), (w - 30, 20 + k * 8)], 1.0, 2, "#3a2416", 0.35)
        b += line([(30, h - 26 - k * 8), (w - 30, h - 24 - k * 8)], 1.0, 2, "#3a2416", 0.35)
    b += box(t, t, w - 2 * t, h - 2 * t, "#b9875a", 2.8, 1.0)                   # cork
    for (cx, cy) in [(26, 26), (w - 26, 26), (26, h - 26), (w - 26, h - 26)]:  # brass corners
        b += shape([(cx - 34, cy - 34), (cx + 34, cy - 34), (cx + 34, cy - 10), (cx - 10, cy + 34), (cx - 34, cy + 34)]
                   if (cx < w / 2 and cy < h / 2) else ellipse_pts(cx, cy, 30, 30, 8), "#c9a04a", 2.4, 0.6)
        b += rivet(cx, cy, 6)
    a = render(b, w, h)
    # cork speckle inside the panel
    rng = np.random.default_rng(8)
    yy, xx = np.mgrid[0:h, 0:w]
    inside = (xx > t + 4) & (xx < w - t - 4) & (yy > t + 4) & (yy < h - t - 4)
    n = rng.random((h, w))
    dark = inside & (n < 0.10); light = inside & (n > 0.94)
    a[dark, :3] *= 0.72; a[light, :3] = np.minimum(1, a[light, :3] * 1.18)
    a = texture(a, age=0.3, grime=0.2, stain=0.12, seed=9, grain_amt=0.04, mottle_scale=90)
    a = comic(a, cell=6, strength=0.16, seed=3)
    a = rim(a, 3)
    from room import paper
    return paper(a, 8, 10, 6, 0.55)

def notice(w=330, h=440, seed=1, tint="#efe4c8", pin="#b8322a", tape=False):
    """A paper notice, slightly uneven, with a push pin (or tape) at the top and a fold line."""
    rnd(seed)
    pts = [(16 + jit(3), 30 + jit(3)), (w - 16 + jit(3), 26 + jit(3)), (w - 12 + jit(3), h - 20 + jit(3)), (14 + jit(3), h - 16 + jit(3))]
    b = shape(pts, tint, 2.4, 1.2)
    b += line([(24, h * 0.62 + jit(4)), (w - 24, h * 0.6 + jit(4))], 1.0, 1.0, "#000", 0.10)   # fold
    b += f'<path d="M{w-16} {h-60} L{w-60} {h-18} L{w-14} {h-22}Z" fill="#d8c9a6" opacity=".8"/>'  # dog-ear
    if tape:
        b += shape([(w / 2 - 60, 12), (w / 2 + 56, 18), (w / 2 + 52, 44), (w / 2 - 62, 40)], "#e8dfb0", 1.2, 0.6, op=0.8)
    else:
        b += f'<ellipse cx="{w/2+5}" cy="36" rx="13" ry="6" fill="#000" opacity=".25"/>'
        b += blob(w / 2, 28, 13, 13, pin, 2.2, 14, 0.3) + f'<circle cx="{w/2-4}" cy="{24}" r="4" fill="#fff" opacity=".7"/>'
    return finish(b, w, h, seed, grime=0.12, rimpx=3)

def sign(w=820, h=150):
    """Hanging header plank for the board."""
    rnd(91)
    b = line([(120, 4), (150, 40)], 2.0, 0.4) + line([(w - 120, 4), (w - 150, 40)], 2.0, 0.4)
    b += shape([(20, 40), (w - 20, 34), (w - 14, h - 22), (16, h - 16)], "#e9dcc2", 3.0, 1.4)
    b += shape([(32, 50), (w - 32, 46), (w - 28, h - 32), (28, h - 28)], "#e9dcc2", 1.2, 0.8)
    b += rivet(52, 62, 6) + rivet(w - 52, 58, 6)
    return finish(b, w, h, 11, rimpx=3)

def tag(w=360, h=120):
    """A brown luggage tag for the private join code."""
    rnd(95)
    b = shape([(40, 18), (w - 14, 14), (w - 10, h - 16), (40, h - 12), (10, h / 2)], "#c8a675", 2.6, 1.0)
    b += blob(42, h / 2, 9, 9, "#2a1c14", 2.0, 12, 0.2)
    return finish(b, w, h, 13, rimpx=3)

def blurred_street():
    im = Image.open("/home/claude/envd/project/v3/shero_d1_base.jpg").convert("RGB").resize((1920, 1080))
    return im.filter(ImageFilter.GaussianBlur(5))

if __name__ == "__main__":
    save(corkboard(), OUT + "corkboard.png")
    tints = ["#efe4c8", "#f2e8c2", "#e9e0cc", "#efe0c0"]
    for i in range(4):
        save(notice(seed=20 + i, tint=tints[i], pin=["#b8322a", "#2f6b6b", "#c9a04a", "#b8322a"][i], tape=(i == 2)), OUT + f"notice_{i+1}.png")
    save(notice(seed=31, tint="#d9cfb8", pin="#5a5a5e"), OUT + "notice_new.png")
    save(sign(), OUT + "sign.png")
    save(tag(), OUT + "code_tag.png")
    save(plate(300, 96, "#4e7a3a", "#26401c", "#8ab86a", "paper", seed=41), OUT + "btn_join.png")
    blurred_street().save(OUT + "street_blur.jpg", quality=88)
    print("lobby pieces ok")
