"""Mouths that act (Andre, Dec 1). For each head (face_out/{cN}_head.png, the brow-less heads) one overlay per state,
at the head sprite's size so it lays straight over it:
  smile    a soft upturned curve with a flick at the near corner        (Deal!, Good game!, Peaceful Day)
  grin     an open laugh, angled like BFDI's: teeth along the top        (Nice move!, happy face)
  o        an angled open "O", a lopsided D rather than an oval          (Uh-oh!, shocked, the Rondo lands)
  frown    a downturned curve with a tense corner                         (No deal., annoyed)
  shout    a wide open yell, tilted the other way, teeth and tongue       (Hurry up!)
  wavy     a nervous wobbly line                                          (scared, while the Rondo spins)
Each overlay first erases the drawn mouth: only its ink, inside small boxes read off a gridded close-up of each head,
so the nose tip and the chin lines stay (Dec 1 feedback). The erased strokes are filled with the skin round them.
Then the new mouth is drawn in the cast's tapered ink. The neutral mouth is the head itself (no overlay).
Writes face_out/Face/{cN}_mouth_{state}.png."""
import math, sys
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

STAGE = "/home/claude/rig/face_out/"
MOUTH = {  # where the new mouth goes: cx, cy, width (head pixels, y from the top)
    "c1": (106, 232, 80), "c2": (122, 250, 60), "c3": (92, 244, 82),
    "c4": (113, 226, 50), "c5": (79, 215, 70), "c6": (120, 245, 48),
}
ERASE = {  # boxes holding the drawn mouth's ink (and its corner tick); nose and chin lines are outside them
    "c1": [(66, 226, 142, 239), (138, 221, 150, 234)],
    "c2": [(94, 243, 147, 259), (140, 233, 158, 248)],
    "c3": [(50, 235, 134, 254), (128, 230, 140, 245)],
    "c4": [(88, 221, 136, 235), (131, 216, 142, 227)],
    "c5": [(42, 212, 114, 220), (104, 202, 117, 212)],
    "c6": [(96, 238, 143, 252), (140, 231, 149, 239)],   # her smile; the lower-lip crease and the chin mark stay
}
STATES = ("smile", "grin", "o", "frown", "shout", "wavy")
UP = 4
INK = (30, 18, 14, 255)
INSIDE = (58, 20, 18, 255)
TONGUE = (184, 82, 76, 255)
TEETH = (242, 236, 224, 255)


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
    out = []
    for i in range(n):
        t = i / (n - 1)
        out.append(((1 - t) ** 2 * p0[0] + 2 * (1 - t) * t * p1[0] + t ** 2 * p2[0],
                    (1 - t) ** 2 * p0[1] + 2 * (1 - t) * t * p1[1] + t ** 2 * p2[1]))
    return out


def erase_layer(head, code):
    """Skin painted over the drawn mouth's ink only (inside the ERASE boxes), feathered by a pixel."""
    a = np.array(head.convert("RGBA")).astype(float)
    H, W = a.shape[:2]
    rgb = a[..., :3]
    al = a[..., 3] > 200
    inbox = np.zeros((H, W), bool)
    for (x0, y0, x1, y1) in ERASE[code]:
        inbox[y0:y1, x0:x1] = True
    dark = (rgb.max(2) < 150) & al & inbox                   # the stroke and its anti-aliased edge
    hole = ndimage.binary_dilation(dark, iterations=2) & ndimage.binary_dilation(inbox, iterations=2) & al
    src = al & ~hole & (rgb.max(2) > 110) & (rgb.min(2) < 200)
    wgt = ndimage.gaussian_filter(src.astype(float), 3) + 1e-6
    field = np.stack([ndimage.gaussian_filter(rgb[..., c] * src, 3) / wgt for c in range(3)], -1)
    rng = np.random.default_rng(sum(map(ord, code)))
    grain = ndimage.gaussian_filter(rng.standard_normal((H, W)), 0.7) * 4
    out = np.zeros((H, W, 4))
    out[..., :3] = np.clip(field + grain[..., None], 0, 255)
    soft = ndimage.gaussian_filter(hole.astype(float), 0.7)
    out[..., 3] = np.where(ndimage.binary_erosion(hole), 255, np.clip(soft * 1.6, 0, 1) * 255) * al
    return out


