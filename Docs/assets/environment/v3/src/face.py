"""Faces that act (Andre, Nov 30): the eyebrows come off the head so they can move, and each eye gets overlays for
the states in the team's sketch (Art sketch game.psd, draft notes "decision + emote?"):
  closed   (blink / thinking)  an arched lid line with a little lash flick at the outer corner
  happy                        an upturned crescent, thick along the bottom, flick above the outer corner
  shocked                      a wide-open almond with a heavy, tilted upper lid and a small pupil
  angry                        a squint: flat heavy lids, a slit of eye between them
All in the same 3/4 turn as the art: the far eye (left) is narrower and its outer corner is on the left.

Writes Resources/Puppets/Face/{cN}_{brow_far|brow_near|eyes_closed|eyes_happy|eyes_shocked|eyes_angry}.png at the
head sprite's size (so they lay straight over it) and rewrites {cN}_head.png without its brows.
brows.json records each brow's centre (for its pivot) in head-normalised coordinates (y from the bottom)."""
import json, math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage
sys.path.insert(0, "/home/claude/rig")
import skin as SK

SC = SK.SC
# Staged here until the moving brows are wired into Unity (the game's heads keep their painted brows until then)
STAGE = "/home/claude/rig/face_out/"
OUT = STAGE
FACE = STAGE + "Face/"
CODES = ["c1", "c2", "c3", "c4", "c5", "c6"]
INKC = (30, 18, 14, 255)

def textured_head(code):
    img = SK.load(code, "head")
    return SK.treat(img, code, hash((code, "head")) % 1000, SK.eyes_of(code), SK.IRIS[code], "head")

def eye_boxes(code, W, H):
    out = []
    for (x0, y0, x1, y1) in SK.eyes_of(code):
        out.append((x0 * W, (1 - y1) * H, x1 * W, (1 - y0) * H))
    return sorted(out, key=lambda b: b[0])   # far (left) first

def find_brows(a, code):
    """Dark, thick strokes above each eye: brows are the solid dark ink over the eye, not hair and not the lid."""
    H, W = a.shape[:2]
    m = SK.masks(a, code)
    rgb = a[:, :, :3].astype(float)
    edge = ndimage.distance_transform_edt(m["al"] & ~m["rim"]) < 4 * SC      # the face's outline is not a brow
    dark = (rgb.max(2) < 95) & m["al"] & ~m["hair"] & ~edge
    out = []
    for (x0, y0, x1, y1) in eye_boxes(code, W, H):
        ew, eh = x1 - x0, y1 - y0
        win = np.zeros((H, W), bool)
        wy0 = int(max(0, y0 - eh * 2.6)); wy1 = int(y0 - eh * 0.25)
        wx0 = int(max(0, x0 - ew * 0.35)); wx1 = int(min(W, x1 + ew * 0.35))
        win[wy0:wy1, wx0:wx1] = True
        cand = dark & win
        cand = ndimage.binary_opening(cand, iterations=1)
        lab, n = ndimage.label(ndimage.binary_dilation(cand, iterations=SC))
        best = None
        for k in range(1, n + 1):
            comp = (lab == k) & cand
            area = comp.sum()
            if area < 25 * SC * SC: continue
            ys, xs = np.nonzero(comp)
            span = xs.max() - xs.min()
            thick = area / max(1, span)
            score = area * (1 if span > ew * 0.4 else 0.3) * min(1, thick / (2.0 * SC))
            if best is None or score > best[0]: best = (score, comp)
        brow = best[1] if best else np.zeros((H, W), bool)
        brow = ndimage.binary_dilation(brow, iterations=SC) & m["al"] & ~m["hair"] & (rgb.max(2) < 150)
        out.append(brow)
    return out, m

def inpaint(a, hole, keep):
    """Fills `hole` with the nearest `keep` pixels' colour, then softens it so the patch reads as skin."""
    idx = ndimage.distance_transform_edt(~keep, return_distances=False, return_indices=True)
    filled = a.copy()
    filled[hole] = a[idx[0][hole], idx[1][hole]]
    soft = np.stack([ndimage.gaussian_filter(filled[:, :, c].astype(float), 1.4 * SC) for c in range(3)], -1)
    filled[:, :, :3][hole] = soft[hole].astype(np.uint8)
    return filled

