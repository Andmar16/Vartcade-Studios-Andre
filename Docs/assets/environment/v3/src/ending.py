"""v3.6b The ending: Sundown -> the count -> who's in the bunker.

One looping, CSS-only animation (no script, so it plays on the canvas exactly as written). Every element gets its own
keyframes built from a timeline in seconds, so the Unity version can copy the same beats:

  0.0  SUNDOWN slams in over the room (screen shake, red sky)            -> sfx: gong, wind
  2.6  the table: every player's hand lies face down under their name
  3.2  cards flip one by one, player by player; supply / trash tallies tick up,
       the four supply-kind pips light as each new kind shows             -> sfx: flip, tick, (trash) thud
       a Bunker Key flips: the card flies to the middle, gold rays, flash,
       shake, BUNKER KEY! stamp, sparkles, then it goes back              -> sfx: sting + choir hit
  ...  verdict stamps in seat order: KEY -> SEAT, most kinds -> SEAT,
       qualified but late -> BUNKER FULL, short -> 2 OF 3 KINDS
  ...  the hatch shuts (an iris to black)                                 -> sfx: hatch clang
  ...  inside the bunker: the winners, and a list of who didn't make it, cans counted up.
The rules used are GameManager.DecideSurvivors: the key holder gets a seat, then players with 3+ supply kinds by rank,
2 seats for 2-4 players, 3 for 5-6."""
import os, sys
from PIL import Image
sys.path.insert(0, "/home/claude/envgen")
from lib import page, caption, write
V = "/home/claude/envd/project/v3/"
BACKS = "/home/claude/vartcade-studios-andre/Assets/_Project/Resources/Cards/Backs/"
C = "./v3/cards/"; D = "./v3/dress/"; W3 = "./v3/win/"; U = "./v3/ui3/"; L = "./v3/lobby/"
INK = "#1e1411"
T = 31.0                                    # loop length, seconds

for k in ("food", "water", "medicine", "entertainment"):
    for t in ("supply", "trash", "key"):
        f = f"back_{k}_{t}.jpg"
        if os.path.exists(BACKS + f): Image.open(BACKS + f).convert("RGB").resize((240, 338), Image.LANCZOS).save(V + "cards/" + f, quality=88)
for f, out in (("look_c1_jacket", "head_c1"), ("look_c2_field", "head_c2"), ("look_c3_hoodie", "head_c3"), ("look_c6_blouse", "head_c6")):
    im = Image.open(V + "dress/" + f + ".png"); w, h = im.size
    im.crop((0, 0, w, int(h * 0.6))).save(V + "win/" + out + ".png")

KIND = {"food": "#8a4fb0", "water": "#2f78c8", "medicine": "#3aa56a", "entertainment": "#d24a4a"}
KSHORT = {"food": "FOOD", "water": "WATER", "medicine": "MEDS", "entertainment": "FUN"}
# the game being shown: 4 players, 2 bunker seats
PLAYERS = [
    ("MARCO", "c2", [("food", "supply"), ("water", "supply"), ("medicine", "trash"), ("medicine", "supply"), ("entertainment", "supply")]),
    ("JUN", "c3", [("food", "supply"), ("water", "trash"), ("food", "supply"), ("entertainment", "trash"), ("water", "supply")]),
    ("ANDRE · YOU", "c1", [("food", "supply"), ("medicine", "trash"), ("water", "key"), ("medicine", "supply"), ("food", "trash")]),
    ("LIZA", "c6", [("water", "supply"), ("food", "trash"), ("food", "supply"), ("entertainment", "supply"), ("water", "trash")]),
]
VERDICT = {"MARCO": ("SEAT 2", "4 kinds of supply", "ok"), "JUN": ("2 OF 3 KINDS", "not enough supply", "no"),
           "ANDRE · YOU": ("SEAT 1", "held the Bunker Key", "key"), "LIZA": ("BUNKER FULL", "3 kinds, but seats were taken", "no")}
VERDICT_ORDER = ["ANDRE · YOU", "MARCO", "LIZA", "JUN"]

# ---------------------------------------------------------------- keyframe builder
KF = []
def anim(name, frames, ease="ease-out"):
    """frames: [(seconds, css)] ; holds the first value before and the last value after. Returns an animation shorthand."""
    frames = sorted(frames, key=lambda f: f[0])
    frames = [(min(max(t, 0), T), c) for t, c in frames]
    if frames[0][0] > 0: frames = [(0, frames[0][1])] + frames
    if frames[-1][0] < T: frames = frames + [(T, frames[-1][1])]
    body = "".join(f"{100 * t / T:.3f}%{{{css}}}" for t, css in frames)
    KF.append(f"@keyframes {name}{{{body}}}")
    return f"animation:{name} {T}s {ease} infinite both"

