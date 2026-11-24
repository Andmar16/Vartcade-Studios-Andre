using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TDTS.Managers;
using static TDTS.UI.SundownArt;

namespace TDTS.UI
{
    /// <summary>
    /// Wireframe board 01, items 1 and 2: the Main Menu environment, drawn to the board's exact
    /// shapes (html/01_MainMenu.html) on a 1280 x 720 board scaled to 1920 x 1080: the sky gradient,
    /// the half sun with its glow, the cloud band, the ruins and ground silhouettes, the dead tree,
    /// the bunker hatch with its lid, post and bulb, and the stars. Then the motion from the notes:
    /// the sky breathes, the sun sinks 20 px and rises over 60 s, clouds drift (90 s loop), the bulb
    /// flickers (never more than 3 times a second), the lid rattles every 8 to 12 s, ash drifts, and the
    /// mouse adds a little parallax. Reduce motion stops it all and keeps the bulb on.
    /// </summary>
    public class MenuBackground : MonoBehaviour
    {
        private readonly List<(RectTransform rect, float depth)> layers = new List<(RectTransform, float)>();
        private readonly List<(RectTransform rect, Vector2 speed)> ash = new List<(RectTransform, Vector2)>();

        private RawImage sky;
        private RectTransform sun, clouds, lid;
        private Vector2 sunHome, cloudsHome, lidHome;
        private Image bulb;
        private RawImage bulbGlow;
        private float nextFlicker, flickerOffUntil, nextRattle, rattleUntil;
        private Vector2 parallax;

        /// <summary>The board everything sits on (1920 x 1080); place more pieces with Board.At.</summary>
        public RectTransform BoardRect { get; private set; }

        /// <summary>The front layer, where the puppet stands.</summary>
        public RectTransform Foreground { get; private set; }

        private static readonly Color Ground = Board.Hex("#0E0A0B");
        private static readonly Color BulbOn = Board.Hex("#FFD27A");

        public static MenuBackground Create(Transform canvas)
        {
            RectTransform board = Board.Create(canvas, UITheme.SkyTop, "MenuBoard");
            var bg = board.gameObject.AddComponent<MenuBackground>();
            bg.BoardRect = board;
            bg.Build(board);
            return bg;
        }

