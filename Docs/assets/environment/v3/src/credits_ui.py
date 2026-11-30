"""Credits UI and the open TINDAHAN (Andre, Dec 1): art made for its own size, so nothing is a stretched button.
  UI3/credits_board.png   1680 x 1000: a wooden frame with brass corners round a cork board, a wooden sign for the title
  UI3/scroll_track.png    a sunk wooden slot (9-sliced, vertical)
  UI3/scroll_handle.png   a brass knob with grip lines (9-sliced, vertical)
  UI3/pin.png             a red push-pin for the polaroids
  UI3/note_paper.png      a pinned paper sheet for the credits text (9-sliced)
  Credits/anonymous.jpg   an anonymous profile picture in the team cards' sepia, for whoever has no photo yet
  UI3/shop_open.png       the stall open for business: goods in six compartments and an open counter window in the
                          middle of the bottom row, where the DRESS UP button sits
"""
import math, os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from scipy import ndimage

RES = "/home/claude/vartcade-studios-andre/Assets/_Project/Resources/"
INK = (30, 18, 14, 255)
RIM = (238, 229, 208, 255)
rng = np.random.default_rng(11)


def noise(h, w, scale, seed):
    r = np.random.default_rng(seed)
    out = np.zeros((h, w))
    amp = 1.0
    for o in range(4):
        s = max(1, int(scale / (2 ** o)))
        small = r.standard_normal((h // s + 2, w // s + 2))
        out += amp * np.array(Image.fromarray(small.astype(np.float32)).resize((w, h), Image.BICUBIC))
        amp *= 0.5
    return out / 2.0


def grain(img, amt=8, seed=1):
    a = np.array(img).astype(float)
    n = np.random.default_rng(seed).standard_normal(a.shape[:2]) * amt
    a[..., :3] = np.clip(a[..., :3] + n[..., None], 0, 255)
    return Image.fromarray(a.astype(np.uint8))


def wood(w, h, base=(92, 58, 36), seed=3, vertical=False):
    yy, xx = np.mgrid[:h, :w]
    along = xx if not vertical else yy
    across = yy if not vertical else xx
    n = noise(h, w, 60, seed)
    rings = np.sin(across * 0.35 + n * 3.0 + np.sin(along * 0.01) * 2.0)
    shade = 0.82 + 0.12 * rings + 0.06 * noise(h, w, 8, seed + 1)
    a = np.zeros((h, w, 4))
    a[..., :3] = np.array(base)[None, None, :] * shade[..., None]
    a[..., 3] = 255
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))


def cork(w, h, seed=5):
    base = np.array([182, 134, 88], float)
    n1 = noise(h, w, 30, seed)
    a = np.zeros((h, w, 4))
    a[..., :3] = base * (0.9 + 0.08 * n1[..., None])
    speck = np.random.default_rng(seed).random((h, w))
    dark = speck > 0.965
    light = speck < 0.03
    a[dark, :3] *= 0.62
    a[light, :3] = np.minimum(255, a[light, :3] * 1.18)
    a[..., 3] = 255
    img = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.6))
    return img


def rivet(d, x, y, r=7):
    d.ellipse((x - r, y - r, x + r, y + r), fill=(176, 138, 64, 255), outline=INK, width=2)
    d.ellipse((x - r * 0.5, y - r * 0.6, x - r * 0.05, y - r * 0.15), fill=(240, 214, 150, 255))