def show(name, t0, t1, fade=0.25, extra_in="", extra_out=""):
    """Visible from t0 to t1 (fading)."""
    return anim(name, [(t0, f"opacity:0;{extra_in}"), (t0 + fade, f"opacity:1;{extra_out}"), (t1, "opacity:1"), (min(T, t1 + fade), "opacity:0")])

# ---------------------------------------------------------------- timeline
t = 3.2; FLIP = 0.5; GAP = 0.35; KEYHOLD = 3.0
flips = []          # (player i, card j, t)
key_at = None
for i, (_, _, hand) in enumerate(PLAYERS):
    for j, (k, typ) in enumerate(hand):
        flips.append((i, j, t))
        if typ == "key":
            key_at = t; t += KEYHOLD
        t += FLIP
    t += GAP
count_end = t
VERD0 = count_end + 0.3; VSTEP = 0.75
verd_t = {n: VERD0 + VSTEP * q for q, n in enumerate(VERDICT_ORDER)}
HATCH = VERD0 + VSTEP * len(VERDICT_ORDER) + 0.8
BUNKER = HATCH + 1.4
END = T - 0.5

# ---------------------------------------------------------------- styles
css = f"""
.wrap{{position:relative;width:1600px;height:900px;overflow:hidden;flex:none}}
.screen{{position:relative;width:1920px;height:1080px;transform:scale(.8333);transform-origin:0 0;overflow:hidden;background:#0c0705}}
.full{{position:absolute;inset:0;width:100%;height:100%}}
.ab{{position:absolute}}
.layer{{position:absolute;inset:0;pointer-events:none}}
.sky{{position:absolute;inset:0;background:linear-gradient(180deg,#2a1020 0%,#a8321f 55%,#f08a3a 100%);mix-blend-mode:multiply}}
.vig{{position:absolute;inset:0;background:radial-gradient(ellipse at 50% 50%,transparent 35%,rgba(8,4,2,.85))}}
.bigt{{position:absolute;left:0;right:0;top:330px;text-align:center;font:400 220px/1 Anton,sans-serif;color:#f4d65a;letter-spacing:10px;
 -webkit-text-stroke:6px #b91c14;paint-order:stroke fill;text-shadow:10px 12px 0 #3a0a08}}
.subt{{position:absolute;left:0;right:0;top:590px;text-align:center;font:400 40px Anton,sans-serif;color:#f4e9d8;letter-spacing:4px;text-shadow:0 3px 4px #000}}
.felt{{position:absolute;inset:0;background:radial-gradient(ellipse at 50% 45%,rgba(60,38,26,.55),rgba(14,8,5,.92))}}
.hdr{{position:absolute;left:0;right:0;top:34px;text-align:center;font:400 54px Anton,sans-serif;color:#f4d65a;letter-spacing:3px;-webkit-text-stroke:2px #b91c14;paint-order:stroke fill;text-shadow:4px 5px 0 #3a0a08}}
.hdr small{{display:block;font:500 20px Roboto,sans-serif;color:#e8dcc6;letter-spacing:1px;-webkit-text-stroke:0;text-shadow:none;margin-top:4px}}
.col{{position:absolute;top:140px;width:440px;height:880px}}
.face{{position:absolute;left:120px;top:0;width:200px;height:200px;border-radius:50%;overflow:hidden;border:6px solid {INK};background:radial-gradient(ellipse at 50% 70%,#e9c98e,#a8703e);box-shadow:6px 8px 0 rgba(0,0,0,.45)}}
.face img{{position:absolute;left:50%;bottom:-6px;width:230px;translate:-50% 0}}
.face.you{{border-color:#f4d65a;outline:5px solid {INK}}}
.nm{{position:absolute;left:70px;top:186px;width:300px;height:78px;background-size:100% 100%;display:flex;align-items:center;justify-content:center;font:400 28px Anton,sans-serif;color:{INK};padding-bottom:4px;box-sizing:border-box}}
.hand{{position:absolute;left:0;top:300px;width:440px;height:240px}}
.card{{position:absolute;top:0;width:128px;height:180px;transform-origin:50% 100%}}
.card .in{{position:absolute;inset:0}}
.card img{{position:absolute;inset:0;width:100%;height:100%;border-radius:9px;border:3px solid {INK};box-sizing:border-box;box-shadow:4px 6px 0 rgba(0,0,0,.45)}}
.tally{{position:absolute;left:20px;top:548px;width:400px;height:150px;background:#efe4c8;border:4px solid {INK};border-radius:10px;box-shadow:5px 7px 0 rgba(0,0,0,.4)}}
.row{{position:absolute;left:16px;height:44px;display:flex;align-items:center;gap:10px;font:400 26px Anton,sans-serif;color:{INK};letter-spacing:1px}}
.num{{position:absolute;left:150px;width:60px;font:400 42px/44px Anton,sans-serif;color:{INK}}}
.num span{{position:absolute;left:0;top:0}}
.pips{{position:absolute;left:16px;top:100px;display:flex;gap:8px}}
.pip{{position:relative;width:86px;height:34px;border:3px solid {INK};border-radius:17px;background:#d5c9ad;font:400 17px/28px Anton,sans-serif;color:#8a7e66;text-align:center;letter-spacing:1px}}
.pip i{{position:absolute;inset:-3px;border-radius:17px;border:3px solid {INK};font-style:normal;color:#fff;line-height:28px}}
.stamp{{position:absolute;left:50%;top:712px;translate:-50% 0;padding:8px 22px 10px;border:7px solid;font:400 48px Anton,sans-serif;letter-spacing:3px;border-radius:10px;white-space:nowrap;background:rgba(239,228,200,.92);text-align:center;line-height:1}}
.stamp small{{display:block;font:700 15px Roboto,sans-serif;letter-spacing:.5px;margin-top:6px}}
.stamp.ok{{color:#2f7a34;border-color:#2f7a34}} .stamp.no{{color:#b02a22;border-color:#b02a22}} .stamp.key{{color:#8a5a00;border-color:#c8920a;background:#f8e7a4}}
.rays{{position:absolute;left:960px;top:520px;width:1500px;height:1500px;margin:-750px 0 0 -750px;border-radius:50%;
 background:repeating-conic-gradient(rgba(255,214,90,.55) 0 8deg,transparent 8deg 20deg);-webkit-mask:radial-gradient(circle,#000 18%,transparent 62%);mask:radial-gradient(circle,#000 18%,transparent 62%)}}
.halo{{position:absolute;left:960px;top:520px;width:900px;height:900px;margin:-450px 0 0 -450px;border-radius:50%;background:radial-gradient(circle,rgba(255,236,160,.9),rgba(255,190,60,.35) 35%,transparent 65%)}}
.flash{{position:absolute;inset:0;background:#fff8e0}}
.keystamp{{position:absolute;left:960px;top:840px;translate:-50% 0;padding:10px 36px 14px;background:#f4d65a;border:8px solid {INK};font:400 96px/1 Anton,sans-serif;color:#b91c14;letter-spacing:6px;
 box-shadow:10px 12px 0 rgba(0,0,0,.5);white-space:nowrap}}
.spark{{position:absolute;width:26px;height:26px;margin:-13px 0 0 -13px;background:#ffe27a;clip-path:polygon(50% 0,61% 39%,100% 50%,61% 61%,50% 100%,39% 61%,0 50%,39% 39%);filter:drop-shadow(0 0 6px #fff1a8)}}
.iris{{position:absolute;inset:0;background:radial-gradient(circle at 50% 50%,transparent var(--r),#070403 calc(var(--r) + 2px))}}
.hatchtxt{{position:absolute;left:0;right:0;top:500px;text-align:center;font:400 64px Anton,sans-serif;color:#e8dcc6;letter-spacing:8px}}
/* bunker */
.sign{{position:absolute;left:50%;top:22px;translate:-50% 0;width:900px;height:164px;background-size:100% 100%;text-align:center}}
.sign b{{display:block;margin-top:44px;font:400 60px/1 Anton,sans-serif;color:{INK};letter-spacing:2px}}
.sign small{{display:block;margin-top:6px;font:500 18px Roboto,sans-serif;color:#5a4a3a;letter-spacing:1px}}
.glow{{position:absolute;left:50%;top:120px;width:1300px;height:1000px;translate:-50% 0;background:radial-gradient(ellipse at 50% 30%,rgba(255,214,140,.55),rgba(255,190,110,.16) 45%,transparent 70%);mix-blend-mode:screen}}
.floor{{position:absolute;left:0;right:0;bottom:0;height:170px;background:linear-gradient(180deg,transparent,rgba(10,5,3,.85))}}
.pup{{position:absolute;bottom:262px;filter:drop-shadow(10px 12px 0 rgba(0,0,0,.4))}}
.plate{{position:absolute;bottom:150px;width:360px;height:118px;translate:-50% 0;background-size:100% 100%;text-align:center}}
.plate b{{display:block;margin-top:16px;font:400 34px/1 Anton,sans-serif;color:{INK}}}
.plate small{{display:block;margin-top:5px;font:700 15px Roboto,sans-serif;color:#2a1c14}}
.ribbon{{position:absolute;padding:10px 30px 14px;background:#b8322a;color:#f4d65a;font:400 34px Anton,sans-serif;letter-spacing:2px;border:4px solid {INK};box-shadow:5px 7px 0 rgba(0,0,0,.4);transform:rotate(-4deg)}}
.out{{position:absolute;left:60px;top:230px;width:340px;padding:16px 18px 10px;background:rgba(20,12,9,.86);border:3px solid #6a4a3a;border-radius:10px;color:#e8dcc6;font:500 15px/1.35 Roboto,sans-serif}}
.out h4{{margin:0 0 10px;font:400 26px Anton,sans-serif;color:#e07a5f;letter-spacing:1px}}
.who{{position:relative;display:flex;gap:12px;align-items:center;border-top:1px solid rgba(255,255,255,.14);padding:10px 0}}
.who .ph{{flex:none;width:64px;height:64px;border-radius:50%;overflow:hidden;border:3px solid #6a4a3a;background:#3a2a22;position:relative;filter:grayscale(.75) brightness(.8)}}
.who .ph img{{position:absolute;left:50%;bottom:-3px;width:76px;translate:-50% 0}}
.who b{{display:block;font:400 22px Anton,sans-serif;color:#f4e9d8;letter-spacing:.5px}}
.reward{{position:absolute;right:60px;top:230px;width:300px;padding:18px 22px;background:#efe4c8;border:4px solid {INK};border-radius:10px;box-shadow:6px 8px 0 rgba(0,0,0,.4);font:500 17px/1.5 Roboto,sans-serif;color:{INK};transform:rotate(1.5deg)}}
.reward h4{{margin:0 0 4px;font:400 26px Anton,sans-serif;letter-spacing:1px}}
.reward .big{{position:relative;height:60px;margin:4px 0 6px;font:400 52px/60px Anton,sans-serif;color:#3e7a34}}
.reward .big span{{position:absolute;left:0;top:0}}
.pbtn{{position:absolute;background-size:100% 100%;display:flex;align-items:center;justify-content:center;padding-bottom:8px;box-sizing:border-box;font-family:Anton,sans-serif;letter-spacing:1px}}
.beat{{position:absolute;left:64px;bottom:58px;z-index:70;padding:6px 12px;background:rgba(0,0,0,.55);border-radius:6px;font:500 15px Roboto,sans-serif;color:#d8ccb8}}
.beat span{{position:absolute;left:12px;top:6px;white-space:nowrap}}
"""