def stroke(d, pts, w0, w1=None, col=INKC):
    """A tapered ink stroke (thick in the middle), like the sketch's brush lines."""
    w1 = w0 if w1 is None else w1
    n = len(pts)
    for i in range(n - 1):
        t = i / max(1, n - 2)
        w = w1 + (w0 - w1) * math.sin(t * math.pi)
        d.line([pts[i], pts[i + 1]], fill=col, width=max(1, int(round(w))))
        r = w / 2
        d.ellipse((pts[i][0] - r, pts[i][1] - r, pts[i][0] + r, pts[i][1] + r), fill=col)

def arc(cx, cy, rx, ry, a0, a1, n=24):
    return [(cx + rx * math.cos(a), cy + ry * math.sin(a)) for a in np.linspace(a0, a1, n)]

def eye_overlays(head, m, code):
    """One overlay per state: a skin patch over the open eye, then the state's linework drawn on it."""
    a = np.array(head); H, W = a.shape[:2]
    rgb = a[:, :, :3].astype(float)
    mx = rgb.max(2); mn = rgb.min(2)
    skin_pix = a[m["skin"]][:, :3]
    states = {}
    for state in ("closed", "happy", "shocked", "angry"):
        layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        patch = np.zeros((H, W), bool)
        geo = []
        for i, (x0, y0, x1, y1) in enumerate(eye_boxes(code, W, H)):
            box = np.zeros((H, W), bool); box[int(y0) - SC:int(y1) + SC, int(x0) - SC:int(x1) + SC] = True
            white = box & (mx > 150) & (mx - mn < 60) & m["al"]
            dark = box & (mx < 120) & m["al"]
            eye = ndimage.binary_fill_holes(ndimage.binary_closing(white | (dark & ndimage.binary_dilation(white, iterations=3 * SC)), iterations=2 * SC)) & box
            if not eye.any(): eye = box & m["al"]
            ys, xs = np.nonzero(eye)
            gx0, gy0, gx1, gy1 = min(xs.min(), x0), min(ys.min(), y0), max(xs.max(), x1), max(ys.max(), y1)
            geo.append((xs.min(), ys.min(), xs.max(), ys.max(), i == 0))
            # a smooth oval over the whole eye (lids and lashes included), with a margin
            ecx, ecy = (gx0 + gx1) / 2, (gy0 + gy1) / 2
            erx, ery = (gx1 - gx0) / 2 * 1.22 + 2 * SC, (gy1 - gy0) / 2 * 1.55 + 2 * SC
            yy, xx = np.mgrid[:H, :W]
            oval = ((xx - ecx) / erx) ** 2 + ((yy - ecy) / ery) ** 2 < 1
            patch |= oval & m["al"] & ~m["hair"]
        # the skin patch: the median skin colour in a ring round each eye (no line art in it), a touch darker at the
        # top like a lid in shadow, the same paper grain, and a soft edge
        # the skin colour field round the eyes: a wide blur of skin-only pixels (normalised, so line art and the eye
        # itself don't leak in), then the same paper grain, a touch darker at the top like a lid in shadow
        pa = np.zeros((H, W, 4), float)
        src = m["skin"] & ~patch & ~(rgb.max(2) < 80)
        wgt = ndimage.gaussian_filter(src.astype(float), 6 * SC) + 1e-6
        field = np.stack([ndimage.gaussian_filter(rgb[..., c] * src, 6 * SC) / wgt for c in range(3)], -1)
        rng = np.random.default_rng(3)
        grain = ndimage.gaussian_filter(rng.standard_normal((H, W)), 0.8 * SC) * 6
        lab, n = ndimage.label(patch)
        for k in range(1, n + 1):
            one = lab == k
            ys = np.nonzero(one.any(1))[0]
            t = np.clip((np.arange(H)[:, None] - ys.min()) / max(1, ys.max() - ys.min()), 0, 1)
            shade = np.broadcast_to(0.94 + 0.06 * t, (H, W))
            pa[one, :3] = np.clip(field[one] * shade[one][:, None] + grain[one][:, None], 0, 255)
            pa[one, 3] = 255
        alpha = ndimage.gaussian_filter(pa[:, :, 3], 1.6 * SC)
        halo = ndimage.binary_dilation(patch, iterations=4 * SC) & ~patch        # the feathered edge needs colour too
        pa[halo, :3] = np.clip(field[halo] + grain[halo][:, None], 0, 255)
        core = ndimage.binary_erosion(patch, iterations=2 * SC)
        pa[:, :, 3] = np.where(core, 255, alpha) * m["al"]
        layer = Image.fromarray(pa.astype(np.uint8))
        d = ImageDraw.Draw(layer)
        for (ex0, ey0, ex1, ey1, far) in geo:
            w, h = ex1 - ex0, max(ey1 - ey0, 4 * SC)
            cx, cy = (ex0 + ex1) / 2, (ey0 + ey1) / 2
            lw = (2.8 if far else 3.6) * SC
            outer = ex0 if far else ex1                     # the outer corner: left on the far eye, right on the near
            flick = -1 if far else 1
            if state == "closed":
                pts = arc(cx, cy + h * 0.45, w * 0.55, h * 0.75, math.pi * 1.06, math.pi * 1.94)
                stroke(d, pts, lw * 1.2, lw * 0.5)
                stroke(d, [(outer + flick * 1 * SC, cy + h * 0.05), (outer + flick * 4 * SC, cy + h * 0.32), (outer + flick * 2 * SC, cy + h * 0.55)], lw * 0.7, lw * 0.4)
            elif state == "happy":
                # the sketch's happy eye: one thick upturned bowl (the lower lid pushed up by the smile), flick above
                bowl = arc(cx, cy - h * 0.35, w * 0.52, h * 0.95, math.pi * 0.06, math.pi * 0.94)
                stroke(d, bowl, lw * 1.9, lw * 0.6)
                stroke(d, [(outer, cy - h * 0.3), (outer + flick * 3 * SC, cy - h * 0.75), (outer + flick * 1 * SC, cy - h * 1.05)], lw * 0.7, lw * 0.4)
            elif state == "shocked":
                rx, ry = w * 0.56, h * 0.8
                almond = arc(cx, cy, rx, ry, 0, 2 * math.pi, 40)
                d.polygon(almond, fill=(240, 232, 218, 255))
                pr = max(1.6 * SC, min(w, h) * 0.17)
                d.ellipse((cx - pr + w * 0.04, cy - pr, cx + pr + w * 0.04, cy + pr), fill=(26, 16, 12, 255))
                d.ellipse((cx + w * 0.04 + pr * 0.2, cy - pr * 0.7, cx + w * 0.04 + pr * 0.75, cy - pr * 0.15), fill=(255, 252, 244, 255))
                top = arc(cx, cy + ry * 0.15, rx * 1.08, ry * 1.2, math.pi * 1.0, math.pi * 2.0)
                top = [(x, y - (x - cx) * 0.12 * flick) for x, y in top]   # tilted, like the sketch
                stroke(d, top, lw * 1.6, lw * 0.8)
                bot = arc(cx, cy, rx * 0.9, ry, math.pi * 0.15, math.pi * 0.85)
                stroke(d, bot, lw * 0.6, lw * 0.3)
                stroke(d, [(outer, cy - h * 0.1), (outer + flick * 4 * SC, cy - h * 0.2), (outer + flick * 2 * SC, cy + h * 0.5)], lw * 0.7, lw * 0.4)
            elif state == "angry":
                sh = h * 0.42
                slit = [(ex0, cy), (cx, cy - sh / 2), (ex1, cy), (cx, cy + sh / 2)]
                d.polygon(arc(cx, cy, w * 0.5, sh / 2, 0, 2 * math.pi, 30), fill=(240, 232, 220, 255))
                pr = sh * 0.48
                d.ellipse((cx - pr, cy - pr, cx + pr, cy + pr), fill=tuple(SK.IRIS[code]) + (255,))
                d.ellipse((cx - pr * 0.5, cy - pr * 0.5, cx + pr * 0.5, cy + pr * 0.5), fill=(26, 16, 12, 255))
                tilt = 0.22 * (-flick)                                          # the inner corner pulled down
                topl = [(ex0 - 1 * SC, cy - sh / 2 - (ex0 - cx) * tilt), (ex1 + 1 * SC, cy - sh / 2 - (ex1 - cx) * tilt)]
                stroke(d, [topl[0], ((topl[0][0] + topl[1][0]) / 2, (topl[0][1] + topl[1][1]) / 2 - 0.5 * SC), topl[1]], lw * 1.8, lw * 1.2)
                stroke(d, [(ex0 + w * 0.1, cy + sh / 2 + 0.5 * SC), (cx, cy + sh / 2 + 1.2 * SC), (ex1 - w * 0.1, cy + sh / 2 + 0.5 * SC)], lw * 0.9, lw * 0.5)
        # mask the lid patch's soft paint back to the head silhouette; the ink stays crisp
        states[state] = layer
    return states

