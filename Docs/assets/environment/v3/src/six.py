"""Six-player table mockups: two ways to seat five opponents.
A = one long back row (wider table, smaller puppets).
B = three across the back (same as 3-4 players) + one at each end of the table, nearer the camera."""
import sys, subprocess
import numpy as np
from PIL import Image
sys.path.insert(0, "/home/claude/envgen/v3")
import room
from style import over, save, W, H

PROJ = "/home/claude/envd/project/"
OUT = PROJ + "v3/six/"

def seat(code, sx, feet, h, flip, turn, fade=0):
    im = Image.open(f"{room.CAST}{code}.png").convert("RGBA")
    k = h / im.height; im = im.resize((round(im.width * k), h), Image.LANCZOS)
    if flip: im = im.transpose(Image.FLIP_LEFT_RIGHT)
    a = room.cutout(im)
    if abs(turn) > 0.1: a = room.angle(a, -turn)
    if fade:  # lower body sinks into the shadow beside the table instead of ending in a hard cut
        a = a.copy(); n = a.shape[0]; ramp = np.clip((np.arange(n) - (n - fade)) / fade, 0, 1)[:, None]
        a[:, :, :3] *= (1 - 0.88 * ramp)[..., None] if a.ndim == 3 else 1
        a[:, :, 3] *= np.clip(1 - (np.arange(n)[:, None] - (n - fade * 0.3)) / (fade * 0.3), 0, 1)
    layer = np.zeros((H, W, 4), np.float32)
    dx = int(np.sign(sx - 960) * 26)
    return room.place(layer, a, sx - a.shape[1] // 2, feet - a.shape[0], (int(dx * 1.3), 20, 11, 0.7))

def scene(name, back, front=(), table=None):
    """back = seats behind the table; front = seats drawn over the table (the ends)."""
    if table: room.TL, room.TR = (table[0], room.EDGE), (table[1], room.EDGE)
    room.SEATS = ()
    base, L = room.compose(day=1, parts=True)
    lit = room.light_fn(1, 10, False, None, 0.0)
    out = over(base, L["spider"]); out = over(out, L["fan"])
    for s in back: out = over(out, lit(seat(*s)))
    out = over(out, L["table"]); out = over(out, L["lamp"])
    for s in front: out = over(out, lit(seat(*s)))
    out[:, :, 3] = 1
    save(out, OUT + f"{name}.png", (W, H)); Image.open(OUT + f"{name}.png").convert("RGB").save(OUT + f"{name}.jpg", quality=90)
    room.TL, room.TR = (420, room.EDGE), (1500, room.EDGE)

if __name__ == "__main__":
    import os; os.makedirs(OUT, exist_ok=True)
    F = room.EDGE + 70
    if "A" in sys.argv[1:]:
        # Long back row: 5 across a wider table, puppets 340 px
        xs = [330, 645, 960, 1275, 1590]
        codes = ["c2", "c1", "c5", "c4", "c6"]
        scene("six_A", [(c, x, F, 340, x < 960, max(-1.3, min(1.3, (x - 960) / 440))) for c, x in zip(codes, xs)], table=(250, 1670))
    if "B" in sys.argv[1:]:
        # Same back row as 3-4 players, plus an end seat each side, closer to camera
        back = [("c2", 290, 900, 430, True, -1.45), ("c1", 520, F, 400, True, -1.0), ("c5", 960, F, 400, False, 0),
                ("c4", 1400, F, 400, False, 1.0), ("c6", 1630, 900, 430, False, 1.45)]
        front = []  # everyone sits behind the table; the table's corners cover the end seats' laps
        scene("six_B", back, front)
    print("ok")