def CAN(h=26):
    return (f'<svg width="{h}" height="{h}" viewBox="0 0 24 24" style="vertical-align:-4px">'
            '<ellipse cx="12" cy="17" rx="10" ry="4.5" fill="#8e8e86" stroke="#1e1411" stroke-width="1.6"/>'
            '<rect x="2" y="8" width="20" height="9" fill="#c33a2c"/><path d="M2 8v9M22 8v9" stroke="#1e1411" stroke-width="1.6"/>'
            '<rect x="2" y="11" width="20" height="3.2" fill="#f4e7c4"/>'
            '<ellipse cx="12" cy="8" rx="10" ry="4.5" fill="#d4d2c8" stroke="#1e1411" stroke-width="1.6"/>'
            '<path d="M15 6.5l3-2.2" stroke="#1e1411" stroke-width="1.6" stroke-linecap="round"/></svg>')
BIN = ('<svg width="26" height="26" viewBox="0 0 24 24" style="vertical-align:-4px"><path d="M5 7h14l-1.4 14H6.4Z" fill="#7d8a70" stroke="#1e1411" stroke-width="1.6" stroke-linejoin="round"/>'
       '<path d="M3 7h18M9 7V4h6v3M10 10v8M14 10v8" stroke="#1e1411" stroke-width="1.6" fill="none"/></svg>')
