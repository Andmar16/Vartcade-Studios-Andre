using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TDTS.Data;
using TDTS.Managers;
using static TDTS.UI.SundownArt;

namespace TDTS.UI
{
    /// <summary>
    /// Wireframe boards 03 / 04 / 05: the game table as a room in the bunker, built to the boards' exact
    /// numbers (html/03_Table_Day.html) on a 1280 x 720 board scaled to 1920 x 1080:
    /// - 03-1 Wall with plank lines, the window (its sky darkens a step each Day; moon at Night), the
    ///   supply shelf, and the hanging lamp with its pool of light.
    /// - 03-2 Opponents seated behind the far edge of the table at scale 1.15, the table (a trapezoid)
    ///   covering their lower bodies, its dark edge, and the dashed oval in the middle.
    /// - 03-3 Each opponent's "Name · N cards" tag and their cards lying face-up on the table.
    /// - 03-4 The draw pile (three stacked backs) and the Rondo dial with their labels.
    /// - 04-1 At Night the lamp goes out and the room turns teal; 05-2 the active seat gets a spotlight.
    /// It also places the scene's table pieces where the board has them. BoardController adds it first.
    /// </summary>
    public class TableRoom : MonoBehaviour
    {
        public static TableRoom Current { get; private set; }

        // Seats by "seats after you" (1 = left, 2 = across, 3 = right): board puppet box left/top, big body or thin
        private static readonly (float left, float top, bool big)[] SeatBox = { (0, 0, false), (250f, 210f, true), (580f, 175f, false), (910f, 210f, false) };
        // Their "Name · N cards" tags
        public static readonly Vector2[] TagAt = { Vector2.zero, new Vector2(244f, 380f), new Vector2(574f, 345f), new Vector2(904f, 380f) };

        private IGameView view;
        private RectTransform board, seats, spotlight, lampGlow;
        private RawImage windowSky;
        private RectTransform windowSun;
        private Image windowMoon, nightTint, dimmer;
        private TextMeshProUGUI pileLabel;
        private int skyDay = -1;
        private bool skyNight;
        private float night;

        private static readonly Color Dark = Board.Hex("#120E0C");
        private static readonly Color LampColor = Board.Hex("#F2B45A");

        public RectTransform BoardRect => board;

        private void Awake()
        {
            Current = this;
            Canvas canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) { enabled = false; return; }
            Transform root = canvas.rootCanvas.transform;
            BuildRoom(root);
            LayOutTable(root);
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        private void Start() => view = GameView.Current;

        // ---------- The room ----------

