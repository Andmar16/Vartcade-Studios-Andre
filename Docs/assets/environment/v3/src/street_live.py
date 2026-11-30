"""Exports the menu's live street (Nov 30): the base without the moving things, and each mover as its own sprite.
Resources/StreetV3: street_base_live.jpg, street_jeepney, street_wheel, street_rooster, street_cat, street_cat_eyes,
street_cat_tail, street_led (+ the old clouds / crows / laundry). Prints the boxes for RoomArtLayout."""
import json
import outside
import export_game as EG
outside.LIVE = True
base, layers = outside.compose(day=1, parts=True)
d = EG.RES + "StreetV3/"
EG.jpg(base, d + "street_base_live.jpg")
for k in ("jeepney", "wheel", "rooster", "cat", "cat_eyes", "cat_tail", "led"):
    EG.crop_save(layers[k], f"{d}street_{k}.png", k)
print(json.dumps(EG.lay))
# wheel centres in the 1920 x 1080 frame (jeepney at (860, 560) scale 1.15; wheels at local x -96 / 340, y 216)
print("wheels", [(860 + 1.15 * wx, 560 + 1.15 * 216) for wx in (-96, 340)])
