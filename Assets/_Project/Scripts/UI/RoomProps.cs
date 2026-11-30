using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TDTS.Managers;
using static TDTS.UI.SundownArt;

namespace TDTS.UI
{
    /// <summary>
    /// Things in the bunker room that tell its story: a radio, an evacuation map, a gas mask, tally marks,
    /// a photo, the bunker rules, a first aid kit, a newspaper, tins and a candle. Click one (it glows when
    /// hovered) to read its note; the radio plays a different broadcast each time. Hidden extras: a mouse
    /// hole by the floor and the lamp. Notes found are remembered between games ("NOTE 3 OF 13 FOUND").
    /// Everything is drawn from plain shapes, no image files. TableRoom adds this.
    /// </summary>
    public class RoomProps : MonoBehaviour
    {
        private RectTransform board, wall, table, radioLed, candleFlame, mouse;
        private RawImage candleGlow;
        private Image candleFlameImage;
        private RectTransform note;
        private int radioIndex, lampClicks;
        private float nightAmount;

        private const string FoundKey = "TDTS.NotesFound";

        private static readonly Color Ink = Board.Hex("#120E0C");
        private static readonly Color PaperColor = Board.Hex("#E9DFC8");
        private static readonly Color Wood = Board.Hex("#5A3E2B");

        /// <summary>
        /// The painted v3 room already has its props drawn in; this only lays invisible, glowing hot spots over
        /// them (positions in the 1920 x 1080 art) so clicking one opens its note. The wall calendar opens the
        /// Day counter.
        /// </summary>
        public void BuildArt(RectTransform board)
        {
            this.board = board;
            wall = table = Board.Rect(board, "LoreSpots", 0f, 0f, 1280f, 720f);
            Transform after = board.Find("BackdropNext");
            if (after != null) wall.SetSiblingIndex(after.GetSiblingIndex() + 1);

            void Spot(string name, float x0, float y0, float x1, float y1, Action open, float spread = 0.15f) =>
                Clickable(wall, name, x0 / Board.S, y0 / Board.S, (x1 - x0) / Board.S, (y1 - y0) / Board.S, open, spread);

            Spot("Radio", 62f, 145f, 195f, 202f, () => { Show(RoomLore.Radio[radioIndex % RoomLore.Radio.Length]); radioIndex++; });
            Spot("Candle", 292f, 120f, 325f, 200f, () => Show(RoomLore.Candle), 0.5f);
            Spot("Tins", 58f, 228f, 295f, 302f, () => Show(RoomLore.Tins));
            Spot("FirstAid", 166f, 338f, 282f, 402f, () => Show(RoomLore.FirstAid));
            Spot("Sign", 438f, 30f, 714f, 106f, () => Show(RoomLore.Sign));
            Spot("Poster", 428f, 110f, 612f, 336f, () => Show(RoomLore.Poster));
            Spot("Calendar", 658f, 192f, 797f, 368f, () => BoardHud.Current?.OpenDayCounter());
            Spot("Photo", 798f, 258f, 862f, 332f, () => Show(RoomLore.Photo), 0.4f);
            Spot("Clock", 808f, 98f, 912f, 200f, () => Show(RoomLore.Clock), 0.3f);
            Spot("Window", 1058f, 106f, 1368f, 362f, () => Show(RoomLore.Sun), 0.1f);
            Spot("Tv", 1576f, 490f, 1714f, 592f, () => Show(RoomLore.Tv));
            Spot("Drawing", 1708f, 322f, 1834f, 422f, () => Show(RoomLore.Drawing));
        }

        public void Build(RectTransform board)
        {
            this.board = board;
            // Wall things sit behind the lamp's light (so it falls on them) and behind the seats;
            // table things sit on the table, under the Night tint
            Transform glow = board.Find("LampGlow");
            wall = Board.Rect(board, "WallProps", 0f, 0f, 1280f, 720f);
            wall.SetSiblingIndex(glow != null ? glow.GetSiblingIndex() : 1);
            Transform tint = board.Find("NightTint");
            table = Board.Rect(board, "TableProps", 0f, 0f, 1280f, 720f);
            if (tint != null) table.SetSiblingIndex(tint.GetSiblingIndex());

            BuildRondoPanel();
            // The small things all live on the low shelf under the calendar: radio and gas mask on top,
            // tins and the photo below. The open wall keeps only the Rondo, the window, the poster and the kit.
            Moved(wall, BuildRadio, 52f - 0.7f * 182f, 206f, 0.7f);
            Moved(wall, BuildGasMask, 128f - 0.5f * 462f, 204f - 0.5f * 22f, 0.5f);
            Moved(wall, BuildTins, 54f - 0.62f * 294f, 262f - 0.62f * 546f, 0.62f);
            Moved(wall, BuildPhoto, 116f - 0.62f * 722f, 258f - 0.62f * 92f, 0.62f);
            BuildRules();
            BuildFirstAid();
            BuildMouseHole();
            BuildWindowTape();
            // On the table, only the candle (front left) and the newspaper (front right)
            Moved(table, BuildCandle, -25f, 38f);
            Moved(table, BuildNewspaper, -160f, 22f);
            BuildLampHit();
        }

