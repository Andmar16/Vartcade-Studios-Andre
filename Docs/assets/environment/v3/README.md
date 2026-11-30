# Environment v3.2 (Nov 26): the picked look

Andre's picks from the Environment Drafts canvas, combined and redrawn by Claude. Not in the game yet:
these are the approved-direction drafts, built in layers so the same pictures can go into Unity (checklist E05-E08).

## What was picked
- **Room:** R-B (Filipino home bunker) with R-A's steel shelf, poster and pipes and R-C's portrait, children's
  drawings and peeling wallpaper. Spider web, crows on the wire, tally marks, card-art labels (Millenium Tuna,
  Peak, First Aid), the shelf empties over the 10 days.
- **Outside / menu:** M-A Filipino street (sari-sari store, jeepney, rooster, Silong billboard, houses with laundry,
  water tank on a roof platform, bunker hatch).
- **Props:** P01-P20, redrawn (proper jeepney and tandang).  **Motion:** A01-A10.  **Light:** L1-L5 built in.
- **Pixel details:** X01-X12 at 3 px cells (1080p).  **Overlays:** OV3, OV7, OV8 + OV10 (new warm balance).
- **Rondo:** each of the 8 results changes both scenes.

## Style rules (v3.2)
- Thin, sketchy ink (2-3 px at 1080p) with a faint second pass; grime, drips, rust and paper grain.
- Paper cut-out 2.5D (Paper Mario feel): every object has a pale paper edge and a soft shadow on the surface
  behind it; seated characters are turned slightly toward the middle; print-dot (halftone) shading in dark areas.
  Things painted or scratched on a wall (web, crack, tally, stains) get no paper edge.
- Cast: dark grey long-sleeved top by default; brass paper-fastener at the shoulder joint.
- Table: smaller (far edge y = 650 at 1080p, x 420-1500), banig mat in the middle, scratches, rings, spill, candle.

## Files
- `renders/` room and street for Day 1 / 5 / 9, Night and each Rondo result (1280x720 JPG previews).
- `props/` P01-P20 as transparent PNGs (400x300).
- `src/` the Python that draws everything (SVG drawn in code, rendered with cairosvg, textures in numpy).
  Paths inside point at Claude's workspace; change `OUT`, `CAST` and `ROOT` to rebuild elsewhere.
  `python3 room.py d1 night tornado` renders states; `python3 room.py hero` exports the moving layers.

## Canvas
"10 Days to Sundown: Environment Drafts" (claude.ai artifact), right-hand v3 column: THE GAME (20 s loop),
Main menu, Dial + wheel, Room/Street (moving), states, props, pixel, overlays, cast.

## Menu UI kit (v3.3, Nov 26)
`ui/` holds the main-menu pieces, drawn in the same paper style, after the zip's button references:
- `btn_play` (brick), `btn_bots` (cream), `btn_tutorial` (gold), `btn_shop` (teal): paper buttons with a bevel,
  a darker lip, brass rivets and a pale cut edge. `btn_small` and `btn_quit`: wood plank buttons.
  For Unity, 9-slice them with about 40 px borders so the rivets stay in the corners.
- `mirror_back` + `mirror_glass` + `mirror_frame`: the vanity mirror the avatar looks out of (the glass is an
  ellipse 400 x 510 centred at 260, 410 in the 520 x 720 frame). `plaque`: the name plate.
- `shop`: TINDAHAN stall with 8 locked slots (no clothing yet).
- `screen_frame`: 1920 x 1080 wooden frame with brass corners, inner shadow and a slight vignette; see-through middle.

## In the game (Nov 26, v3.3)
Approved by Andre and added to the branch. Everything falls back to the older code-drawn look if a sprite is missing.

