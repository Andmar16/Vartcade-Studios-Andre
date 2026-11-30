"""v3.6 Sundown results: a paper-puppet curtain call.
Winners: inside the bunker under the lamp (1 winner = LONE SURVIVOR, 2 winners = SURVIVORS).
Losers: out on the street at Sundown, in front of the shut hatch, with the winners' photos pinned up."""
import sys
from PIL import Image, ImageFilter, ImageEnhance
sys.path.insert(0, "/home/claude/envgen")
from lib import page, caption, write
V = "/home/claude/envd/project/v3/"
D = "./v3/dress/"
W3 = "./v3/win/"
U = "./v3/ui3/"
L = "./v3/lobby/"
INK = "#1e1411"
import os
os.makedirs(V + "win", exist_ok=True)

# backgrounds: the warm room (blurred a touch for depth), the street at Sundown (blurred, reddened)
room = Image.open("/home/claude/vartcade-studios-andre/Assets/_Project/Resources/RoomV3/room_peaceful.jpg").convert("RGB").resize((1920, 1080), Image.LANCZOS).filter(ImageFilter.GaussianBlur(3))
room.save(V + "win/bg_inside.jpg", quality=88)
st = Image.open(V + "street_d9.jpg").convert("RGB").resize((1920, 1080), Image.LANCZOS).filter(ImageFilter.GaussianBlur(2.5))
st = ImageEnhance.Color(st).enhance(0.8)
st.save(V + "win/bg_outside.jpg", quality=88)
# losers look worn: a little faded and dusty
for f, out in (("look_c3_hoodie", "lose_c3"), ("look_c5_polo", "lose_c5"), ("look_c6_blouse", "lose_c6")):
    im = Image.open(V + "dress/" + f + ".png").convert("RGBA")
    rgb = ImageEnhance.Color(im.convert("RGB")).enhance(0.55)
    rgb = ImageEnhance.Brightness(rgb).enhance(0.82)
    o = rgb.convert("RGBA"); o.putalpha(im.getchannel("A")); o.save(V + "win/" + out + ".png")
# polaroid heads of the winners
for f, out in (("look_c1_jacket", "head_c1"), ("look_c2_field", "head_c2")):
    im = Image.open(V + "dress/" + f + ".png"); w, h = im.size
    im.crop((0, 0, w, int(h * 0.62))).save(V + "win/" + out + ".png")