BOX = ('<svg width="26" height="26" viewBox="0 0 24 24" style="vertical-align:-4px"><path d="M3 8l9-4 9 4v10l-9 4-9-4Z" fill="#c9a35a" stroke="#1e1411" stroke-width="1.6" stroke-linejoin="round"/>'
       '<path d="M3 8l9 4 9-4M12 12v10" stroke="#1e1411" stroke-width="1.6" fill="none"/></svg>')

def counter(prefix, times, final_hide, sign=""):
    """A number that steps 0,1,2.. at the given times (each step pops)."""
    out = [f'<span style="{anim(f"{prefix}_0", [(0, "opacity:1"), (times[0] if times else final_hide, "opacity:0") if times else (final_hide, "opacity:1")], "steps(1,end)")}">{sign}0</span>']
    for q, tt in enumerate(times):
        end = times[q + 1] if q + 1 < len(times) else final_hide
        pop_ = min(0.3, (end - tt) * 0.7)
        fr = [(0, "opacity:0;transform:scale(1)"), (tt, "opacity:0;transform:scale(1.8)"), (tt + 0.01, "opacity:1;transform:scale(1.8)"),
              (tt + pop_, "opacity:1;transform:scale(1)")]
        if end < T: fr += [(end, "opacity:1;transform:scale(1)"), (end + 0.01, "opacity:0")]
        out.append(f'<span style="{anim(f"{prefix}_{q + 1}", fr, "linear")}">{sign}{q + 1}</span>')
    return "".join(out)