| Where | What | Code |
|---|---|---|
| `Resources/RoomV3` | 12 painted room backdrops (Day 1-3, 4-7, 8+, Night, 8 Rondo results) + table, lamp, fan blades, spider (day and night) | `TableRoom.BuildArtRoom` |
| `Resources/StreetV3` | menu street + clouds, crows, laundry | `StreetBackdrop` |
| `Resources/UI3` | paper buttons (9-sliced), mirror, plaque, shop, screen frame | `MainMenuController` (art mode) |
| `Resources/Dial` | day/night porthole: disc, horizon, frame, tick | `DayNightDial` (top bar) |
| `Resources/Wheel` | Rondo wheel face, two bulb rims, hub, pointer | `RondoDial.BuildArt` |
| `Resources/Overlays` | OV7 paper, OV3 dusk, OV8 night (+ OV10 warm in code) | `ScreenOverlays`, Settings > Screen filters |
| `Resources/Puppets` | cast parts with a paper edge; each part casts a hard paper shadow | `Puppet` |

Layout changes: the table's far edge is now y = 650 (was 556), seats at x 520 / 960 / 1400, puppets 400 px tall
(were 300), side seats turned slightly in. The positions of the separate pieces are in `RoomArtLayout.cs`,
written by `src/export_game.py`. To re-export: `python3 export_game.py room|street|ui|dial|wheel|overlays`.

## Five and six players (Nov 29): Option B picked

![6 players](renders/six_players/six_players_B_in_play.jpg)

The scene only had zones for 3 opponents, so players 5 and 6 had no seat. Now up to 5 opponents sit at the table.
Option B was picked over A (one long back row, `six_players_A_not_picked.jpg`).

| Opponents | Seats after you, in turn order (going round to your left) |
|---|---|
| 1-3 | back left (520), back middle (960), back right (1400), as before |
| 4 | left end, back left, back right, right end |
| 5 | left end, back left, back middle, back right, right end |

- **End seats** stand at x 290 / 1630 with their feet at y 900, 430 px tall, turned in. They sit *behind* the
  table like everyone else; the table's corners cover their laps, so no extra art is needed.
- **Their cards** lie on the table's end in front of them, turned sideways toward their owner (z 270 left, 90 right).
  Name tag and cards: left zone centred (330, 830), right zone (1470, 830).
- **Code:** `TableRoom.Spot`, `SpotFor`, `PlaceZone`, `CardFacing`, `SeatPuppet(Spot, seat)`. `TableRoom` copies the
  scene's `PlayerRight` zone as `PlayerSeat4` and `PlayerSeat5` in `Awake`; each zone moves to its spot once it
  knows how many are playing (`PlayerZoneController.PlaceAtSpot`). Empty seats show nothing.
- **To check in Unity:** the right end seat sits close to the action buttons and the Rondo wheel; the end zones'
  card rows at 150 px tall; 4- and 5-player games, not just 6.
- Mockups: `src/six.py` (room) and `src/six_board.py` (HUD on top).

## Lobby v3.4 (Nov 30): open bunkers and the waiting room

![Lobby 1](renders/lobby/lobby1_open_bunkers.png)
![Lobby 2](renders/lobby/lobby2_waiting_room.png)

Decisions (Andre, Nov 30): English labels; every table is named **Bunker ni (host)**; full and started tables are hidden;
players can customize while waiting; guests must press **READY** before the host can start.

- **Open bunkers** (`LobbyV3`, browse): public tables are paper notices on a corkboard over the street, 3 per page plus an
  *Open a table* notice (Public = listed on the board, Private = code only; both get a code). Each notice shows
  *Bunker ni (host)*, *Host: (name)*, six seat dots and **3/6 PLAYERS**; tap the notice or JOIN. Bottom bar: name,
  *Have a code?* + JOIN, REFRESH. The list refreshes every 6 s (the service rate-limits queries).
