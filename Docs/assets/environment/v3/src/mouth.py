"""Mouths that act (Andre, Dec 1: "add some frowning or open mouths"). For each head (face_out/{cN}_head.png, the
brow-less heads) one overlay per mouth state, at the head sprite's size so it lays straight over it:
  smile    a soft upturned curve with a flick at the near corner        (Deal!, Good game!, Peaceful Day)
  grin     open D-shaped laugh: teeth along the top, tongue at the bottom (Nice move!, happy face)
  o        a small open "O"                                              (Uh-oh!, shocked, the Rondo lands)
  frown    a downturned curve with a tense corner                         (No deal., angry face)
  shout    a wide open yell, corners pulled down, teeth showing           (Hurry up!)
  wavy     a nervous wobbly line                                          (scared, while the Rondo spins)
Each overlay is a skin patch over the drawn mouth (the same normalised skin-field blend as the eye patches) with the
new mouth in the cast's tapered ink. The neutral mouth is the head itself (no overlay).
Mouth centres and widths were read off a gridded close-up of each head (head pixels, y from the top).
Writes face_out/Face/{cN}_mouth_{state}.png and mouths.json (centre, width; normalised, y from the bottom)."""
import json, math, sys
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage
sys.path.insert(0, "/home/claude/rig")
import skin as SK

STAGE = "/home/claude/rig/face_out/"
MOUTH = {  # cx, cy, width (head pixels)
    "c1": (108, 231, 80), "c2": (126, 249, 60), "c3": (94, 243, 82),
    "c4": (114, 222, 52), "c5": (81, 210, 70), "c6": (120, 241, 48),
}
EXTRA_RY = {"c6": 7}       # C6 has a drawn lower lip under her mouth line
STATES = ("smile", "grin", "o", "frown", "shout", "wavy")
UP = 4                      # draw at 4x, then shrink, for clean lines
INK = (30, 18, 14, 255)
INSIDE = (74, 24, 20, 255)
TONGUE = (176, 84, 74, 255)
TEETH = (240, 232, 218, 255)


def stroke(d, pts, w0, w1=None):
    w1 = w0 if w1 is None else w1
    n = len(pts)
    for i in range(n - 1):
        t = i / max(1, n - 2)
        w = w1 + (w0 - w1) * math.sin(t * math.pi)
        d.line([pts[i], pts[i + 1]], fill=INK, width=max(1, int(round(w))))
        r = w / 2
        d.ellipse((pts[i][0] - r, pts[i][1] - r, pts[i][0] + r, pts[i][1] + r), fill=INK)


def curve(p0, p1, p2, n=28):
    """Quadratic curve through p0 (start), p1 (control), p2 (end)."""
    out = []
    for i in range(n):
        t = i / (n - 1)
        out.append(((1 - t) ** 2 * p0[0] + 2 * (1 - t) * t * p1[0] + t ** 2 * p2[0],
                    (1 - t) ** 2 * p0[1] + 2 * (1 - t) * t * p1[1] + t ** 2 * p2[1]))
    return out


def patch_layer(head, code, cx, cy, w):
    """The skin patch over the drawn mouth, at head size (RGBA float)."""
    a = np.array(head.convert("RGBA")).astype(float)
    H, W = a.shape[:2]
    m = SK.masks(a.astype(np.uint8), code)
    rgb = a[..., :3]
    al = a[..., 3] > 200
    yy, xx = np.mgrid[:H, :W]
    rx, ry = w * 0.66 + 5, max(9.0, w * 0.2) + 5 + EXTRA_RY.get(code, 0)
    dy = EXTRA_RY.get(code, 0) * 0.6                          # a taller patch reaches down over a drawn lower lip
    patch = (((xx - cx - w * 0.04) / rx) ** 2 + ((yy - cy - dy) / ry) ** 2 < 1) & al & ~m["hair"]
    edge = ndimage.distance_transform_edt(al) < 3          # never paint over the face's outline
    patch &= ~edge
    src = al & ~patch & (rgb.max(2) > 90) & (rgb.min(2) < 200) & ~m["hair"]   # no ink, no white highlight ticks
    wgt = ndimage.gaussian_filter(src.astype(float), 7) + 1e-6
    field = np.stack([ndimage.gaussian_filter(rgb[..., c] * src, 7) / wgt for c in range(3)], -1)
    rng = np.random.default_rng(hash(code) % 997)
    grain = ndimage.gaussian_filter(rng.standard_normal((H, W)), 0.8) * 5
    out = np.zeros((H, W, 4))
    out[..., :3] = np.clip(field + grain[..., None], 0, 255)
    soft = ndimage.gaussian_filter(patch.astype(float), 1.4)
    core = ndimage.binary_erosion(patch, iterations=2)
    out[..., 3] = np.where(core, 255, soft * 255) * (al & ~edge)
    return out


def draw_mouth(state, cx, cy, w):
    """The new mouth, drawn at UP x on a transparent layer. 3/4 turn: the near (right) half is a little longer."""
    s = UP
    cx, cy, w = cx * s, cy * s, w * s
    lw = max(2.4, w / s * 0.05) * s
    L, R = cx - w * 0.44, cx + w * 0.52
    layer = Image.new("RGBA", (1, 1))
    return L, R, cx, cy, w, lw