# ---------------------------------------------------------------- phase 1: Sundown
P1 = f'''<div class="layer" style="{show("p1", 0, 2.4, 0.2)}">
<img class="full" src="./v3/room_d9.jpg" alt="The bunker on the last day"><div class="sky" style="{anim("sky", [(0, "opacity:0"), (0.9, "opacity:1")])}"></div><div class="vig"></div>
<div class="bigt" style="{anim("bigt", [(0.15, "opacity:0;transform:scale(2.6) rotate(-6deg)"), (0.45, "opacity:1;transform:scale(.94) rotate(-2deg)"), (0.6, "transform:scale(1.04) rotate(-2deg)"), (0.75, "transform:scale(1) rotate(-2deg)")], "cubic-bezier(.2,.9,.3,1)")}">SUNDOWN</div>
<div class="subt" style="{show("subt", 0.9, 2.4)}">THE HATCH CLOSES. COUNT YOUR CARDS.</div>
</div>'''

# ---------------------------------------------------------------- phase 2: the count
cols = []
CX = [40, 500, 960, 1420]                                    # column left edges (1920 wide)
pid = 0
for i, (name, code, hand) in enumerate(PLAYERS):
    x0 = CX[i]
    you = "YOU" in name
    cards = []; sup_t = []; tr_t = []; kind_t = {}
    for j, (k, typ) in enumerate(hand):
        ft = next(tt for (pi, cj, tt) in flips if pi == i and cj == j)
        left = 26 + j * 66; rot = (j - 2) * 5
        face = f"back_{k}_{typ}.jpg"
        lift = (f"transform:translateY(0) rotate({rot}deg)", f"transform:translateY(-40px) rotate({rot}deg) scale(1.08)")
        # the whole card lifts as it flips
        holder = anim(f"cl{i}{j}", [(ft - 0.05, lift[0]), (ft + 0.15, lift[1]), (ft + 0.42, lift[1]), (ft + 0.62, lift[0])])
        back = anim(f"cb{i}{j}", [(ft, "transform:scaleX(1)"), (ft + 0.18, "transform:scaleX(0)")], "ease-in")
        front = anim(f"cf{i}{j}", [(ft + 0.18, "transform:scaleX(0)"), (ft + 0.36, "transform:scaleX(1)")], "ease-out")
        if typ == "key":   # fly to the middle, hold, fly back
            # card centre in screen coords -> the middle of the screen
            cx_ = x0 + left + 64; cy_ = 140 + 300 + 90
            dx, dy = 960 - cx_, 470 - cy_
            fly = f"z-index:50;transform:translate({dx}px,{dy}px) rotate(0deg) scale(2.7)"
            up = "z-index:50;" + lift[1]
            holder = anim(f"cl{i}{j}", [(ft - 0.05, "z-index:1;" + lift[0]), (ft, "z-index:50;" + lift[0]), (ft + 0.15, up), (ft + 0.45, up), (ft + 0.8, fly), (ft + KEYHOLD - 0.25, fly),
                                        (ft + KEYHOLD + 0.2, "z-index:50;" + lift[0]), (ft + KEYHOLD + 0.25, "z-index:1;" + lift[0])], "cubic-bezier(.3,1.3,.5,1)")
        cards.append(f'<div class="card" style="left:{left}px;{holder}"><div class="in" style="{back}"><img src="{C}back_facedown.jpg" alt=""></div>'
                     f'<div class="in" style="{front}"><img src="{C}{face}" alt="{k} {typ}"></div></div>')
        reveal = ft + 0.36
        if typ == "supply" or typ == "key":
            if typ == "supply": sup_t.append(reveal)
            if k not in kind_t: kind_t[k] = reveal
        if typ == "trash": tr_t.append(reveal)
    pips = ""
    for k in ("food", "water", "medicine", "entertainment"):
        lit = ""
        if k in kind_t:
            tt = kind_t[k]
            lit = f'<i style="background:{KIND[k]};{anim(f"kp{i}{k[:3]}", [(tt, "opacity:0;transform:scale(1.6)"), (tt + 0.25, "opacity:1;transform:scale(1)")])}">{KSHORT[k]}</i>'
        pips += f'<div class="pip">{KSHORT[k]}{lit}</div>'
    vt = verd_t[name]; stamp, why, cls = VERDICT[name]
    st = anim(f"vs{i}", [(vt, "opacity:0;transform:scale(2.4) rotate(-14deg)"), (vt + 0.22, "opacity:1;transform:scale(.95) rotate(-7deg)"), (vt + 0.34, "opacity:1;transform:scale(1) rotate(-7deg)")], "cubic-bezier(.2,.9,.3,1)")
    dim = "" if cls != "no" else f';{anim(f"dim{i}", [(vt + 0.2, "filter:none"), (vt + 0.6, "filter:grayscale(.7) brightness(.75)")])}'
    cols.append(f'''<div class="col" style="left:{x0}px">
<div style="position:absolute;inset:0{dim}"><div class="face{' you' if you else ''}"><img src="{W3}head_{code}.png" alt="{name}"></div>
<div class="nm" style="background-image:url({U}plaque.png)">{name}</div>
<div class="hand">{"".join(cards)}</div>
<div class="tally"><div class="row" style="top:8px">{BOX} SUPPLY</div><div class="num" style="top:8px">{counter(f"ns{i}", sup_t, HATCH)}</div>
<div class="row" style="top:52px;left:226px">{BIN} TRASH</div><div class="num" style="top:52px;left:350px">{counter(f"nt{i}", tr_t, HATCH)}</div>
<div class="row" style="top:52px">KINDS</div><div class="num" style="top:52px">{counter(f"nk{i}", sorted(kind_t.values()), HATCH)}</div>
<div class="pips">{pips}</div></div></div>
<div class="stamp {cls}" style="{st}">{stamp}<small>{why}</small></div></div>''')

