"""v3.4 lobby mockups: (1) the public table browser on a barangay corkboard, (2) the waiting room at the table."""
import sys
sys.path.insert(0, "/home/claude/envgen")
from lib import page, caption, write, GOLD, CHAR, CREAM
INK = "#1e1411"
L = "./v3/lobby/"
css = f"""
.wrap{{position:relative;width:1600px;height:900px;overflow:hidden;flex:none}}
.screen{{position:relative;width:1920px;height:1080px;transform:scale(.8333);transform-origin:0 0;overflow:hidden;background:#000}}
.full{{position:absolute;inset:0;width:100%;height:100%;display:block}}
.ab{{position:absolute}}
.shade{{position:absolute;inset:0;background:radial-gradient(ellipse at 50% 45%,rgba(14,8,6,.35),rgba(14,8,6,.8))}}
.warm{{position:absolute;inset:0;background:rgba(255,168,92,.10);mix-blend-mode:soft-light}}
.pbtn{{position:absolute;background-size:100% 100%;display:flex;align-items:center;justify-content:center;padding-bottom:8px;box-sizing:border-box;
 font-family:Anton,sans-serif;letter-spacing:1px;cursor:pointer;transition:transform .12s}}
.pbtn:hover{{transform:translateY(-3px) rotate(-.6deg)}}
.pbtn span{{text-shadow:0 2px 0 rgba(0,0,0,.35)}}
.title{{left:110px;top:44px;font:400 74px/1 Anton,sans-serif;color:#f4d65a;-webkit-text-stroke:3px #b91c14;paint-order:stroke fill;
 text-shadow:4px 5px 0 #3a0a08;transform:rotate(-1.5deg)}}
.title small{{display:block;font:500 21px Roboto,sans-serif;color:#efe6cf;-webkit-text-stroke:0;text-shadow:0 2px 2px #000;margin-top:8px;letter-spacing:0}}
.signtx{{position:absolute;left:0;right:0;top:46px;text-align:center;font:400 46px/1 Anton,sans-serif;color:{INK};letter-spacing:2px}}
.signtx small{{display:block;font:500 17px Roboto,sans-serif;letter-spacing:1px;margin-top:4px;color:#5a4a3a}}
.note{{position:absolute;width:330px;height:440px;background-size:100% 100%;box-sizing:border-box;padding:62px 34px 0;color:{INK};transition:transform .15s}}
.note:hover{{transform:rotate(0deg) translateY(-6px)!important}}
.note h3{{margin:0;font:400 34px/1.02 Anton,sans-serif;letter-spacing:.5px}}
.note .host{{display:flex;align-items:center;gap:10px;margin:10px 0 12px;font:500 17px Roboto,sans-serif;color:#4a3a2e}}
.note .host img{{width:46px;height:46px;border-radius:50%;border:3px solid {INK};background:#cdbf9e;object-fit:cover}}
.seats{{display:grid;grid-template-columns:repeat(6,36px);gap:6px;margin:4px 0 8px}}
.seat{{width:36px;height:36px;border-radius:50%;border:3px solid {INK};box-sizing:border-box;background:#cdbf9e;overflow:hidden}}
.seat img{{width:100%;height:100%;object-fit:cover}}
.seat.open{{border-style:dashed;background:transparent;opacity:.55}}
.meta{{font:500 16px/1.4 Roboto,sans-serif;color:#4a3a2e}}
.meta b{{font-weight:700;color:{INK}}}
.chip{{display:inline-block;margin:8px 6px 0 0;padding:3px 10px;border:2px solid {INK};border-radius:20px;font:700 13px Roboto,sans-serif;letter-spacing:.5px}}
.stamp{{position:absolute;right:16px;top:96px;padding:6px 14px;border:4px solid #a8392f;color:#a8392f;font:400 28px Anton,sans-serif;transform:rotate(14deg);opacity:.85;border-radius:6px}}
.plus{{font:400 96px/1 Anton,sans-serif;color:#7a6a52;text-align:center;margin-top:24px}}
.arrow{{position:absolute;width:74px;height:110px;display:flex;align-items:center;justify-content:center;font:400 70px Anton,sans-serif;color:#f4d65a;
 background:#5b3d2c;border:4px solid {INK};border-radius:14px;box-shadow:5px 7px 0 rgba(0,0,0,.45);outline:3px solid rgba(239,230,210,.8)}}
.dots{{position:absolute;left:0;right:0;display:flex;justify-content:center;gap:12px}}
.dots i{{width:16px;height:16px;border-radius:50%;border:3px solid {INK};background:#7a5640}}.dots i.on{{background:#f4d65a}}
.bar{{position:absolute;display:flex;align-items:center;gap:14px}}
.lbl{{font:400 22px Anton,sans-serif;color:#efe6cf;letter-spacing:1px;text-shadow:0 2px 2px #000}}
.field{{height:64px;padding:0 20px;display:flex;align-items:center;background:#efe4c8;border:4px solid {INK};border-radius:10px;
 font:500 26px Roboto,sans-serif;color:{INK};box-shadow:inset 0 4px 0 rgba(0,0,0,.12),4px 6px 0 rgba(0,0,0,.4);outline:3px solid rgba(239,230,210,.7)}}
.field.code{{font:400 32px Anton,sans-serif;letter-spacing:6px;color:#8a7a62}}
.upd{{font:500 16px Roboto,sans-serif;color:#d8ccb8;text-shadow:0 2px 2px #000}}
.tag{{position:absolute;width:360px;height:120px;background-size:100% 100%;display:flex;flex-direction:column;justify-content:center;padding-left:84px;box-sizing:border-box;color:{INK}}}
.tag small{{font:700 14px Roboto,sans-serif;letter-spacing:1px}}.tag b{{font:400 46px/1 Anton,sans-serif;letter-spacing:6px}}
.banner{{position:absolute;left:50%;top:26px;translate:-50% 0;width:820px;height:150px;background-size:100% 100%}}
.nametag{{position:absolute;translate:-50% 0;padding:6px 16px;background:#efe4c8;border:3px solid {INK};border-radius:6px;outline:2px solid rgba(239,230,210,.8);
 font:400 24px Anton,sans-serif;color:{INK};letter-spacing:.5px;box-shadow:3px 5px 0 rgba(0,0,0,.4);white-space:nowrap;text-align:center}}
.nametag small{{display:block;font:600 12px Roboto,sans-serif;letter-spacing:1px;color:#6a5a44}}
.nametag.open{{background:rgba(239,228,200,.35);border-style:dashed;color:#efe6cf;text-shadow:0 2px 2px #000}}
.nametag.open small{{color:#efe6cf}}
.host{{}}
.crown{{position:absolute;top:-22px;left:50%;translate:-50% 0;padding:2px 8px;background:#e0a23a;border:2px solid {INK};font:400 13px Anton,sans-serif;border-radius:4px}}
.chair{{position:absolute;translate:-50% 0;width:120px;height:150px;border:4px dashed rgba(239,230,210,.55);border-radius:60px 60px 14px 14px}}
.wait{{position:absolute;left:50%;bottom:170px;translate:-50% 0;font:500 22px Roboto,sans-serif;color:#efe6cf;text-shadow:0 2px 3px #000}}
@keyframes bob{{0%,100%{{transform:translateY(0)}}50%{{transform:translateY(-4px)}}}}
.dots i.on{{animation:bob 1.6s ease-in-out infinite}}
@media (prefers-reduced-motion: reduce){{*{{animation:none!important;transition:none!important}}}}
"""
def B(x, y, img, w, h, text, fg, size=34, src="./v3/ui3/"):
    return f'<div class="pbtn" style="left:{x}px;top:{y}px;width:{w}px;height:{h}px;background-image:url({src}{img}.png);color:{fg};font-size:{size}px"><span>{text}</span></div>'