def mouth_overlay(head, code, state):
    cx, cy, w = MOUTH[code]
    W, H = head.size
    base = patch_layer(head, code, cx, cy, w)
    big = Image.new("RGBA", (W * UP, H * UP), (0, 0, 0, 0))
    d = ImageDraw.Draw(big)
    L, R, X, Y, ww, lw = draw_mouth(state, cx, cy, w)
    if state == "smile":
        stroke(d, curve((L, Y - ww * 0.05), (X, Y + ww * 0.22), (R, Y - ww * 0.1)), lw * 1.5, lw * 0.6)
        stroke(d, curve((R - ww * 0.02, Y - ww * 0.1), (R + ww * 0.08, Y - ww * 0.14), (R + ww * 0.06, Y - ww * 0.22), 8), lw * 0.7, lw * 0.4)
    elif state == "grin":
        top = curve((L, Y - ww * 0.06), (X, Y - ww * 0.02), (R, Y - ww * 0.09))
        bot = curve((R, Y - ww * 0.09), (X + ww * 0.03, Y + ww * 0.5), (L, Y - ww * 0.06))
        shape = top + bot
        d.polygon(shape, fill=INSIDE)
        tongue = curve((L + ww * 0.25, Y + ww * 0.2), (X + ww * 0.03, Y + ww * 0.42), (R - ww * 0.22, Y + ww * 0.18))
        d.polygon(tongue + [(X + ww * 0.05, Y + ww * 0.14)], fill=TONGUE)
        teeth = top + curve((R - ww * 0.04, Y - ww * 0.02), (X, Y + ww * 0.08), (L + ww * 0.04, Y + ww * 0.01))
        d.polygon(teeth, fill=TEETH)
        stroke(d, bot, lw * 1.7, lw * 0.8)
        stroke(d, top, lw * 1.0, lw * 0.8)
    elif state == "o":
        rx, ry = ww * 0.19, ww * 0.25
        ox = X + ww * 0.05
        oval = [(ox + rx * math.cos(a), Y + ww * 0.04 + ry * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 40)]
        d.polygon(oval, fill=INSIDE)
        d.ellipse((ox - rx * 0.55, Y + ww * 0.04 + ry * 0.2, ox + rx * 0.55, Y + ww * 0.04 + ry * 0.95), fill=TONGUE)
        stroke(d, oval, lw * 1.4, lw * 1.0)
    elif state == "frown":
        stroke(d, curve((L + ww * 0.04, Y + ww * 0.1), (X, Y - ww * 0.16), (R, Y + ww * 0.12)), lw * 1.6, lw * 0.6)
        stroke(d, curve((R - ww * 0.01, Y + ww * 0.12), (R + ww * 0.06, Y + ww * 0.15), (R + ww * 0.07, Y + ww * 0.22), 8), lw * 0.7, lw * 0.4)
    elif state == "shout":
        # a yell: the top arched up, the corners pulled down, a squarer opening than the laugh
        top = curve((L - ww * 0.02, Y + ww * 0.16), (X, Y - ww * 0.34), (R + ww * 0.02, Y + ww * 0.14))
        bot = curve((R + ww * 0.02, Y + ww * 0.14), (X + ww * 0.04, Y + ww * 0.5), (L - ww * 0.02, Y + ww * 0.16))
        d.polygon(top + bot, fill=INSIDE)
        tongue = curve((L + ww * 0.18, Y + ww * 0.28), (X + ww * 0.04, Y + ww * 0.42), (R - ww * 0.16, Y + ww * 0.27))
        d.polygon(tongue + [(X + ww * 0.05, Y + ww * 0.2)], fill=TONGUE)
        teeth = top + curve((R - ww * 0.08, Y + ww * 0.1), (X, Y - ww * 0.12), (L + ww * 0.08, Y + ww * 0.11))
        d.polygon(teeth, fill=TEETH)
        stroke(d, bot, lw * 1.6, lw * 0.9)
        stroke(d, top, lw * 1.6, lw * 0.9)
    elif state == "wavy":
        pts = [(L + ww * 0.08 + (R - L - ww * 0.12) * t, Y + math.sin(t * math.pi * 3.2) * ww * 0.05) for t in np.linspace(0, 1, 30)]
        stroke(d, pts, lw * 1.2, lw * 0.6)
    small = big.resize((W, H), Image.LANCZOS)
    out = Image.fromarray(base.astype(np.uint8))
    out.alpha_composite(small)
    return out


def run(preview=False):
    meta, rows = {}, []
    for code in MOUTH:
        head = Image.open(f"{STAGE}{code}_head.png").convert("RGBA")
        W, H = head.size
        cx, cy, w = MOUTH[code]
        meta[code] = [cx / W, 1 - cy / H, w / W]
        tiles = []
        for st in STATES:
            ov = mouth_overlay(head, code, st)
            if preview:
                t = head.copy(); t.alpha_composite(ov); tiles.append(t)
            else:
                ov.save(f"{STAGE}Face/{code}_mouth_{st}.png", optimize=True)
        rows.append([head] + tiles)
    json.dump(meta, open("/home/claude/rig/mouths.json", "w"), indent=1)
    if preview:
        tw = max(t.width for r in rows for t in r); th = max(t.height for r in rows for t in r)
        sh = Image.new("RGB", (tw * 7, th * len(rows)), (196, 186, 170))
        for y, r in enumerate(rows):
            for x, t in enumerate(r):
                sh.paste(t, (x * tw, y * th), t)
        sh.save("/tmp/mouth_prev.png")
        print(sh.size)


if __name__ == "__main__":
    run(preview=sys.argv[1:] == ["preview"])