shake = anim("shake", [(key_at + 0.75, "transform:translate(0,0)"), (key_at + 0.8, "transform:translate(-14px,8px)"), (key_at + 0.85, "transform:translate(12px,-10px)"),
                       (key_at + 0.9, "transform:translate(-10px,-6px)"), (key_at + 0.95, "transform:translate(8px,10px)"), (key_at + 1.0, "transform:translate(-4px,2px)"),
                       (key_at + 1.06, "transform:translate(0,0)")], "linear")
sparks = ""
import math, random
random.seed(5)
for s in range(16):
    a = s / 16 * 2 * math.pi + random.uniform(-.2, .2); r = random.uniform(300, 520)
    tt = key_at + 0.85 + random.uniform(0, .5)
    sparks += (f'<div class="spark" style="left:960px;top:470px;{anim(f"sp{s}", [(tt, "opacity:0;transform:translate(0,0) scale(.3) rotate(0)"), (tt + 0.05, "opacity:1"), (tt + 1.2, f"opacity:1;transform:translate({r * math.cos(a):.0f}px,{r * math.sin(a):.0f}px) scale(1.3) rotate(180deg)"), (tt + 1.6, f"opacity:0;transform:translate({r * 1.1 * math.cos(a):.0f}px,{r * 1.1 * math.sin(a) + 60:.0f}px) scale(.6) rotate(260deg)")], "cubic-bezier(.1,.8,.3,1)")}"></div>')
