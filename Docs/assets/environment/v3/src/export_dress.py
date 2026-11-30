"""Exports the dress-up art for Unity: Resources/Dress/...
  Outfits/{outfit}_{cN}_torso.png, _arm.png   same size as Puppets/{cN}_torso/arm, so the puppet's boxes still fit
  Acc/{acc}_{cN}.png                          head pieces: the head sprite padded by PAD px left, right and top
                                              neck pieces: same size as the torso sprite
  Thumbs/{item}.png                           shop card pictures
  Frames/frame_{id}.png, Mats/mat_{id}.png    mirror frames and table mats
  can.png                                     the CANS icon
Run after dress2.py / decor.py. Writes Unity .meta files from the puppet sprite's importer settings."""
import os, re, uuid, glob, sys
from PIL import Image
sys.path.insert(0, "/home/claude/rig")
import dress2 as D

RES = "/home/claude/vartcade-studios-andre/Assets/_Project/Resources/"
OUT = RES + "Dress/"
SRC = "/home/claude/envd/project/v3/dress/"
SPRITE_META = open(RES + "Puppets/c1_torso.png.meta").read()
FOLDER_META = open(RES + "Lobby.meta").read()
PAD = D.SC * 70 // 2           # head padding at sprite size (35 px)
CODES = ["c1", "c2", "c3", "c4", "c5", "c6"]

def meta_for(path, max_size=1024):
    m = re.sub(r"guid: \w+", "guid: " + uuid.uuid4().hex, SPRITE_META, count=1)
    m = re.sub(r"maxTextureSize: \d+", f"maxTextureSize: {max_size}", m)
    if not os.path.exists(path + ".meta"):
        open(path + ".meta", "w").write(m)

def folder(path):
    os.makedirs(path, exist_ok=True)
    if not os.path.exists(path.rstrip("/") + ".meta"):
        open(path.rstrip("/") + ".meta", "w").write(re.sub(r"guid: \w+", "guid: " + uuid.uuid4().hex, FOLDER_META, count=1))

def save(img, path, max_size=1024):
    img.save(path, optimize=True)
    meta_for(path, max_size)

def half(img, size):
    return img.resize(size, Image.LANCZOS)

for f in (OUT, OUT + "Outfits/", OUT + "Acc/", OUT + "Thumbs/", OUT + "Frames/", OUT + "Mats/"):
    folder(f)

# outfits
for oid, name, tier, price, fn in D.OUTFITS:
    if fn is None: continue
    for code in CODES:
        torso, arm = fn(code)
        t0 = Image.open(f"{D.P}{code}_torso.png"); a0 = Image.open(f"{D.P}{code}_arm.png")
        save(half(torso, t0.size), OUT + f"Outfits/{oid}_{code}_torso.png")
        save(half(arm, a0.size), OUT + f"Outfits/{oid}_{code}_arm.png")
    print("outfit", oid)

# accessories
for aid, *_ in D.ACCESSORIES:
    for code in CODES:
        if aid in D.NECK:
            bare = D.load(code, "torso")
            layer = D.torso_acc(code, aid, bare, layer_only=True)
            size = Image.open(f"{D.P}{code}_torso.png").size
        else:
            layer = D.acc_finish(D.acc_layer(code, aid, D.SC * 70))
            h0 = Image.open(f"{D.P}{code}_head.png").size
            size = (h0[0] + 2 * PAD, h0[1] + PAD)
        save(half(layer, size), OUT + f"Acc/{aid}_{code}.png")
    print("acc", aid)

# thumbnails, frames, mats
def thumb(src, dst, h=260):
    im = Image.open(src).convert("RGBA"); im = im.crop(im.getbbox())
    im.thumbnail((h, h), Image.LANCZOS); save(im, dst, 512)
for oid, *_ in D.OUTFITS:
    thumb(SRC + f"outfit_{oid}_c2.png", OUT + f"Thumbs/{oid}.png")
for aid, *_ in D.ACCESSORIES:
    thumb(SRC + f"acc_{aid}.png", OUT + f"Thumbs/{aid}.png")
for f in glob.glob(SRC + "frame_*.png"):
    im = Image.open(f); im.thumbnail((520, 720), Image.LANCZOS); save(im, OUT + "Frames/" + os.path.basename(f), 1024)
for f in glob.glob(SRC + "mat_*.png"):
    im = Image.open(f); im.thumbnail((720, 720), Image.LANCZOS); save(im, OUT + "Mats/" + os.path.basename(f), 1024)

# the can icon
from PIL import ImageDraw
S = 4; W = 64 * S
can = Image.new("RGBA", (W, W), (0, 0, 0, 0)); d = ImageDraw.Draw(can)
ink = (30, 20, 17, 255); lw = int(2.4 * S)
d.ellipse((4 * S, 38 * S, 60 * S, 58 * S), fill=(142, 142, 134, 255), outline=ink, width=lw)
d.rectangle((4 * S, 20 * S, 60 * S, 48 * S), fill=(195, 58, 44, 255))
d.rectangle((4 * S, 29 * S, 60 * S, 38 * S), fill=(244, 231, 196, 255))
d.line((4 * S, 20 * S, 4 * S, 48 * S), fill=ink, width=lw); d.line((60 * S, 20 * S, 60 * S, 48 * S), fill=ink, width=lw)
d.ellipse((4 * S, 10 * S, 60 * S, 30 * S), fill=(212, 210, 200, 255), outline=ink, width=lw)
d.ellipse((14 * S, 14 * S, 50 * S, 26 * S), outline=(142, 142, 134, 255), width=S * 2)
d.line((40 * S, 16 * S, 50 * S, 9 * S), fill=ink, width=lw)
save(can.resize((64, 64), Image.LANCZOS), OUT + "can.png", 128)
print("exported to", OUT)