def open_mouth(big, L, R, Y, w, tilt, depth, shift, lw, teeth=0.0, tongue=True, bow=0.04):
    """A BFDI-style open mouth: a straight-ish top edge tilted by `tilt`, a deep lopsided bottom (deepest at `shift`),
    dark inside, a tongue at the bottom, teeth along the top if asked, and a thick ink edge."""
    X = (L + R) / 2
    tl, tr = (L, Y + tilt * w / 2), (R, Y - tilt * w / 2)
    top = curve(tl, (X, (tl[1] + tr[1]) / 2 - bow * w), tr, 20)
    bottom = curve(tr, (X + shift * w, Y + depth * w * 2), tl, 32)
    shape = top + bottom
    mask = Image.new("L", big.size, 0)
    ImageDraw.Draw(mask).polygon(shape, fill=255)
    inside = Image.new("RGBA", big.size, (0, 0, 0, 0))
    di = ImageDraw.Draw(inside)
    di.polygon(shape, fill=INSIDE)
    if tongue:
        tx = X + shift * w * 0.8
        ty = Y + depth * w * 0.95
        di.ellipse((tx - w * 0.3, ty - w * 0.06, tx + w * 0.3, ty + w * 0.5), fill=TONGUE)
    if teeth > 0:
        band = [(x, y + teeth * w) for x, y in reversed(top)]
        di.polygon(top + band, fill=TEETH)
    clipped = Image.new("RGBA", big.size, (0, 0, 0, 0))
    clipped.paste(inside, (0, 0), mask)
    big.alpha_composite(clipped)
    d = ImageDraw.Draw(big)
    stroke(d, bottom, lw * 1.8, lw * 1.0)
    stroke(d, top, lw * 1.3, lw * 1.0)


def mouth_overlay(head, code, state):
    cx, cy, w = MOUTH[code]
    W, H = head.size
    base = erase_layer(head, code)
    big = Image.new("RGBA", (W * UP, H * UP), (0, 0, 0, 0))
    d = ImageDraw.Draw(big)
    s = UP
    X, Y, ww = cx * s, cy * s, w * s
    lw = max(2.4, w * 0.05) * s
    L, R = X - ww * 0.44, X + ww * 0.52
    if state == "smile":
        stroke(d, curve((L, Y - ww * 0.05), (X, Y + ww * 0.22), (R, Y - ww * 0.1)), lw * 1.5, lw * 0.6)
        stroke(d, curve((R - ww * 0.02, Y - ww * 0.1), (R + ww * 0.08, Y - ww * 0.14), (R + ww * 0.06, Y - ww * 0.22), 8), lw * 0.7, lw * 0.4)
    elif state == "grin":
        open_mouth(big, L, R, Y - ww * 0.04, ww, tilt=0.14, depth=0.3, shift=0.12, lw=lw, teeth=0.08)
    elif state == "o":
        ow = ww * 0.62
        open_mouth(big, X - ow * 0.44, X + ow * 0.56, Y - ww * 0.06, ow, tilt=0.24, depth=0.58, shift=-0.1, lw=lw * 0.95, bow=0.1)
    elif state == "frown":
        stroke(d, curve((L + ww * 0.04, Y + ww * 0.1), (X, Y - ww * 0.16), (R, Y + ww * 0.12)), lw * 1.6, lw * 0.6)
        stroke(d, curve((R - ww * 0.01, Y + ww * 0.12), (R + ww * 0.06, Y + ww * 0.15), (R + ww * 0.07, Y + ww * 0.22), 8), lw * 0.7, lw * 0.4)
    elif state == "shout":
        # a yell: the top edge arched up, the corners pulled down, tilted the other way from the laugh
        open_mouth(big, L - ww * 0.04, R + ww * 0.04, Y + ww * 0.1, ww * 1.08, tilt=-0.12, depth=0.36, shift=-0.06, lw=lw, teeth=0.07, bow=0.2)
    elif state == "wavy":
        pts = [(L + ww * 0.08 + (R - L - ww * 0.12) * t, Y + math.sin(t * math.pi * 3.2) * ww * 0.05) for t in np.linspace(0, 1, 30)]
        stroke(d, pts, lw * 1.2, lw * 0.6)
    small = big.resize((W, H), Image.LANCZOS)
    out = Image.fromarray(base.astype(np.uint8))
    out.alpha_composite(small)
    return out


def run(preview=False):
    rows = []
    for code in MOUTH:
        head = Image.open(f"{STAGE}{code}_head.png").convert("RGBA")
        tiles = []
        for st in STATES:
            ov = mouth_overlay(head, code, st)
            if preview:
                t = head.copy(); t.alpha_composite(ov); tiles.append(t)
            else:
                ov.save(f"{STAGE}Face/{code}_mouth_{st}.png", optimize=True)
        rows.append([head] + tiles)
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
