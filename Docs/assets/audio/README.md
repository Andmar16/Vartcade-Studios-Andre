# Audio: background music (Nov 30)

Feedback round 1 (Andre): keep Silong, Vigil and Last Days; Scavenge too bouncy; Sundown fun but too epic. Both redone (v2).

Five original loops, written for the moods in `10_Sound_Mood/LINKS.txt` (the YouTube references were not
listened to: the notes next to each link were the brief). All loops are seamless (checked: the jump at the loop
point is smaller than the normal sample-to-sample change in each track) and levelled to roughly the same loudness.

| Track | File (Resources/Music) | Plays | Mood brief | Tempo, key | Length | Instruments |
|---|---|---|---|---|---|---|
| Silong | `menu_silong.ogg` | Main menu, lobby | sad-ish, with a beat, pre-war | 84 bpm, A minor | 45.7 s | nylon guitar arpeggios, steel guitar played tremolo like a rondalla bandurria, upright bass, brush kit, slow strings in the 2nd half, vinyl crackle |
| Scavenge (v2) | `day_scavenge.ogg` | Day phase | energetic, punk-ish, *but v1 was too bouncy*: now steady | 100 bpm, E minor | 38.4 s | clean muted guitar arpeggio in even 8ths, long bass notes, soft kick on 1 and 3, rim clicks, maracas, quiet pad; the menu's tremolo guitar returns in bar 9 |
| Vigil | `night_vigil.ogg` | Night phase | poetic, thematic | 66 bpm, D minor | 43.6 s | warm pad, music box melody, kalimba ostinato played like a quiet gong-chime row, bass, crickets |
| Last Days | `pressure_lastdays.ogg` | Day phase on the last 3 Days, or after a disaster Rondo result | pressure and stress | 132 bpm, C minor | 29.1 s | staccato string ostinato, low strings, brass swells, timpani, heartbeat kick, clock ticks |
| Sundown (v2) | `sundown_results.ogg` | Sundown (results) | epic, post-apocalyptic, *but v1 was too epic*: now bittersweet | 72 bpm, A minor | 26.7 s | soft choir and strings, nylon guitar, the tune on tremolo steel guitar, a horn answer, brush kit (no timpani, toms or crashes) |

**In the game:** `Scripts/Audio/Music.cs` plays one track at a time, crossfades (equal power, 1.5 s) and keeps
playing across scenes. `GameMusic.cs` (added by `BoardController`) picks Day / Night / Last Days / Sundown twice a
second from `GameView.Current`. Menu and lobby call `Music.Play(MusicTrack.Menu)`. Settings has a new **Music**
slider (`GameSettings.MusicVolume`, default 0.7) under the master **Volume**. Clips import as Vorbis, streamed.

**How they're made:** `src/songs.py` writes the notes; `src/engine.py` renders them with FluidSynth and the
GeneralUser GS soundfont (v2.0.3, by S. Christian Collins), adds the synthesized layers (crackle, crickets, ticks),
renders three passes and keeps the middle one so reverb tails wrap, then masters and encodes OGG (q6).
Soundfont license: "You may use GeneralUser GS without restriction for your own music creation, private or
commercial", and its samples allow "full use in music production". The author notes he can't be 100% sure of every
sample's origin; no complaints in 25 years. Re-render: `pip install pyfluidsynth`, get the soundfont from
github.com/mrbumpy409/GeneralUser-GS, `python3 songs.py [track]`.

**Open:** these are v1 drafts made without listening; change tempo, instruments or melody in `songs.py` and re-render.

# Sound effects v1 (Nov 30)

Subtle, and tied to what already moves or happens on screen. All synthesized in `src/sfx.py` (no outside samples)
except the music-box chime and the morning birds (GeneralUser GS). Resources/Sfx; one-shots load into memory,
ambience beds stream. Settings has a new **Sound** slider (`GameSettings.SoundVolume`, default 0.8).
`Scripts/Audio/Sfx.cs` plays one-shots (10 voices, small random pitch) and one ambience bed at a time (2 s crossfade).

| Sound | Plays when | Where it's triggered |
|---|---|---|
| `ui_hover`, `ui_click` | hover / press any drawn button | `MenuButtonFx` |
| `ui_pin` | join a table / open a table | `LobbyV3` |
| `ui_stamp` | press READY | `LobbyV3` |
| `amb_street` | menu and lobby board (wind, far traffic) | `StreetBackdrop.Create`, `LobbyV3` |
| `crow_caw_1/2` | the crows loop back across the street sky (~16 s) | `StreetBackdrop` |
| `laundry_flap` | end of a laundry swing, 35% of the time | `StreetBackdrop` |
| `jeepney_far` | every 35-70 s, far off, passing left to right with two horn beeps | `StreetBackdrop` |
| `amb_room_day` / `amb_room_night` | in the bunker (room tone, fan swish at the fan art's speed, lamp hum) | `TableSounds`, waiting room |
| `lamp_creak` | end of a lamp swing, 30% of the time | `TableRoom` |
| `dial_turn` + `night_gong` | Night falls | `TableSounds` |
| `dial_turn` + `morning_birds` | Day comes | `TableSounds` |
| `paper_whoosh`, `calendar_tear` | the Day / Night calendar page drops in, then tears | `PhaseCalendar` |
| `card_draw`, `card_play`, `card_flip` | your hand grows, shrinks, or you peek | `TableSounds` |
| `turn_chime` | your turn starts | `TableSounds` |
| `rondo_spin`, `rondo_tick`, `rondo_land` | wheel starts, each of 16 pegs passes the pointer, it stops | `RondoDial` |

Reduce motion stops the animations but not the sounds of game events; the street sounds keep their own timing.