- **Waiting room** (`LobbyV3`, wait): the real table (`RoomV3`), everyone else seated on the 6-seat layout
  (`TableRoom.SpotFor(k, 5)`), name tags with HOST / READY / NOT READY, open spots say a bot plays them. Invite code on
  the tag + COPY. Guests: **I'M READY** (tap again to undo). Host: **START GAME** unlocks when every guest is ready
  (`SessionManager.EveryoneReady`; `StartGame` also refuses otherwise). **CUSTOMIZE** opens the mirror: pick one of the
  six characters; outfit slots are locked until the shop.
- **Look in game:** your pick is saved (`PlayerLook.Saved`) and shared as the player property `look`; puppets at the
  table and in the main-menu mirror use it. Bots and players who haven't picked keep their seat's character, so a bot
  can share a character with a player (fix later if it matters).
- **Code:** `SessionManager` (public/private, `FindOpenTablesAsync`, `JoinTableAsync`, `SetReadyAsync`, `SetLookAsync`),
  `LobbyV3.cs`, `PlayerLook.cs`, `Puppet.Create(..., look)`, `TableRoom.SpotPose`. `LobbyController` hands over to
  `LobbyV3` when `Resources/Lobby` exists; its old layout (fallback) also got a READY button.
- **Art:** `Resources/Lobby` (corkboard, notice_1-3, notice_new, sign, code_tag, btn_join). Sources: `src/lobby.py`,
  `src/lobby_board.py`.
- **To check in Unity:** compile; two devices (Multiplayer Play Mode): public table appears on the other's board within
  ~6 s, join by tapping, READY gating, look shows on both; private table never appears on the board; join by code.

## Dress Up shop v3.5 (Nov 30): clothes, accessories, frames, mats, paid in CANS

![Dress up](renders/shop/dress_up.jpg)
![Sample looks](renders/shop/sample_looks.jpg)

Decisions (Andre, Nov 30): the clothes are paper cut-outs that follow each character's 3/4 turn (curves, fabric texture,
pixel-dither shading, halftone, paper rim); the currency is **CANS** (a supplies currency, not points).

- **Art:** every outfit is drawn on each of the six torsos and arms (`src/dress2.py`): each row of the body is treated as
  a slice of a cylinder turned to the viewer's left, so prints, numbers, zips and pockets squash toward the far side and
  hems and collars curve round the body. Head pieces follow the eyes and the top of each head; neck pieces follow the
  collar. `src/export_dress.py` writes `Resources/Dress`: `Outfits/{outfit}_{cN}_torso|arm` (same size as the bare
  sprite), `Acc/{acc}_{cN}` (head pieces = head sprite padded 35 px left, right and top; neck pieces = torso size),
  `Thumbs`, `Frames`, `Mats`, `can`. PNGs are palette-quantized to keep the repo small (~5 MB).
- **Items and prices** (`Wardrobe.cs`, first pass): 11 outfits, 14 accessories (one per slot: eyes, head, face, ears,
  neck), 6 mirror frames, 6 table mats. Tiers Free / Normal / Rare / Holiday (Holiday sells Oct-Jan).
- **CANS:** after each game you bank 1 can per real Supply card held at Sundown, +10 for a bunker seat
  (`Wardrobe.CansFor`). A Normal jacket (30) is about two or three games. Saved in PlayerPrefs (`TDTS.Cans`,
  `TDTS.Owned`, `TDTS.Wear`).
- **Screen:** `DressUpScreen.cs` (board V3_DressUp): mirror with your puppet trying things on, character arrows, tabs,
  pages of 8 cards (tier, picture, price, OWNED / WEARING / NEED x MORE), BACK / SAVE LOOK / BUY. Opened from the
  main-menu stall (now open, shows your cans) and from WARDROBE in the lobby's CUSTOMIZE.
- **Wearing it:** `Puppet.Dress(Wardrobe.Look)` swaps the torso and arm art and adds head and neck pieces (they move
  with the head). What you wear is shared online as the player property `wear` ("outfit;acc+acc;frame;mat",
  `PlayerLook.WearFor`). Your frame goes round the mirror; your table mat lies over the banig in the middle of the
  table (you see your own).
