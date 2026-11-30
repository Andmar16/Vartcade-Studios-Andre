"""The bunker the winners end up in (Andre, Nov 30: the v1 R-A "Concrete bunker", redone in the v3 paper style).
Curved concrete vault with ribbed panels and bolts, pipes along the ceiling, a hanging lamp, steel shelves full of
supplies (same props as the table room), a bunk bed, a WARNING / STAY INSIDE poster, the round vault door (shut),
sandbags and water drums on a concrete floor. Empty in the middle: the winners stand there (feet at y = 818).
Writes Resources/RoomV3/bunker_inside.jpg (1920 x 1080) and a preview copy."""
import math, sys
from scipy import ndimage
import numpy as np
from PIL import Image
from style import *
from style import P as C
import room as RM

OUT_UNITY = "/home/claude/vartcade-studios-andre/Assets/_Project/Resources/RoomV3/bunker_inside.jpg"
OUT_PREV = "/home/claude/envd/project/v3/win/bunker_inside.jpg"
FLOOR = 760   # where the back wall meets the floor
ARCH = lambda x: 60 + 230 * ((x - 960) / 960) ** 2   # the vault's springing line (y of the ceiling at x)

def vault():
    rnd(31)
    b = f'<rect width="{W}" height="{H}" fill="#2a2a27"/>'
    # back wall: concrete panels between ribs, slightly curved at the top
    b += f'<path d="M0 {ARCH(0)} ' + " ".join(f"L{x} {ARCH(x):.0f}" for x in range(0, W + 1, 40)) + f' L{W} {FLOOR} L0 {FLOOR}Z" fill="#7d7b6e"/>'
    for x in range(0, W + 1, 240):
        top = ARCH(x)
        b += shape([(x - 14, top), (x + 14, top), (x + 16, FLOOR), (x - 16, FLOOR)], C["concrete_dk"], 2.2, 1.2)  # rib
        for yy in range(int(top) + 40, FLOOR - 20, 92):
            b += f'<circle cx="{x}" cy="{yy}" r="4.5" fill="#3a3934"/>' + ink(rough(ellipse_pts(x, yy, 5, 5, 8)), 0.9, 0.3)
    for yy in (300, 520):   # panel joints
        b += line([(0, yy + 4), (W, yy)], 1.2, 2.0, op=0.45)
    # the ceiling vault, darker, with the arch edge
    b += f'<path d="M0 0 L{W} 0 L{W} {ARCH(W)} ' + " ".join(f"L{x} {ARCH(x):.0f}" for x in range(W, -1, -40)) + 'Z" fill="#3b3b36"/>'
    b += ink(" ".join(("M" if i == 0 else "L") + f"{x} {ARCH(x):.1f}" for i, x in enumerate(range(0, W + 1, 30))), 3.0)
    b += line([(x, ARCH(x) + 14) for x in range(0, W + 1, 120)], 1.4, 1.5, op=0.5)
    for k in range(1, 4):   # the vault's curve, picked out by faint form-work lines
        b += line([(x, ARCH(x) * (1 - k * 0.24)) for x in range(0, W + 1, 80)], 1.1, 1.0, op=0.35)
    # cracks and water stains
    for cx, cy in ((700, 380), (1290, 610), (220, 640)):
        pts = [(cx, cy)]
        for _ in range(5): pts.append((pts[-1][0] + R.uniform(-30, 30), pts[-1][1] + R.uniform(10, 32)))
        b += line(pts, 1.3, 1.0, op=0.7)
    return b

def pipes():
    b = shape([(0, 128), (W, 116), (W, 140), (0, 152)], "#6a706e", 2.4, 1.0)          # main pipe under the arch
    for x in (180, 560, 1360, 1760):
        b += box(x, 108, 24, 48, "#555b5a", 2.0, 1.0)
    b += shape([(1480, 136), (1504, 136), (1504, 380), (1480, 380)], "#6a706e", 2.2, 1.0)  # a down-pipe to the door
    b += blob(1492, 300, 22, 22, C["rust"], 2.2) + line([(1470, 300), (1514, 300)], 2.0) + line([(1492, 278), (1492, 322)], 2.0)
    b += shape([(360, 152), (380, 152), (380, 250), (360, 250)], "#6a706e", 2.0, 1.0)
    return b

