using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TDTS.Data;
using TDTS.Managers;
using static TDTS.UI.SundownArt;

namespace TDTS.UI
{
    /// <summary>
    /// The title screen, built to wireframe board 01 (html/01_MainMenu.html) number for number:
    /// the environment (MenuBackground), the logo and tagline, Play online / Play vs bots / Tutorial,
    /// the Cards, Profile and Settings row, Quit on PC, the puppet by the hatch, the profile chip and
    /// the footer. Builds its own UI at runtime and hides the scene's older canvas.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Scene Names")]
        [SerializeField] private string lobbySceneName = "Lobby";
        [SerializeField] private string gameSceneName = "Game";
        [SerializeField] private string cardGallerySceneName = "CardGallery";

        [Header("Old scene panels (hidden; kept so their buttons still compile)")]
        [SerializeField] private GameObject howToPlayPanel;
        [SerializeField] private GameObject settingsPanel;

        private const string TutorialSeenKey = "menu.tutorialSeen";
        private static bool logoDropped; // the logo bounces in on first load only

        private Transform canvas;
        private RectTransform board, logo, profileChip;
        private GameObject newTag;
        private Vector2 logoHome;
        private float logoStart;

        private static readonly Color Ink = Board.Hex("#13191D");
        private static readonly Color Slate = Board.Hex("#2B2F33");

        private void Start()
        {
            HideSceneCanvas();
            EnsureCameraAndEventSystem();
            canvas = PlainCanvas(transform);
            MenuBackground background = MenuBackground.Create(canvas);
            board = background.BoardRect;

            // 01-8: the puppet stands by the hatch (board box 1170,452, 94 x 140)
            Puppet.Create(background.Foreground, new Vector2((1170f + 47f) / 1280f, 1f - 592f / 720f), 1, 140f * Board.S);

            BuildLogo();
            BuildButtons();
            BuildProfileChip();
            Board.Text(board, "Footer", $"v{Application.version} · Vartcade Studio", 856f, 693f, 400f, 14f, 11f, Board.Hex("#8A8178"),
                align: TextAlignmentOptions.TopRight);
            logoStart = Time.unscaledTime;
        }

        // The logo drops in with a small bounce, first load only
        private void Update()
        {
            if (logo == null || logoDropped) return;
            float t = (Time.unscaledTime - logoStart) / 0.7f;
            if (t >= 1f)
            {
                logo.anchoredPosition = logoHome;
                logoDropped = true;
                return;
            }
            float bounce = 1f - Mathf.Pow(1f - t, 3f) * Mathf.Cos(t * Mathf.PI * 2.5f);
            logo.anchoredPosition = logoHome + new Vector2(0f, Mathf.LerpUnclamped(160f, 0f, bounce));
        }

        public void OnPlayOnlinePressed() => SceneManager.LoadScene(lobbySceneName);
        public void OnPlayBotsPressed() => SceneManager.LoadScene(gameSceneName);
        public void OnPlayPressed() => OnPlayOnlinePressed(); // kept for the old scene buttons

        public void OnTutorialPressed()
        {
            // The guided game (W15) is still to come; until then the tutorial opens How to play
            PlayerPrefs.SetInt(TutorialSeenKey, 1);
            PlayerPrefs.Save();
            if (newTag != null) newTag.SetActive(false);
            MenuScreens.HowToPlay(canvas);
        }

        public void OnHowToPlayPressed() => MenuScreens.HowToPlay(canvas);
        public void OnCardsPressed() => SceneManager.LoadScene(cardGallerySceneName);
        public void OnSettingsPressed() => MenuScreens.Settings(canvas);
        public void OnProfilePressed() => MenuScreens.Profile(canvas, BuildProfileChip);

        public void OnQuitPressed()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void ClosePanel(GameObject panel)
        {
            if (panel != null) panel.SetActive(false);
        }

        // ---------- Building ----------