- **Known:** puppets facing right are mirrored cut-outs, so a printed "01" or "SILONG" reads backwards on them.

## The ending v3.6 (Nov 30): the count, then the bunker

![Ending frames](renders/ending/ending_frames.jpg)

Decisions (Andre, Nov 30): no abrupt end; flip every player's cards one by one counting Supply and Trash; a flashier
moment for the Bunker Key; the winners stand in the bunker with a side list of who didn't make it; **the bunker always
has 2 seats** (any table size: `GameManager.BunkerSeats`).

`GameOverController.cs` (board V3_Ending): SUNDOWN title (gong) → THE COUNT: columns per player with portrait, hand fan,
SUPPLY / TRASH / KINDS and the four kind pips; cards flip one at a time (≈12 s total, SKIP speeds it up) → a Bunker Key
flies to the centre with rays, flash, shake, BUNKER KEY! stamp and sparkles (`key_reveal`) → verdict stamps in seat
order (SEAT 1, SEAT 2, BUNKER FULL, TIED, x OF 3 KINDS) → the hatch doors slam (`hatch_shut`) → inside the bunker:
winners on plaques (LONE SURVIVOR / SURVIVORS), DIDN'T MAKE IT list with reasons, CANS BROUGHT HOME counted up
(`can_tick`), MAIN MENU / PLAY AGAIN (online: LEAVE TABLE). Online, the host turns every hand over at Sundown
(`CardSnapshot.Revealed`) so clients can watch the count. The old LOCKED OUT screen is dropped.
Sources: `src/ending.py`, `src/victory.py`, `src/dress_board.py`.

**To check in Unity:** compile; buy and save a look from the main menu and from the lobby; puppets at the table wear it
(also on a second device); play to Sundown offline and online (key holder, bunker full, tie); cans go up by the shown
amount.

## Fixes and a living menu (Nov 30, evening)

![Winners in the concrete bunker](renders/ending/winners_two.jpg)

- **Collars:** the jackets' stand collars (the jumpsuit "turtlenecks") now wrap the whole neck, so no skin shows beside
  them on any body (`neck_wrap` in `src/dress2.py`). ![collars](renders/shop/fix_collars.jpg)
- **Headband / cat ears:** a plain curved band set into the hair, no longer tracing C6's heart-shaped hairline.
- **Cheek bandage:** redrawn after Andre's PSD sample: a slanted plaster with a shorter strip across it, pad and blood
  spot in the middle, on the near cheek, clipped to the head. ![fixes](renders/shop/fix_headband_bandage.jpg)
- **The bunker (ending):** the winners now stand in a separate concrete bunker, the v1 R-A "Concrete bunker" redone in
  the v3 paper style: curved vault, ribs and bolts, pipes, hanging lamp, full supply shelves, bunk bed, WARNING / STAY
  INSIDE poster, the round vault door (shut), sandbags and water drums (`src/bunker.py` ->
  `Resources/RoomV3/bunker_inside.jpg`). Used by `GameOverController` and the result boards.
