"""Puts the HUD (cards facing their owners, name tags, hand, pile, wheel, dial, buttons) over the six-player rooms."""
import sys, subprocess, contextlib, io
sys.path.insert(0, "/home/claude/envgen/v3")
with contextlib.redirect_stdout(io.StringIO()):
    import game  # css, dial, wheel and hand pieces (also rewrites V3_Game, unchanged)
PROJ = "/home/claude/envd/project/"
FRONTS = ["front_food", "front_water", "front_medicine", "front_entertainment", "front_swap_deck"]

def row_cards(cx, cy, n, tilt, gap=40):
    return "".join(f'<img class="ocard" src="./v3/cards/{FRONTS[(i + cx) % 5]}.jpg" alt="" style="left:{cx + (i - (n - 1) / 2) * gap - 31:.0f}px;'
                   f'top:{cy:.0f}px;transform:rotate({180 + tilt + (i - (n - 1) / 2) * 4:.0f}deg)">' for i in range(n))

def side_cards(cx, cy, n, rot, gap=34):
    """Cards for an end seat: lying along the table, bottoms toward their owner."""
    return "".join(f'<img class="ocard" src="./v3/cards/{FRONTS[(i + cy) % 5]}.jpg" alt="" style="left:{cx - 31:.0f}px;'
                   f'top:{cy + (i - (n - 1) / 2) * gap - 43:.0f}px;transform:rotate({rot + (i - (n - 1) / 2) * 3:.0f}deg)">' for i in range(n))

def tag(x, y, name, n):
    return f'<div class="tag" style="left:{x}px;top:{y}px">{name} <b>· {n}</b></div>'

LAYOUT = {
    "A": dict(cards=row_cards(330, 690, 3, -20) + row_cards(645, 688, 4, -10) + row_cards(960, 684, 5, 0)
              + row_cards(1275, 688, 3, 10) + row_cards(1590, 690, 4, 20),
              tags=tag(330, 600, "LIZA", 3) + tag(645, 600, "ANA", 4) + tag(960, 600, "BOY", 5) + tag(1275, 600, "JUN", 3) + tag(1590, 600, "MIA", 4)),
    "B": dict(cards=side_cards(415, 830, 3, 90) + row_cards(520, 690, 4, -14) + row_cards(960, 684, 5, 0)
              + row_cards(1400, 690, 3, 14) + side_cards(1545, 810, 4, -90),
              tags=tag(300, 690, "LIZA", 3) + tag(520, 600, "ANA", 4) + tag(960, 600, "BOY", 5) + tag(1400, 600, "JUN", 3) + tag(1625, 690, "MIA", 4)),
}

CSS = game.css + """html,body{margin:0;background:#000}.screen{transform:none}*{animation:none!important}.yourturn{opacity:1}"""

def board(k):
    L = LAYOUT[k]
    return f'''<!DOCTYPE html><html><head><meta charset="utf-8"><style>{CSS}</style></head><body><div class="screen">
<img class="full" src="./v3/six/six_{k}.jpg" alt=""><div class="warm"></div><div class="paper"></div>
<div class="hud">{L["cards"]}{L["tags"]}
<img class="pile" src="./v3/cards/back_facedown.jpg" alt="" style="left:690px;top:760px;transform:rotate(-4deg)">
<img class="pile" src="./v3/cards/back_facedown.jpg" alt="" style="left:696px;top:754px;transform:rotate(2deg)">
<img class="pile" src="./v3/cards/front_swap_deck.jpg" alt="" style="left:930px;top:770px;transform:rotate(8deg)">
{game.wheel_svg()}<div class="hand">{game.hand}</div>{game.dial_svg()}
<div class="info">DAY 3 OF 10<small>Sundown in 8 days · your turn · 6 players</small></div>
<div class="plate btn" style="right:120px;top:30px;width:56px">II</div><div class="plate btn" style="right:36px;top:30px;width:56px">☰</div>
<div class="plate btn hot" style="right:40px;bottom:210px;width:200px;color:#f4d65a">PLAY CARD</div>
<div class="plate btn" style="right:40px;bottom:140px;width:200px">TRADE</div>
<div class="plate btn" style="right:40px;bottom:70px;width:200px">END TURN</div>
<div class="yourturn">YOUR TURN</div></div></div></body></html>'''

if __name__ == "__main__":
    for k in sys.argv[1:] or ["A", "B"]:
        open(PROJ + f"_six_{k}.html", "w").write(board(k))
        subprocess.run(["google-chrome", "--headless=new", "--no-sandbox", "--disable-gpu", "--hide-scrollbars", "--window-size=1920,1080",
                        "--virtual-time-budget=1500", f"--screenshot={PROJ}v3/six/game6_{k}.png", f"file://{PROJ}_six_{k}.html"],
                       stderr=subprocess.DEVNULL, timeout=90)
        print("ok", k)