def poster(x, y):
    b = shape([(x, y), (x + 200, y + 4), (x + 196, y + 250), (x - 2, y + 246)], "#e7b23c", 2.6, 1.4)
    b += text(x + 99, y + 52, "WARNING", 38, INK)
    b += blob(x + 99, y + 130, 52, 52, INK, 2.0)
    for k in range(3):
        a0 = math.radians(k * 120 - 90 + 30); a1 = math.radians(k * 120 - 90 + 90)
        p = [(x + 99, y + 130)] + [(x + 99 + 44 * math.cos(a0 + (a1 - a0) * t), y + 130 + 44 * math.sin(a0 + (a1 - a0) * t)) for t in np.linspace(0, 1, 8)]
        b += f'<path d="M{p[0][0]} {p[0][1]} ' + " ".join(f"L{px_:.1f} {py_:.1f}" for px_, py_ in p[1:]) + 'Z" fill="#e7b23c"/>'
    b += blob(x + 99, y + 130, 12, 12, "#e7b23c", 1.6)
    b += text(x + 99, y + 224, "STAY INSIDE", 24, INK)
    b += line([(x + 4, y + 6), (x + 40, y - 10)], 1.2, 0.5, op=0.6)   # a curled corner of tape
    return b

def vault_door(cx, cy, r):
    b = blob(cx, cy, r + 26, r + 26, "#4f504b", 2.8, 40)                    # the frame set in the wall
    b += blob(cx, cy, r, r, C["metal"], 3.0, 40)
    b += blob(cx, cy, r * 0.74, r * 0.74, "#6d7473", 2.4, 36)
    for k in range(8):
        a = k * math.pi / 4
        b += line([(cx + r * 0.2 * math.cos(a), cy + r * 0.2 * math.sin(a)), (cx + r * 0.68 * math.cos(a), cy + r * 0.68 * math.sin(a))], 7, 0.6, C["metal_dk"])
    b += blob(cx, cy, r * 0.2, r * 0.2, C["gold"], 2.4, 20)
    for k in range(16):                                                           # bolts round the rim
        a = k * math.pi / 8
        b += f'<circle cx="{cx + r * 0.88 * math.cos(a):.1f}" cy="{cy + r * 0.88 * math.sin(a):.1f}" r="7" fill="#43484a"/>'
    b += box(cx - r - 40, cy - 30, 30, 60, "#555b5a", 2.2, 0.8)               # the hinge
    b += text(cx, cy - r - 40, "HATCH  01", 24, "#d8cbb0", font="Bitter", weight="bold")
    return b

def shelves():
    b = ""
    x0, x1, top = 40, 420, 240
    for xx in (x0, x1 - 16):
        b += box(xx, top, 16, FLOOR + 40 - top, C["metal_dk"], 2.4, 1.0)
    for yy in (top + 40, top + 160, top + 280, top + 400):
        b += box(x0 - 6, yy, x1 - x0 + 12, 14, C["metal"], 2.4, 1.0)
        b += hatch(x0 + 16, yy + 14, x1 - x0 - 32, 24, 6, 60, 0.25, 1.0)
    for i, xx in enumerate((60, 118, 176, 234, 292, 350)):           # full of tuna
        b += RM.tuna(xx, top + 6 + (0 if i % 2 else 0))
    b += RM.tuna(89, top - 26) + RM.tuna(147, top - 26) + RM.tuna(205, top - 26)
    b += RM.galon(64, top + 54) + RM.galon(150, top + 54) + RM.aid(250, top + 92)
    b += RM.bigas(70, top + 194) + RM.bigas(170, top + 194) + RM.books(270, top + 214)
    for i, xx in enumerate((64, 140, 216, 292)):                       # water bottles
        b += shape([(xx, top + 330), (xx + 40, top + 330), (xx + 44, top + 398), (xx - 4, top + 398)], "#7fb4cf", 1.8, 0.8)
        b += box(xx + 12, top + 316, 16, 16, "#3a6a8a", 1.6, 0.4)
    return b

def bunk(x, y):
    b = box(x, y, 18, FLOOR + 50 - y, C["metal_dk"], 2.4, 1.0) + box(x + 330, y, 18, FLOOR + 50 - y, C["metal_dk"], 2.4, 1.0)
    for yy in (y + 110, y + 330):
        b += box(x - 4, yy, 356, 16, C["metal"], 2.2, 1.0)
        b += shape([(x + 10, yy - 34), (x + 340, yy - 38), (x + 342, yy + 2), (x + 8, yy + 4)], "#6b7a5c", 2.2, 1.6)        # army blanket
        b += shape([(x + 16, yy - 52), (x + 96, yy - 56), (x + 100, yy - 30), (x + 14, yy - 28)], "#e6dcc4", 2.0, 1.4)      # pillow
        b += line([(x + 120, yy - 30), (x + 330, yy - 34)], 1.2, 1.6, op=0.5)
    b += line([(x + 36, y + 120), (x + 36, y + 330)], 2.4, 0.6, C["metal_dk"])                                               # ladder
    for k in range(5):
        b += line([(x + 18, y + 150 + k * 40), (x + 36, y + 150 + k * 40)], 2.2, 0.4, C["metal_dk"])
    return b