def seats(filled):
    out = '<div class="seat" style="background:#1e1411"></div>' * len(filled)
    return out + '<div class="seat open"></div>' * (6 - len(filled))

def note(i, x, y, rot, title, host, hc, filled, opened, chips, stamp=""):
    st = f'<div class="stamp">{stamp}</div>' if stamp else ""
    n = len(filled)
    return f'''<div class="note" style="left:{x}px;top:{y}px;transform:rotate({rot}deg);background-image:url({L}notice_{i}.png)">{st}
<h3>{title}</h3><div class="host">Host: <b>{host}</b></div>
<div class="seats">{seats(filled)}</div>
<div class="meta" style="font:400 30px Anton,sans-serif;color:#1e1411;margin-top:2px">{n}/6 PLAYERS</div><div class="meta">Opened {opened}</div>{"".join(f'<span class="chip">{c}</span>' for c in chips)}
{B(10, 316, "btn_join", 300, 96, "JOIN", "#f4ecd2", 32, L)}</div>'''

# ---------- 1. Browser ----------
BX, BY = 180, 196
board = f'''<img class="ab" src="{L}corkboard.png" alt="Corkboard of open tables" style="left:{BX}px;top:{BY}px;width:1560px;height:700px">
<div class="ab" style="left:{BX+370}px;top:{BY-110}px;width:820px;height:150px;background:url({L}sign.png) 0 0/100% 100%">
<div class="signtx">OPEN BUNKERS<small>PUBLIC TABLES · TAP ONE TO JOIN</small></div></div>'''
notes = note(1, BX + 82, BY + 92, -2.5, "BUNKER NI MARCO", "Marco", "c2", ["c2", "c4", "c5"], "2 min ago", [])
notes += note(2, BX + 438, BY + 104, 1.8, "BUNKER NI LIZA", "Liza", "c6", ["c6", "c3", "c1", "c4", "c5"], "6 min ago", [], stamp="1 LEFT")
notes += note(3, BX + 794, BY + 88, -1.2, "BUNKER NI JUN", "Jun", "c4", ["c4"], "just now", [])
notes += f'''<div class="note" style="left:{BX+1150}px;top:{BY+100}px;transform:rotate(2.4deg);background-image:url({L}notice_new.png)">
<h3>OPEN A TABLE</h3><div class="meta">It's named Bunker ni (your name).</div><div style="display:flex;gap:10px;margin:16px 0 12px"><span class="chip" style="background:#1e1411;color:#efe4c8;font-size:18px;padding:6px 18px">PUBLIC</span><span class="chip" style="font-size:18px;padding:6px 18px">PRIVATE</span></div>
<div class="meta">Public: it goes on this board for anyone to join. Friends can still use the code.</div>
{B(10, 316, "btn_tutorial", 300, 96, "OPEN TABLE", INK, 30)}</div>'''
nav = f'''<div class="arrow" style="left:{BX-50}px;top:{BY+290}px">‹</div><div class="arrow" style="left:{BX+1536}px;top:{BY+290}px">›</div>
<div class="dots" style="top:{BY+650}px"><i class="on"></i><i></i><i></i></div>'''
bottom = f'''<div class="bar" style="left:{BX}px;top:950px"><span class="lbl">NAME</span><div class="field" style="width:250px">Andre</div></div>
<div class="bar" style="left:{BX+520}px;top:950px"><span class="lbl">HAVE A CODE?</span><div class="field code" style="width:200px">K7Q__</div>
<div style="position:relative;width:200px;height:84px">{B(0, -4, "btn_small", 200, 90, "JOIN", CREAM, 28)}</div></div>
<div class="bar" style="left:{BX+1160}px;top:950px"><div style="position:relative;width:240px;height:84px">{B(0, -4, "btn_small", 240, 90, "REFRESH", CREAM, 26)}</div>
<span class="upd">Updated 4s ago<br>3 open tables</span></div>'''
screen1 = f'''<div class="wrap"><div class="screen">
<img class="full" src="{L}street_blur.jpg" alt="Street outside the bunker, blurred"><div class="shade"></div><div class="warm"></div>
<div class="ab title">PLAY ONLINE<small>Pick a bunker to join, or open your own.</small></div>
{B(1600, 50, "btn_small", 200, 90, "‹ MENU", CREAM, 28)}
{board}{notes}{nav}{bottom}
<img class="full" src="./v3/ui3/screen_frame.png" alt="">
</div></div>'''
write("V3_LobbyBrowse.dc.html", page("v3.4: Public tables", 1600, 980, screen1 + caption(
    "LOBBY 1", "PUBLIC TABLES: THE CORKBOARD",
    "Public tables are paper notices pinned to a corkboard (your zip's lobby carousel: cards in a row, arrows, one card for opening your own). "
    "Each is 'Bunker ni (host)' with 3/6 PLAYERS and six seat dots; tap the notice or JOIN. Full and started tables are hidden. Private tables: type the host's code at the bottom.",
    "Pages of 3 + 'open a table'\nRefreshes every 6 seconds"), css=css))

