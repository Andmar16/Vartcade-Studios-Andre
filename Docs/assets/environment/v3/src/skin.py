"""Texture and depth for the cast's own art (Andre, Nov 30): skin, hair and eyes get the same paper treatment as
the clothes (dress2.py): rounded light from the near side, stepped pixel-dither shadows, halftone dots in the
dark, paper fibre, the cut-paper rim. Eyes are cleaned up: whites with a lid shadow, a coloured iris that is
lighter at the bottom, a dark pupil and a catch-light.

Reads the untouched sprites from rig/puppets_orig and writes Resources/Puppets (same sizes, so the rig still fits).
Line art (the black ink) is never painted over."""
import json, math, os, sys
import numpy as np
from PIL import Image
from scipy import ndimage

ORIG = "/home/claude/rig/puppets_orig/"
OUT = "/home/claude/vartcade-studios-andre/Assets/_Project/Resources/Puppets/"
LAYOUT = {d["code"]: d for d in json.load(open("/home/claude/rig/cast_layout.json"))}
SC = 2
INK = np.array([30, 18, 14], float)
RIM = np.array([238, 229, 208], float)
BAYER = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]], float) / 16.0
IRIS = {"c1": (104, 70, 44), "c2": (92, 104, 96), "c3": (70, 44, 28), "c4": (108, 74, 40), "c5": (66, 42, 28), "c6": (84, 54, 34)}

def load(code, part):
    im = Image.open(f"{ORIG}{code}_{part}.png").convert("RGBA")
    return im.resize((im.width * SC, im.height * SC), Image.LANCZOS)

def masks(a, code):
    """Skin is matched against the character's own skin colour (so auburn hair isn't skin); hair is the big areas
    that are neither skin nor line art (thin outlines and brows are dropped by size and an opening)."""
    rgb = a[:, :, :3].astype(float); al = a[:, :, 3] > 140
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    mx, mn = rgb.max(2), rgb.min(2)
    rim = al & (mx > 205) & (mx - mn < 45) & (r > 200)
    ref = np.array(LAYOUT[code]["skin"], float)
    # compare colour, not brightness: chroma direction plus a loose brightness range
    lum = rgb.mean(2, keepdims=True) + 1e-3; rl = ref.mean()
    chroma = np.linalg.norm(rgb / lum - ref / rl, axis=2)
    skin = al & ~rim & (chroma < 0.28) & (lum[..., 0] > rl * 0.45) & (lum[..., 0] < rl * 1.35)
    skin = ndimage.binary_opening(skin, iterations=SC)
    gold = al & (r > 200) & (g > 150) & (b < 70) & (r - b > 150)
    lab, n = ndimage.label(gold)
    if n:
        sizes = ndimage.sum(np.ones_like(lab), lab, range(1, n + 1))
        gold = np.isin(lab, 1 + np.nonzero(sizes < al.sum() * 0.01)[0])
    skin &= ~gold
    ink = al & (mx < 60)
    other = al & ~skin & ~rim & ~gold
    hair = ndimage.binary_opening(other, iterations=4 * SC)
    lab, n = ndimage.label(hair)
    if n:
        sizes = ndimage.sum(np.ones_like(lab), lab, range(1, n + 1))
        hair = np.isin(lab, 1 + np.nonzero(sizes > al.sum() * 0.02)[0])
    hair = ndimage.binary_dilation(hair, iterations=3 * SC) & other     # grow back to the edges the opening ate
    return dict(al=al, rim=rim, skin=skin, ink=ink & ~hair, hair=hair, gold=gold)