        /// <summary>Builds a prop inside a group shifted (and scaled) along the wall.</summary>
        private void Moved(RectTransform parent, Action build, float dx, float dy, float scale = 1f)
        {
            RectTransform homeWall = wall, homeTable = table;
            RectTransform group = Board.Rect(parent, "Moved", dx, dy, 1280f, 720f);
            group.localScale = new Vector3(scale, scale, 1f);
            wall = table = group; // the prop builders draw into "wall" or "table"
            build();
            wall = homeWall;
            table = homeTable;
        }

        // ---------- The Rondo's panel ----------

        private RectTransform beaconSweep;
        private Image beaconDome;
        private RawImage beaconGlow;

        /// <summary>
        /// The Rondo's own place: a riveted steel panel on the wall with hazard stripes, a name plate and a
        /// warning beacon on top. The beacon sleeps until Day 6, then turns like a siren light; it goes wild
        /// while the wheel spins. The wheel itself (the scene's RondoWheel) hangs in the middle of the panel.
        /// </summary>
        private void BuildRondoPanel()
        {
            Vector2 spot = TableRoom.RondoSpot;
            float size = TableRoom.RondoSize;
            float left = spot.x - 23f, top = spot.y - 16f, w = size + 46f, h = size + 56f;
            RectTransform panel = Board.Box(wall, "RondoPanel", left, top, w, h, Board.Hex("#3F474C"), 6f, Board.Hex("#1A1F22"), 4f,
                shadow: new Vector2(4f, 5f), shadowColor: new Color(0f, 0f, 0f, 0.45f));
            // Hazard stripes across the top
            RectTransform band = Board.Rect(panel, "Hazard", 4f, 4f, w - 8f, 10f);
            band.gameObject.AddComponent<RectMask2D>();
            Bar(band, "Base", 0f, 0f, w - 8f, 10f, Board.Hex("#1A1F22"));
            for (float x = -10f; x < w; x += 14f) Bar(band, "Stripe", x, -6f, 7f, 24f, UITheme.Gold, 40f);
            // A darker ring the wheel sits in
            Board.Ellipse(panel, "Socket", 23f - 6f, 16f - 6f, size + 12f, size + 12f, Board.Hex("#22282B"), Board.Hex("#14181A"), 3f);
            // Rivets
            foreach (Vector2 r in new[] { new Vector2(8f, 20f), new Vector2(w - 16f, 20f), new Vector2(8f, h - 16f), new Vector2(w - 16f, h - 16f) })
                Board.Ellipse(panel, "Rivet", r.x, r.y, 7f, 7f, Board.Hex("#7A8388"), Board.Hex("#1A1F22"), 1.5f);
            // Name plate
            RectTransform plate = Board.Box(panel, "Plate", w / 2f - 66f, h - 30f, 132f, 24f, Board.Hex("#14181A"), 3f, Board.Hex("#7A8388"), 1.5f);
            Board.Text(plate, "Name", "THE RONDO", 8f, 2f, 80f, 20f, 15f, UITheme.Cream, BoardFont.Title, letterSpacing: 1.5f);
            Board.Text(plate, "From", "DAY 6+", 84f, 6f, 44f, 14f, 10f, UITheme.Brick, bold: true, letterSpacing: 1f);

            // Beacon: a sweeping beam behind, the dome, its glow, and the base
            float cx = left + w / 2f;
            beaconSweep = Board.Rect(wall, "BeaconSweep", cx, top - 2f, 1f, 1f);
            for (int k = 0; k < 2; k++)
            {
                RectTransform beam = Board.Rect(beaconSweep, "Beam", -130f, -14f, 260f, 28f);
                beam.localEulerAngles = new Vector3(0f, 0f, k * 90f);
                var beamImage = beam.gameObject.AddComponent<RawImage>();
                beamImage.texture = PoolTexture();
                beamImage.color = new Color(1f, 0.2f, 0.15f, 0.22f);
                beamImage.raycastTarget = false;
            }
            beaconSweep.SetSiblingIndex(panel.GetSiblingIndex()); // behind the panel
            beaconGlow = Board.Rect(wall, "BeaconGlow", cx - 40f, top - 42f, 80f, 80f).gameObject.AddComponent<RawImage>();
            beaconGlow.texture = PoolTexture();
            beaconGlow.raycastTarget = false;
            beaconDome = Board.Box(wall, "Beacon", cx - 12f, top - 20f, 24f, 18f, Board.Hex("#7A1E1A"), 12f, Board.Hex("#14181A"), 2f, 0f)
                .Find("Fill").GetComponent<Image>();
            Board.Box(wall, "BeaconBase", cx - 18f, top - 4f, 36f, 7f, Board.Hex("#2A2F33"), 2f, Board.Hex("#14181A"), 1.5f);

            Clickable(wall, "RondoHit", left, top - 20f, w, h + 20f, () => Show(RoomLore.Rondo), 0.08f);
        }