# ---------- 2. Waiting room ----------
F = 720
tags = [(290, 640, "MARCO", "READY", "", False), (520, 560, "LIZA", "NOT READY", "", False), (960, 560, "JUN", "READY", "", False)]
nt = "".join(f'<div class="nametag" style="left:{x}px;top:{y}px">{n}<small style="color:{"#3e7a34" if s=="READY" else "#6a5a44"}">{s}</small></div>' for x, y, n, s, _, h in tags)
nt += '<div class="chair" style="left:1400px;top:420px"></div><div class="nametag open" style="left:1400px;top:560px">OPEN SEAT<small>A BOT PLAYS IF EMPTY</small></div>'
nt += '<div class="chair" style="left:1630px;top:560px;width:140px;height:180px"></div><div class="nametag open" style="left:1630px;top:680px">OPEN SEAT<small>A BOT PLAYS IF EMPTY</small></div>'
screen2 = f'''<div class="wrap"><div class="screen">
<img class="full" src="{L}wait_room.jpg" alt="The bunker table with three other players seated"><div class="warm"></div>
<div class="banner" style="background-image:url({L}sign.png)"><div class="signtx">BUNKER NI ANDRE<small>PUBLIC TABLE · 4/6 PLAYERS · YOU ARE THE HOST</small></div></div>
{nt}
<div class="tag" style="left:70px;top:60px;background-image:url({L}code_tag.png)"><small>INVITE CODE</small><b>K7QX2</b></div>
{B(1600, 50, "btn_small", 200, 90, "COPY", CREAM, 28)}
<div class="wait">Waiting for everyone to press READY. You can customize meanwhile.</div>
{B(560, 940, "btn_quit", 260, 96, "LEAVE", CREAM, 32)}
{B(110, 940, "btn_bots", 300, 96, "CUSTOMIZE", INK, 30)}
<div style="opacity:.75">{B(860, 920, "btn_play", 560, 120, "WAITING · 2/3 READY", CREAM, 40)}</div>
<img class="full" src="./v3/ui3/screen_frame.png" alt="">
</div></div>'''
write("V3_LobbyWait.dc.html", page("v3.4: Waiting room", 1600, 980, screen2 + caption(
    "LOBBY 2", "WAITING ROOM: AT THE TABLE",
    "After joining you wait at the actual table: everyone who's in sits in the seat they'll play from (same 6-seat layout as the game, ends behind the corners). "
    "Open seats say a bot plays them. Guests press READY (tags show READY / NOT READY); the host's START unlocks once everyone's ready. CUSTOMIZE opens the mirror to pick your character while you wait. The invite code is on the tag.",
    "Host view, 2 of 3 ready.\nGuests get an I'M READY button"), css=css))
print("lobby boards ok")