css = f"""
.wrap{{position:relative;width:1600px;height:900px;overflow:hidden;flex:none}}
.screen{{position:relative;width:1920px;height:1080px;transform:scale(.8333);transform-origin:0 0;overflow:hidden;background:#000}}
.full{{position:absolute;inset:0;width:100%;height:100%}}
.ab{{position:absolute}}
.pbtn{{position:absolute;background-size:100% 100%;display:flex;align-items:center;justify-content:center;padding-bottom:8px;box-sizing:border-box;font-family:Anton,sans-serif;letter-spacing:1px}}
.sign{{position:absolute;left:50%;top:22px;translate:-50% 0;width:900px;height:164px;background-size:100% 100%;text-align:center}}
.sign b{{display:block;margin-top:44px;font:400 60px/1 Anton,sans-serif;color:{INK};letter-spacing:2px}}
.sign small{{display:block;margin-top:6px;font:500 18px Roboto,sans-serif;color:#5a4a3a;letter-spacing:1px}}
.glow{{position:absolute;left:50%;top:120px;width:1300px;height:1000px;translate:-50% 0;background:radial-gradient(ellipse at 50% 30%,rgba(255,214,140,.55),rgba(255,190,110,.16) 45%,transparent 70%);mix-blend-mode:screen}}
.vig{{position:absolute;inset:0;background:radial-gradient(ellipse at 50% 55%,transparent 40%,rgba(10,5,3,.75))}}
.red{{position:absolute;inset:0;background:linear-gradient(180deg,rgba(200,60,30,.35),rgba(60,10,10,.55));mix-blend-mode:multiply}}
.floor{{position:absolute;left:0;right:0;bottom:0;height:170px;background:linear-gradient(180deg,transparent,rgba(10,5,3,.85))}}
.pup{{position:absolute;bottom:262px;filter:drop-shadow(10px 12px 0 rgba(0,0,0,.4))}}
.spot{{position:absolute;bottom:236px;height:90px;border-radius:50%;background:radial-gradient(ellipse,rgba(255,220,150,.55),transparent 70%)}}
.plate{{position:absolute;bottom:150px;width:360px;height:118px;translate:-50% 0;background-size:100% 100%;text-align:center}}
.plate b{{display:block;margin-top:16px;font:400 34px/1 Anton,sans-serif;color:{INK}}}
.plate small{{display:block;margin-top:5px;font:700 15px Roboto,sans-serif;color:#2a1c14}}
.ribbon{{position:absolute;padding:10px 30px 14px;background:#b8322a;color:#f4d65a;font:400 34px Anton,sans-serif;letter-spacing:2px;border:4px solid {INK};box-shadow:5px 7px 0 rgba(0,0,0,.4);transform:rotate(-4deg)}}
.reward{{position:absolute;right:70px;top:230px;width:300px;padding:18px 22px;background:#efe4c8;border:4px solid {INK};border-radius:10px;box-shadow:6px 8px 0 rgba(0,0,0,.4);font:500 18px/1.5 Roboto,sans-serif;color:{INK};transform:rotate(1.5deg)}}
.reward h4{{margin:0 0 6px;font:400 26px Anton,sans-serif;letter-spacing:1px}}
.reward .pts{{font:400 46px Anton,sans-serif;color:#3e7a34}}
.out{{position:absolute;left:70px;top:230px;width:330px;padding:16px 20px;background:rgba(20,12,9,.82);border:3px solid #6a4a3a;border-radius:10px;color:#e8dcc6;font:500 16px/1.45 Roboto,sans-serif}}
.out h4{{margin:0 0 8px;font:400 24px Anton,sans-serif;color:#e07a5f;letter-spacing:1px}}
.out .who{{display:flex;justify-content:space-between;border-top:1px solid rgba(255,255,255,.12);padding:6px 0}}
.out .who b{{font:400 20px Anton,sans-serif;color:#f4e9d8;letter-spacing:.5px}}
.stampbig{{position:absolute;padding:8px 26px;border:8px solid #c0392b;color:#c0392b;font:400 84px Anton,sans-serif;letter-spacing:4px;transform:rotate(-8deg);border-radius:10px;background:rgba(240,230,210,.12)}}
.polaroid{{position:absolute;width:200px;padding:12px 12px 46px;background:#f6f0e2;border:3px solid {INK};box-shadow:6px 8px 0 rgba(0,0,0,.45)}}
.polaroid img{{width:100%;display:block;background:radial-gradient(ellipse at 50% 60%,#ffd58a,#c98a4a)}}
.polaroid span{{position:absolute;left:0;right:0;bottom:8px;text-align:center;font:400 24px Anton,sans-serif;color:{INK}}}
.pin{{position:absolute;top:-12px;left:50%;width:24px;height:24px;margin-left:-12px;border-radius:50%;background:#b8322a;border:3px solid {INK}}}
.dust{{position:absolute;inset:0;background-image:radial-gradient(rgba(240,200,160,.35) 1px,transparent 1.6px);background-size:46px 38px;opacity:.5}}
"""

def B(x, y, img, w, h, text, fg, size=34):
    return f'<div class="pbtn" style="left:{x}px;top:{y}px;width:{w}px;height:{h}px;background-image:url({U}{img}.png);color:{fg};font-size:{size}px">{text}</div>'

def plate(cx, name, why):
    return f'<div class="plate" style="left:{cx}px;background-image:url({U}plaque.png)"><b>{name}</b><small>{why}</small></div>'

def outside_list(rows):
    r = "".join(f'<div class="who"><b>{n}</b><span>{w}</span></div>' for n, w in rows)
    return f'<div class="out"><h4>DIDN\'T MAKE IT</h4>{r}</div>'