        private RectTransform Layer(RectTransform board, string name, float depth)
        {
            var rect = NewRect(name, board, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            layers.Add((rect, depth));
            return rect;
        }

        private void Build(RectTransform board)
        {
            // Sky: linear-gradient(180deg, #0B0E1A 0%, #1A1C33 42%, #4A2A2A 68%, #6B331E 78%, #F28C3A 86%)
            RectTransform skyLayer = Layer(board, "Sky", 4f);
            sky = NewRect("Gradient", skyLayer, Vector2.zero, Vector2.one, new Vector2(-30f, -30f), new Vector2(30f, 30f)).gameObject.AddComponent<RawImage>();
            sky.texture = Board.Gradient((0f, Board.Hex("#0B0E1A")), (0.42f, Board.Hex("#1A1C33")), (0.68f, Board.Hex("#4A2A2A")),
                (0.78f, Board.Hex("#6B331E")), (0.86f, Board.Hex("#F28C3A")));
            sky.raycastTarget = false;

            // Stars (exact spots from the board)
            (float x, float y, float s, float a)[] stars =
            {
                (120, 140, 4, .5f), (300, 90, 3, .4f), (520, 210, 5, .3f), (760, 120, 3, .5f), (980, 260, 4, .4f), (1150, 80, 3, .5f),
                (1210, 330, 5, .3f), (640, 60, 3, .4f), (420, 330, 4, .3f), (880, 380, 3, .5f), (220, 420, 4, .4f), (1060, 450, 3, .3f),
            };
            foreach (var star in stars) Board.Ellipse(skyLayer, "Star", star.x, star.y, star.s, star.s, UITheme.WithAlpha(UITheme.Cream, star.a));

            // The half sun at 700,520 (260 x 130) with box-shadow 0 0 80px 20px rgba(242,140,58,.6)
            RectTransform sunLayer = Layer(board, "Sun", 6f);
            sun = Board.Rect(sunLayer, "Sun", 0f, 0f, 1280f, 720f);
            sunHome = sun.anchoredPosition;
            Board.Glow(sun, "Glow", 700f, 520f, 260f, 130f, 80f, 20f, UITheme.WithAlpha(UITheme.Sun, 0.6f));
            var half = Board.Rect(sun, "Half", 700f, 520f, 260f, 130f);
            half.gameObject.AddComponent<RectMask2D>();
            Board.Ellipse(half, "Disc", 0f, 0f, 260f, 260f, UITheme.Sun);

            // Cloud band: top 300, height 70, opacity .35, two #3A3050 ellipses at 30% / 75%
            RectTransform cloudLayer = Layer(board, "Clouds", 8f);
            clouds = Board.Rect(cloudLayer, "Band", 0f, 300f, 1280f, 70f);
            cloudsHome = clouds.anchoredPosition;
            var cloudGroup = clouds.gameObject.AddComponent<CanvasGroup>();
            cloudGroup.alpha = 0.35f;
            cloudGroup.blocksRaycasts = false;
            foreach ((float cx, float cy, float w) in new[] { (0.30f, 0.5f, 760f), (0.75f, 0.4f, 700f), (1.30f, 0.5f, 760f), (1.75f, 0.4f, 700f) })
                Board.Glow(clouds, "Cloud", cx * 1280f - w / 2f, cy * 70f - 35f, w, 70f, 0f, 0f, Board.Hex("#3A3050"));

            // Ruins: bottom 120, height 120, #1A1012, clip-path polygon from the board
            RectTransform ruinsLayer = Layer(board, "Ruins", 10f);
            var ruins = Board.Rect(ruinsLayer, "Ruins", -10f, 480f, 1300f, 120f).gameObject.AddComponent<RawImage>();
            ruins.texture = Board.Polygon(Points(0, 70, 6, 40, 9, 55, 15, 20, 18, 22, 20, 45, 28, 35, 33, 60, 40, 30, 42, 32, 44, 10, 46, 12,
                47, 50, 55, 45, 63, 65, 70, 30, 74, 34, 80, 55, 88, 25, 93, 50, 100, 35, 100, 100, 0, 100), Board.Hex("#1A1012"));
            ruins.raycastTarget = false;

            // Ground, tree, hatch and bulb
            RectTransform front = Layer(board, "Ground", 14f);
            Foreground = front;
            var ground = Board.Rect(front, "Ground", -20f, 570f, 1320f, 170f).gameObject.AddComponent<RawImage>();
            ground.texture = Board.Polygon(Points(0, 27, 20, 18, 45, 31, 70, 13, 100, 25, 100, 100, 0, 100), Ground);
            ground.raycastTarget = false;

            Rotated(front, "Trunk", 540f, 400f, 10f, 190f, -6f, Ground);
            Rotated(front, "Branch", 500f, 430f, 70f, 6f, -30f, Ground);
            Rotated(front, "Branch", 548f, 450f, 60f, 5f, 25f, Ground);

            // Hatch 1000,545 200x40 (rounded top), lid 1060,530 80x18, post 1088,490 3x42, bulb 1078,478 24x20
            Board.Box(front, "Hatch", 1000f, 545f, 208f, 48f, Board.Hex("#2E3A3E"), 100f, Ground, 4f, 6f);
            lid = Board.Box(front, "Lid", 1060f, 530f, 86f, 24f, Board.Hex("#3D4B50"), 4f, Ground, 3f);
            lidHome = lid.anchoredPosition;
            Board.Rect(front, "Post", 1088f, 490f, 3f, 42f).gameObject.AddComponent<Image>().color = Ground;
            bulbGlow = Board.Glow(front, "BulbGlow", 1078f, 478f, 24f, 20f, 30f, 10f, UITheme.WithAlpha(BulbOn, 0.55f));
            bulb = Board.Ellipse(front, "Bulb", 1078f, 478f, 24f, 20f, BulbOn).GetComponent<Image>();

            // Ash in front of everything
            RectTransform ashLayer = Layer(board, "Ash", 18f);
            var rng = new System.Random(11);
            for (int i = 0; i < 36; i++)
            {
                float size = 2f + (float)rng.NextDouble() * 2.5f;
                var flake = Board.Rect(ashLayer, "Ash", (float)rng.NextDouble() * 1280f, (float)rng.NextDouble() * 720f, size, size);
                flake.gameObject.AddComponent<Image>().color = new Color(0.75f, 0.72f, 0.7f, 0.2f + (float)rng.NextDouble() * 0.25f);
                flake.GetComponent<Image>().raycastTarget = false;
                ash.Add((flake, new Vector2(-6f - (float)rng.NextDouble() * 10f, 8f + (float)rng.NextDouble() * 14f)));
            }

            ScheduleFlicker();
            nextRattle = Time.unscaledTime + Random.Range(8f, 12f);
        }

        private static Vector2[] Points(params float[] xy)
        {
            var pts = new Vector2[xy.Length / 2];
            for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2(xy[2 * i] / 100f, xy[2 * i + 1] / 100f);
            return pts;
        }

        /// <summary>A bar at board px, rotated around its centre like CSS transform: rotate().</summary>
        private static void Rotated(Transform parent, string name, float left, float top, float w, float h, float degrees, Color color)
        {
            var rect = Board.Rect(parent, name, left, top, w, h);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition += new Vector2(w / 2f * Board.S, -h / 2f * Board.S);
            rect.localEulerAngles = new Vector3(0f, 0f, -degrees); // CSS rotates clockwise
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            bool still = GameSettings.ReduceMotion;
            foreach (var (rect, _) in ash) rect.gameObject.SetActive(!still);
            if (still)
            {
                bulb.color = BulbOn;
                bulbGlow.color = UITheme.WithAlpha(BulbOn, 0.55f);
                return;
            }

            sky.color = Color.Lerp(Color.white, new Color(1f, 0.92f, 0.88f), (Mathf.Sin(t * Mathf.PI * 2f / 20f) + 1f) * 0.5f);
            sun.anchoredPosition = sunHome + new Vector2(0f, (-10f + Mathf.Cos(t * Mathf.PI * 2f / 60f) * 10f) * Board.S);
            clouds.anchoredPosition = cloudsHome + new Vector2(-Mathf.Repeat(t / 90f, 1f) * 1280f * Board.S, 0f);

            foreach (var (rect, speed) in ash)
            {
                Vector2 p = rect.anchoredPosition + speed * Board.S * Time.unscaledDeltaTime;
                if (p.y > 0f) p.y = -720f * Board.S;
                if (p.x < 0f) p.x = 1280f * Board.S;
                rect.anchoredPosition = p;
            }

            if (t >= nextFlicker) { flickerOffUntil = t + Random.Range(0.06f, 0.14f); ScheduleFlicker(); }
            bool on = t >= flickerOffUntil;
            bulb.color = on ? BulbOn : Board.Hex("#6B5A3A");
            bulbGlow.color = UITheme.WithAlpha(BulbOn, on ? 0.55f : 0.08f);

            if (t >= nextRattle) { rattleUntil = t + 0.5f; nextRattle = t + Random.Range(8f, 12f); }
            lid.anchoredPosition = lidHome + new Vector2(t < rattleUntil ? Mathf.Sin(t * 60f) * 1.5f : 0f, 0f);

            Vector2 target = Vector2.zero;
            if (Mouse.current != null && Screen.width > 0)
            {
                Vector2 m = Mouse.current.position.ReadValue();
                target = Vector2.ClampMagnitude(new Vector2(m.x / Screen.width - 0.5f, m.y / Screen.height - 0.5f) * 2f, 1.4f);
            }
            parallax = Vector2.Lerp(parallax, target, 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));
            foreach (var (rect, depth) in layers) rect.anchoredPosition = -parallax * depth;
        }

        private void ScheduleFlicker() =>
            nextFlicker = Time.unscaledTime + (Random.value < 0.3f ? Random.Range(0.34f, 0.6f) : Random.Range(2f, 6f));

        /// <summary>A flat shape placed by an anchor point (fraction of the parent) with a size in pixels.</summary>
        public static RectTransform Shape(Transform parent, Vector2 anchor, Vector2 size, Color color, float rotation = 0f,
            bool circle = false, float cornerScale = 0f, Vector2? pivot = null)
        {
            var rect = NewRect("Shape", parent, anchor, anchor, Vector2.zero, Vector2.zero);
            rect.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;
            rect.localEulerAngles = new Vector3(0f, 0f, rotation);
            Image image = rect.gameObject.AddComponent<Image>();
            if (circle) image.sprite = CircleSprite();
            else if (cornerScale > 0f) Rounded(image, color, cornerScale);
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }
    }
}