- **Studio intro:** `StudioIntro.cs` plays `StreamingAssets/Intro/studio_intro.mp4` once per launch over the main menu
  (any click / key / tap skips; music and street sounds wait, then fade in). The team's Intro_Studio.mp4 was only
  adjusted for loudness (-13.9 LUFS peaking at 0 dB, brought to -16 LUFS / -2.4 dB to sit with the game's music), a
  short audio fade at the end, and re-encoded H.264 Main + AAC 48 kHz with fast start. Only plays when the game starts
  on the MainMenu scene.
- **Living menu street** (`StreetBackdrop.cs`, `src/street_live.py`, preview: `src/menu_preview.py`): the jeepney,
  rooster, cat and BUKAS sign are now their own sprites. The jeepney loops: idles (shake, exhaust puffs), honks, drives
  off left, comes back from the right and brakes (`jeep_idle`, `jeep_horn`, `jeep_leave`, `jeep_arrive`); the rooster
  pecks or crows (`rooster_crow`); the cat swishes its tail, blinks and meows (`cat_meow`); the BUKAS LED blinks; the
  hatch lamp flickers (`lamp_buzz`); litter blows across the road (`paper_rustle`); a dog and a tricycle are heard far
  off (`dog_far`, `tricycle_far`). Reduce motion keeps everything still.

## The cast, textured; the headband as a semicircle (Nov 30, late)

![Cast textured](renders/shop/cast_textured.jpg)

- **Skin and hair** now get the same paper treatment as the clothes (`src/skin.py`, reading the untouched originals
  kept outside the repo): rounded light from the near side (from the silhouette's distance field), a warm mottle,
  stepped 3 px dither in the shade, halftone dots, paper fibre. Hair gets long strand texture and a sheen band on the
  lit crown. Skin is told from hair by each character's own skin colour (`cast_layout.json`), so C4's auburn hair
  stays hair. Line art is never painted over.
- **Eyes:** off-white with a shadow under the upper lid and darker corners; the iris (found as the dark pixels with
  eye-white on both sides, so the lid line is left alone) is redrawn in the character's eye colour, lighter at the
  bottom with a dark rim, a pupil and a catch-light. The blink lids in `Puppet.cs` are a shade darker to match.
- **The default Bunker Top** gets the shop clothes' canvas treatment in its own grey.
- **Headband / cat ears:** a plain semicircle sized to each head (side to side, ends at the top of the forehead, top
  just inside the crown, under C6's hair dip).

## Merged with the team beta (Dec 1)

`update-layout` now includes `feature/feedback-and-public-lobby` (24 commits, to 3ad5825, Nov 26). Andre picked
"merge the beta into ours" and "2 seats, or 3 with 5-6 players".

**Rules now (from the beta):** one Night action; peeks are free and optional; a 10 s pause after your Night action;
Swap lets you pick which of their cards you take; a used Morning card is discarded. **Seats:** 2, or 3 with 5-6
players (`GameManager.BunkerSeatsFor`, the balance report's rule h). The Sundown reveal and our ending stay.

**How the seven conflicts were settled**

| File | Kept |
|---|---|
| SessionManager | The beta's Relay retry (Singapore first), public list and Quick Play; our "Bunker ni ..." names, READY, look and wear. Both lobbies' calls are there. |
| TableRoom | The beta's table (board layout, RoomProps, RoomLife, TableInput, RondoOverlay); ours added on top: seats 4-5, the shop mat, look and wear on the puppets, the lamp creak. |
| PlayerZoneController | The beta's cards-on-the-table spots, drag targets, hop/flinch; ours: 4-5 opponents and look/wear. |
| Puppet | The beta's puppet (suit number, hop, flinch, thinking, look-at); ours: the chosen character and `Dress`. |
| LobbyController | The beta's board-02 lobby as the fallback; it still hands over to LobbyV3 (corkboard) when its art is present. Guests there count as ready when they sit. |
| MainMenuController | Our mirror (wear) and CANS; the caption moves onto the red awning (beta feedback). |
| GameOverController | Ours (the count, Key reveal, bunker). It now reads the table's seat count; three winners stand closer together. |

**Joined up:** `PlayerLook.Saved` is now the profile's character (`PlayerProfile.character`), so the lobby mirror,
the profile screen and the portrait agree. An old "TDTS.Look" pick moves into the profile once.

**To check in Unity:** 5-6 player games. The beta's table has the END TURN column on the right and the Rondo in the
right wall frame, where Option B's end seats were. In a game, 4 or 5 opponents now sit along the back edge, a bit
smaller (`TableRoom.GameSeatX`); the lobby's waiting room still shows Option B. The beta's emote wheel and centred
Rondo spin are still in; they will be replaced by the approved quick-chat wheel and the full-screen Rondo event.

## Faces, quick chat, the full-screen Rondo, frames on the results (Dec 1, late)

**Faces.** The heads in `Resources/Puppets` no longer have painted brows; `Puppets/Face/` holds each character's brows
(far and near), four eye states (closed, happy, shocked, angry) and six mouths (smile, grin, o, frown, shout, wavy),
each the size of the head sprite. `Puppet.Face` combines them into nine faces: Neutral, Thinking, Happy, Laugh, Shocked,
Scared, Annoyed, Angry, Calm. Brows turn about their own centres and pop 25% past their mark before settling. Blinks use
the drawn closed eye. A hop shows Happy, a flinch Shocked; every 14-28 s a character pulls a small idle face.
Generators: `src/face.py` (brows, eyes) and `src/mouth.py` (mouths; centres read off a gridded close-up of each head).

**Quick chat** (`UI/QuickChat.cs`). Tab, the CHAT button next to your portrait, or a tap on your portrait opens a wheel:
Trade?, Deal!, No deal., Your turn!, Hurry up!, Nice move!, Uh-oh!, Good game! (keys 1-8), and four faces in the middle
(Haha!, Whoa!, Grr..., Hmm...). The speaker's character pulls the matching face and a bubble pops over their head.
3 s between your lines; the host allows one line per seat every 2.5 s (`NetworkGameBridge.ChatRpc / HostSay`).
Settings > Quick chat > Hide turns off other players' bubbles. It replaces the beta's emote chips and wheel.

**The Rondo, full screen** (`UI/RondoOverlay.cs`). The wall wheel pops out to the middle over everything, the room
dims, it spins with a click per peg, creeps through the last wedge and a half, teeters on the last peg and tips over;
a flash, a shake and the result banner. Everyone looks scared while it spins, then shocked (and flinches) or calm on a
Peaceful Day. Tap to move on; it shrinks back into the wall frame, which keeps today's result and covers no cards.
The wall wheel spins quietly in the room so the clicks aren't doubled.

**Frames on the results.** The count shows each player in their own mirror frame from the shop, and in the bunker each
winner stands in front of their frame hung on the wall, so everyone sees the frame they picked.

**Credits.** Illustrations: Andrea Marie Barros, Rex Jean Villa, Rico Lyndon Cuevas. Tools we used: CapCut, Unity, Krita,
Procreate, ibisPaint, Claude, GitHub.

## Credits board, the open TINDAHAN, face fixes (Dec 1, night)

- **Credits** sit on their own art (`UI3/credits_board`, 1680 x 1000, so nothing is a stretched button): a wooden frame
  with brass corners round a cork board, the title on a hanging plank. Polaroids and section tags are pinned on
  (`UI3/pin`), the text is on pinned paper (`UI3/note_paper`, 9-sliced), and a brass scrollbar runs down the right
  (`UI3/scroll_track`, `UI3/scroll_handle`). Dragging, the wheel or the scrollbar stops the slow roll.
  Klarence has an anonymous profile picture in the cards' sepia (`Credits/anonymous`) until there is a photo.
- **TINDAHAN** is open (`UI3/shop_open`): goods in six compartments (a cap, a jacket, glasses, a beanie, the polka-dot
  top, cans) and a DRESS UP button in the open counter window opens the customization screen. The CANS tag hangs
  off the stall's left side.
- **Faces:** C4's two sideburns and C1's sideburn by the ear take the hair colour; C1's eyes both look the way her face
  is turned; C6's right ear is filled and her eyes look forward; mouths erase only the drawn mouth's ink (noses and
  chin lines stay); the open "O", the laugh and the shout are angled like BFDI mouths (`src/fixes.py`, `src/mouth.py`).
- **Phones:** the Rondo wheel, the credits and Settings shrink to fit short (wide-phone) screens.