        private void HideSceneCanvas()
        {
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
                if (root != gameObject && root.GetComponent<Canvas>() != null) root.SetActive(false);
        }

        private static Transform PlainCanvas(Transform parent)
        {
            var go = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return go.transform;
        }

        // 01-3: left 80, top 70. TEN DAYS 96px/0.88 cream, letter-spacing 2, shadow 4 4; TO SUNDOWN 52px gold,
        // letter-spacing 4, shadow 3 3; tagline Special Elite 18px cream at 85%, 10px below
        private void BuildLogo()
        {
            logo = Board.Rect(board, "Logo", 80f, 70f, 800f, 180f);
            logoHome = logo.anchoredPosition;
            if (!logoDropped) logo.anchoredPosition = logoHome + new Vector2(0f, 160f);
            Board.Text(logo, "TenDays", "TEN DAYS", 0f, -8f, 800f, 96f, 96f, UITheme.Cream, BoardFont.Title, letterSpacing: 2f, shadow: new Vector2(4f, 4f));
            Board.Text(logo, "ToSundown", "TO SUNDOWN", 0f, 84.5f, 800f, 52f, 52f, UITheme.Gold, BoardFont.Title, letterSpacing: 4f, shadow: new Vector2(3f, 3f));
            Board.Text(logo, "Tagline", "The bunker has room for two. Make sure one of them is you.", 0f, 146.5f, 800f, 22f, 18f,
                UITheme.WithAlpha(UITheme.Cream, 0.85f), BoardFont.Flavor);
        }

        // 01-4 to 01-7: column at 80,300, 330 wide, gap 12. Buttons: Anton uppercase, letter-spacing 1,
        // 3px charcoal border, radius 6, hard shadow 0 4px 0 charcoal.
        private void BuildButtons()
        {
            float top = 300f;
            Button Next(string text, float height, Color fill, Color ink, float size, float padLeft, UnityEngine.Events.UnityAction action)
            {
                Button b = PosterButton(board, text, 80f, top, 330f, height, fill, ink, size, padLeft, action);
                top += height + 12f;
                return b;
            }

            Next("PLAY ONLINE", 64f, UITheme.Brick, UITheme.Cream, 30f, 22f, OnPlayOnlinePressed);
            Next("PLAY VS BOTS", 52f, UITheme.Cream, Ink, 22f, 18f, OnPlayBotsPressed);
            Button tutorial = Next("TUTORIAL", 52f, UITheme.Gold, Ink, 22f, 18f, OnTutorialPressed);

            // NEW tag: Roboto bold 11, charcoal pill, gold text, padding 4 8, radius 4, at the right padding edge
            var tag = Board.Box(tutorial.transform, "New", 330f - 6f - 18f - 44f, 15.5f, 44f, 19f, Ink, 4f);
            Board.Text(tag, "Label", "NEW", 0f, 3f, 44f, 13f, 11f, UITheme.Gold, bold: true, align: TextAlignmentOptions.Top);
            newTag = tag.gameObject;
            newTag.SetActive(PlayerPrefs.GetInt(TutorialSeenKey, 0) == 0);

            // Secondary row: three flex buttons, gap 10, #2B2F33, 17px, padding 10
            float w = (330f - 20f) / 3f;
            PosterButton(board, "CARDS", 80f, top, w, 43f, Slate, UITheme.Cream, 17f, -1f, OnCardsPressed);
            PosterButton(board, "PROFILE", 80f + w + 10f, top, w, 43f, Slate, UITheme.Cream, 17f, -1f, OnProfilePressed);
            PosterButton(board, "SETTINGS", 80f + 2f * (w + 10f), top, w, 43f, Slate, UITheme.Cream, 17f, -1f, OnSettingsPressed);
            top += 43f + 12f;

            // Quit (PC only): transparent, #B9AFA3 text, #555 border, no shadow, 16px, 120 wide
            if (!Application.isMobilePlatform)
                PosterButton(board, "QUIT", 80f, top, 120f, 38f, Board.Hex("#120D0E"), Board.Hex("#B9AFA3"), 16f, -1f, OnQuitPressed,
                    border: Board.Hex("#555555"), shadow: false);
        }

