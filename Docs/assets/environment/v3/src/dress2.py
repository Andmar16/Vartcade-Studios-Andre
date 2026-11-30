"""v3.5b dress-up art: outfits and accessories, reworked (Andre: more curves, texture, pixel texturing,
3/4 perspective, paper feel).

How the 3/4 turn is handled
  Each row of a torso (or sleeve) is treated as a slice of a cylinder seen turned to the viewer's left:
  x = mid + half * sin(theta). The chest's front centre sits left of the middle (theta0 < 0).
  Fabric coordinates (s = arc length from the front centre, y) are mapped onto the body, so prints, ribs, the
  "01" and pocket lines squash toward the far edge and wrap round it. Lines round the body (hems, collars,
  pockets) sag a little toward the viewer (we look from slightly above). Light comes from the near side.
Paper and pixel pass
  Shadows are stepped with a small ordered dither (3 px cells, like the scene's pixel details), fabric gets a
  weave / knit / nylon texture, then halftone dots in the dark parts and paper fibre, and the cut-paper rim.
Everything is drawn at 2x and saved at 2x (boards) and at sprite size (game)."""
import json, math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from scipy import ndimage

P = "/home/claude/vartcade-studios-andre/Assets/_Project/Resources/Puppets/"
OUT = "/home/claude/envd/project/v3/dress/"
GAME = "/home/claude/envd/project/v3/dress/game/"
os.makedirs(GAME, exist_ok=True)
LAYOUT = {d["code"]: d for d in json.load(open("/home/claude/rig/cast_layout.json"))}
ANTON = "/usr/share/fonts/truetype/google-fonts/ofl/anton/Anton-Regular.ttf"
SC = 2
INK = np.array([30, 18, 14], float)
RIM = np.array([238, 229, 208], float)
BAYER = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]], float) / 16.0
R = np.random.default_rng(9)

# ---------------------------------------------------------------- loading and masks
def load(code, part):
    im = Image.open(f"{P}{code}_{part}.png").convert("RGBA")
    return im.resize((im.width * SC, im.height * SC), Image.LANCZOS)

def masks(a):
    rgb = a[:, :, :3].astype(float); al = a[:, :, 3] > 160
    mx, mn = rgb.max(2), rgb.min(2)
    cloth = al & (mx - mn < 28) & (mx > 36) & (mx < 150)
    skin = al & (rgb[:, :, 0] - rgb[:, :, 2] > 30) & (rgb[:, :, 0] > 90) & (rgb[:, :, 0] < 245) & ~((mx > 200) & (mx - mn < 45))
    rim = al & (mx > 200) & (mx - mn < 45)
    ink = al & ~cloth & ~skin & ~rim & (mx < 120)
    brad = al & (rgb[:, :, 0] > 150) & (rgb[:, :, 2] < 120) & (rgb[:, :, 0] - rgb[:, :, 2] > 60) & ~skin
    cloth = ndimage.binary_closing(cloth, iterations=2) & al & ~rim & ~skin
    return dict(al=al, cloth=cloth, skin=skin, rim=rim, ink=ink, brad=brad)

class Body:
    """Per-row cylinder for a part: theta, fabric s, shading, and mapping helpers."""
    def __init__(self, m, front=-0.22, light=0.55):
        body = ndimage.binary_dilation(m["cloth"] | m["ink"], iterations=1) & m["al"] & ~m["rim"]
        H, W = body.shape
        self.H, self.W = H, W
        self.left = np.full(H, -1.0); self.right = np.full(H, -1.0)
        for y in range(H):
            xs = np.nonzero(body[y])[0]
            if len(xs) > 8: self.left[y], self.right[y] = xs.min(), xs.max()
        ok = self.left >= 0
        ys = np.arange(H)
        # smooth the silhouette so curves don't wobble with the outline
        for arr in (self.left, self.right):
            if ok.sum() > 4:
                arr[~ok] = np.interp(ys[~ok], ys[ok], arr[ok])
                arr[:] = ndimage.gaussian_filter1d(arr, 6)
        self.ok = ok
        self.mid = (self.left + self.right) / 2; self.half = np.maximum(4, (self.right - self.left) / 2)
        yy, xx = np.mgrid[:H, :W].astype(float)
        u = np.clip((xx - self.mid[:, None]) / self.half[:, None], -0.999, 0.999)
        self.theta = np.arcsin(u)
        self.theta0 = math.asin(front)
        self.s = (self.theta - self.theta0) * self.half[:, None]     # fabric x, px from the front centre
        self.y = yy
        self.shade = 0.58 + 0.42 * np.clip(np.cos(self.theta - light), 0, 1)
        self.top = ys[ok].min() if ok.any() else 0
        self.bot = ys[ok].max() if ok.any() else H - 1

    def at(self, s, y, sag=0.0):
        """Screen point for fabric (s, y); sag bows lines round the body toward the viewer."""
        y = int(np.clip(y, 0, self.H - 1))
        th = s / self.half[y] + self.theta0
        th = np.clip(th, -math.pi / 2, math.pi / 2)
        return (self.mid[y] + self.half[y] * math.sin(th), y + sag * math.cos(th) * SC)

    def ring(self, y, s0=-1e9, s1=1e9, sag=6, n=40):
        """A line round the body at height y (from fabric s0 to s1)."""
        lo = max(s0, (-math.pi / 2 - self.theta0) * self.half[int(y)]); hi = min(s1, (math.pi / 2 - self.theta0) * self.half[int(y)])
        return [self.at(lo + (hi - lo) * k / (n - 1), y, sag) for k in range(n)]

    def seam(self, s, y0, y1, n=30, drift=0.0):
        """A line down the body at fabric s (drift bends it, e.g. a zip pulled by the turn)."""
        return [self.at(s + drift * (k / (n - 1)) ** 2 * SC, y0 + (y1 - y0) * k / (n - 1)) for k in range(n)]

def cyl_mask(b, m):
    return m["cloth"]

# ---------------------------------------------------------------- cloth painting
def weave(b, kind):
    s, y = b.s, b.y
    if kind == "canvas":
        return 1 + 0.05 * np.sin(s * 2 * math.pi / (3.2 * SC)) * np.sin(y * 2 * math.pi / (3.2 * SC)) + 0.03 * R.standard_normal(s.shape)
    if kind == "knit":
        rib = np.cos(s * 2 * math.pi / (9 * SC))
        return 1 + 0.09 * rib + 0.025 * R.standard_normal(s.shape)
    if kind == "nylon":
        return 1 + 0.02 * R.standard_normal(s.shape)
    return 1 + 0.035 * R.standard_normal(s.shape)          # cotton