def credits_board():
    W, H, F = 1680, 1000, 46
    out = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    # cork inside
    out.paste(cork(W - 2 * F, H - 2 * F), (F, F))
    # inner shadow on the cork
    sh = Image.new("L", (W, H), 0)
    ImageDraw.Draw(sh).rectangle((F, F, W - F, H - F), outline=255, width=28)
    sh = sh.filter(ImageFilter.GaussianBlur(14))
    shadow = Image.new("RGBA", (W, H), (40, 22, 10, 0))
    shadow.putalpha(sh.point(lambda v: int(v * 0.55)))
    mask = Image.new("L", (W, H), 0); ImageDraw.Draw(mask).rectangle((F, F, W - F, H - F), fill=255)
    out.paste(Image.alpha_composite(out, shadow), (0, 0), mask)
    # the frame: four planks, mitred
    top = wood(W, F, seed=7); left = wood(F, H, seed=8, vertical=True)
    frame = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    frame.paste(top, (0, 0)); frame.paste(top.transpose(Image.FLIP_TOP_BOTTOM), (0, H - F))
    frame.paste(left, (0, 0)); frame.paste(left.transpose(Image.FLIP_LEFT_RIGHT), (W - F, 0))
    fm = Image.new("L", (W, H), 0); ImageDraw.Draw(fm).rectangle((0, 0, W, H), fill=255); ImageDraw.Draw(fm).rectangle((F, F, W - F, H - F), fill=0)
    out.paste(frame, (0, 0), fm)
    d = ImageDraw.Draw(out)
    # bevel lines, mitres, ink edges
    d.rectangle((6, 6, W - 7, H - 7), outline=(140, 96, 60, 255), width=3)
    d.rectangle((F - 5, F - 5, W - F + 4, H - F + 4), outline=(52, 30, 18, 255), width=5)
    for (x0, y0, x1, y1) in ((0, 0, F, F), (W, 0, W - F, F), (0, H, F, H - F), (W, H, W - F, H - F)):
        d.line((x0, y0, x1, y1), fill=(52, 30, 18, 255), width=3)
    d.rectangle((0, 0, W - 1, H - 1), outline=INK, width=5)
    # brass corner plates
    for cx, cy, sx, sy in ((0, 0, 1, 1), (W, 0, -1, 1), (0, H, 1, -1), (W, H, -1, -1)):
        pts = [(cx, cy), (cx + sx * 110, cy), (cx + sx * 110, cy + sy * 26), (cx + sx * 26, cy + sy * 110), (cx, cy + sy * 110)]
        d.polygon(pts, fill=(168, 124, 52, 255), outline=INK)
        d.line([(cx + sx * 10, cy + sy * 10), (cx + sx * 96, cy + sy * 10)], fill=(232, 200, 120, 255), width=3)
        rivet(d, cx + sx * 22, cy + sy * 22); rivet(d, cx + sx * 84, cy + sy * 14, 6); rivet(d, cx + sx * 14, cy + sy * 84, 6)
    # the title sign: a wooden plank hung from two brass rings
    sw, shh = 960, 150
    sign = wood(sw, shh, base=(110, 70, 42), seed=12)
    sm = Image.new("L", (sw, shh), 0); ImageDraw.Draw(sm).rounded_rectangle((0, 0, sw - 1, shh - 1), 18, fill=255)
    sx0, sy0 = (W - sw) // 2, 20
    ss = Image.new("RGBA", (sw + 40, shh + 40), (0, 0, 0, 0)); ImageDraw.Draw(ss).rounded_rectangle((24, 28, sw + 16, shh + 22), 18, fill=(0, 0, 0, 120))
    out.alpha_composite(ss.filter(ImageFilter.GaussianBlur(8)), (sx0 - 20, sy0 - 20))
    out.paste(sign, (sx0, sy0), sm)
    d = ImageDraw.Draw(out)
    d.rounded_rectangle((sx0, sy0, sx0 + sw - 1, sy0 + shh - 1), 18, outline=INK, width=5)
    d.rounded_rectangle((sx0 + 10, sy0 + 10, sx0 + sw - 11, sy0 + shh - 11), 12, outline=(150, 104, 64, 255), width=2)
    for x in (sx0 + 40, sx0 + sw - 40):
        rivet(d, x, sy0 + shh // 2, 9)
    return grain(out, 5, 21)


def scroll_parts():
    # track: a sunk slot, 28 x 160, sliced with 14 px ends
    tw, th = 28, 160
    t = wood(tw, th, base=(60, 36, 22), seed=31, vertical=True)
    m = Image.new("L", (tw, th), 0); ImageDraw.Draw(m).rounded_rectangle((0, 0, tw - 1, th - 1), 13, fill=255)
    track = Image.new("RGBA", (tw, th), (0, 0, 0, 0)); track.paste(t, (0, 0), m)
    d = ImageDraw.Draw(track)
    d.rounded_rectangle((0, 0, tw - 1, th - 1), 13, outline=INK, width=3)
    d.line((7, 14, 7, th - 14), fill=(20, 12, 8, 255), width=3)          # the inside shadow
    # handle: a brass knob, 28 x 90, sliced with 18 px ends, three grip lines
    hw, hh = 28, 90
    handle = Image.new("RGBA", (hw, hh), (0, 0, 0, 0)); d = ImageDraw.Draw(handle)
    d.rounded_rectangle((0, 0, hw - 1, hh - 1), 13, fill=(180, 136, 58, 255), outline=INK, width=3)
    d.line((8, 10, 8, hh - 10), fill=(240, 210, 140, 255), width=3)
    for y in (hh // 2 - 10, hh // 2, hh // 2 + 10):
        d.line((7, y, hw - 8, y), fill=(96, 66, 26, 255), width=2)
    return grain(track, 4, 32), grain(handle, 4, 33)


def pin():
    s = 64
    img = Image.new("RGBA", (s, s), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    d.ellipse((18, 26, 54, 50), fill=(0, 0, 0, 90))                          # shadow on the cork
    img = img.filter(ImageFilter.GaussianBlur(3)); d = ImageDraw.Draw(img)
    d.ellipse((12, 10, 46, 44), fill=(190, 46, 40, 255), outline=INK, width=3)
    d.ellipse((19, 15, 33, 27), fill=(240, 130, 118, 255))
    return img


def note_paper():
    w, h = 256, 160
    a = np.zeros((h, w, 4))
    a[..., :3] = np.array([240, 230, 210]) * (0.96 + 0.04 * noise(h, w, 20, 41)[..., None])
    a[..., 3] = 255
    img = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
    # a slightly torn edge: wobble the alpha along the border
    m = Image.new("L", (w, h), 0); dm = ImageDraw.Draw(m)
    pts = []
    for i in range(41):
        t = i / 40
        pts.append((4 + t * (w - 8), 4 + math.sin(t * 19) * 1.5))
    for i in range(26):
        t = i / 25
        pts.append((w - 4 + math.sin(t * 13) * 1.5, 4 + t * (h - 8)))
    for i in range(41):
        t = 1 - i / 40
        pts.append((4 + t * (w - 8), h - 4 + math.sin(t * 23) * 1.5))
    for i in range(26):
        t = 1 - i / 25
        pts.append((4 + math.sin(t * 17) * 1.5, 4 + t * (h - 8)))
    dm.polygon(pts, fill=255)
    img.putalpha(m)
    d = ImageDraw.Draw(img)
    d.line(pts + [pts[0]], fill=(150, 130, 100, 255), width=2)
    return grain(img, 5, 42)


def anonymous():
    """The team cards' sepia, a grey head-and-shoulders silhouette, a big question mark and a doodled '??' sticker."""
    s = 400
    yy, xx = np.mgrid[:s, :s]
    a = np.zeros((s, s, 4))
    base = np.array([168, 132, 92], float)
    vig = 1 - 0.55 * np.clip(np.hypot(xx - s / 2, yy - s / 2) / (s * 0.72), 0, 1) ** 1.6
    a[..., :3] = base * (vig * (0.92 + 0.08 * noise(s, s, 24, 51)))[..., None]
    a[..., 3] = 255
    img = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
    # silhouette, on its own layer clipped to the photo inside the paper frame
    sl = Image.new("RGBA", (s, s), (0, 0, 0, 0)); dl = ImageDraw.Draw(sl)
    sil = (96, 90, 86, 255)
    dl.ellipse((s / 2 - 150, 250, s / 2 + 150, 470), fill=sil)
    dl.ellipse((s / 2 - 70, 92, s / 2 + 70, 238), fill=sil)
    dl.rectangle((s / 2 - 22, 220, s / 2 + 22, 262), fill=sil)
    font = ImageFont.truetype(RES + "Fonts/Anton.ttf", 120)
    dl.text((s / 2 - dl.textlength("?", font=font) / 2, 88), "?", font=font, fill=(236, 226, 204, 255))
    clip = Image.new("L", (s, s), 0); ImageDraw.Draw(clip).rectangle((31, 31, s - 32, s - 32), fill=255)
    img.paste(sl, (0, 0), Image.composite(sl.split()[3], Image.new("L", (s, s), 0), clip))
    img2 = img; d2 = ImageDraw.Draw(img2)
    d2.rectangle((14, 14, s - 15, s - 15), outline=(228, 214, 186, 255), width=16)
    d2.rectangle((30, 30, s - 31, s - 31), outline=(90, 66, 44, 255), width=3)
    # the doodled "??" sticker, top right, like the cards' stickers
    st = Image.new("RGBA", (110, 90), (0, 0, 0, 0)); ds = ImageDraw.Draw(st)
    ds.rounded_rectangle((4, 4, 106, 86), 14, fill=(236, 226, 204, 255), outline=(60, 40, 30, 255), width=3)
    f2 = ImageFont.truetype(RES + "Fonts/Anton.ttf", 56)
    ds.text((55 - ds.textlength("??", font=f2) / 2, 4), "??", font=f2, fill=(181, 59, 50, 255))
    img2.alpha_composite(st.rotate(-12, expand=True, resample=Image.BICUBIC), (262, 40))
    return grain(img2, 9, 52).convert("RGB")


def crop_alpha(path):
    im = Image.open(path).convert("RGBA")
    return im.crop(im.getbbox())


def shop_open():
    """The stall from UI3/shop.png, open: each paper panel and padlock is replaced by a shadowed compartment
    with goods in it; the two middle compartments of the bottom row become one open counter window."""
    shop = Image.open(RES + "UI3/shop.png").convert("RGBA")
    W, H = shop.size
    boxes_top = [(52, 112, 160, 210), (187, 112, 295, 210), (320, 112, 428, 210), (455, 112, 563, 210)]
    boxes_bot = [(52, 236, 160, 335), (455, 236, 563, 335)]
    window = (187, 236, 428, 335)
    d = ImageDraw.Draw(shop)

    def hollow(box):
        x0, y0, x1, y1 = box
        inside = wood(x1 - x0, y1 - y0, base=(58, 36, 24), seed=x0 + y0)
        sh = Image.new("L", inside.size, 0); ImageDraw.Draw(sh).rectangle((0, 0, inside.width, 18), fill=255)
        sh = sh.filter(ImageFilter.GaussianBlur(8))
        dark = Image.new("RGBA", inside.size, (16, 8, 4, 0)); dark.putalpha(sh.point(lambda v: int(v * 0.7)))
        inside = Image.alpha_composite(inside, dark)
        shop.paste(inside, (x0, y0))
        ImageDraw.Draw(shop).rectangle(box, outline=INK, width=3)

    for b in boxes_top + boxes_bot + [window]:
        hollow(b)
    # goods, cut from the shop's own art
    goods = [
        crop_alpha(RES + "Dress/Acc/cap_c2.png"),
        crop_alpha(RES + "Dress/Outfits/jacket_rust_big_torso.png") if os.path.exists(RES + "Dress/Outfits/jacket_rust_big_torso.png") else None,
        crop_alpha(RES + "Dress/Acc/glasses_round_c2.png"),
        crop_alpha(RES + "Dress/Acc/beanie_c2.png"),
        None,
        None,
    ]
    outfits = sorted(f for f in os.listdir(RES + "Dress/Outfits") if f.endswith(".png") and "torso" in f)
    pick = [f for f in outfits if "jacket_01" in f] or outfits
    goods[1] = crop_alpha(RES + "Dress/Outfits/" + pick[0])
    polka = [f for f in outfits if "polka" in f] or outfits
    goods[4] = crop_alpha(RES + "Dress/Outfits/" + polka[0])
    can = Image.open(RES + "Dress/can.png").convert("RGBA")
    stack = Image.new("RGBA", (can.width * 2 + 10, int(can.height * 1.8)), (0, 0, 0, 0))
    stack.alpha_composite(can, (0, stack.height - can.height)); stack.alpha_composite(can, (can.width + 10, stack.height - can.height))
    stack.alpha_composite(can, (can.width // 2 + 5, 0))
    goods[5] = stack
    for g, (x0, y0, x1, y1) in zip(goods, boxes_top + boxes_bot):
        if g is None:
            continue
        g = g.copy(); g.thumbnail((x1 - x0 - 16, y1 - y0 - 14), Image.LANCZOS)
        shop.alpha_composite(g, (x0 + (x1 - x0 - g.width) // 2, y1 - 6 - g.height))
    # the open window: a little awning lip and a counter edge; the DRESS UP button sits in here (MainMenuController)
    x0, y0, x1, y1 = window
    d = ImageDraw.Draw(shop)
    d.rectangle((x0 - 6, y1 - 12, x1 + 6, y1 + 2), fill=(120, 78, 46, 255), outline=INK, width=3)
    for i in range(6):
        sx = x0 + 10 + i * (x1 - x0 - 20) / 5
        d.ellipse((sx - 12, y0 - 6, sx + 12, y0 + 12), fill=(181, 59, 50, 255), outline=INK, width=2)
    return grain(shop, 3, 61)


if __name__ == "__main__":
    tmpl_dir = RES
    credits_board().save(RES + "UI3/credits_board.png", optimize=True)
    tr, hd = scroll_parts()
    tr.save(RES + "UI3/scroll_track.png"); hd.save(RES + "UI3/scroll_handle.png")
    pin().save(RES + "UI3/pin.png")
    note_paper().save(RES + "UI3/note_paper.png")
    anonymous().save(RES + "Credits/anonymous.jpg", quality=88)
    shop_open().save(RES + "UI3/shop_open.png", optimize=True)
    print("ok")