        private void UpdateBeacon(float t, bool still)
        {
            if (beaconDome == null) return;
            IGameView view = GameView.Current;
            bool awake = view != null && view.CurrentDay >= 6;
            GameObject banner = GameObject.Find("RondoBanner");
            bool spinning = banner != null && banner.activeInHierarchy;
            float speed = spinning ? 900f : 240f;
            float on = still ? (awake ? 1f : 0.2f) : awake || spinning ? 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(t * (spinning ? 14f : 4f))) : 0.15f + 0.1f * Mathf.Sin(t * 1.2f);
            beaconDome.color = Color.Lerp(Board.Hex("#5A1814"), Board.Hex("#FF3B2E"), on);
            beaconGlow.color = new Color(1f, 0.25f, 0.18f, 0.55f * on);
            beaconSweep.gameObject.SetActive(awake || spinning);
            if (!still) beaconSweep.localEulerAngles = new Vector3(0f, 0f, -t * speed % 360f);
        }

        // ---------- Clickable things ----------

        /// <summary>An invisible hit area over a prop; it glows when hovered and opens onClick.</summary>
        private RectTransform Clickable(Transform parent, string name, float left, float top, float w, float h, Action onClick, float spread = 0.25f)
        {
            RectTransform hit = Board.Rect(parent, name, left, top, w, h);
            Image image = hit.gameObject.AddComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0f);
            image.raycastTarget = true;
            hit.gameObject.AddComponent<Button>().onClick.AddListener(() => onClick());
            HoverGlow.Add(hit.gameObject, spread: spread);
            return hit;
        }

        private static Image Bar(Transform parent, string name, float left, float top, float w, float h, Color color, float rot = 0f)
        {
            RectTransform r = Board.Rect(parent, name, left, top, w, h);
            if (rot != 0f) r.localEulerAngles = new Vector3(0f, 0f, rot);
            Image image = r.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        // ---------- Decor: cracks, a cobweb ----------

        private void BuildDecor()
        {
            Color crack = new Color(0f, 0f, 0f, 0.45f);
            // A crack running down from the ceiling, and one by the window
            Bar(wall, "Crack", 542f, 0f, 2f, 30f, crack, 12f);
            Bar(wall, "Crack", 535f, 28f, 2f, 22f, crack, -18f);
            Bar(wall, "Crack", 542f, 46f, 1.5f, 16f, crack, 25f);
            Bar(wall, "Crack", 1080f, 250f, 2f, 26f, crack, -30f);
            Bar(wall, "Crack", 1093f, 272f, 1.5f, 18f, crack, 10f);
            // A cobweb in the top-right corner
            Color web = new Color(1f, 1f, 1f, 0.12f);
            for (int i = 0; i < 4; i++) Bar(wall, "Web", 1240f, 0f, 1f, 50f, web, 20f + i * 22f);
            for (int i = 1; i <= 3; i++) Bar(wall, "Web", 1280f - i * 12f, i * 10f, i * 14f, 1f, web, -40f);
        }

        // ---------- Radio, on top of the shelf ----------

        private void BuildRadio()
        {
            RectTransform radio = Board.Box(wall, "Radio", 186f, 24f, 76f, 36f, Board.Hex("#3E4A3A"), 5f, Ink, 3f);
            // Antenna
            RectTransform antenna = Board.Rect(wall, "Antenna", 252f, 2f, 2.5f, 26f);
            antenna.pivot = new Vector2(0.5f, 0f);
            antenna.anchoredPosition += new Vector2(1.25f * Board.S, -26f * Board.S);
            antenna.localEulerAngles = new Vector3(0f, 0f, -22f);
            antenna.gameObject.AddComponent<Image>().color = Ink;
            // Speaker grille, dial and a red light
            for (int i = 0; i < 4; i++) Bar(radio, "Grille", 8f, 7f + i * 5f, 30f, 2f, new Color(0f, 0f, 0f, 0.45f));
            Board.Ellipse(radio, "Dial", 46f, 6f, 18f, 18f, Board.Hex("#C9B98A"), Ink, 2f);
            Bar(radio, "Needle", 54f, 8f, 2f, 8f, Brick(), 25f);
            radioLed = Board.Ellipse(radio, "Light", 64f, 22f, 5f, 5f, Board.Hex("#E0303A"));
            Clickable(wall, "RadioHit", 182f, 0f, 84f, 62f, () =>
            {
                Show(RoomLore.Radio[radioIndex % RoomLore.Radio.Length]);
                radioIndex++;
                Motion.Shake(radio, 3f, 0.3f);
            });
        }

        private static Color Brick() => UITheme.Brick;

        // ---------- Evacuation map ----------

        private void BuildMap()
        {
            RectTransform map = Board.Box(wall, "Map", 300f, 34f, 150f, 104f, PaperColor, 2f, Board.Hex("#8A7A62"), 2f);
            map.localEulerAngles = new Vector3(0f, 0f, -2f);
            Color road = Board.Hex("#9C8664");
            Bar(map, "Road", 6f, 40f, 138f, 3f, road, 4f);
            Bar(map, "Road", 60f, 4f, 3f, 92f, road, -8f);
            Bar(map, "Road", 90f, 50f, 60f, 3f, road, -30f);
            Bar(map, "River", 0f, 72f, 150f, 4f, Board.Hex("#6E97A8"), -6f);
            // Crossed-out roads, the route and the bunker
            foreach (Vector2 x in new[] { new Vector2(14f, 30f), new Vector2(120f, 30f), new Vector2(40f, 62f), new Vector2(108f, 74f) })
                Board.Text(map, "X", "X", x.x, x.y, 14f, 16f, 15f, UITheme.Brick, BoardFont.Title);
            for (int i = 0; i < 6; i++) Bar(map, "Route", 64f + i * 9f, 42f + i * 5f, 5f, 2f, UITheme.Brick, 30f);
            RectTransform bunker = Board.Box(map, "Bunker", 116f, 74f, 20f, 16f, Ink, 3f);
            Board.Text(bunker, "No", "12", 0f, 0f, 20f, 16f, 10f, UITheme.Cream, bold: true, align: TextAlignmentOptions.Center);
            Board.Ellipse(map, "Ring", 110f, 68f, 32f, 28f, new Color(0f, 0f, 0f, 0f), UITheme.Brick, 2f);
            Board.Text(map, "Title", "SECTOR 4", 6f, 4f, 80f, 12f, 9f, Board.Hex("#5A4A3A"), BoardFont.Flavor);
            // Pins
            Board.Ellipse(wall, "Pin", 304f, 30f, 8f, 8f, UITheme.Brick, Ink, 1.5f);
            Board.Ellipse(wall, "Pin", 438f, 26f, 8f, 8f, UITheme.Brick, Ink, 1.5f);
            Clickable(wall, "MapHit", 296f, 26f, 158f, 116f, () => Show(RoomLore.Map));
        }

        // ---------- Gas mask on a hook ----------

        private void BuildGasMask()
        {
            Board.Ellipse(wall, "Hook", 484f, 26f, 8f, 8f, Ink);
            Bar(wall, "Strap", 480f, 30f, 2f, 22f, Board.Hex("#2A2A2A"), 25f);
            Bar(wall, "Strap", 494f, 30f, 2f, 22f, Board.Hex("#2A2A2A"), -25f);
            RectTransform mask = Board.Ellipse(wall, "Mask", 466f, 46f, 46f, 52f, Board.Hex("#3D433D"), Ink, 3f);
            Board.Ellipse(mask, "LensL", 7f, 12f, 14f, 14f, Board.Hex("#8FB3B8"), Ink, 2f);
            Board.Ellipse(mask, "LensR", 25f, 12f, 14f, 14f, Board.Hex("#8FB3B8"), Ink, 2f);
            Board.Ellipse(mask, "Filter", 13f, 32f, 20f, 18f, Board.Hex("#2A2E2A"), Ink, 2f);
            for (int i = 0; i < 3; i++) Bar(mask, "Vent", 17f, 37f + i * 4f, 12f, 1.5f, new Color(1f, 1f, 1f, 0.2f));
            Clickable(wall, "MaskHit", 462f, 22f, 54f, 80f, () => { Show(RoomLore.GasMask); Motion.Shake(mask, 3f, 0.4f); });
        }

        // ---------- Tally marks ----------

        private void BuildTally()
        {
            RectTransform marks = Board.Rect(wall, "Tally", 708f, 30f, 96f, 40f);
            Color scratch = new Color(0.9f, 0.85f, 0.75f, 0.35f);
            float x = 0f;
            for (int g = 0; g < 4; g++)
            {
                for (int i = 0; i < 4; i++) Bar(marks, "Mark", x + i * 5f, 4f, 1.5f, 22f, scratch, UnityEngine.Random.Range(-4f, 4f));
                if (g < 3) Bar(marks, "Cross", x - 2f, 14f, 22f, 1.5f, scratch, 30f);
                x += 26f;
            }
            Board.Text(marks, "Words", "10 DAYS?", 2f, 28f, 90f, 12f, 9f, scratch, BoardFont.Flavor);
            Clickable(wall, "TallyHit", 704f, 26f, 100f, 46f, () => Show(RoomLore.Tally));
        }

        // ---------- Photograph ----------

        private void BuildPhoto()
        {
            RectTransform frame = Board.Box(wall, "Photo", 726f, 96f, 52f, 62f, Board.Hex("#F4E9D8"), 2f, Board.Hex("#6B4A2A"), 4f);
            frame.localEulerAngles = new Vector3(0f, 0f, 5f);
            var picture = Board.Rect(frame, "Picture", 8f, 8f, 36f, 40f).gameObject.AddComponent<RawImage>();
            picture.texture = Board.Gradient((0f, Board.Hex("#8DB7C9")), (0.6f, Board.Hex("#CFE3E8")), (0.61f, Board.Hex("#D9C38E")), (1f, Board.Hex("#D9C38E")));
            picture.raycastTarget = false;
            Board.Ellipse(frame, "Sun", 32f, 10f, 8f, 8f, Color.white);
            for (int i = 0; i < 4; i++) Bar(frame, "Person", 13f + i * 6f, 30f, 3f, 9f, Board.Hex("#3A2C24"));
            Board.Ellipse(frame, "Circle", 10f, 26f, 16f, 16f, new Color(0f, 0f, 0f, 0f), UITheme.Brick, 1.2f);
            Clickable(wall, "PhotoHit", 722f, 92f, 60f, 70f, () => Show(RoomLore.Photo));
        }

        // ---------- Bunker rules poster ----------

        private void BuildRules()
        {
            RectTransform poster = Board.Box(wall, "Rules", 1094f, 84f, 118f, 148f, Board.Hex("#E8D9A8"), 2f, Board.Hex("#8A7A52"), 2f);
            poster.localEulerAngles = new Vector3(0f, 0f, 2.5f);
            Bar(poster, "Band", 0f, 0f, 118f, 26f, UITheme.Brick);
            Board.Text(poster, "Title", "BUNKER 12", 0f, 3f, 118f, 22f, 16f, UITheme.Cream, BoardFont.Title, letterSpacing: 1f, align: TextAlignmentOptions.Top);
            Board.Text(poster, "Big", "ROOM FOR\nTWO", 0f, 34f, 118f, 50f, 19f, Ink, BoardFont.Title, align: TextAlignmentOptions.Top);
            for (int i = 0; i < 5; i++) Bar(poster, "Line", 12f, 92f + i * 9f, i == 4 ? 50f : 94f, 3f, new Color(0f, 0f, 0f, 0.3f));
            Bar(wall, "Tape", 1130f, 78f, 40f, 12f, new Color(0.9f, 0.88f, 0.75f, 0.6f), -4f);
            Clickable(wall, "RulesHit", 1090f, 76f, 126f, 160f, () => Show(RoomLore.Rules));
        }

        // ---------- First aid kit ----------

        private void BuildFirstAid()
        {
            RectTransform kit = Board.Box(wall, "FirstAid", 1150f, 250f, 62f, 44f, Board.Hex("#EDEAE2"), 5f, Ink, 3f);
            Bar(kit, "CrossV", 25f, 8f, 12f, 28f, UITheme.Brick);
            Bar(kit, "CrossH", 15f, 16f, 32f, 12f, UITheme.Brick);
            Bar(kit, "Handle", 22f, -6f, 18f, 5f, Ink);
            Clickable(wall, "FirstAidHit", 1146f, 240f, 70f, 58f, () => { Show(RoomLore.FirstAid); Motion.Shake(kit, 3f, 0.3f); });
        }

        // ---------- Mouse hole (hidden) ----------

        private void BuildMouseHole()
        {
            Board.Box(wall, "MouseHole", 1236f, 300f, 22f, 18f, Board.Hex("#0A0706"), 11f, radiusBottom: 0f);
            mouse = Board.Rect(wall, "Mouse", 1238f, 304f, 18f, 10f);
            Board.Ellipse(mouse, "Body", 0f, 0f, 16f, 10f, Board.Hex("#6B6460"));
            Board.Ellipse(mouse, "Ear", 2f, -3f, 6f, 6f, Board.Hex("#8A817C"));
            Bar(mouse, "Tail", 14f, 6f, 10f, 1.5f, Board.Hex("#6B6460"), -15f);
            mouse.gameObject.SetActive(false);
            Clickable(wall, "MouseHit", 1230f, 294f, 34f, 28f, () =>
            {
                Show(RoomLore.Mouse);
                RunMouse();
            }, 0.6f);
        }

        /// <summary>The mouse bolts out of the hole along the floor and off to the left.</summary>
        private void RunMouse()
        {
            if (mouse == null) return;
            mouse.gameObject.SetActive(true);
            Vector2 home = new Vector2(1238f * Board.S, -304f * Board.S);
            Motion.Run(1.1f, t =>
            {
                mouse.anchoredPosition = home + new Vector2(-180f * Board.S * Motion.InOutSine(t), Mathf.Abs(Mathf.Sin(t * 30f)) * 2f * Board.S);
            }, mouse, 0f, () => { if (mouse != null) { mouse.gameObject.SetActive(false); mouse.anchoredPosition = home; } });
        }

        // ---------- Storm tape on the window, and the window itself ----------

        private void BuildWindowTape()
        {
            Transform glass = board.Find("Window/Glass");
            if (glass == null) return;
            Color tape = new Color(0.93f, 0.9f, 0.8f, 0.55f);
            Bar(glass, "Tape", -10f, 28f, 90f, 7f, tape, 30f);
            Bar(glass, "Tape", -10f, 28f, 90f, 7f, tape, -30f).rectTransform.anchoredPosition += new Vector2(0f, -40f * Board.S);
            Bar(glass, "Tape", 170f, 10f, 80f, 7f, tape, -35f);
            Clickable(wall, "WindowHit", 820f, 70f, 256f, 166f, () => Show(RoomLore.Sun), 0.1f);
        }

        // ---------- On the table: newspaper, tins, candle ----------

        private void BuildNewspaper()
        {
            RectTransform paper = Board.Box(table, "Newspaper", 1000f, 588f, 116f, 76f, Board.Hex("#D9D3C4"), 2f, Board.Hex("#8A8478"), 1.5f, shadow: new Vector2(3f, 4f), shadowColor: new Color(0f, 0f, 0f, 0.35f));
            paper.localEulerAngles = new Vector3(0f, 0f, 7f);
            Board.Text(paper, "Masthead", "THE DAILY HORIZON", 4f, 3f, 108f, 9f, 7f, Ink, BoardFont.Flavor, align: TextAlignmentOptions.Top);
            Bar(paper, "Rule", 4f, 13f, 108f, 1f, Ink);
            Board.Text(paper, "Headline", "TEN DAYS.", 4f, 15f, 108f, 22f, 20f, Ink, BoardFont.Title, align: TextAlignmentOptions.Top);
            for (int c = 0; c < 3; c++)
                for (int i = 0; i < 4; i++) Bar(paper, "Text", 4f + c * 37f, 42f + i * 7f, 33f, 3f, new Color(0f, 0f, 0f, 0.3f));
            Clickable(table, "NewspaperHit", 994f, 580f, 128f, 92f, () => Show(RoomLore.Paper));
        }

        private void BuildTins()
        {
            float[] xs = { 300f, 330f, 316f };
            float[] ys = { 576f, 580f, 552f };
            for (int i = 0; i < 3; i++)
            {
                RectTransform tin = Board.Box(table, "Tin", xs[i], ys[i], 26f, 30f, Board.Hex(i == 1 ? "#7E8A8E" : "#959DA1"), 3f, Ink, 2f);
                Bar(tin, "Rim", 2f, 6f, 22f, 2f, new Color(0f, 0f, 0f, 0.25f));
                Bar(tin, "Rim", 2f, 20f, 22f, 2f, new Color(0f, 0f, 0f, 0.25f));
            }
            Clickable(table, "TinsHit", 294f, 546f, 66f, 68f, () => Show(RoomLore.Tins));
        }

        private void BuildCandle()
        {
            candleGlow = Board.Rect(table, "CandleGlow", 376f, 520f, 120f, 120f).gameObject.AddComponent<RawImage>();
            candleGlow.texture = PoolTexture();
            candleGlow.raycastTarget = false;
            Board.Ellipse(table, "Dish", 420f, 600f, 34f, 10f, Board.Hex("#8A7A62"), Ink, 2f);
            RectTransform wax = Board.Box(table, "Candle", 429f, 574f, 16f, 30f, Board.Hex("#EDE4CF"), 3f, Ink, 2f);
            for (int i = 0; i < 3; i++) Bar(wax, "Hour", 3f, 6f + i * 7f, 6f, 1f, new Color(0f, 0f, 0f, 0.35f));
            Bar(table, "Wick", 436.5f, 568f, 1.5f, 7f, Ink);
            candleFlame = Board.Ellipse(table, "Flame", 432f, 552f, 10f, 18f, Board.Hex("#FFC24A"));
            candleFlame.pivot = new Vector2(0.5f, 0f);
            candleFlame.anchoredPosition += new Vector2(5f * Board.S, -18f * Board.S);
            candleFlameImage = candleFlame.GetComponent<Image>();
            Board.Ellipse(candleFlame, "Core", 3f, 8f, 4f, 8f, Board.Hex("#FFF3C4"));
            Clickable(table, "CandleHit", 414f, 546f, 46f, 66f, () => Show(RoomLore.Candle), 0.5f);
        }

        // ---------- The lamp (hidden): click it and it swings ----------

        private void BuildLampHit()
        {
            Clickable(board, "LampHit", 604f, 60f, 78f, 50f, () =>
            {
                GetComponent<RoomLife>()?.Kick();
                if (++lampClicks == 3) Show(RoomLore.Lamp);
            }, 0.4f).SetAsLastSibling();
        }

        // ---------- Every frame ----------

        private void Update()
        {
            float t = Time.unscaledTime;
            bool still = Motion.Off;
            IGameView view = GameView.Current;
            nightAmount = Mathf.MoveTowards(nightAmount, view != null && view.EyesClosed ? 1f : 0f, Time.unscaledDeltaTime / 1.2f);

            UpdateBeacon(t, still);

            // The radio's light blinks
            if (radioLed != null) radioLed.GetComponent<Image>().color = Board.Hex("#E0303A", (still || Mathf.Repeat(t, 1.6f) < 0.8f) ? 1f : 0.25f);

            // The candle flickers, and glows brighter once the lamp is out
            if (candleFlame != null)
            {
                float f = still ? 1f : 0.85f + 0.15f * Mathf.PerlinNoise(t * 6f, 7f);
                candleFlame.localScale = new Vector3(0.9f + 0.1f * f, f, 1f);
                candleFlame.localEulerAngles = new Vector3(0f, 0f, still ? 0f : (Mathf.PerlinNoise(t * 3f, 1f) - 0.5f) * 14f);
                candleGlow.color = new Color(1f, 0.75f, 0.35f, (0.18f + 0.35f * nightAmount) * f);
            }

            if (note != null && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) CloseNote();
        }

        // ---------- The note ----------

        private void CloseNote()
        {
            if (note != null) Destroy(note.gameObject);
            note = null;
        }

        /// <summary>
        /// Shows a note over the table: paper notes are cream with tape, the radio is a dark panel with
        /// green text, the newspaper is grey newsprint. The words type themselves out; click anywhere to close.
        /// </summary>
        public void Show(RoomLore.Note n)
        {
            CloseNote();
            int found = MarkFound(n.id);
            Transform canvas = board.parent;
            note = Board.Rect(canvas, "LoreNote", 0f, 0f, 1280f, 720f);
            note.anchorMin = note.anchorMax = new Vector2(0.5f, 0.5f);
            note.pivot = new Vector2(0.5f, 0.5f);
            note.anchoredPosition = Vector2.zero;
            note.SetAsLastSibling();
            var shade = Board.Rect(note, "Shade", -400f, -200f, 2080f, 1120f).gameObject;
            shade.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.3f);
            shade.AddComponent<Button>().onClick.AddListener(CloseNote);
            Motion.FadeIn(shade.AddComponent<CanvasGroup>(), 0.2f);

            Color fill, ink, accent;
            BoardFont titleFont = BoardFont.Flavor;
            switch (n.style)
            {
                case RoomLore.Style.Radio: fill = Board.Hex("#1C2420"); ink = Board.Hex("#7CFF9A"); accent = Board.Hex("#7CFF9A"); titleFont = BoardFont.Body; break;
                case RoomLore.Style.Newspaper: fill = Board.Hex("#D9D3C4"); ink = Ink; accent = Ink; titleFont = BoardFont.Title; break;
                default: fill = Board.Hex("#F4E9D8"); ink = UITheme.Charcoal; accent = UITheme.Brick; break;
            }
            bool radio = n.style == RoomLore.Style.Radio;
            RectTransform card = Board.Box(note, "Card", 400f, 170f, 480f, 360f, fill, radio ? 12f : 3f, radio ? Board.Hex("#3E4A3A") : Board.Hex("#8A7A62"), radio ? 6f : 2f,
                shadow: new Vector2(0f, 8f), shadowColor: new Color(0f, 0f, 0f, 0.5f));
            card.localEulerAngles = new Vector3(0f, 0f, radio ? 0f : UnityEngine.Random.Range(-2.5f, 2.5f));
            if (n.style == RoomLore.Style.Paper) Bar(card, "Tape", 190f, -10f, 100f, 22f, new Color(0.9f, 0.88f, 0.75f, 0.7f), -3f);
            if (radio) for (int i = 0; i < 18; i++) Bar(card, "Scan", 6f, 6f + i * 19f, 468f, 1f, new Color(0.5f, 1f, 0.6f, 0.05f));

            float titleSize = n.style == RoomLore.Style.Newspaper ? 54f : 22f;
            float titleH = n.style == RoomLore.Style.Newspaper ? 62f : 30f;
            if (n.style == RoomLore.Style.Newspaper)
            {
                Board.Text(card, "Masthead", "THE DAILY HORIZON · EXTRA", 30f, 22f, 420f, 16f, 13f, ink, BoardFont.Flavor, align: TextAlignmentOptions.Top);
                Bar(card, "Rule", 30f, 42f, 420f, 2f, ink);
            }
            float top = n.style == RoomLore.Style.Newspaper ? 48f : 30f;
            Board.Text(card, "Title", n.title, 30f, top, 420f, titleH, titleSize, accent, titleFont, bold: radio, letterSpacing: 1f,
                align: n.style == RoomLore.Style.Newspaper ? TextAlignmentOptions.Top : TextAlignmentOptions.TopLeft);
            var body = Board.Text(card, "Body", n.body, 30f, top + titleH + 12f, 420f, 360f - top - titleH - 60f, radio ? 17f : 18f, ink,
                n.style == RoomLore.Style.Newspaper ? BoardFont.Body : BoardFont.Flavor);
            body.textWrappingMode = TextWrappingModes.Normal;
            body.lineSpacing = 8f;
            Board.Text(card, "Found", $"NOTE {found} OF {RoomLore.All.Length} FOUND  ·  CLICK ANYWHERE TO CLOSE", 30f, 360f - 34f, 420f, 14f, 10f,
                UITheme.WithAlpha(ink, 0.55f), bold: true, letterSpacing: 1f);

            Motion.PopIn(Motion.Centre(card), 0.38f, 0f, 0.75f);
            StartCoroutine(TypeOut(body, radio ? 55f : 80f));
        }

        /// <summary>The words appear a few letters at a time, like they're being typed (or received).</summary>
        private IEnumerator TypeOut(TextMeshProUGUI body, float perSecond)
        {
            if (Motion.Off) yield break;
            body.ForceMeshUpdate();
            int total = body.textInfo.characterCount;
            float shown = 0f;
            body.maxVisibleCharacters = 0;
            while (body != null && shown < total)
            {
                shown += perSecond * Time.unscaledDeltaTime;
                body.maxVisibleCharacters = Mathf.Min(total, (int)shown);
                yield return null;
            }
            if (body != null) body.maxVisibleCharacters = 99999;
        }

        /// <summary>Remembers the note was found; returns how many have been found so far.</summary>
        private static int MarkFound(string id)
        {
            int index = Array.IndexOf(RoomLore.All, id), mask = PlayerPrefs.GetInt(FoundKey, 0);
            if (index >= 0)
            {
                mask |= 1 << index;
                PlayerPrefs.SetInt(FoundKey, mask);
            }
            int count = 0;
            for (int i = 0; i < RoomLore.All.Length; i++) if ((mask & (1 << i)) != 0) count++;
            return count;
        }
    }
}