        private void BuildRoom(Transform canvas)
        {
            board = Board.Create(canvas, Board.Hex("#241C1A"), "TableBoard");
            board.parent.Find("TableBoardFill").SetAsFirstSibling();
            board.SetSiblingIndex(1);

            // Wall planks: repeating-linear-gradient(90deg, rgba(255,255,255,.025) 0 80px, rgba(0,0,0,.08) 80px 82px), top 330
            for (float x = 80f; x < 1280f; x += 82f)
                Plain(board, "Plank", x, 0f, 2f, 330f, new Color(0f, 0f, 0f, 0.08f));

            BuildWindow();

            // Shelf 120,60 150x190 (+3 border), two boards, three supplies
            Board.Box(board, "Shelf", 120f, 60f, 156f, 196f, Board.Hex("#2E2420"), 4f, Dark, 3f);
            Plain(board, "Board", 130f, 80f, 130f, 6f, Dark);
            Plain(board, "Board", 130f, 140f, 130f, 6f, Dark);
            Board.Box(board, "Supply", 140f, 96f, 30f, 44f, Board.Hex("#5A4A3A"), 0f, Dark, 2f);
            Board.Box(board, "Supply", 176f, 104f, 38f, 36f, Board.Hex("#44535A"), 0f, Dark, 2f);
            Board.Box(board, "Supply", 150f, 154f, 44f, 38f, Board.Hex("#6B4A2A"), 0f, Dark, 2f);

            // Lamp: pool of light 490,40 300x300, cord 638,0 3x70, shade 610,68 60x26 (+3 border), bulb 630,90 20x16
            lampGlow = Board.Rect(board, "LampGlow", 490f, 40f, 300f, 300f);
            var glow = lampGlow.gameObject.AddComponent<RawImage>();
            glow.texture = PoolTexture();
            glow.color = UITheme.WithAlpha(LampColor, 0.30f);
            glow.raycastTarget = false;

            seats = Board.Rect(board, "Seats", 0f, 0f, 1280f, 720f);
            spotlight = Board.Rect(board, "Spotlight", 0f, 0f, 300f, 420f);
            var spot = spotlight.gameObject.AddComponent<RawImage>();
            spot.texture = PoolTexture();
            spot.color = new Color(1f, 0.85f, 0.55f, 0f);
            spot.raycastTarget = false;

            // The table: 90,330 1100x390, clip-path polygon(18% 0, 82% 0, 100% 100%, 0 100%), #3E2A1F
            var table = Board.Rect(board, "Table", 90f, 330f, 1100f, 390f).gameObject.AddComponent<RawImage>();
            table.texture = Board.Polygon(new[] { new Vector2(0.18f, 0f), new Vector2(0.82f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) },
                Board.Hex("#3E2A1F"), 1100, 390);
            table.raycastTarget = false;
            Board.Box(board, "Edge", 289f, 322f, 702f, 14f, Board.Hex("#2A1C15"), 3f);
            DashedOval(board, 420f, 380f, 446f, 156f, new Color(244f / 255f, 233f / 255f, 216f / 255f, 0.18f));

            // Lamp in front of the wall and the table
            Plain(board, "Cord", 638f, 0f, 3f, 70f, Dark);
            Board.Box(board, "Shade", 610f, 68f, 66f, 32f, Board.Hex("#2D3A3E"), 30f, Dark, 3f, 4f);
            Board.Box(board, "Bulb", 630f, 90f, 20f, 16f, Board.Hex("#FFD27A"), 0f, radiusBottom: 10f);

            // 03-4: draw pile at 520,400 (backs at 0,0 / 4,-4 / 8,-8) and its label; the Rondo label
            for (int i = 0; i < 3; i++)
            {
                RectTransform back = Board.Rect(board, "PileCard", 520f + 4f * i, 400f - 4f * i, 74f, 104f);
                CardFace.DrawBack(back, null, 74f, 104f);
            }
            pileLabel = Board.Text(board, "PileLabel", "Draw pile", 520f, 510f, 90f, 14f, 12f, UITheme.Cream, bold: true, align: TextAlignmentOptions.Top);
            Board.Text(board, "RondoLabel", "Rondo · from Day 6", 686f, 504f, 90f, 30f, 11f, Board.Hex("#B9AFA3"), bold: true,
                align: TextAlignmentOptions.Top).textWrappingMode = TextWrappingModes.Normal;

            dimmer = Plain(board, "SpotlightDim", 0f, 0f, 1280f, 720f, new Color(0f, 0f, 0f, 0f));
            nightTint = Plain(board, "NightTint", 0f, 0f, 1280f, 720f, new Color(0.04f, 0.13f, 0.17f, 0f));
        }

        private void BuildWindow()
        {
            // 820,70 240x150, border 8 #3A2C24, radius 4
            RectTransform frame = Board.Box(board, "Window", 820f, 70f, 256f, 166f, Board.Hex("#3B2A4A"), 4f, Board.Hex("#3A2C24"), 8f);
            var glass = Board.Rect(frame, "Glass", 8f, 8f, 240f, 150f);
            glass.gameObject.AddComponent<RectMask2D>();
            windowSky = Board.Rect(glass, "Sky", 0f, 0f, 240f, 150f).gameObject.AddComponent<RawImage>();
            windowSky.raycastTarget = false;
            var sunGlow = Board.Glow(glass, "SunGlow", 90f, 62f, 54f, 54f, 30f, 0f, UITheme.WithAlpha(UITheme.Sun, 0.8f));
            windowSun = Board.Ellipse(glass, "Sun", 90f, 62f, 54f, 54f, UITheme.Sun);
            sunGlow.transform.SetParent(windowSun, true);
            windowMoon = Board.Ellipse(glass, "Moon", 50f, 26f, 34f, 34f, UITheme.Cream).GetComponent<Image>();
            var hills = Board.Rect(glass, "Hills", 0f, 116f, 240f, 34f).gameObject.AddComponent<RawImage>();
            hills.texture = Board.Polygon(new[] { new Vector2(0f, .6f), new Vector2(.12f, .4f), new Vector2(.22f, .55f), new Vector2(.35f, .2f), new Vector2(.46f, .5f),
                new Vector2(.6f, .35f), new Vector2(.72f, .6f), new Vector2(.85f, .3f), new Vector2(1f, .5f), new Vector2(1f, 1f), new Vector2(0f, 1f) }, Dark, 480, 68);
            hills.raycastTarget = false;
            Plain(glass, "Bar", 116f, 0f, 8f, 150f, Board.Hex("#3A2C24"));
        }