def floor():
    b = f'<path d="M0 {FLOOR} L{W} {FLOOR} L{W} {H} L0 {H}Z" fill="#45433c"/>'
    for k in range(8):
        yy = FLOOR + 10 + k * k * 6
        b += line([(0, yy), (W, yy)], 1.0, 1.5, op=0.35)
    for xx in range(-800, 2800, 200):
        b += line([(960 + (xx - 960) * 0.3, FLOOR), (xx, H)], 1.0, 1.5, op=0.3)
    b += f'<path d="M0 {FLOOR} L{W} {FLOOR}" stroke="#1e1411" stroke-width="5"/>'
    b += box(900, 1000, 120, 40, "#2e2d29", 2.0, 0.8) + hatch(904, 1004, 112, 32, 8, 0, 0.5, 1.4)      # floor drain
    return b

def floor_props():
    b = ""
    for i, (x, y) in enumerate(((1410, 770), (1500, 776), (1455, 730), (1590, 770))):   # sandbags
        b += oshape([(x, y + 40), (x + 6, y + 10), (x + 50, y), (x + 100, y + 8), (x + 104, y + 40), (x + 60, y + 52)], "#b39a6a", 2.4, 1.4)
        b += line([(x + 30, y + 14), (x + 34, y + 44)], 1.0, 0.6, op=0.5)
    for x in (1720, 1810):                                                                # blue water drums
        b += shape([(x, 640), (x + 80, 640), (x + 84, 820), (x - 4, 820)], "#3b6fa0", 2.6, 1.2)
        b += f'<ellipse cx="{x+40}" cy="640" rx="40" ry="10" fill="#4f86b8"/>' + line([(x, 700), (x + 80, 700)], 1.6, 0.6) + line([(x - 2, 770), (x + 82, 770)], 1.6, 0.6)
    b += box(500, 780, 110, 60, C["teal_dk"], 2.4, 1.0) + blob(530, 810, 16, 16, "#2a1c14", 1.8)         # the radio, on the floor
    b += line([(590, 780), (626, 720)], 2.0, 0.5)
    return b

def lamp():
    x = 960
    b = line([(x, 0), (x, 214)], 2.0, 0.3)
    b += shape([(x - 66, 256), (x - 42, 218), (x + 42, 218), (x + 66, 256)], "#2c373c", 2.6, 1.0)
    b += blob(x, 260, 15, 13, "#ffd27a", 1.8)
    return b

def compose():
    wall = texture(render(vault() + pipes()), age=0.35, grime=0.45, stain=0.45, seed=61, grain_amt=0.04)
    fl = texture(render(floor()), age=0.3, grime=0.45, stain=0.0, seed=62)
    deco = render(poster(1180, 300) + vault_door(1640, 470, 190) + shelves() + bunk(470, 360))
    deco = RM.paper(rim(comic(texture(deco, age=0.2, grime=0.22, stain=0.12, seed=63, grain_amt=0.03, mottle_scale=120), seed=6)), 10, 13, 6, 0.5)
    props = RM.paper(rim(comic(texture(render(floor_props()), age=0.2, grime=0.25, stain=0.05, seed=64, grain_amt=0.03, mottle_scale=70), seed=7)), 10, 8, 5, 0.55)
    out = over(wall, fl); out = over(out, deco); out = over(out, props)
    out = over(out, render(dither(0, 130, W, 60, "#100a08", 3, "up", 0.5) + dither(0, FLOOR - 70, W, 70, "#0e0a08", 3, "down", 0.3)))
    out = over(out, render(lamp()))
    lift = glow(H, W, 960, 330, 760, (1.0, 0.82, 0.5), 0.42) + glow(H, W, 960, 760, 520, (1.0, 0.78, 0.45), 0.18)
    cone = render(f'<path d="M930 262 L990 262 L1500 {H} L420 {H}Z" fill="#ffe2a8" opacity=".10"/>')
    cone[:, :, 3] = ndimage.gaussian_filter(cone[:, :, 3], 30)
    out = over(out, cone)
    out[:, :, :3] = np.clip(out[:, :, :3] * (0.8 + lift * 1.2) + lift * 0.2, 0, 1)
    out = grade(out, tint=(1.04, 0.98, 0.9), sat=0.95, vignette=0.6, warm=0.3)
    out[:, :, 3] = 1
    return out

if __name__ == "__main__":
    img = compose()
    im = Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8), "RGBA").convert("RGB")
    im.save(OUT_UNITY, quality=88); im.save(OUT_PREV, quality=88)
    print("bunker ok")