CAN = ('<svg width="40" height="40" viewBox="0 0 24 24" style="vertical-align:-6px;margin-left:6px">'
       '<ellipse cx="12" cy="17" rx="10" ry="4.5" fill="#8e8e86" stroke="#1e1411" stroke-width="1.6"/>'
       '<rect x="2" y="8" width="20" height="9" fill="#c33a2c"/><path d="M2 8v9M22 8v9" stroke="#1e1411" stroke-width="1.6"/>'
       '<rect x="2" y="11" width="20" height="3.2" fill="#f4e7c4"/>'
       '<ellipse cx="12" cy="8" rx="10" ry="4.5" fill="#d4d2c8" stroke="#1e1411" stroke-width="1.6"/>'
       '<path d="M15 6.5l3-2.2" stroke="#1e1411" stroke-width="1.6" stroke-linecap="round"/></svg>')
def reward(title, pts, lines):
    return f'<div class="reward"><h4>{title}</h4><div class="pts">+{pts}{CAN}</div>{lines}</div>'

buttons_win = B(560, 960, "btn_small", 300, 92, "MAIN MENU", "#f4ecd2", 30) + B(900, 944, "btn_play", 460, 112, "PLAY AGAIN", "#f4ecd2", 42)
buttons_lose = B(560, 960, "btn_small", 300, 92, "MAIN MENU", "#f4ecd2", 30) + B(900, 944, "btn_play", 460, 112, "REMATCH", "#f4ecd2", 42)

def inside(body):
    return f'''<div class="wrap"><div class="screen"><img class="full" src="{W3}bunker_inside.jpg" alt="Inside the concrete bunker">
<div class="glow"></div><div class="vig"></div><div class="floor"></div>{body}
<img class="full" src="{U}screen_frame.png" alt=""></div></div>'''

# ---------- 1 winner
one = f'''<div class="sign" style="background-image:url({L}sign.png)"><b>SAFE IN THE BUNKER</b><small>DAY 10 · SUNDOWN · THE HATCH IS SHUT</small></div>
<div class="spot" style="left:640px;width:640px"></div>
<img class="pup" src="{D}look_c1_jacket.png" alt="Andre, the lone survivor" style="left:785px;height:560px">
<div class="ribbon" style="left:1120px;top:300px">LONE SURVIVOR</div>
{plate(960, "ANDRE · YOU", "Held the Bunker Key")}
{outside_list([("MARCO", "2 of 3 Supply kinds"), ("JUN", "no Water"), ("LIZA", "no Medicine")])}
{reward("CANS BROUGHT HOME", 12, "Reached the bunker · 10<br>1 per Supply card kept · 2")}
{buttons_win}'''
write("V3_Win1.dc.html", page("v3.6: Results, 1 winner", 1600, 980, inside(one) + caption(
    "RESULTS 1", "ONE WINNER: LONE SURVIVOR",
    "Inside the concrete bunker (R-A, redone), under the lamp: the winner takes a curtain call in their outfit, on a name plate saying why they got in. "
    "The side list names who didn't make it and why; the right card counts the cans you bring home (the shop currency). Music: 'Sundown'.",
    "Everyone sees this screen; whoever\ndidn't make it finds YOU in the list"), css=css))

# ---------- 2 winners
two = f'''<div class="sign" style="background-image:url({L}sign.png)"><b>SAFE IN THE BUNKER</b><small>DAY 10 · SUNDOWN · 2 SEATS, BOTH TAKEN</small></div>
<div class="spot" style="left:470px;width:980px"></div>
<img class="pup" src="{D}look_c1_jacket.png" alt="Andre" style="left:530px;height:520px">
<img class="pup" src="{D}look_c2_field.png" alt="Marco" style="left:1000px;height:520px">
<div class="ribbon" style="left:820px;top:270px">SURVIVORS</div>
{plate(700, "ANDRE · YOU", "Held the Bunker Key")}
{plate(1180, "MARCO", "Food, Water, Medicine")}
{outside_list([("JUN", "2 of 3 Supply kinds"), ("LIZA", "the bunker was full")])}
{reward("CANS BROUGHT HOME", 12, "Reached the bunker · 10<br>1 per Supply card kept · 2")}
{buttons_win}'''
write("V3_Win2.dc.html", page("v3.6: Results, 2 winners", 1600, 980, inside(two) + caption(
    "RESULTS 2", "TWO WINNERS: SURVIVORS",
    "Same stage, two winners side by side, each with their reason. The bunker always has 2 seats, at any table size. "
    "Each winner sees 'YOU' on their own plate.",
    "Seat order: Key holder first,\nthen most Supply"), css=css))

print("victory boards ok")