KEYFX_UNDER = f'''<div class="halo" style="{anim("halo", [(key_at + 0.6, "opacity:0;transform:scale(.3)"), (key_at + 0.9, "opacity:1;transform:scale(1)"), (key_at + KEYHOLD - 0.3, "opacity:1;transform:scale(1.05)"), (key_at + KEYHOLD, "opacity:0;transform:scale(1.1)")])}"></div>
<div class="rays" style="{anim("rays", [(key_at + 0.6, "opacity:0;transform:rotate(0deg) scale(.4)"), (key_at + 0.95, "opacity:1;transform:rotate(30deg) scale(1)"), (key_at + KEYHOLD - 0.3, "opacity:1;transform:rotate(110deg) scale(1.05)"), (key_at + KEYHOLD, "opacity:0;transform:rotate(125deg) scale(1.1)")], "linear")}"></div>
'''
KEYFX_OVER = f'''<div class="flash" style="{anim("flash", [(key_at + 0.78, "opacity:0"), (key_at + 0.82, "opacity:.85"), (key_at + 1.2, "opacity:0")], "ease-out")}"></div>
{sparks}
<div class="keystamp" style="{anim("kst", [(key_at + 1.0, "opacity:0;transform:scale(3) rotate(-12deg)"), (key_at + 1.22, "opacity:1;transform:scale(.92) rotate(-4deg)"), (key_at + 1.34, "opacity:1;transform:scale(1) rotate(-4deg)"), (key_at + KEYHOLD - 0.3, "opacity:1;transform:scale(1) rotate(-4deg)"), (key_at + KEYHOLD, "opacity:0;transform:scale(.8) rotate(-4deg)")], "cubic-bezier(.2,.9,.3,1)")}">BUNKER KEY!</div>'''

hdr_lines = [(2.6, VERD0 - 0.1, "Every hand, card by card. Need 3 kinds of supply, or the Bunker Key."),
             (VERD0, HATCH, "2 seats in the bunker: the Key first, then the most kinds.")]
hdr_small = "".join(f'<span style="position:absolute;left:0;right:0;{show(f"hs{q}", a, b, 0.2)}">{s}</span>' for q, (a, b, s) in enumerate(hdr_lines))
P2 = f'''<div class="layer" style="{show("p2", 2.4, HATCH + 0.6, 0.3)}">
<img class="full" src="{W3}bg_inside.jpg" alt="The table"><div class="felt"></div>
<div class="hdr">THE COUNT<small style="position:relative;height:26px">{hdr_small}</small></div>
<div class="layer" style="{shake}">{"".join(cols)}
<div class="layer" style="{anim("dimkey", [(key_at + 0.5, "background:rgba(0,0,0,0)"), (key_at + 0.8, "background:rgba(10,5,2,.6)"), (key_at + KEYHOLD - 0.2, "background:rgba(10,5,2,.6)"), (key_at + KEYHOLD + 0.1, "background:rgba(0,0,0,0)")])};z-index:40"></div>
<div class="layer" style="z-index:45">{KEYFX_UNDER}</div><div class="layer" style="z-index:55">{KEYFX_OVER}</div></div>
</div>'''
# ---------------------------------------------------------------- phase 3: the hatch
P3 = f'''<div class="layer" style="{anim("iris", [(HATCH, "--r:1400px;opacity:1"), (HATCH + 0.9, "--r:0px;opacity:1"), (BUNKER + 0.2, "--r:0px;opacity:1"), (BUNKER + 0.6, "--r:0px;opacity:0")], "ease-in")};pointer-events:none" class="iris"></div>
<div class="hatchtxt" style="{show("htx", HATCH + 0.8, BUNKER - 0.1, 0.2)}">THE HATCH SHUTS</div>'''

# ---------------------------------------------------------------- phase 4: inside the bunker
def B(x, y, img, w, h, text, fg, size=34):
    return f'<div class="pbtn" style="left:{x}px;top:{y}px;width:{w}px;height:{h}px;background-image:url({U}{img}.png);color:{fg};font-size:{size}px">{text}</div>'
def pop(name, t0, dx=0, dy=40):
    return anim(name, [(t0, f"opacity:0;transform:translate({dx}px,{dy}px)"), (t0 + 0.45, "opacity:1;transform:translate(0,0)")], "cubic-bezier(.2,.9,.3,1.2)")
b0 = BUNKER + 0.4
outs = [("LIZA", "c6", "Bunker full", "3 kinds of supply, but both seats were taken"), ("JUN", "c3", "Not enough supply", "only 2 of the 3 kinds needed")]
out_rows = "".join(f'<div class="who" style="{pop(f"or{q}", b0 + 1.6 + 0.35 * q, -30, 0)}"><div class="ph"><img src="{W3}head_{c}.png" alt=""></div><div><b>{n}</b>{w}<br><span style="color:#b8a890">{d}</span></div></div>'
                   for q, (n, c, w, d) in enumerate(outs))
