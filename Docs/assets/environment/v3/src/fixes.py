"""Head fixes (Andre, Dec 1): C4's sideburn and C1's side get their hair colour; C1's far eye gets its iris back;
C6's right ear is filled with skin and her eyes look forward instead of rolling up.
Works on face_out_bak/{cN}_head.png (the brow-less heads) and writes face_out/{cN}_head.png."""
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage
import sys
sys.path.insert(0, '/home/claude/rig')
import skin as SK

SRC, OUT = '/home/claude/rig/face_out_bak/', '/home/claude/rig/face_out/'

def load(k): return np.array(Image.open(f'{SRC}{k}_head.png').convert('RGBA')).astype(float)

def poly_mask(shape, pts):
    m = Image.new('L', (shape[1], shape[0]), 0); ImageDraw.Draw(m).polygon(pts, fill=255)
    return np.array(m) > 0

def copy_texture(a, mask, dx, dy, darken=1.0):
    """Fills `mask` with the pixels found (dx, dy) away, so the halftone and grain carry on; keeps ink and the rim."""
    ys, xs = np.nonzero(mask)
    sy, sx = np.clip(ys + dy, 0, a.shape[0] - 1), np.clip(xs + dx, 0, a.shape[1] - 1)
    a[ys, xs, :3] = a[sy, sx, :3] * darken
    a[ys, xs, 3] = 255

def light(a): return (a[..., :3].min(2) > 170) & (a[..., :3].max(2) - a[..., :3].min(2) < 45)   # cream rim / white
def ink(a): return a[..., :3].max(2) < 70

def iris(a, box, centre, r, col, look=(0, 0)):
    """Repaints the eye opening in `box`: white, a soft shadow under the upper lid, the iris and pupil where we say."""
    x0, y0, x1, y1 = box
    sub = np.zeros(a.shape[:2], bool); sub[y0:y1, x0:x1] = True
    white = light(a) & sub
    if not white.any(): return
    hull = ndimage.binary_fill_holes(ndimage.binary_closing(white, iterations=3)) & sub
    opening = hull & (a[..., :3].max(2) > 55) & (a[..., 3] > 200)
    H, W = a.shape[:2]
    yy, xx = np.mgrid[:H, :W]
    top = np.array([ys.min() if len(ys) else 0 for ys in [np.nonzero(opening[:, x])[0] for x in range(W)]])
    base = np.array([240, 234, 224], float)
    shade = np.clip((yy - top[None, :]) / 4.0, 0, 1)          # darker just under the lid
    col_white = base[None, None, :] * (0.82 + 0.18 * shade[..., None])
    a[opening, :3] = col_white[opening]
    cx, cy = centre
    d = np.hypot(xx - cx, yy - cy)
    ir = opening & (d < r)
    grad = np.clip(0.75 + 0.35 * (yy - (cy - r)) / (2 * r), 0.7, 1.1)
    a[ir, :3] = np.clip(np.array(col, float)[None, :] * grad[ir][:, None], 0, 255)
    rim = opening & (d < r) & (d > r - 1.3)
    a[rim, :3] = np.array(col, float) * 0.45
    pu = opening & (d < r * 0.45)
    a[pu, :3] = (24, 15, 11)
    hl = opening & (np.hypot(xx - (cx + r * 0.35), yy - (cy - r * 0.35)) < max(1.2, r * 0.22))
    a[hl, :3] = (255, 252, 244)

def save(a, k): Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(f'{OUT}{k}_head.png', optimize=True)

# ---- C4: the sideburn between the flick and the face takes the hair colour
a = load('c4')
gap = poly_mask(a.shape, [(36, 136), (54, 132), (56, 182), (46, 184), (36, 160)]) & light(a)
gap = ndimage.binary_dilation(gap, iterations=1) & (light(a) | (a[..., 3] < 250)) & poly_mask(a.shape, [(34, 134), (56, 130), (58, 184), (44, 186), (34, 160)])
copy_texture(a, gap, 0, -40)
# the sideburn by her right ear (our right): a cream and see-through sliver under the hair, now hair
burn = poly_mask(a.shape, [(189, 156), (209, 156), (206, 168), (196, 192), (189, 182)])
burn &= light(a) | (a[..., 3] < 250)
copy_texture(a, burn, 8, -62)
save(a, 'c4')

# ---- C1: the side under her fringe (left of the swept strand) is hair; the far eye gets its iris
a = load('c1')
# the cream sliver between the hair and the ear is a sideburn: hair colour
burn = poly_mask(a.shape, [(198, 156), (218, 156), (216, 192), (204, 194), (198, 176)]) & light(a)
burn = ndimage.binary_dilation(burn, iterations=1) & (light(a) | (a[..., 3] < 250)) & poly_mask(a.shape, [(196, 154), (220, 154), (218, 196), (202, 196), (196, 176)])
copy_texture(a, burn, 0, -36)
iris(a, (48, 156, 86, 174), (61, 166.3), 5.4, SK.IRIS['c1'])   # looks the way her face is turned, like her near eye
save(a, 'c1')

# ---- C6: the right ear filled with skin (a shade darker), and both eyes looking forward
a = load('c6')
solid = a[..., 3] > 128
box = np.zeros(solid.shape, bool); box[140:215, 196:242] = True
closed = ndimage.binary_fill_holes(ndimage.binary_closing(solid, iterations=4)) & box
ear = closed & ~solid
ear |= box & light(a) & ndimage.binary_dilation(ear, iterations=3) & ndimage.binary_erosion(closed, iterations=4)  # the cream lines inside it, not the outer rim
ear &= ndimage.binary_erosion(closed, iterations=2)  # never past the ear's own outline
# flat skin (her cheek's colour) with grain, a shade darker inside the ear; the swirl lines stay ink
cheek = a[200:215, 100:120, :3].reshape(-1, 3).mean(0)
rng = np.random.default_rng(6)
grain = ndimage.gaussian_filter(rng.standard_normal(a.shape[:2]), 0.8) * 5
ys, xs = np.nonzero(ear)
a[ys, xs, :3] = np.clip(cheek[None, :] * 0.9 + grain[ys, xs][:, None], 0, 255)
a[ys, xs, 3] = 255

iris(a, (54, 164, 100, 192), (76, 181), 6.8, SK.IRIS['c6'])
iris(a, (124, 164, 164, 194), (141, 182), 6.8, SK.IRIS['c6'])
save(a, 'c6')

for k in ('c2', 'c3', 'c5'):
    Image.open(f'{SRC}{k}_head.png').save(f'{OUT}{k}_head.png')
print('ok')