def dither_steps(light, lo, hi, cell=3):
    H, W = light.shape
    th = BAYER[(np.arange(H) // (cell * SC) % 4)[:, None], (np.arange(W) // (cell * SC) % 4)[None, :]]
    lv = np.clip((light - lo) / (hi - lo), 0, 1) * 3
    return (np.floor(lv) + (lv - np.floor(lv) > th)) / 3 * (hi - lo) + lo

def roundness(mask, light_dir=(0.55, -0.35)):
    """A cheap 3D form for a flat shape: how far inside the silhouette (distance transform) + which way it faces."""
    if not mask.any(): return np.ones(mask.shape)
    filled = ndimage.binary_fill_holes(ndimage.binary_closing(mask, iterations=3 * SC))
    dist = ndimage.distance_transform_edt(filled)
    depth = np.sqrt(np.clip(dist / max(1, np.percentile(dist[filled], 92)), 0, 1))
    gy, gx = np.gradient(ndimage.gaussian_filter(depth, 6 * SC))
    facing = -(gx * light_dir[0] + gy * light_dir[1]) * 40 * SC     # surfaces turned toward the light
    yy, xx = np.nonzero(filled)
    u = np.zeros(mask.shape); u[filled] = (np.arange(mask.shape[1])[None, :].repeat(mask.shape[0], 0)[filled] - xx.min()) / max(1, xx.max() - xx.min())
    side = 0.88 + 0.2 * u                                               # the near (right) side a little brighter
    return np.clip((0.72 + 0.32 * depth + 0.12 * np.clip(facing, -1, 1)) * side, 0.55, 1.2)

def fbm(shape, scale, seed, octaves=4):
    rng = np.random.default_rng(seed); out = np.zeros(shape); amp = 1; tot = 0
    for o in range(octaves):
        s = max(2, int(scale / 2 ** o))
        n = rng.standard_normal((shape[0] // s + 2, shape[1] // s + 2))
        out += ndimage.zoom(n, s, order=1)[:shape[0], :shape[1]] * amp; tot += amp; amp *= 0.5
    return out / tot

def paper_pass(a, al, halftone=0.2, seed=1):
    H, W = al.shape
    L = a[:, :, :3].mean(2) / 255
    cell = 5 * SC
    yy, xx = np.mgrid[:H, :W]
    cx = (xx % cell) - cell / 2; cy = (yy % cell) - cell / 2
    dots = (np.sqrt(cx * cx + cy * cy) / (cell / 2) < np.clip((0.4 - L) / 0.3, 0, 1) * 1.05) & al
    a[:, :, :3] *= (1 - dots * halftone)[..., None]
    rng = np.random.default_rng(seed)
    fib = ndimage.zoom(rng.standard_normal((H // 8 + 1, W // 2 + 1)), (8, 2), order=1)[:H, :W]
    a[:, :, :3] *= (1 - 0.035 * fib * al)[..., None]
    return a

def treat(img, code, seed, eyes=None, iris=None, part="head"):
    if part in ("torso", "arm"):
        img = default_top(img, part)
    a = np.array(img).astype(float); m = masks(a.astype(np.uint8), code); H, W = m["al"].shape
    if part in ("torso", "arm"): m["hair"][:] = False      # the grey top is cloth, already treated
    rgb = a[:, :, :3]
    # --- skin: rounded light, a warm mottle, stepped dither in the shade, a touch of cheek colour
    if m["skin"].any():
        form = roundness(m["skin"] | m["ink"] & ndimage.binary_dilation(m["skin"], iterations=4 * SC))
        mottle = 1 + 0.035 * fbm((H, W), 40 * SC, seed)
        light = form * mottle
        shade = np.where(light < 0.92, dither_steps(light, 0.6, 0.92), light)
        warm = np.stack([np.ones((H, W)), 0.97 + 0.03 * shade, 0.93 + 0.07 * shade], -1)   # shadows go warmer, not grey
        sel = m["skin"]
        rgb[sel] = np.clip(rgb[sel] * shade[sel][:, None] * warm[sel], 0, 255)
    # --- hair: strands (stretched noise along the fall of the hair), sheen on the lit crown, stepped shade
    if m["hair"].any():
        form = roundness(m["hair"], (0.6, -0.7))
        strands = fbm((H, W * 6), 18 * SC, seed + 7, 3)
        strands = ndimage.zoom(strands, (1, 1 / 6), order=1)[:H, :W]               # long in y, thin in x
        strands = ndimage.rotate(strands, 12, reshape=False, mode="reflect")
        ys = np.nonzero(m["hair"].any(1))[0]
        v = (np.arange(H) - ys.min()) / max(1, ys.max() - ys.min())
        sheen = np.exp(-((v[:, None] - 0.28) / 0.1) ** 2) * np.clip(form - 0.85, 0, 1) * 3
        light = form * (1 + 0.09 * strands)
        shade = np.where(light < 0.9, dither_steps(light, 0.62, 0.9), light)
        sel = m["hair"]
        base = rgb[sel]
        lifted = base * shade[sel][:, None] + (255 - base) * (sheen[sel] * 0.22)[:, None] + 10 * sheen[sel][:, None]
        rgb[sel] = np.clip(lifted, 0, 255)
    # --- eyes
    if eyes:
        for (x0, y0, x1, y1) in eyes:
            ex0, ey0, ex1, ey1 = int(x0 * W), int((1 - y1) * H), int(x1 * W), int((1 - y0) * H)
            box = np.zeros((H, W), bool); box[max(0, ey0 - SC):ey1 + SC, max(0, ex0 - SC):ex1 + SC] = True
            mx = rgb.max(2); mn = rgb.min(2)
            white = box & (mx > 150) & (mx - mn < 55) & m["al"]
            dark = box & (mx < 110) & m["al"]
            if not white.any(): continue
            wy, wx = np.nonzero(white)
            # the iris: dark pixels with eye-white on both sides in the same row (so the lid line above is left out)
            cand = np.zeros((H, W), bool)
            for y in range(max(0, ey0 - SC), min(H, ey1 + SC)):
                xs = np.nonzero(white[y])[0]
                if len(xs) >= 2: cand[y, xs.min() + 1:xs.max()] = dark[y, xs.min() + 1:xs.max()]
            opening = white | cand
            top = wy.min(); bot = wy.max()
            t = np.clip((np.arange(H)[:, None] - top) / max(1, bot - top), 0, 1)
            cxw = (wx.min() + wx.max()) / 2; hw = max(1, (wx.max() - wx.min()) / 2)
            corner = np.clip(np.abs(np.arange(W)[None, :] - cxw) / hw, 0, 1)
            sclera = np.array([246, 238, 226], float)
            k = (0.8 + 0.2 * t) * (1 - 0.14 * corner ** 2)            # lid shadow at the top, darker corners
            rgb[white] = sclera[None, :] * k[white][:, None]
            lab, n = ndimage.label(cand)
            if n:
                sizes = ndimage.sum(np.ones_like(lab), lab, range(1, n + 1))
                irisblob = lab == (1 + int(np.argmax(sizes)))
                iy, ix = np.nonzero(irisblob)
                icx, icy = ix.mean(), iy.mean()
                rad = min(max(2.5 * SC, math.sqrt(len(ix) / math.pi) * 1.15), (bot - top + 1) * 0.62)
                yy, xx = np.mgrid[:H, :W]
                rr = np.sqrt((xx - icx) ** 2 + (yy - icy) ** 2)
                disc = (rr < rad) & ndimage.binary_dilation(opening, iterations=SC) & box & ~(m["ink"] & ~opening)
                col = np.array(iris or (90, 60, 40), float)
                grad = 0.75 + 0.6 * np.clip((yy - (icy - rad)) / (2 * rad), 0, 1)          # lighter at the bottom
                ring = np.clip((rr / rad - 0.75) / 0.25, 0, 1)                              # darker rim
                irgb = col[None, None, :] * grad[..., None] * (1 - 0.45 * ring[..., None])
                rgb[disc] = irgb[disc]
                pupil = (rr < rad * 0.42) & disc
                rgb[pupil] = [26, 16, 12]
                lid = disc & (yy < top + (bot - top) * 0.3)                                 # the lid's shadow on the iris
                rgb[lid] *= 0.7
                hl = (np.sqrt((xx - (icx + rad * 0.3)) ** 2 + (yy - (icy - rad * 0.35)) ** 2) < max(1.3 * SC, rad * 0.26)) & disc
                rgb[hl] = [255, 252, 244]
            # keep the eye's ink outline crisp on top
            rgb[m["ink"] & box & ~ndimage.binary_dilation(opening, iterations=SC)] = INK
    a[:, :, :3] = rgb
    a = paper_pass(a, m["al"] & ~m["rim"], seed=seed)
    a[:, :, :3][m["ink"] & ~m["hair"]] = np.minimum(a[:, :, :3][m["ink"] & ~m["hair"]], 60)
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))

def default_top(img, part):
    """The free Bunker Top gets the same cloth treatment as the shop's clothes (dress2.paint), in its own grey."""
    import dress2 as D
    a = np.array(img)
    cm = D.masks(a)["cloth"]
    if not cm.any(): return img
    col = tuple(int(v) for v in np.median(a[:, :, :3][cm], axis=0) * 1.18)
    out, m, b = D.paint(img, col, tuple(int(v * 0.9) for v in col), "canvas", front=0.0 if part == "arm" else -0.22)
    return out

def eyes_of(code):
    return LAYOUT[code]["eyes"]

def run(codes=None, preview=None):
    out = {}
    for code in codes or ["c1", "c2", "c3", "c4", "c5", "c6"]:
        for part in ("head", "torso", "arm", "hairback"):
            if not os.path.exists(f"{ORIG}{code}_{part}.png"): continue
            img = load(code, part)
            done = treat(img, code, hash((code, part)) % 1000, eyes_of(code) if part == "head" else None, IRIS[code] if part == "head" else None, part)
            size = Image.open(f"{ORIG}{code}_{part}.png").size
            small = done.resize(size, Image.LANCZOS)
            out[(code, part)] = small
            if preview is None: small.save(f"{OUT}{code}_{part}.png", optimize=True)
    return out

if __name__ == "__main__":
    if sys.argv[1:] == ["masks"]:
        tiles = []
        for code in ["c1", "c2", "c3", "c4", "c5", "c6"]:
            a = np.array(load(code, "head")); m = masks(a, code)
            v = np.zeros(a.shape[:2] + (3,), np.uint8)
            v[m["skin"]] = (220, 150, 110); v[m["hair"]] = (80, 160, 240); v[m["ink"]] = (0, 0, 0); v[m["rim"]] = (255, 255, 255); v[m["gold"]] = (255, 220, 0)
            tiles.append(Image.fromarray(v).resize((a.shape[1] // 2, a.shape[0] // 2)))
        W = sum(t.width for t in tiles); s = Image.new("RGB", (W, max(t.height for t in tiles)), (60, 60, 60)); x = 0
        for t in tiles: s.paste(t, (x, 0)); x += t.width
        s.save("/tmp/masks.png")
    elif sys.argv[1:] == ["preview"]:
        res = run(preview=True)
        heads = [res[(c, "head")] for c in ["c1", "c2", "c3", "c4", "c5", "c6"]]
        origs = [Image.open(f"{ORIG}{c}_head.png").convert("RGBA") for c in ["c1", "c2", "c3", "c4", "c5", "c6"]]
        W = sum(h.width for h in heads); Hh = max(h.height for h in heads)
        s = Image.new("RGB", (W, Hh * 2), (70, 62, 56)); x = 0
        for o, h in zip(origs, heads):
            s.paste(o, (x, 0), o); s.paste(h, (x, Hh), h); x += h.width
        s.save("/tmp/skin_prev.png")
    else:
        run(); print("skin ok")