def paint(img, top, bottom=None, kind="cotton", pattern=None, gloss=0.0, front=-0.22):
    """Recolours the grey default top: colour by height, cylinder light, the artist's own shading (softened),
    fabric texture, a print mapped onto the body, stepped pixel-dither shadows."""
    a = np.array(img).astype(float); m = masks(a.astype(np.uint8)); b = Body(m, front)
    H, W = m["al"].shape
    t = np.clip((np.arange(H) - b.top) / max(1, b.bot - b.top), 0, 1)[:, None, None]
    c0 = np.array(top, float); c1 = np.array(bottom if bottom else top, float)
    col = np.broadcast_to(c0 * (1 - t) + c1 * t, (H, W, 3)).copy()
    if pattern is not None:
        pc, pa = pattern(b)
        col = col * (1 - pa[..., None]) + pc * pa[..., None]
    drawn = np.clip(a[:, :, :3].mean(2) / 58.0, 0.7, 1.2) ** 0.6           # keep the original brush shading, softly
    light = b.shade * drawn * weave(b, kind)
    # stepped shadow: 4 tones with a 3 px ordered dither on the dark side (the pixel texture)
    cell = 3 * SC
    th = BAYER[(np.arange(H) // cell % 4)[:, None], (np.arange(W) // cell % 4)[None, :]]
    lv = np.clip((light - 0.55) / 0.5, 0, 1) * 3
    stepped = (np.floor(lv) + (lv - np.floor(lv) > th)) / 3 * 0.5 + 0.55
    dark_side = np.clip((0.9 - light) / 0.2, 0, 1)
    light = light * (1 - dark_side) + stepped * dark_side
    rgb = col * light[..., None]
    if gloss:  # a soft highlight streak down the lit side (nylon)
        streak = np.exp(-((b.theta - 0.45) / 0.16) ** 2) * gloss
        rgb = rgb + (255 - rgb) * streak[..., None] * 0.6
    sel = m["cloth"]
    a[:, :, :3][sel] = np.clip(rgb[sel], 0, 255)
    return Image.fromarray(a.astype(np.uint8)), m, b

def finish(img, m, halftone=0.22, keep_rim=True):
    """Paper pass: print dots in the shadows, paper fibre, then the cut-paper rim back on top."""
    a = np.array(img).astype(float); H, W = a.shape[:2]
    L = a[:, :, :3].mean(2) / 255
    cell = 5 * SC
    yy, xx = np.mgrid[:H, :W]
    cx = (xx % cell) - cell / 2; cy = (yy % cell) - cell / 2
    cover = np.clip((0.42 - L) / 0.3, 0, 1) * (a[:, :, 3] > 128)
    dots = (np.sqrt(cx * cx + cy * cy) / (cell / 2) < cover * 1.05)
    a[:, :, :3] *= (1 - dots * halftone)[..., None]
    fib = ndimage.zoom(R.standard_normal((H // 8 + 1, W // 2 + 1)), (8, 2), order=1)[:H, :W]
    a[:, :, :3] *= (1 - 0.035 * fib)[..., None]
    if keep_rim:  # rebuild the rim round the final silhouette (details may have grown it)
        al = a[:, :, 3] > 128
        ring = ndimage.binary_dilation(al, iterations=3 * SC) & ~al
        a[ring] = list(RIM) + [235]
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))

def mapped_text(b, text, size, s0, y0, colour, sel):
    """Prints text onto the body in fabric space, so it wraps and squashes with the 3/4 turn."""
    f = ImageFont.truetype(ANTON, size * SC)
    tw, th = int(f.getlength(text)) + 8, int(size * SC * 1.4)
    t = Image.new("L", (tw, th), 0); ImageDraw.Draw(t).text((4, 0), text, font=f, fill=255)
    tm = np.array(t).astype(float) / 255
    u = (b.s - s0 * SC).astype(int); v = (b.y - y0).astype(int)
    inside = (u >= 0) & (u < tw) & (v >= 0) & (v < th) & sel & (np.cos(b.theta) > 0.15)
    alpha = np.zeros(b.s.shape); alpha[inside] = tm[v[inside], u[inside]]
    return alpha

def stroke(d, pts, w=4, col=(30, 18, 14, 255)):
    d.line([(float(x), float(y)) for x, y in pts], fill=col, width=int(w * SC), joint="curve")

def band(d, b, y, h, fill, s0=-1e9, s1=1e9, sag=6, outline=True):
    """A strip round the body (hem, cuff, stripe, collar), drawn as a curved quad."""
    top = b.ring(y, s0, s1, sag); bot = b.ring(y + h, s0, s1, sag)
    d.polygon([(float(x), float(yv)) for x, yv in top + bot[::-1]], fill=fill)
    if outline:
        stroke(d, top, 3); stroke(d, bot, 3)

def tint(c, k): return tuple(int(max(0, min(255, v * k))) for v in c) + (255,)

def neck_of(m, b):
    """Neck: bottom-centre of the skin above the collar, its width, and the skin mask."""
    sk = m["skin"].copy(); H = sk.shape[0]; sk[H // 2:] = False
    ys, xs = np.nonzero(sk)
    if not len(xs): return (b.mid[b.top + 10], b.top + 10), 60 * SC
    low = ys.max(); row = xs[ys >= low - 3 * SC]
    return (float(row.mean()), float(low)), float(row.max() - row.min())


def neck_wrap(img, m, b, nx, ny, col, height=34, lit=0.25):
    """The back of a stand collar / roll neck: covers every bit of neck skin from the collar line up to `height`
    px, so no skin shows beside the collar (Andre, Nov 30). Shaded round the neck, inked along its edges."""
    a = np.array(img).astype(float); H, W = m["al"].shape
    region = np.zeros((H, W), bool)
    y0 = int(max(0, ny - height * SC)); y1 = int(min(H, ny + 8 * SC))
    region[y0:y1] = m["skin"][y0:y1]
    region = ndimage.binary_dilation(region, iterations=2 * SC) & m["al"] & ~m["rim"]
    region &= ~(m["cloth"] & (np.arange(H)[:, None] > ny + 2 * SC))   # don't spill onto the jacket body
    if not region.any(): return img
    xs = np.nonzero(region.any(0))[0]; x0, x1 = xs.min(), xs.max()
    u = (np.arange(W) - x0) / max(1, x1 - x0)
    shade = 0.72 + 0.34 * np.clip(u, 0, 1) ** 0.8                       # far side (left) in shadow
    rib = 1 + 0.05 * np.cos(np.arange(W) * 2 * math.pi / (7 * SC))
    rgb = np.broadcast_to(np.array(col[:3], float)[None, None, :] * (shade * rib)[None, :, None], (H, W, 3))
    a[:, :, :3][region] = np.clip(rgb[region], 0, 255)
    a[:, :, 3][region] = 255
    edge = ndimage.binary_dilation(region, iterations=int(1.6 * SC)) & ~ndimage.binary_erosion(region, iterations=int(1.6 * SC))
    edge &= region | ~m["cloth"]
    a[edge] = list(INK) + [255]
    return Image.fromarray(a.astype(np.uint8))

# ---------------------------------------------------------------- outfits
def sleeve(code, top, bottom=None, kind="cotton", pattern=None, gloss=0.0, cuff=None, short=False, skin=None):
    arm = load(code, "arm")
    arm, m, b = paint(arm, top, bottom, kind, pattern, gloss, front=0.0)
    d = ImageDraw.Draw(arm)
    H = b.bot - b.top
    # elbow folds: two short curved creases, on the inner (lit) side
    for k, yy in enumerate((b.top + H * 0.52, b.top + H * 0.58)):
        pts = b.ring(yy, -b.half[int(yy)] * 0.2, b.half[int(yy)] * 0.9, sag=-5)
        stroke(d, pts[len(pts) // 4:], 2.2, (30, 18, 14, 170))
    if short:  # short sleeve: skin below the hem
        a = np.array(arm); cut = int(b.top + H * 0.42)
        lum = a[:, :, :3].mean(2, keepdims=True)
        sk = np.clip(np.array(skin) * np.clip(lum / 150, 0.72, 1.12), 0, 255)
        sel = m["cloth"].copy(); sel[:cut] = False
        a[:, :, :3][sel] = sk[sel]; arm = Image.fromarray(a.astype(np.uint8)); d = ImageDraw.Draw(arm)
        band(d, b, cut - 10 * SC, 10 * SC, tint(bottom or top, 0.85), sag=5)
    elif cuff:
        band(d, b, b.bot - 26 * SC, 16 * SC, cuff, sag=5)
    return finish(arm, m)

def zip_jacket(code, top, bottom, number="01", num_col=(214, 30, 52), kind="canvas", gloss=0.0, stripe=None,
               patches=False, chest_pockets=False, collar_col=None):
    torso = load(code, "torso")
    torso, m, b = paint(torso, top, bottom, kind, gloss=gloss)
    d = ImageDraw.Draw(torso)
    (nx, ny), nw = neck_of(m, b)
    H = b.bot - ny
    # the zip: from the collar to the hem, pulled a little toward the near side as the chest turns
    zs = (nx - b.mid[int(ny)]) / b.half[int(ny)]
    s_front = (math.asin(np.clip(zs, -0.99, 0.99)) - b.theta0) * b.half[int(ny)]
    zip_pts = b.seam(s_front, ny + 10 * SC, b.bot - 2 * SC, drift=10)
    stroke(d, zip_pts, 4.5)
    for k in range(4, len(zip_pts) - 1, 2):   # teeth
        x, y = zip_pts[k]; d.line([(x - 3 * SC, y), (x + 3 * SC, y + 1)], fill=(120, 108, 118, 255), width=SC)
    # hem band and pocket welts, all round the body
    band(d, b, b.bot - 22 * SC, 14 * SC, tint(bottom, 0.82), sag=8)
    py = ny + H * 0.66
    for s0, s1 in ((s_front - 0.95 * nw, s_front - 0.18 * nw), (s_front + 0.25 * nw, s_front + 1.25 * nw)):
        pts = b.ring(py, s0, s1, sag=8, n=16); stroke(d, pts, 3.5)
        stroke(d, [(x, y + 4 * SC) for x, y in pts], 1.8, tint(bottom, 0.55))
    if chest_pockets:
        for s0, s1 in ((s_front - 0.95 * nw, s_front - 0.25 * nw), (s_front + 0.3 * nw, s_front + 1.15 * nw)):
            top_pts = b.ring(ny + H * 0.18, s0, s1, sag=6, n=12); bot_pts = b.ring(ny + H * 0.38, s0, s1, sag=6, n=12)
            d.polygon([(x, y) for x, y in top_pts + bot_pts[::-1]], fill=tint(top, 0.9))
            stroke(d, top_pts + bot_pts[::-1] + top_pts[:1], 3)
            flap = b.ring(ny + H * 0.24, s0, s1, sag=6, n=12); stroke(d, flap, 2.5)
            bx, by = flap[len(flap) // 2]; d.ellipse((bx - 4 * SC, by - 4 * SC, bx + 4 * SC, by + 4 * SC), fill=(200, 170, 90, 255), outline=(30, 18, 14, 255), width=SC)
    if stripe:
        band(d, b, ny + H * 0.44, 12 * SC, stripe + (255,), sag=8)
    a = np.array(torso).astype(float)
    if number:  # printed on the far chest, wrapping with the turn
        al = mapped_text(b, number, 34, (s_front - 0.95 * nw) / SC, ny + H * 0.16, num_col, m["cloth"])
        a[:, :, :3] = a[:, :, :3] * (1 - al[..., None]) + np.array(num_col) * al[..., None] * np.clip(b.shade, 0.7, 1)[..., None]
    if patches:  # a round badge and a name tape, both following the chest
        al = mapped_text(b, "SILONG", 15, (s_front + 0.35 * nw) / SC, ny + H * 0.22, (0, 0, 0), m["cloth"])
        tape = (b.s > s_front + 0.3 * nw) & (b.s < s_front + 1.25 * nw) & (b.y > ny + H * 0.21) & (b.y < ny + H * 0.21 + 22 * SC) & m["cloth"]
        a[:, :, :3][tape] = np.array([214, 202, 160]) * b.shade[tape][:, None]
        a[:, :, :3] = a[:, :, :3] * (1 - al[..., None]) + np.array([40, 34, 28]) * al[..., None]
        badge = ((b.s - (s_front - 0.6 * nw)) ** 2 / (0.28 * nw) ** 2 + (b.y - (ny + H * 0.3)) ** 2 / (26 * SC) ** 2 < 1) & m["cloth"]
        a[:, :, :3][badge] = np.array([196, 160, 74]) * b.shade[badge][:, None]
    torso = Image.fromarray(a.astype(np.uint8)); d = ImageDraw.Draw(torso)
    # stand collar: wraps the neck, open at the front where the zip starts; the far side is narrower
    cc = collar_col or top
    torso = neck_wrap(torso, m, b, nx, ny, cc); d = ImageDraw.Draw(torso)
    for side in (-1, 1):
        w = nw * (0.55 if side < 0 else 0.72)
        hgt = (30 if side < 0 else 40) * SC
        x0 = nx + side * 3 * SC
        poly = [(x0, ny - hgt * 0.75), (x0 + side * w, ny - hgt), (x0 + side * w * 1.06, ny + 6 * SC), (x0, ny + 12 * SC)]
        d.polygon(poly, fill=tint(cc, 0.86 if side < 0 else 0.98))
        stroke(d, poly + poly[:1], 3.5)
        stroke(d, [(x0 + side * w * 0.1, ny - hgt * 0.4), (x0 + side * w * 0.95, ny - hgt * 0.58)], 1.6, tint(cc, 0.6))
    d.rounded_rectangle((nx - 6 * SC, ny - 16 * SC, nx + 7 * SC, ny + 18 * SC), 3 * SC, fill=(80, 74, 86, 255), outline=(30, 18, 14, 255), width=SC * 2)
    return finish(torso, m), sleeve(code, top, bottom, kind, gloss=gloss, cuff=tint(bottom, 0.82))

def turtleneck(code, col):
    torso = load(code, "torso")
    torso, m, b = paint(torso, col, tint(col, 0.9)[:3], "knit")
    a = np.array(torso)
    (nx, ny), nw = neck_of(m, b)
    # roll the collar up the neck: stacked curved bands ("like a pedestal holding the face up")
    sk = m["skin"].copy(); sk[int(ny) + 2:] = False
    a[sk] = list(tint(col, 0.95))
    torso = Image.fromarray(a); d = ImageDraw.Draw(torso)
    ys = np.nonzero(sk.any(1))[0]
    if len(ys):
        y0 = ys.min() + 10 * SC
        for k, yy in enumerate(np.linspace(y0, ny, 4)):
            row = np.nonzero(sk[int(min(yy, ny - 1))])[0]
            if len(row) < 2: continue
            xl, xr = row.min(), row.max()
            pts = [(xl + (xr - xl) * t, yy + math.sin(t * math.pi) * 7 * SC) for t in np.linspace(0, 1, 14)]
            stroke(d, pts, 2.2 if k else 3, (150, 132, 110, 255) if k else (30, 18, 14, 255))
    band(d, b, b.bot - 20 * SC, 13 * SC, tint(col, 0.86), sag=8)
    return finish(torso, m), sleeve(code, col, tint(col, 0.9)[:3], "knit", cuff=tint(col, 0.86))

def polo(code, col, collar=(240, 236, 226)):
    torso = load(code, "torso")
    torso, m, b = paint(torso, col, tint(col, 0.88)[:3], "cotton")
    d = ImageDraw.Draw(torso)
    (nx, ny), nw = neck_of(m, b)
    H = b.bot - ny
    plk = b.seam((nx - b.mid[int(ny)]) / 1.0 * 0 + (math.asin(np.clip((nx - b.mid[int(ny)]) / b.half[int(ny)], -0.99, 0.99)) - b.theta0) * b.half[int(ny)], ny, ny + H * 0.33, n=10)
    stroke(d, plk, 3)
    stroke(d, [(x + 9 * SC, y) for x, y in plk], 2)
    for k in (2, 5, 8):
        x, y = plk[k]; d.ellipse((x + 1 * SC, y - 4 * SC, x + 8 * SC, y + 3 * SC), fill=(244, 240, 230, 255), outline=(30, 18, 14, 255), width=SC)
    for side in (-1, 1):  # collar points; the far one is smaller and tucks behind
        w = nw * (0.5 if side < 0 else 0.72); h = (38 if side < 0 else 50) * SC
        poly = [(nx, ny + 6 * SC), (nx + side * w, ny - 14 * SC), (nx + side * w * 1.05, ny + 4 * SC), (nx + side * w * 0.35, ny + h * 0.75)]
        d.polygon(poly, fill=collar + (255,)); stroke(d, poly + poly[:1], 3.5)
        stroke(d, [(nx + side * w * 0.2, ny + 8 * SC), (nx + side * w * 0.75, ny + 2 * SC)], 1.4, (170, 160, 150, 255))
    band(d, b, b.bot - 18 * SC, 12 * SC, tint(col, 0.84), sag=8)
    return finish(torso, m), sleeve(code, col, tint(col, 0.88)[:3], "cotton", short=True, skin=LAYOUT[code]["skin"])

def print_flowers(b):
    H, W = b.s.shape
    col = np.zeros((H, W, 3)); alpha = np.zeros((H, W))
    base = np.array([238, 232, 214], float)
    col[:] = base; alpha[:] = 1
    rng = np.random.default_rng(4); step = 34 * SC
    for gy in range(-step, H + step, step):
        for gs in range(-W, W, step):
            cs, cy = gs + rng.uniform(-8, 8) * SC + (step / 2 if (gy // step) % 2 else 0), gy + rng.uniform(-8, 8) * SC
            for k in range(5):
                ang = k * 2 * math.pi / 5 + rng.uniform(0, 1)
                ps, py = cs + math.cos(ang) * 7 * SC, cy + math.sin(ang) * 7 * SC
                pet = ((b.s - ps) ** 2 + (b.y - py) ** 2) < (5 * SC) ** 2
                col[pet] = (252, 250, 244)
            ctr = ((b.s - cs) ** 2 + (b.y - cy) ** 2) < (2.6 * SC) ** 2
            col[ctr] = (232, 186, 60)
            leaf = ((b.s - cs - 10 * SC) ** 2 / (7 * SC) ** 2 + (b.y - cy - 8 * SC) ** 2 / (3 * SC) ** 2) < 1
            col[leaf] = (96, 136, 76)
    return col, alpha

def print_dots(b):
    H, W = b.s.shape
    col = np.zeros((H, W, 3)); col[:] = (178, 46, 54)
    step = 24 * SC
    gy = (b.y // step); off = np.where(gy % 2 == 0, 0, step / 2)
    ds = (b.s + off) % step - step / 2; dy = b.y % step - step / 2
    dot = ds ** 2 + dy ** 2 < (5.5 * SC) ** 2
    col[dot] = (246, 238, 222)
    return col, np.ones((H, W))

def blouse(code, printer, collar=(250, 248, 240), frill=True):
    torso = load(code, "torso")
    torso, m, b = paint(torso, (255, 255, 255), kind="cotton", pattern=printer)
    d = ImageDraw.Draw(torso)
    (nx, ny), nw = neck_of(m, b)
    if frill:  # a frilled round neck, scallops along a curve round the neck (near side larger)
        for k in range(11):
            t = k / 10; x = nx - nw * 0.75 + t * nw * 1.6; y = ny - 4 * SC + math.sin(t * math.pi) * 14 * SC
            r = (7 + 4 * t) * SC
            d.ellipse((x - r, y - r * 0.7, x + r, y + r), fill=collar + (255,), outline=(30, 18, 14, 255), width=int(1.6 * SC))
    a = np.array(torso)
    return finish(torso, m), sleeve(code, (255, 255, 255), kind="cotton", pattern=printer, cuff=collar + (255,))

def hoodie(code, col):
    torso = load(code, "torso")
    torso, m, b = paint(torso, col, tint(col, 0.86)[:3], "knit")
    d = ImageDraw.Draw(torso)
    (nx, ny), nw = neck_of(m, b)
    H = b.bot - ny
    # the hood bunched round the back of the neck: a thick roll, visible above the near shoulder
    hood = [(nx - nw * 0.85, ny + 4 * SC), (nx - nw * 0.9, ny - 30 * SC), (nx - nw * 0.2, ny - 52 * SC), (nx + nw * 0.8, ny - 58 * SC),
            (nx + nw * 1.35, ny - 26 * SC), (nx + nw * 1.25, ny + 10 * SC), (nx + nw * 0.4, ny + 16 * SC)]
    d.polygon(hood, fill=tint(col, 0.78)); stroke(d, hood + hood[:1], 4)
    stroke(d, [(nx - nw * 0.6, ny - 6 * SC), (nx + nw * 0.3, ny - 34 * SC), (nx + nw * 1.05, ny - 12 * SC)], 2, tint(col, 0.5))
    for sx in (-0.25, 0.35):  # drawstrings with metal tips
        x0 = nx + nw * sx; pts = [(x0, ny + 6 * SC), (x0 + 3 * SC, ny + H * 0.2), (x0 + 1 * SC, ny + H * 0.3)]
        stroke(d, pts, 2.4, (236, 230, 220, 255)); x, y = pts[-1]
        d.rectangle((x - 2 * SC, y, x + 2 * SC, y + 9 * SC), fill=(180, 180, 186, 255), outline=(30, 18, 14, 255))
    # kangaroo pocket: a curved patch on the belly
    s_mid = (math.asin(np.clip((nx - b.mid[int(ny)]) / b.half[int(ny)], -0.99, 0.99)) - b.theta0) * b.half[int(ny)]
    top_pts = b.ring(ny + H * 0.58, s_mid - nw * 0.9, s_mid + nw * 1.0, sag=8, n=16)
    bot_pts = b.ring(b.bot - 26 * SC, s_mid - nw * 1.1, s_mid + nw * 1.2, sag=8, n=16)
    d.polygon(top_pts + bot_pts[::-1], fill=tint(col, 0.92)); stroke(d, top_pts, 3)
    stroke(d, [top_pts[0], bot_pts[0]], 3); stroke(d, [top_pts[-1], bot_pts[-1]], 3)
    band(d, b, b.bot - 20 * SC, 13 * SC, tint(col, 0.8), sag=8)
    return finish(torso, m), sleeve(code, col, tint(col, 0.86)[:3], "knit", cuff=tint(col, 0.8))

def tee(code, col, text="SILONG"):
    torso = load(code, "torso")
    torso, m, b = paint(torso, col, tint(col, 0.92)[:3], "cotton")
    (nx, ny), nw = neck_of(m, b)
    H = b.bot - ny
    a = np.array(torso).astype(float)
    s_mid = (math.asin(np.clip((nx - b.mid[int(ny)]) / b.half[int(ny)], -0.99, 0.99)) - b.theta0) * b.half[int(ny)]
    # the Silong Shelters sun printed on the chest (mapped, so it turns with the body)
    cs, cy, r = s_mid + 6 * SC, ny + H * 0.33, 34 * SC
    sun = ((b.s - cs) ** 2 + (b.y - cy) ** 2 < r ** 2) & m["cloth"] & (np.cos(b.theta) > 0.1)
    a[:, :, :3][sun] = np.array([244, 196, 48]) * np.clip(b.shade[sun], 0.75, 1)[:, None]
    rim_ = (np.abs(np.sqrt((b.s - cs) ** 2 + (b.y - cy) ** 2) - r) < 2.2 * SC) & m["cloth"]
    a[:, :, :3][rim_] = INK
    for ex in (-11, 11):
        eye = ((b.s - cs - ex * SC) ** 2 + (b.y - cy + 8 * SC) ** 2 < (3.6 * SC) ** 2) & m["cloth"]
        a[:, :, :3][eye] = INK
    mouth = (np.abs(np.sqrt((b.s - cs) ** 2 + (b.y - cy + 4 * SC) ** 2) - 16 * SC) < 2 * SC) & (b.y > cy + 4 * SC) & m["cloth"]
    a[:, :, :3][mouth] = INK
    al = mapped_text(b, text, 16, (cs - 34 * SC) / SC, cy + r + 6 * SC, (30, 18, 14), m["cloth"])
    a[:, :, :3] = a[:, :, :3] * (1 - al[..., None]) + INK * al[..., None]
    torso = Image.fromarray(a.astype(np.uint8)); d = ImageDraw.Draw(torso)
    neck = b.ring(ny + 2 * SC, s_mid - nw * 0.8, s_mid + nw * 0.9, sag=-10, n=16); stroke(d, neck, 3.5)
    stroke(d, [(x, y + 5 * SC) for x, y in neck], 1.6, tint(col, 0.7))
    band(d, b, b.bot - 16 * SC, 10 * SC, tint(col, 0.88), sag=8)
    return finish(torso, m), sleeve(code, col, tint(col, 0.92)[:3], "cotton", short=True, skin=LAYOUT[code]["skin"])

OUTFITS = [
    ("default", "Bunker Top", "FREE", 0, None),
    ("jacket_01", "Bunker Jacket 01", "NORMAL", 30, lambda c: zip_jacket(c, (64, 150, 140), (146, 122, 136))),
    ("jacket_rust", "Bunker Jacket, Rust", "NORMAL", 30, lambda c: zip_jacket(c, (182, 94, 52), (122, 86, 82), number="07", num_col=(244, 214, 90))),
    ("field", "Field Jacket", "RARE", 45, lambda c: zip_jacket(c, (100, 108, 66), (80, 86, 58), number=None, patches=True, chest_pockets=True)),
    ("raincoat", "Typhoon Raincoat", "RARE", 50, lambda c: zip_jacket(c, (246, 196, 40), (228, 166, 26), number=None, kind="nylon", gloss=0.55, stripe=(232, 232, 222))),
    ("turtleneck", "Cream Turtleneck", "NORMAL", 15, lambda c: turtleneck(c, (228, 214, 188))),
    ("polo", "Navy Polo", "NORMAL", 20, lambda c: polo(c, (54, 74, 116))),
    ("sampaguita", "Sampaguita Blouse", "NORMAL", 25, lambda c: blouse(c, print_flowers)),
    ("polka", "Polka Dot Top", "NORMAL", 20, lambda c: blouse(c, print_dots, collar=(246, 238, 222))),
    ("hoodie", "Grey Hoodie", "NORMAL", 20, lambda c: hoodie(c, (122, 126, 136))),
    ("silong_tee", "Silong Shelters Tee", "FREE", 0, lambda c: tee(c, (238, 228, 200))),
]

# ---------------------------------------------------------------- accessories
def head_geo(code, pad):
    head = load(code, "head"); W, H = head.size
    big = Image.new("RGBA", (W + 2 * pad, H + pad), (0, 0, 0, 0)); big.alpha_composite(head, (pad, pad))
    ev = LAYOUT[code]["eyes"]
    boxes = sorted([(e[0] * W + pad, (1 - e[3]) * H + pad, e[2] * W + pad, (1 - e[1]) * H + pad) for e in ev], key=lambda b: b[0])
    al = np.array(big)[:, :, 3] > 128
    cols = np.nonzero(al.any(0))[0]; rows = np.nonzero(al.any(1))[0]
    topline = np.full(big.width, np.nan)
    for x in cols: topline[x] = np.nonzero(al[:, x])[0].min()
    topline = ndimage.gaussian_filter1d(np.nan_to_num(topline, nan=rows.max()), 4 * SC)
    return big, boxes, (cols.min(), rows.min(), cols.max(), rows.max()), topline, al

def acc_finish(layer, shadow=True):
    a = np.array(layer).astype(float); al = a[:, :, 3] > 100
    out = np.zeros_like(a)
    if shadow:  # a soft paper shadow under the piece
        sh = ndimage.shift(al.astype(float), (4 * SC, 3 * SC), order=0)
        sh = ndimage.gaussian_filter(sh, 1.5 * SC) * 0.35
        out[:, :, 3] = sh * 255
    ring = ndimage.binary_dilation(ndimage.binary_opening(al, iterations=SC), iterations=2 * SC) & ~al
    out[ring] = list(RIM) + [235]
    o = Image.fromarray(np.clip(out, 0, 255).astype(np.uint8)); o.alpha_composite(finish_acc(layer))
    return o

def finish_acc(layer):
    a = np.array(layer).astype(float); H, W = a.shape[:2]
    fib = ndimage.zoom(R.standard_normal((H // 8 + 1, W // 2 + 1)), (8, 2), order=1)[:H, :W]
    a[:, :, :3] *= (1 - 0.04 * fib)[..., None]
    L = a[:, :, :3].mean(2) / 255; cell = 4 * SC
    yy, xx = np.mgrid[:H, :W]; cx = (xx % cell) - cell / 2; cy = (yy % cell) - cell / 2
    dots = (np.sqrt(cx * cx + cy * cy) / (cell / 2) < np.clip((0.4 - L) / 0.3, 0, 1)) & (a[:, :, 3] > 100)
    a[:, :, :3] *= (1 - dots * 0.2)[..., None]
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))

def shaded_fill(size, mask, base, lo=0.72, hi=1.12, axis_x=True, light=0.65):
    """Fills a mask with a colour lit from the near side, plus a small pixel dither in the shade."""
    H, W = mask.shape
    yy, xx = np.mgrid[:H, :W]
    ys, xs = np.nonzero(mask)
    if not len(xs): return np.zeros((H, W, 4))
    u = (xx - xs.min()) / max(1, xs.max() - xs.min())
    v = (yy - ys.min()) / max(1, ys.max() - ys.min())
    lightv = lo + (hi - lo) * np.clip(u * light + (1 - v) * (1 - light), 0, 1)
    th = BAYER[(yy // (3 * SC)) % 4, (xx // (3 * SC)) % 4]
    lv = (lightv - lo) / (hi - lo) * 3
    step = (np.floor(lv) + ((lv - np.floor(lv)) > th)) / 3 * (hi - lo) + lo
    lightv = np.where(lightv < (lo + hi) / 2, step, lightv)
    out = np.zeros((H, W, 4)); out[..., :3] = np.clip(np.array(base) * lightv[..., None], 0, 255); out[..., 3] = mask * 255
    return out

def draw_mask(size, fn):
    m = Image.new("L", size, 0); fn(ImageDraw.Draw(m)); return np.array(m) > 127

def acc_layer(code, kind, pad):
    head, (far, near), hb, topline, hal = head_geo(code, pad)
    W, H = head.size
    L = Image.new("RGBA", head.size, (0, 0, 0, 0)); d = ImageDraw.Draw(L)
    fcx, fcy = (far[0] + far[2]) / 2, (far[1] + far[3]) / 2
    ncx, ncy = (near[0] + near[2]) / 2, (near[1] + near[3]) / 2
    ew = max(far[2] - far[0], near[2] - near[0])
    ear_x = hb[2] - (hb[2] - hb[0]) * 0.08
    hw = hb[2] - hb[0]; hh = hb[3] - hb[1]
    inkc = (30, 18, 14, 255)

    def put(arr):
        L.alpha_composite(Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)))

    if kind.startswith("glasses") or kind.startswith("shades"):
        rn = ew * 0.82; rf = rn * 0.74                   # far lens narrower: the face is turned
        lenses = [(fcx - 1 * SC, fcy + 1 * SC, rf, rn * 0.78), (ncx + 1 * SC, ncy, rn, rn * 0.8)]
        for cx, cy, rx, ry in lenses:
            if kind == "shades_heart":
                pts = [(cx + rx * (16 * math.sin(t) ** 3) / 16, cy - ry * (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) / 15) for t in np.linspace(0, 2 * math.pi, 48)]
                mk = draw_mask(head.size, lambda dd: dd.polygon(pts, fill=255))
                put(shaded_fill(head.size, mk, (226, 64, 112)) * np.array([1, 1, 1, 0.9]))
                d.line(pts + pts[:1], fill=inkc, width=3 * SC)
            elif kind == "shades":
                box = (cx - rx, cy - ry * 0.72, cx + rx, cy + ry * 0.82)
                mk = draw_mask(head.size, lambda dd: dd.rounded_rectangle(box, 7 * SC, fill=255))
                put(shaded_fill(head.size, mk, (40, 38, 46), 0.6, 1.3) * np.array([1, 1, 1, 0.94]))
                d.rounded_rectangle(box, 7 * SC, outline=inkc, width=3 * SC)
            elif kind == "glasses_half":
                d.arc((cx - rx, cy - ry * 1.05, cx + rx, cy + ry), 0, 180, fill=(70, 60, 60, 255), width=int(1.4 * SC))
                d.line([(cx - rx, cy - ry * 0.15), (cx + rx, cy - ry * 0.28)], fill=inkc, width=6 * SC)
                d.line([(cx - rx * 0.8, cy - ry * 0.3), (cx + rx * 0.6, cy - ry * 0.4)], fill=(120, 90, 70, 255), width=2 * SC)
            else:
                d.ellipse((cx - rx, cy - ry, cx + rx, cy + ry), outline=inkc, width=int(3.4 * SC))
                d.ellipse((cx - rx + 2 * SC, cy - ry + 2 * SC, cx + rx - 2 * SC, cy + ry - 2 * SC), outline=(170, 130, 70, 255), width=SC)
            # glass shine: one diagonal stroke
            d.line([(cx - rx * 0.5, cy - ry * 0.1), (cx - rx * 0.05, cy - ry * 0.55)], fill=(255, 255, 255, 170), width=int(2.4 * SC))
        # bridge (arched) and the near temple running back to the ear
        bx0 = fcx + rf - 1 * SC; bx1 = ncx - rn + 1 * SC; by = (fcy + ncy) / 2 - ew * 0.25
        d.line([(bx0, fcy - ew * 0.15), ((bx0 + bx1) / 2, by), (bx1, ncy - ew * 0.15)], fill=inkc, width=int(3.2 * SC), joint="curve")
        d.line([(ncx + rn, ncy - ew * 0.2), (ncx + rn + (ear_x - ncx - rn) * 0.6, ncy - ew * 0.3), (ear_x, ncy - ew * 0.12)], fill=inkc, width=int(3.2 * SC), joint="curve")

    elif kind == "bandage_cheek":
        # After Andre's PSD sample: a plaster on the near cheek, between the nose and the ear, below the eye.
        # One long strip on a slant with a shorter one across it; the pad and its blood spot where they cross.
        # Squashed a little sideways (the cheek turns away), clipped to the head so it never sticks out.
        cx, cy = ncx + (ear_x - ncx) * 0.34, ncy + ew * 1.15
        squash = 0.86
        layer = Image.new("RGBA", head.size, (0, 0, 0, 0)); dl = ImageDraw.Draw(layer)
        def strip(ang, ln, wd):
            r = math.radians(ang); dx, dy = math.cos(r) * ln * squash, math.sin(r) * ln
            nx_, ny_ = -math.sin(r) * wd * squash, math.cos(r) * wd
            return [(cx - dx - nx_, cy - dy - ny_), (cx + dx - nx_, cy + dy - ny_), (cx + dx + nx_, cy + dy + ny_), (cx - dx + nx_, cy - dy + ny_)], (dx, dy)
        for ang, ln, wd in ((-52, ew * 0.78, ew * 0.2), (38, ew * 0.5, ew * 0.18)):
            poly, (dx, dy) = strip(ang, ln, wd)
            mk = draw_mask(head.size, lambda dd: dd.rounded_rectangle if False else dd.polygon(poly, fill=255)) & hal
            arr = shaded_fill(head.size, mk, (222, 200, 196), 0.86, 1.06)
            arr[..., 3] *= 0.94                                  # a touch see-through, like the sample
            layer.alpha_composite(Image.fromarray(arr.astype(np.uint8)))
            dl.line(poly + poly[:1], fill=inkc, width=int(2.0 * SC), joint="curve")
            for k in (0.18, 0.3, 0.7, 0.82):                     # breathing holes on the tabs
                px_, py_ = cx - dx + 2 * dx * k, cy - dy + 2 * dy * k
                dl.ellipse((px_ - 1.1 * SC, py_ - 1.1 * SC, px_ + 1.1 * SC, py_ + 1.1 * SC), fill=(184, 160, 156, 255))
        pad, _ = strip(-52, ew * 0.24, ew * 0.2)
        dl.polygon(pad, fill=(238, 214, 214, 255)); dl.line(pad + pad[:1], fill=inkc, width=int(1.6 * SC))
        stain = Image.new("RGBA", head.size, (0, 0, 0, 0))
        ImageDraw.Draw(stain).ellipse((cx - ew * 0.13, cy - ew * 0.12, cx + ew * 0.11, cy + ew * 0.13), fill=(196, 64, 70, 170))
        layer.alpha_composite(stain.filter(ImageFilter.GaussianBlur(1.6 * SC)))
        arr = np.array(layer); arr[..., 3] = (arr[..., 3] * hal).astype(np.uint8)   # clipped to the head
        L.alpha_composite(Image.fromarray(arr))

    elif kind == "bandage_head":
        y = min(fcy, ncy) - ew * 1.75
        x0, x1 = hb[0] + hw * 0.02, hb[2] - hw * 0.02
        def wrap(off, sag):
            return [(x0 + (x1 - x0) * t, y + off - sag * math.sin(t * math.pi) + (t - 0.5) * -10 * SC) for t in np.linspace(0, 1, 30)]
        for k, (off, hgt) in enumerate(((0, ew * 0.55), (ew * 0.32, ew * 0.5))):
            top_, bot_ = wrap(off, 8 * SC), wrap(off + hgt, 10 * SC)
            poly = top_ + bot_[::-1]
            mk = draw_mask(head.size, lambda dd: dd.polygon(poly, fill=255)) & hal
            put(shaded_fill(head.size, mk, (242, 236, 224), 0.8, 1.06))
            d.line(top_, fill=inkc, width=int(2.4 * SC)); d.line(bot_, fill=inkc, width=int(2.4 * SC))
            for t in np.linspace(0.08, 0.92, 9):  # gauze weave lines
                i = int(t * 29); d.line([top_[i], (bot_[i][0] + 6 * SC, bot_[i][1])], fill=(206, 196, 178, 255), width=SC)
        tail = [(x1 - 4 * SC, y + ew * 0.3), (x1 + 22 * SC, y + ew * 0.55), (x1 + 16 * SC, y + ew * 0.95), (x1 - 6 * SC, y + ew * 0.7)]
        d.polygon(tail, fill=(236, 228, 214, 255)); d.line(tail + tail[:1], fill=inkc, width=int(2.2 * SC))
        st = Image.new("RGBA", head.size, (0, 0, 0, 0)); ImageDraw.Draw(st).ellipse((ncx, y + ew * 0.15, ncx + ew * 0.55, y + ew * 0.6), fill=(190, 60, 60, 140))
        L.alpha_composite(st.filter(ImageFilter.GaussianBlur(2 * SC)))

    elif kind in ("cap", "beanie", "headband", "cat_ears"):
        xs = np.arange(W)
        span = (xs >= hb[0] + hw * 0.0) & (xs <= hb[2] - hw * 0.02)
        x0, x1 = xs[span].min(), xs[span].max()
        crown_top = topline - (8 if kind != "headband" else 0) * SC
        if kind in ("cap", "beanie"):
            depth = hh * (0.3 if kind == "cap" else 0.36)
            base_y = hb[1] + depth
            def bline(t): return base_y + 10 * SC * math.sin(t * math.pi) - (t - 0.5) * 14 * SC   # the band sags toward us, rises to the far side
            band_pts = [(x0 + (x1 - x0) * t, bline(t)) for t in np.linspace(0, 1, 40)]
            top_pts = [(x, min(crown_top[int(x)] - (6 if kind == "beanie" else 2) * SC, by - 6 * SC)) for x, by in band_pts]
            # round the crown off so it isn't a copy of the hair
            ty = np.array([p[1] for p in top_pts]); tmin = ty.min()
            dome = [(x, tmin + (by - tmin) * (1 - math.sin(t * math.pi)) ** 1.6 * 0.95) for (x, by), t in zip(band_pts, np.linspace(0, 1, 40))]
            crown = [(x, min(a_, b_)) for (x, a_), (_, b_) in zip(dome, top_pts)]
            poly = crown + band_pts[::-1]
            colr = (176, 46, 52) if kind == "cap" else (58, 96, 112)
            mk = draw_mask(head.size, lambda dd: dd.polygon(poly, fill=255))
            put(shaded_fill(head.size, mk, colr, 0.7, 1.12))
            if kind == "cap":
                for t in (0.3, 0.62):  # panel seams from the button down to the band
                    sx = x0 + (x1 - x0) * t; d.line([((x0 + x1) / 2 + 6 * SC, tmin + 4 * SC), (sx, tmin + depth * 0.35), (sx + (t - 0.5) * 20 * SC, bline(t))], fill=(110, 28, 34, 255), width=int(1.8 * SC), joint="curve")
                d.ellipse(((x0 + x1) / 2, tmin - 2 * SC, (x0 + x1) / 2 + 12 * SC, tmin + 6 * SC), fill=(140, 34, 40, 255), outline=inkc, width=SC)
                # brim: a flattened oval toward the way she faces (left), underside in shadow
                bx, by = x0 + (x1 - x0) * 0.22, bline(0.22) + 2 * SC
                brim = [(bx + math.cos(t) * hw * 0.4 - hw * 0.12, by + math.sin(t) * hh * 0.07) for t in np.linspace(math.pi * 0.05, math.pi * 1.05, 30)]
                brim = [(bx + hw * 0.18, by - 4 * SC)] + brim
                mk2 = draw_mask(head.size, lambda dd: dd.polygon(brim, fill=255))
                put(shaded_fill(head.size, mk2, (150, 36, 42), 0.62, 1.0))
                d.line(brim + brim[:1], fill=inkc, width=int(3 * SC), joint="curve")
                f = ImageFont.truetype(ANTON, int(hh * 0.11)); d.text(((x0 + x1) / 2 - hw * 0.04, tmin + depth * 0.32), "S", font=f, fill=(244, 214, 90, 255))
            else:
                cuff_top = [(x, y - hh * 0.09) for x, y in band_pts]
                cuff = cuff_top + band_pts[::-1]
                mk2 = draw_mask(head.size, lambda dd: dd.polygon(cuff, fill=255))
                put(shaded_fill(head.size, mk2, (46, 80, 94), 0.68, 1.08))
                for k in range(2, 38, 3):  # ribs that follow the curve
                    (xa, ya), (xb, yb) = cuff_top[k], band_pts[k]
                    d.line([(xa, ya + 2 * SC), (xb, yb - 2 * SC)], fill=(28, 52, 64, 255), width=int(1.6 * SC))
                d.line(cuff_top, fill=inkc, width=int(2.4 * SC))
                px_, py_ = (x0 + x1) / 2 + 8 * SC, tmin - 6 * SC; pr = 15 * SC
                pom = [(px_ + (pr + R.uniform(-3, 3) * SC) * math.cos(t), py_ + (pr + R.uniform(-3, 3) * SC) * math.sin(t)) for t in np.linspace(0, 2 * math.pi, 36)]
                mk3 = draw_mask(head.size, lambda dd: dd.polygon(pom, fill=255))
                put(shaded_fill(head.size, mk3, (206, 86, 64), 0.72, 1.12))
                d.line(pom + pom[:1], fill=inkc, width=int(2 * SC))
            d.line(crown + crown[:1], fill=inkc, width=int(3.2 * SC), joint="curve")
            d.line(band_pts, fill=inkc, width=int(3.2 * SC))
        else:
            # A plain semicircle (Andre, Nov 30), sized to each head: it spans the head from side to side, its ends
            # come down to the top of the forehead, and its top sits just inside the crown (under any dip in the hair,
            # like C6's heart-shaped top, so it always lies on the hair instead of floating).
            xa, xb = x0 + hw * 0.05, x1 - hw * 0.07
            cxh, rx = (xa + xb) / 2, (xb - xa) / 2
            base = min(fcy, ncy) - ew * 1.15
            mid = crown_top[int(cxh - rx * 0.45):int(cxh + rx * 0.45)]
            apex = float(mid.max()) + hh * 0.04
            ry = max(hh * 0.12, base - apex)
            th = 8 * SC
            pts = [(cxh + rx * math.cos(a_), base - ry * math.sin(a_)) for a_ in np.linspace(math.pi, 0, 48)]
            upper = [(cxh + (rx + th * 0.6) * math.cos(a_), base - (ry + th) * math.sin(a_)) for a_ in np.linspace(math.pi, 0, 48)]
            colr = (200, 60, 72) if kind == "headband" else (36, 30, 36)
            mk = draw_mask(head.size, lambda dd: dd.polygon(upper + pts[::-1], fill=255))
            put(shaded_fill(head.size, mk, colr, 0.75, 1.12))
            d.line(upper, fill=inkc, width=int(2.2 * SC)); d.line(pts, fill=inkc, width=int(2.2 * SC))
            if kind == "cat_ears":
                for t, s in ((0.3, 0.78), (0.66, 1.0)):   # the far ear smaller
                    i = int(t * (len(upper) - 1)); ex, ey = upper[i]
                    ear = [(ex - 17 * SC * s, ey + 2 * SC), (ex - 3 * SC * s, ey - 34 * SC * s), (ex + 15 * SC * s, ey)]
                    inner = [(ex - 9 * SC * s, ey - 2 * SC), (ex - 3 * SC * s, ey - 22 * SC * s), (ex + 7 * SC * s, ey - 2 * SC)]
                    mk = draw_mask(head.size, lambda dd: dd.polygon(ear, fill=255)); put(shaded_fill(head.size, mk, (40, 34, 40), 0.75, 1.15))
                    d.polygon(inner, fill=(232, 150, 164, 255)); d.line(ear + ear[:1], fill=inkc, width=int(2.4 * SC))

    elif kind == "earring_drop":
        ex, ey = ear_x - hw * 0.03, ncy + ew * 1.25
        d.arc((ex - 5 * SC, ey - 6 * SC, ex + 5 * SC, ey + 6 * SC), 200, 90, fill=(200, 160, 74, 255), width=int(1.6 * SC))
        d.ellipse((ex - 7 * SC, ey + 8 * SC, ex + 7 * SC, ey + 26 * SC), outline=(200, 160, 74, 255), width=int(2.4 * SC))
        d.ellipse((ex - 2 * SC, ey + 12 * SC, ex + 1 * SC, ey + 16 * SC), fill=(255, 240, 190, 255))
        gem = [(ex - 5 * SC, ey + 26 * SC), (ex + 5 * SC, ey + 26 * SC), (ex, ey + 38 * SC)]
        d.polygon(gem, fill=(176, 36, 52, 255), outline=inkc)
    return L

def torso_acc(code, kind, torso, layer_only=False):
    """Neck pieces on the torso sprite, following the collar's curve. The neck is found on the bare sprite,
    because a turtleneck or hood covers it."""
    bare = load(code, "torso"); m = masks(np.array(bare)); b = Body(m)
    (nx, ny), nw = neck_of(m, b)
    if kind == "choker" and not masks(np.array(torso))["skin"][int(ny) - 30 * SC:int(ny) - 10 * SC].any():
        ny -= 6 * SC   # neck covered (turtleneck): sit the choker on top of the roll
    L = Image.new("RGBA", torso.size, (0, 0, 0, 0)); d = ImageDraw.Draw(L)
    inkc = (30, 18, 14, 255)
    if kind == "necklace_cross":
        pts = [(nx - nw * 0.7 + t * nw * 1.5, ny + 4 * SC + math.sin(t * math.pi) * 44 * SC - (t - 0.5) * 8 * SC) for t in np.linspace(0, 1, 30)]
        for k, (x, y) in enumerate(pts):
            if k % 2 == 0: d.ellipse((x - 2.2 * SC, y - 2.2 * SC, x + 2.2 * SC, y + 2.2 * SC), fill=(214, 182, 96, 255), outline=(120, 90, 40, 255))
        cx, cy = pts[15][0], pts[15][1] + 6 * SC
        cross = [(cx - 3 * SC, cy), (cx + 3 * SC, cy), (cx + 3 * SC, cy + 8 * SC), (cx + 10 * SC, cy + 8 * SC), (cx + 10 * SC, cy + 14 * SC), (cx + 3 * SC, cy + 14 * SC),
                 (cx + 3 * SC, cy + 30 * SC), (cx - 3 * SC, cy + 30 * SC), (cx - 3 * SC, cy + 14 * SC), (cx - 10 * SC, cy + 14 * SC), (cx - 10 * SC, cy + 8 * SC), (cx - 3 * SC, cy + 8 * SC)]
        mk = draw_mask(torso.size, lambda dd: dd.polygon(cross, fill=255)); L.alpha_composite(Image.fromarray(shaded_fill(torso.size, mk, (222, 186, 96), 0.75, 1.2).astype(np.uint8)))
        d.line(cross + cross[:1], fill=inkc, width=int(1.8 * SC))
    elif kind == "choker":
        top_ = [(nx - nw * 0.62 + t * nw * 1.34, ny - 14 * SC + math.sin(t * math.pi) * 8 * SC - (t - 0.5) * 6 * SC) for t in np.linspace(0, 1, 24)]
        bot_ = [(x, y + 10 * SC) for x, y in top_]
        mk = draw_mask(torso.size, lambda dd: dd.polygon(top_ + bot_[::-1], fill=255)); L.alpha_composite(Image.fromarray(shaded_fill(torso.size, mk, (34, 30, 34), 0.75, 1.3).astype(np.uint8)))
        d.line(top_, fill=inkc, width=int(1.6 * SC)); d.line(bot_, fill=inkc, width=int(1.6 * SC))
        gx, gy = top_[12][0], top_[12][1] + 5 * SC
        d.ellipse((gx - 6 * SC, gy - 6 * SC, gx + 6 * SC, gy + 6 * SC), fill=(200, 50, 70, 255), outline=inkc, width=SC)
        d.ellipse((gx - 3 * SC, gy - 4 * SC, gx, gy - 1 * SC), fill=(255, 210, 210, 255))
    elif kind == "scarf":
        top_ = [(nx - nw * 0.85 + t * nw * 1.9, ny - 26 * SC + math.sin(t * math.pi) * 10 * SC) for t in np.linspace(0, 1, 24)]
        bot_ = [(x, y + 26 * SC + math.sin(t * math.pi) * 8 * SC) for (x, y), t in zip(top_, np.linspace(0, 1, 24))]
        tri = [(nx + nw * 0.05, ny + 6 * SC), (nx + nw * 0.7, ny + 4 * SC), (nx + nw * 0.3, ny + 70 * SC)]
        for poly in (top_ + bot_[::-1], tri):
            mk = draw_mask(torso.size, lambda dd: dd.polygon(poly, fill=255))
            arr = shaded_fill(torso.size, mk, (200, 88, 58), 0.72, 1.12)
            yy, xx = np.mgrid[:torso.height, :torso.width]
            dots = (((xx // (8 * SC) + yy // (8 * SC)) % 2 == 0) & ((xx % (8 * SC)) < 2 * SC) & ((yy % (8 * SC)) < 2 * SC) & mk)
            arr[dots, :3] = (246, 232, 214)
            L.alpha_composite(Image.fromarray(arr.astype(np.uint8)))
            d.line(poly + poly[:1], fill=inkc, width=int(2.4 * SC), joint="curve")
        d.ellipse((nx + nw * 0.1, ny - 2 * SC, nx + nw * 0.42, ny + 16 * SC), fill=(180, 74, 48, 255), outline=inkc, width=SC * 2)   # the knot
    if layer_only: return acc_finish(L)
    out = torso.copy(); out.alpha_composite(acc_finish(L)); return out

ACCESSORIES = [
    ("bandage_cheek", "Cheek Bandage", "FREE", 0), ("bandage_head", "Head Bandage", "NORMAL", 8),
    ("glasses_round", "Round Glasses", "NORMAL", 12), ("glasses_half", "Half-frame Glasses", "NORMAL", 12),
    ("shades", "Shades", "NORMAL", 15), ("shades_heart", "Heart Shades", "RARE", 30),
    ("cap", "Silong Cap", "NORMAL", 15), ("beanie", "Beanie", "NORMAL", 12),
    ("headband", "Headband", "FREE", 0), ("cat_ears", "Cat-ear Headband", "HOLIDAY", 40),
    ("earring_drop", "Drop Earrings", "NORMAL", 10), ("necklace_cross", "Cross Necklace", "NORMAL", 10),
    ("choker", "Choker", "NORMAL", 10), ("scarf", "Bandana Scarf", "RARE", 25),
]
NECK = {"necklace_cross", "choker", "scarf"}

# ---------------------------------------------------------------- assemble
def dressed(code, outfit=None, accs=()):
    Lay = LAYOUT[code]; HPX = 640 * SC; FW = Lay["aspect"] * HPX
    parts = {n: load(code, n) for n in ("torso", "arm", "head")}
    if os.path.exists(f"{P}{code}_hairback.png"): parts["hairback"] = load(code, "hairback")
    if outfit: parts["torso"], parts["arm"] = outfit(code)
    for a in accs:
        if a in NECK: parts["torso"] = torso_acc(code, a, parts["torso"])
    HP = 70 * SC
    heads = [a for a in accs if a not in NECK]
    off = (0, 0)
    if heads:
        big, *_ = head_geo(code, HP)
        for a in heads: big.alpha_composite(acc_finish(acc_layer(code, a, HP)))
        parts["head"] = big; off = (HP, HP)
    cv = Image.new("RGBA", (round(FW) + 80 * SC, HPX + 120 * SC), (0, 0, 0, 0))
    for nme in ["hairback", "torso", "arm", "head"]:
        if nme not in parts: continue
        r = Lay["parts"][nme]; ox, oy = off if nme == "head" else (0, 0)
        cv.alpha_composite(parts[nme], (40 * SC + round(r[0] * FW) - ox, 100 * SC + round((1 - r[3]) * HPX) - oy))
    return cv.crop(cv.getbbox())

LOOKS = [
    ("look_c1_jacket", "c1", "jacket_01", ["bandage_cheek"]),
    ("look_c2_field", "c2", "field", ["cap", "glasses_round"]),
    ("look_c3_hoodie", "c3", "hoodie", ["bandage_head"]),
    ("look_c4_turtle", "c4", "turtleneck", ["glasses_half", "earring_drop", "choker"]),
    ("look_c5_polo", "c5", "polo", ["beanie"]),
    ("look_c6_blouse", "c6", "sampaguita", ["cat_ears"]),
]

if __name__ == "__main__":
    which = sys.argv[1:]
    fns = {o[0]: o[4] for o in OUTFITS}
    if not which or "looks" in which:
        for name, code, outfit, accs in LOOKS:
            dressed(code, fns[outfit], accs).save(OUT + name + ".png")
    if not which or "outfits" in which:
        for oid, *_, fn in OUTFITS:
            for code in ("c2", "c5"):
                dressed(code, fn).save(OUT + f"outfit_{oid}_{code}.png")
    if not which or "acc" in which:
        for aid, *_ in ACCESSORIES:
            im = dressed("c1" if aid not in ("cap", "beanie") else "c3", None, [aid]); w, h = im.size
            im.crop((0, 0, w, int(h * 0.62))).save(OUT + f"acc_{aid}.png")
    j = json.load(open(OUT + "items.json")); j["outfits"] = [o[:4] for o in OUTFITS]; j["accessories"] = ACCESSORIES
    json.dump(j, open(OUT + "items.json", "w"), indent=1)
    print("dress2 ok")
