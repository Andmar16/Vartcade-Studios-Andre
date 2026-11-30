"""v3.5 boards: the Dress-up / Tindahan screen, and the priced catalog of everything in it."""
import json, sys
sys.path.insert(0, "/home/claude/envgen")
from lib import page, caption, write
D = "./v3/dress/"
U = "./v3/ui3/"
INK = "#1e1411"
items = json.load(open("/home/claude/envd/project/v3/dress/items.json"))
for k in ("frames", "mats"):   # one currency scale for everything: cans
    items[k] = [[a, b, c, p if p < 100 else p // 10] for a, b, c, p in items[k]]
# CANS: the shop currency. A dented tuna can, the thing you'd actually trade in a bunker.
def CAN(h=22):
    return (f'<svg width="{h}" height="{h}" viewBox="0 0 24 24" style="vertical-align:-3px;margin-left:4px">'
            '<ellipse cx="12" cy="17" rx="10" ry="4.5" fill="#8e8e86" stroke="#1e1411" stroke-width="1.6"/>'
            '<rect x="2" y="8" width="20" height="9" fill="#c33a2c" stroke="none"/>'
            '<path d="M2 8v9M22 8v9" stroke="#1e1411" stroke-width="1.6"/>'
            '<rect x="2" y="11" width="20" height="3.2" fill="#f4e7c4"/>'
            '<ellipse cx="12" cy="8" rx="10" ry="4.5" fill="#d4d2c8" stroke="#1e1411" stroke-width="1.6"/>'
            '<ellipse cx="12" cy="8" rx="6.5" ry="2.6" fill="none" stroke="#8e8e86" stroke-width="1"/>'
            '<path d="M15 6.5l3-2.2" stroke="#1e1411" stroke-width="1.6" stroke-linecap="round"/></svg>')
def cans(n, h=22): return f"{n}{CAN(h)}"
TIER = {"FREE": "#6f6a60", "NORMAL": "#4e7a3a", "RARE": "#2f5f8a", "HOLIDAY": "#b8322a"}

css = f"""
.wrap{{position:relative;width:1600px;height:900px;overflow:hidden;flex:none}}
.screen{{position:relative;width:1920px;height:1080px;transform:scale(.8333);transform-origin:0 0;overflow:hidden;background:#000}}
.full{{position:absolute;inset:0;width:100%;height:100%}}
.ab{{position:absolute}}
.shade{{position:absolute;inset:0;background:radial-gradient(ellipse at 30% 50%,rgba(14,8,6,.25),rgba(14,8,6,.78))}}
.pbtn{{position:absolute;background-size:100% 100%;display:flex;align-items:center;justify-content:center;padding-bottom:8px;box-sizing:border-box;font-family:Anton,sans-serif;letter-spacing:1px}}
.title{{font:400 70px/1 Anton,sans-serif;color:#f4d65a;-webkit-text-stroke:3px #b91c14;paint-order:stroke fill;text-shadow:4px 5px 0 #3a0a08;transform:rotate(-1.5deg)}}
.panel{{position:absolute;left:760px;top:128px;width:1080px;height:800px;background:#efe4c8;border:5px solid {INK};border-radius:14px;
 box-shadow:10px 14px 0 rgba(0,0,0,.45);outline:4px solid rgba(239,230,210,.75)}}
.panel::after{{content:"";position:absolute;inset:0;border-radius:10px;background:repeating-linear-gradient(0deg,rgba(0,0,0,.025) 0 2px,transparent 2px 5px);pointer-events:none}}
.tabs{{position:absolute;left:760px;top:70px;display:flex;gap:10px}}
.tab{{padding:12px 26px 16px;background:#cdbf9e;border:4px solid {INK};border-bottom:none;border-radius:12px 12px 0 0;font:400 26px Anton,sans-serif;color:#4a3a2e;letter-spacing:1px}}
.tab.on{{background:#efe4c8;color:{INK};transform:translateY(4px)}}
.wallet{{position:absolute;right:80px;top:66px;padding:10px 22px;background:#f4d65a;border:4px solid {INK};border-radius:30px;font:400 32px Anton,sans-serif;color:{INK};box-shadow:4px 6px 0 rgba(0,0,0,.4)}}
.wallet small{{font:700 15px Roboto,sans-serif;letter-spacing:1px}}
.grid{{position:absolute;left:792px;top:160px;display:grid;grid-template-columns:repeat(4,240px);gap:18px 22px}}
.card{{position:relative;width:240px;height:330px;background:#fbf5e4;border:4px solid {INK};border-radius:10px;box-shadow:4px 6px 0 rgba(0,0,0,.3);overflow:hidden}}
.card.sel{{outline:6px solid #f4d65a;transform:translateY(-6px) rotate(-1deg);box-shadow:8px 12px 0 rgba(0,0,0,.35)}}
.card .pic{{position:absolute;left:10px;right:10px;top:34px;height:186px;display:flex;align-items:flex-end;justify-content:center;background:radial-gradient(ellipse at 50% 70%,#e6dcc2,#d8ccae);border-radius:6px}}
.card .pic img{{max-width:100%;max-height:100%}}
.card .tier{{position:absolute;left:0;top:0;right:0;height:30px;display:flex;align-items:center;padding-left:12px;font:400 17px Anton,sans-serif;color:#f4ecd2;letter-spacing:2px}}
.card .nm{{position:absolute;left:12px;right:8px;top:228px;font:400 22px/1.05 Anton,sans-serif;color:{INK}}}
.price{{position:absolute;left:12px;bottom:10px;padding:4px 12px 4px 10px;background:#f4d65a;border:3px solid {INK};border-radius:4px 16px 16px 4px;font:400 22px Anton,sans-serif;color:{INK}}}
.price.free{{background:#d8ccae}}
.price.short{{background:#e3b0a8}}
.state{{position:absolute;right:10px;bottom:12px;font:700 13px Roboto,sans-serif;letter-spacing:1px;color:#3e7a34}}
.state.lock{{color:#a8392f}}
.stamp{{position:absolute;right:12px;top:40px;padding:4px 10px;border:4px solid #3e7a34;color:#3e7a34;font:400 22px Anton,sans-serif;transform:rotate(12deg);background:rgba(251,245,228,.8);border-radius:6px}}
.try{{position:absolute;left:792px;top:886px;width:1020px;font:500 22px Roboto,sans-serif;color:{INK}}}
.try b{{font-family:Anton,sans-serif;font-weight:400;font-size:26px;letter-spacing:.5px}}
.plaque{{position:absolute;background-size:100% 100%;display:flex;align-items:center;justify-content:center;font:400 34px Anton,sans-serif;color:{INK}}}
.arrow{{position:absolute;width:64px;height:90px;display:flex;align-items:center;justify-content:center;font:400 60px Anton,sans-serif;color:#f4d65a;background:#5b3d2c;border:4px solid {INK};border-radius:12px;box-shadow:4px 6px 0 rgba(0,0,0,.4)}}
.lbl{{font:400 24px Anton,sans-serif;color:#efe6cf;letter-spacing:1px;text-shadow:0 2px 2px #000}}
"""

def B(x, y, img, w, h, text, fg, size=32, src=U):
    return f'<div class="pbtn" style="left:{x}px;top:{y}px;width:{w}px;height:{h}px;background-image:url({src}{img}.png);color:{fg};font-size:{size}px">{text}</div>'

def card(pic, name, tier, price, wallet, state="", sel=False, stamp=""):
    p = "FREE" if price == 0 else cans(price)
    pc = "price free" if price == 0 else ("price short" if price > wallet and state != "OWNED" and state != "WEARING" else "price")
    st = state
    if not st and price > wallet: st = f"NEED {price - wallet} MORE"
    stc = "state lock" if st.startswith("NEED") else "state"
    stp = f'<div class="stamp">{stamp}</div>' if stamp else ""
    return f'''<div class="card{' sel' if sel else ''}"><div class="tier" style="background:{TIER[tier]}">{tier}</div>
<div class="pic"><img src="{pic}" alt="{name}"></div>{stp}<div class="nm">{name.upper()}</div>
<div class="{pc}">{p}</div><div class="{stc}">{st}</div></div>'''

WALLET = 85
out = {o[0]: o for o in items["outfits"]}
grid = "".join([
    card(D + "outfit_default_c2.png", "Bunker Top", "FREE", 0, WALLET, "OWNED"),
    card(D + "outfit_jacket_01_c2.png", "Bunker Jacket 01", "NORMAL", 30, WALLET, "", True),
    card(D + "outfit_jacket_rust_c2.png", "Bunker Jacket, Rust", "NORMAL", 30, WALLET),
    card(D + "outfit_field_c2.png", "Field Jacket", "RARE", 45, WALLET),
    card(D + "outfit_raincoat_c2.png", "Typhoon Raincoat", "RARE", 50, WALLET),
    card(D + "outfit_turtleneck_c5.png", "Cream Turtleneck", "NORMAL", 15, WALLET, "OWNED"),
    card(D + "outfit_sampaguita_c5.png", "Sampaguita Blouse", "NORMAL", 25, WALLET),
    card(D + "outfit_silong_tee_c5.png", "Silong Shelters Tee", "FREE", 0, WALLET, "WEARING", stamp="WEARING"),
])
screen = f'''<div class="wrap"><div class="screen">
<img class="full" src="{D}room_blur.jpg" alt="The bunker, blurred"><div class="shade"></div>
<div class="ab title" style="left:110px;top:40px">DRESS UP</div>
<div class="ab" style="left:112px;top:120px;font:500 20px Roboto,sans-serif;color:#efe6cf">Try anything on in the mirror. Pay in cans you bring home from each game.</div>
<div class="ab" style="left:140px;top:170px;width:520px;height:720px">
 <img class="full" src="{U}mirror_back.png" alt="">
 <div class="ab" style="left:60px;top:155px;width:400px;height:510px;border-radius:50%;overflow:hidden;display:flex;align-items:flex-end;justify-content:center">
  <img src="{D}look_c1_jacket.png" alt="Your avatar in the Bunker Jacket 01" style="width:290px;margin-bottom:-4px"></div>
 <img class="full" src="{U}mirror_glass.png" alt=""><img class="full" src="{D}frame_capiz.png" alt="Capiz shell frame">
</div>
<div class="arrow" style="left:60px;top:470px">‹</div><div class="arrow" style="left:676px;top:470px">›</div>
<div class="plaque" style="left:220px;top:880px;width:360px;height:110px;background-image:url({U}plaque.png)">ANDRE</div>
<div class="ab lbl" style="left:180px;top:996px;width:440px;text-align:center;font-size:20px">CHARACTER 1 OF 6 · CAPIZ FRAME</div>
<div class="tabs"><div class="tab on">CLOTHES</div><div class="tab">ACCESSORIES</div><div class="tab">FRAMES</div><div class="tab">TABLE MAT</div></div>
<div class="wallet">{WALLET}{CAN(34)} <small>CANS</small></div>
<div class="panel"></div>
<div class="grid">{grid}</div>
<div class="try">Trying on: <b>BUNKER JACKET 01</b> · {cans(30, 24)} · you have {cans(WALLET, 24)}</div>
{B(1400, 960, "btn_play", 440, 100, "BUY · " + cans(30, 34), "#f4ecd2", 36)}
{B(1080, 966, "btn_small", 290, 90, "SAVE LOOK", "#f4ecd2", 28)}
{B(780, 966, "btn_quit", 260, 90, "‹ BACK", "#f4ecd2", 28)}
<img class="full" src="{U}screen_frame.png" alt="">
</div></div>'''
write("V3_DressUp.dc.html", page("v3.5: Dress up", 1600, 980, screen + caption(
    "SHOP 1", "DRESS UP / TINDAHAN",
    "Your avatar in the mirror on the left tries on whatever you pick; arrows change character. Tabs: clothes, accessories, mirror frames, table mats. "
    "Cards show tier (Free / Normal / Rare / Holiday, from Rex's sheet), price in CANS (a supplies currency), and OWNED / WEARING / NEED x MORE. BUY spends cans; SAVE LOOK keeps it.",
    "Clothes drawn on each character's own torso\n(3/4, big and thin bodies)"), css=css))

# ---------------- catalog sheet
cat_css = css + f"""
.sheet{{position:relative;width:1600px;background:#2a1f19;padding:36px 40px 40px;box-sizing:border-box}}
.sheet h2{{margin:28px 0 14px;font:400 40px Anton,sans-serif;color:#f4d65a;letter-spacing:1px}}
.sheet h2 small{{font:500 16px Roboto,sans-serif;color:#d8ccb8;letter-spacing:0;margin-left:12px}}
.row{{display:flex;flex-wrap:wrap;gap:16px}}
.it{{width:230px;background:#efe4c8;border:4px solid {INK};border-radius:10px;overflow:hidden;position:relative}}
.it .tier{{height:26px;display:flex;align-items:center;padding-left:10px;font:400 15px Anton,sans-serif;color:#f4ecd2;letter-spacing:2px}}
.it .pics{{display:flex;align-items:flex-end;justify-content:center;gap:6px;height:190px;padding:6px;background:radial-gradient(ellipse at 50% 70%,#e6dcc2,#d2c6a8)}}
.it .pics img{{max-height:100%;max-width:100%}}
.it .nm{{padding:8px 10px 2px;font:400 20px/1.05 Anton,sans-serif;color:{INK}}}
.it .pr{{padding:0 10px 10px;font:700 16px Roboto,sans-serif;color:#4a3a2e}}
.look{{display:flex;gap:20px;align-items:flex-end}}
.look figure{{margin:0;text-align:center;font:500 15px Roboto,sans-serif;color:#d8ccb8}}
.look img{{height:300px;display:block;margin-bottom:6px}}
"""
def it(pics, name, tier, price):
    ims = "".join(f'<img src="{p}" alt="">' for p in pics)
    return f'<div class="it"><div class="tier" style="background:{TIER[tier]}">{tier}</div><div class="pics">{ims}</div><div class="nm">{name.upper()}</div><div class="pr">{"FREE" if price == 0 else cans(price, 18)}</div></div>'

looks = [("look_c1_jacket", "C1 · Bunker Jacket 01 + cheek bandage<br>(your PSD sample)"), ("look_c2_field", "C2 · Field Jacket, cap, round glasses"),
         ("look_c3_hoodie", "C3 · Hoodie, head bandage"), ("look_c4_turtle", "C4 · Turtleneck, half frames, earrings, choker"),
         ("look_c5_polo", "C5 · Navy Polo, beanie"), ("look_c6_blouse", "C6 · Sampaguita Blouse, cat ears")]
html = '<div class="sheet"><h2>SAMPLE LOOKS <small>every outfit fits both body templates; accessories follow each face\'s 3/4 turn</small></h2><div class="look">'
html += "".join(f'<figure><img src="{D}{f}.png" alt="">{t}</figure>' for f, t in looks) + "</div>"
html += '<h2>CLOTHES <small>shown on a big body (C2) and a thin body (C5)</small></h2><div class="row">'
html += "".join(it([D + f"outfit_{o[0]}_c2.png", D + f"outfit_{o[0]}_c5.png"], o[1], o[2], o[3]) for o in items["outfits"]) + "</div>"
html += '<h2>ACCESSORIES <small>head pieces sit on the face; neck pieces on the collar</small></h2><div class="row">'
html += "".join(it([D + f"acc_{a[0]}.png"], a[1], a[2], a[3]) for a in items["accessories"]) + "</div>"
html += '<h2>MIRROR FRAMES <small>frame your avatar in the menu, lobby and results</small></h2><div class="row">'
html += "".join(it([D + f"frame_{f[0]}.png"], f[1], f[2], f[3]) for f in items["frames"]) + "</div>"
html += '<h2>TABLE MATS <small>what lies on your side of the table</small></h2><div class="row">'
html += "".join(it([D + f"mat_{m[0]}.png"], m[1], m[2], m[3]) for m in items["mats"]) + "</div></div>"
write("V3_Catalog.dc.html", page("v3.5: Shop catalog", 1600, 3130, html + caption(
    "SHOP 2", "CATALOG: CLOTHES, ACCESSORIES, FRAMES, MATS",
    "Every item with tier and price in CANS. After each game you bank 1 can per Supply card you held at Sundown, +10 if you reached the bunker, "
    "so a Normal jacket (30) takes about two or three games. "
    "Free: one of each kind to start. Holiday items only sell in their season.",
    "Prices are a first pass:\nchange freely"), css=cat_css))
print("dress boards ok")