cans_t = [b0 + 2.4 + 0.12 * q for q in range(12)]  # 2 supply + 10 for the seat
cans_num = counter("can", cans_t, T, "+")
P4 = f'''<div class="layer" style="{anim("p4", [(BUNKER, "opacity:0"), (BUNKER + 0.4, "opacity:1"), (END, "opacity:1"), (T, "opacity:0")])}">
<img class="full" src="{W3}bunker_inside.jpg" alt="Inside the concrete bunker"><div class="glow"></div><div class="vig" style="background:radial-gradient(ellipse at 50% 55%,transparent 40%,rgba(10,5,3,.75))"></div><div class="floor"></div>
<div class="sign" style="background-image:url({L}sign.png);{pop("sg", b0 - 0.2, 0, -60)}"><b>SAFE IN THE BUNKER</b><small>DAY 10 · SUNDOWN · 2 SEATS, BOTH TAKEN</small></div>
<img class="pup" src="{D}look_c1_jacket.png" alt="Andre" style="left:560px;height:520px;{pop("pu1", b0 + 0.2, 0, 60)}">
<img class="pup" src="{D}look_c2_field.png" alt="Marco" style="left:1010px;height:520px;{pop("pu2", b0 + 0.5, 0, 60)}">
<div class="ribbon" style="left:830px;top:270px;{pop("rb", b0 + 1.0, 0, -20)}">SURVIVORS</div>
<div class="plate" style="left:730px;background-image:url({U}plaque.png);{pop("pl1", b0 + 0.8, 0, 30)}"><b>ANDRE · YOU</b><small>Held the Bunker Key</small></div>
<div class="plate" style="left:1190px;background-image:url({U}plaque.png);{pop("pl2", b0 + 1.0, 0, 30)}"><b>MARCO</b><small>4 kinds of supply</small></div>
<div class="out" style="{pop("ob", b0 + 1.3, -60, 0)}"><h4>DIDN'T MAKE IT</h4>{out_rows}</div>
<div class="reward" style="{pop("rw", b0 + 1.9, 60, 0)}"><h4>CANS BROUGHT HOME</h4><div class="big">{cans_num}</div>
<div>{CAN(20)} 1 per Supply card kept · 2<br>{CAN(20)} Reached the bunker · 10</div></div>
<div style="{pop("bt", b0 + 2.4, 0, 30)}">{B(560, 960, "btn_small", 300, 92, "MAIN MENU", "#f4ecd2", 30)}{B(900, 944, "btn_play", 460, 112, "PLAY AGAIN", "#f4ecd2", 42)}</div>
</div>'''

beats = [(0, 2.4, "1 · Sundown"), (2.4, key_at, "2 · The count: cards flip one by one"), (key_at, key_at + KEYHOLD, "3 · A Bunker Key: the flashy reveal"),
         (key_at + KEYHOLD, VERD0, "2 · The count (continued)"), (VERD0, HATCH, "4 · Verdicts, in seat order"), (HATCH, BUNKER, "5 · The hatch shuts"), (BUNKER, T, "6 · Inside the bunker")]
beat = '<div class="beat"><span style="position:relative;visibility:hidden">6 · The count: cards flip one by one ·</span>' + "".join(
    f'<span style="{anim(f"bt{q}", [(0, "opacity:0"), (a, "opacity:0"), (a + 0.01, "opacity:1"), (b, "opacity:1"), (b + 0.01, "opacity:0")], "steps(1,end)")}">{s} · {a:.1f}s</span>' for q, (a, b, s) in enumerate(beats)) + "</div>"

screen = f'''<div class="wrap"><div class="screen">{P1}{P2}{P4}{P3}
<img class="full" src="{U}screen_frame.png" alt="" style="z-index:60;pointer-events:none">{beat}</div></div>'''
KFCSS = "\n".join(KF) + "\n@property --r{syntax:'<length>';inherits:false;initial-value:1400px}"
write("V3_Ending.dc.html", page("v3.6: The ending (animated)", 1600, 980, screen + caption(
    "ENDING", "SUNDOWN → THE COUNT → THE BUNKER (plays on a loop, ~31 s)",
    "No abrupt cut: SUNDOWN slams in, then every hand flips card by card while Supply, Trash and the four supply kinds tick up. "
    "A Bunker Key gets its own moment (it flies to the centre: rays, flash, shake, stamp, sparkles). Verdicts stamp in seat order, the hatch shuts, "
    "and the winners stand in the bunker with a side list of who didn't make it and why.",
    "Rules from GameManager.DecideSurvivors\n4 players → 2 seats · bottom-left shows the beat"), css=css + KFCSS))
print("ending ok", f"key at {key_at:.1f}s, count ends {count_end:.1f}s, hatch {HATCH:.1f}s, bunker {BUNKER:.1f}s")