def brow_centre(mask, W, H):
    ys, xs = np.nonzero(mask)
    if not len(xs): return None
    return [float(xs.mean() / W), float(1 - ys.mean() / H), float(xs.min() / W), float(xs.max() / W)]

def run(preview=False):
    os.makedirs(FACE, exist_ok=True)
    meta = {}
    sheets = []
    for code in CODES:
        head = textured_head(code)
        a = np.array(head)
        brows, m = find_brows(a, code)
        H, W = a.shape[:2]
        bare = a.copy()
        rng = np.random.default_rng(5)
        grain = ndimage.gaussian_filter(rng.standard_normal(a.shape[:2]), 0.8 * SC) * 5
        for bm in brows:
            if not bm.any(): continue
            hole = ndimage.binary_dilation(bm, iterations=SC) & m["al"] & ~m["hair"]
            ring = ndimage.binary_dilation(hole, iterations=4 * SC) & ~hole & m["skin"]
            col = np.median(a[ring][:, :3], axis=0) if ring.any() else np.median(a[m["skin"]][:, :3], axis=0)
            bare[hole, :3] = np.clip(col[None, :] + grain[hole][:, None], 0, 255).astype(np.uint8)
        bare_img = Image.fromarray(bare)
        overlays = eye_overlays(bare_img, SK.masks(bare, code), code)
        size = Image.open(f"{SK.ORIG}{code}_head.png").size
        parts = {"head": bare_img}
        for i, name in enumerate(("brow_far", "brow_near")):
            b = np.zeros_like(a); b[brows[i]] = a[brows[i]]
            parts[name] = Image.fromarray(b)
        for k, v in overlays.items(): parts["eyes_" + k] = v
        small = {k: v.resize(size, Image.LANCZOS) for k, v in parts.items()}
        meta[code] = {"brow_far": brow_centre(brows[0], W, H), "brow_near": brow_centre(brows[1], W, H)}
        if preview:
            sheets.append((code, small))
        else:
            small["head"].save(f"{OUT}{code}_head.png", optimize=True)
            for k, v in small.items():
                if k != "head": v.save(f"{FACE}{code}_{k}.png", optimize=True)
    json.dump(meta, open("/home/claude/rig/brows.json", "w"), indent=1)
    return sheets, meta

if __name__ == "__main__":
    if sys.argv[1:] == ["preview"]:
        sheets, meta = run(preview=True)
        rows = []
        for code, s in sheets:
            hd = s["head"]
            tiles = []
            full = hd.copy(); full.alpha_composite(s["brow_far"]); full.alpha_composite(s["brow_near"]); tiles.append(full)
            tiles.append(hd)                                                         # brows lifted off
            for st in ("closed", "happy", "shocked", "angry"):
                t = hd.copy(); t.alpha_composite(s["eyes_" + st]); t.alpha_composite(s["brow_far"]); t.alpha_composite(s["brow_near"]); tiles.append(t)
            rows.append(tiles)
        tw = max(t.width for r in rows for t in r); th = max(t.height for r in rows for t in r)
        sh = Image.new("RGB", (tw * 6, th * len(rows)), (70, 62, 56))
        for y, r in enumerate(rows):
            for x, t in enumerate(r):
                sh.paste(t, (x * tw, y * th), t)
        sh.save("/tmp/face_prev.png"); print(sh.size, json.dumps(meta)[:300])
    else:
        run(); print("face ok")