        /// <summary>border-radius: 50% with border: 3px dashed, as short dashes along the ellipse.</summary>
        private static void DashedOval(Transform parent, float left, float top, float w, float h, Color color)
        {
            var oval = Board.Rect(parent, "Oval", left, top, w, h);
            const int dashes = 46;
            for (int i = 0; i < dashes; i++)
            {
                float a = i * Mathf.PI * 2f / dashes;
                Vector2 p = new Vector2(Mathf.Cos(a) * (w - 3f) / 2f, Mathf.Sin(a) * (h - 3f) / 2f);
                Vector2 tangent = new Vector2(-Mathf.Sin(a) * w, Mathf.Cos(a) * h).normalized;
                var dash = NewRect("Dash", oval, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                dash.sizeDelta = new Vector2(9f * Board.S, 3f * Board.S);
                dash.anchoredPosition = p * Board.S;
                dash.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg);
                Image image = dash.gameObject.AddComponent<Image>();
                image.color = color;
                image.raycastTarget = false;
            }
        }

        private static Image Plain(Transform parent, string name, float left, float top, float w, float h, Color color)
        {
            Image image = Board.Rect(parent, name, left, top, w, h).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        // ---------- Seats ----------

        /// <summary>Seats a puppet for the opponent this many seats after you, at the board's spot and scale 1.15.</summary>
        public Puppet SeatPuppet(int seatsAfterYou, int seatNumber)
        {
            var s = SeatBox[Mathf.Clamp(seatsAfterYou, 1, 3)];
            float w = s.big ? 124f : 94f, h = s.big ? 148f : 140f;
            Vector2 foot = new Vector2((s.left + w / 2f) / 1280f, 1f - (s.top + h * 1.15f) / 720f);
            return Puppet.Create(seats, foot, seatNumber, h * 1.15f * Board.S, s.big);
        }

        // ---------- Live state ----------

        private void Update()
        {
            if (view == null) { view = GameView.Current; if (view == null) return; }

            night = Mathf.MoveTowards(night, view.EyesClosed ? 1f : 0f, Time.deltaTime / 1.2f);
            lampGlow.GetComponent<RawImage>().color = UITheme.WithAlpha(LampColor, 0.30f * (1f - night));
            nightTint.color = new Color(nightTint.color.r, nightTint.color.g, nightTint.color.b, 0.5f * night);
            pileLabel.text = $"Draw pile · {view.DeckCount}";

            if (view.CurrentDay != skyDay || view.EyesClosed != skyNight) PaintWindow(view.CurrentDay, view.SundownDay, view.EyesClosed);

            // 05-2: a soft light on whoever is taking their Day turn
            int seat = SeatOf(view.ActivePlayer);
            bool spot = seat > 0 && !view.IsLocalTurn && view.CurrentState == GameState.DayPhase && !view.EyesClosed;
            if (spot)
            {
                var s = SeatBox[seat];
                Board.At(spotlight, s.left + (s.big ? 62f : 47f) - 150f, s.top - 120f, 300f, 420f);
            }
            var spotImage = spotlight.GetComponent<RawImage>();
            spotImage.color = new Color(1f, 0.85f, 0.55f, Mathf.MoveTowards(spotImage.color.a, spot ? 0.3f : 0f, Time.deltaTime * 2f));
            dimmer.color = new Color(0f, 0f, 0f, Mathf.MoveTowards(dimmer.color.a, spot ? 0.25f : 0f, Time.deltaTime * 2f));
        }

        private int SeatOf(PlayerData player)
        {
            if (player == null || view == null) return 0;
            for (int i = 1; i <= 3; i++) if (view.GetPlayerAfterLocal(i) == player) return i;
            return 0;
        }

        /// <summary>The board's window: linear-gradient(#3B2A4A, #6B331E 55%, #F28C3A) on Day 1, darker each Day.</summary>
        private void PaintWindow(int day, int sundown, bool isNight)
        {
            skyDay = day;
            skyNight = isNight;
            float t = Mathf.Clamp01((day - 1f) / Mathf.Max(1f, sundown - 1f));
            Color Dim(string hex) => Color.Lerp(Board.Hex(hex), Board.Hex("#07070C"), t * 0.85f);
            windowSky.texture = isNight
                ? Board.Gradient((0f, Board.Hex("#03040A")), (0.55f, Board.Hex("#0B1020")), (1f, Board.Hex("#14193A")))
                : Board.Gradient((0f, Dim("#3B2A4A")), (0.55f, Dim("#6B331E")), (1f, Dim("#F28C3A")));
            windowSun.gameObject.SetActive(!isNight);
            Board.At(windowSun, 90f, 62f + t * 50f, 54f, 54f);
            windowMoon.gameObject.SetActive(isNight);
        }

        // ---------- The scene's pieces, where the board has them ----------

        private void LayOutTable(Transform canvas)
        {
            Transform tableArea = canvas.Find("TableArea");
            if (tableArea != null)
            {
                Stretch((RectTransform)tableArea);
                DisableLayout(tableArea);
                // Each zone covers its tag and its cards on the table, so a tap opens the close-up
                PlaceZone(tableArea.Find("PlayerLeft"), 1);
                PlaceZone(tableArea.Find("PlayerTop"), 2);
                PlaceZone(tableArea.Find("PlayerRight"), 3);

                Transform cluster = tableArea.Find("CenterCluster");
                if (cluster != null)
                {
                    Stretch((RectTransform)cluster);
                    DisableLayout(cluster);
                    // The pile keeps its tap-to-draw; its look is drawn by the room
                    Transform pile = cluster.Find("DrawPile");
                    if (pile != null)
                    {
                        PlaceOnBoard((RectTransform)pile, 520f, 392f, 82f, 112f);
                        foreach (Graphic g in pile.GetComponentsInChildren<Graphic>(true))
                            if (g.transform != pile) g.gameObject.SetActive(false);
                        Image hit = pile.GetComponent<Image>();
                        if (hit != null) hit.color = new Color(0f, 0f, 0f, 0f);
                    }
                    // The Rondo dial (212 px with its rim) shrinks to the board's 104 px spot at 680,404
                    Transform wheel = cluster.Find("RondoWheel");
                    if (wheel != null)
                    {
                        PlaceOnBoard((RectTransform)wheel, 680f, 404f, 104f, 104f);
                        wheel.localScale = Vector3.one * (104f * Board.S / 212f);
                        ((RectTransform)wheel).sizeDelta = Vector2.one * 212f;
                    }
                    // The board has no running log on the table; the banners and the morning recap tell the story
                    Transform log = cluster.Find("PlaySpace");
                    if (log != null) log.gameObject.SetActive(false);
                }
            }

            // 03-9: your hand along the bottom (cards 104 x 146, the fan centred under the table)
            Transform handArea = canvas.Find("HandArea");
            if (handArea != null)
            {
                DisableLayout(handArea);
                PlaceOnBoard((RectTransform)handArea, 300f, 548f, 680f, 172f);
                foreach (string hidden in new[] { "HandLabel", "Divider" })
                {
                    Transform t = handArea.Find(hidden);
                    if (t != null) t.gameObject.SetActive(false);
                }
                Transform row = handArea.Find("HandRow");
                if (row != null) Stretch((RectTransform)row);
            }

            // 03-12: the action buttons stand in a column, right 24, bottom 24, 170 x 66, gap 10.
            // Their rows live inside HandArea, so they move up to the canvas first.
            Transform trade = FindDeep(canvas, "TradeButton"), steal = FindDeep(canvas, "StealButton");
            foreach (Transform buttonRow in new[] { trade?.parent, steal?.parent })
            {
                if (buttonRow == null) continue;
                buttonRow.SetParent(board, false);
                PlaceOnBoard((RectTransform)buttonRow, 1280f - 24f - 170f, 380f, 170f, 316f);
                var horizontal = buttonRow.GetComponent<HorizontalLayoutGroup>();
                if (horizontal != null) DestroyImmediate(horizontal);
                var column = buttonRow.GetComponent<VerticalLayoutGroup>() ?? buttonRow.gameObject.AddComponent<VerticalLayoutGroup>();
                column.spacing = 10f * Board.S;
                column.childAlignment = TextAnchor.LowerRight;
                column.childControlWidth = column.childControlHeight = true;
                column.childForceExpandWidth = column.childForceExpandHeight = false;
                foreach (Transform button in buttonRow)
                {
                    var size = button.GetComponent<LayoutElement>() ?? button.gameObject.AddComponent<LayoutElement>();
                    size.preferredHeight = 66f * Board.S;
                    size.preferredWidth = 170f * Board.S;
                    size.flexibleWidth = 0f;
                }
            }
        }

        private void PlaceZone(Transform zone, int seat)
        {
            if (zone == null) return;
            Vector2 tag = TagAt[seat];
            PlaceOnBoard((RectTransform)zone, tag.x - 16f, tag.y - 4f, 200f, 104f);
        }

        /// <summary>Puts a scene piece at board px (left, top, width, height) on the board.</summary>
        public void PlaceOnBoard(RectTransform rect, float left, float top, float w, float h)
        {
            Vector2 boardSize = board.sizeDelta;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(w * Board.S, h * Board.S);
            // The board and every parent used here (the canvas, TableArea, CenterCluster) share the same centre
            rect.anchoredPosition = new Vector2((left + w / 2f) * Board.S - boardSize.x / 2f, boardSize.y / 2f - (top + h / 2f) * Board.S);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void DisableLayout(Transform t)
        {
            var group = t.GetComponent<LayoutGroup>();
            if (group != null) group.enabled = false;
            var fitter = t.GetComponent<ContentSizeFitter>();
            if (fitter != null) fitter.enabled = false;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform child in root)
            {
                if (child.name == name) return child;
                Transform found = FindDeep(child, name);
                if (found != null) return found;
            }
            return null;
        }
    }
}