        /// <summary>
        /// A board button: border, fill, hard shadow, Anton label (left-padded, or centred when padLeft &lt; 0),
        /// hover tilt and press-down.
        /// </summary>
        private static Button PosterButton(Transform parent, string text, float left, float top, float width, float height,
            Color fill, Color ink, float size, float padLeft, UnityEngine.Events.UnityAction onClick, Color? border = null, bool shadow = true)
        {
            RectTransform face = Board.Box(parent, text, left, top, width, height, fill, 6f, border ?? Ink, 3f,
                shadow: shadow ? new Vector2(0f, 4f) : (Vector2?)null);

            // Centre the pivot so hover tilts and scales from the middle
            face.pivot = new Vector2(0.5f, 0.5f);
            face.anchoredPosition += new Vector2(width / 2f * Board.S, -height / 2f * Board.S);

            Image hit = face.GetComponent<Image>() ?? face.gameObject.AddComponent<Image>();
            if (hit.sprite == null && hit.color.a <= 0f) hit.color = new Color(0f, 0f, 0f, 0f);
            hit.raycastTarget = true;
            var button = face.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;
            button.onClick.AddListener(onClick);
            face.gameObject.AddComponent<MenuButtonFx>();

            bool centred = padLeft < 0f;
            var label = Board.Text(face, "Label", text, centred ? 0f : padLeft, 0f, centred ? width : width - padLeft, height, size, ink, BoardFont.Title,
                letterSpacing: 1f, align: centred ? TextAlignmentOptions.Center : TextAlignmentOptions.Left);
            return button;
        }

        // 01-9: right 24, top 20; padding 8 14 8 8; rgba(19,25,29,.85); radius 30; 2px #4A4A4A border;
        // 36px teal avatar with a cream ring; name bold 13 cream; stats 11 #B9AFA3
        private void BuildProfileChip()
        {
            if (profileChip != null) Destroy(profileChip.gameObject);
            PlayerProfile profile = PlayerProfile.Current;
            string name = MenuScreens.ProfileName;
            string stats = profile.gamesPlayed == 0 ? "View profile" : $"{profile.wins} wins · streak {profile.currentStreak}";

            // Width from the longer of the two lines, like the HTML's flex box
            float textWidth = Mathf.Max(Measure(name, 13f, true), Measure(stats, 11f, false));
            float width = 2f + 8f + 36f + 10f + textWidth + 14f + 2f;
            float left = 1280f - 24f - width;
            // rgba(19,25,29,.85) over the night sky comes out as #12171C
            profileChip = Board.Box(board, "ProfileChip", left, 20f, width, 56f, Board.Hex("#12171C"), 30f, Board.Hex("#4A4A4A"), 2f);
            Image hit = profileChip.GetComponent<Image>();
            hit.raycastTarget = true;
            var button = profileChip.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(OnProfilePressed);

            Board.Ellipse(profileChip, "Avatar", 10f, 10f, 36f, 36f, UITheme.Teal, UITheme.Cream, 2f);
            Board.Text(profileChip, "Name", name, 56f, 15f, textWidth + 4f, 15f, 13f, UITheme.Cream, bold: true);
            Board.Text(profileChip, "Stats", stats, 56f, 32f, textWidth + 4f, 13f, 11f, Board.Hex("#B9AFA3"));
        }

        private float Measure(string text, float size, bool bold)
        {
            var probe = Board.Text(board, "Measure", text, 0f, 0f, 400f, 20f, size, Color.clear, bold: bold);
            float width = probe.GetPreferredValues(text).x / Board.S;
            Destroy(probe.gameObject);
            return width;
        }
    }
}
