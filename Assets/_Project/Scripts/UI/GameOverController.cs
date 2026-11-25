using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TDTS.Data;
using TDTS.Managers;
using TDTS.Networking;
using static TDTS.UI.SundownArt;

namespace TDTS.UI
{
    /// <summary>
    /// The Sundown results screen. When the state machine reaches Sundown, the table dims and a
    /// card rises with your own fate up top, then everyone's result one row at a time (spec R1/R2):
    /// who got inside the bunker and why, who was left outside and why.
    /// Built in code; the scene's old panel stays hidden. Never triggered manually.
    /// </summary>
    public class GameOverController : MonoBehaviour
    {
        [Header("Old scene UI (hidden; the screen is built in code)")]
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private TextMeshProUGUI resultText;

        [Header("Scene Names")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        [SerializeField] private float delaySeconds = 1.2f; // let the last move land first

        // Wireframe 09-3: gold SURVIVED, dark red LEFT OUTSIDE
        private static readonly Color Inside = UITheme.Gold;
        private static readonly Color Outside = UITheme.DarkRed;
        private static readonly Color OutsideText = new Color32(0xE0, 0x6A, 0x5E, 255);
        private static readonly Color RowColor = new Color32(0x1A, 0x1E, 0x2E, 255);

        private void Start()
        {
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (resultText != null) resultText.gameObject.SetActive(false);
            if (GameView.Current != null)
                GameView.Current.OnStateChanged += HandleStateChanged;
        }

        private void OnDestroy()
        {
            if (GameView.Current != null)
                GameView.Current.OnStateChanged -= HandleStateChanged;
        }

        private void HandleStateChanged(GameState previous, GameState next)
        {
            if (next != GameState.Sundown || recorded) return;
            RecordResult();
            StartCoroutine(Show());
        }

        // ---------- Your profile ----------

        private bool recorded;
        private bool newBestStreak;

        /// <summary>
        /// Adds this game to your profile straight away, before the screen appears, so leaving early
        /// still counts it. Uses the host's verdict and reason, since a client never sees unpeeked backs.
        /// </summary>
        private void RecordResult()
        {
            PlayerData me = GameView.Current?.LocalPlayer;
            if (me == null) return;
            recorded = true;

            bool heldKey = me.resultReason.Contains("Bunker Key");
            Match supply = Regex.Match(me.resultReason, @"\d+");
            newBestStreak = PlayerProfile.Current.Record(me.isSeated, heldKey,
                supply.Success ? int.Parse(supply.Value) : 0, NetworkGameBridge.IsOnline);
        }

        /// <summary>A line under your verdict about your streak, when there's one worth mentioning.</summary>
        private string StreakLine()
        {
            PlayerProfile profile = PlayerProfile.Current;
            if (!recorded) return "";
            if (newBestStreak && profile.longestStreak > 1) return $"<color=#E07A2E><b>{profile.longestStreak} wins in a row. New best streak!</b></color>";
            if (profile.currentStreak > 1) return $"<color=#E07A2E><b>{profile.currentStreak} wins in a row</b></color>";
            return "";
        }

        public void OnBackToMenuPressed()
        {
            Time.timeScale = 1f;
            if (NetworkGameBridge.IsOnline && SessionManager.Instance != null) _ = SessionManager.Instance.LeaveAsync();
            SceneManager.LoadScene(mainMenuSceneName);
        }

        private void OnPlayAgainPressed() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);

        // ---------- The screen ----------

        private IEnumerator Show()
        {
            yield return new WaitForSeconds(delaySeconds);
            if (TableRoom.Current != null)
            {
                yield return ShowBoard();
                yield break;
            }

            IGameView view = GameView.Current;
            Canvas canvas = FindAnyObjectByType<Canvas>();
            if (view == null || canvas == null) yield break;

            var players = view.Players.ToList(); // seat order; every seat is revealed (D-Q3)
            PlayerData me = view.LocalPlayer;
            bool survived = me != null && me.isSeated;
            int seated = players.Count(p => p.isSeated);

            RectTransform overlay = MenuScreens.Overlay("Sundown", canvas.rootCanvas.transform);
            overlay.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.78f);
            var fade = overlay.gameObject.AddComponent<CanvasGroup>();

            float rowsHeight = players.Count * 84f;
            float half = Mathf.Min(470f, 230f + rowsHeight / 2f);
            var panel = NewPanel("Panel", overlay, new Vector2(-560f, -half), new Vector2(560f, half));
            panel.anchorMin = panel.anchorMax = new Vector2(0.62f, 0.5f);
            var bunker = BuildBunker(overlay, players);

            // Your fate first, in the colour of the outcome
            var eyebrow = NewText("Eyebrow", panel, 24, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), Vector2.one, new Vector2(40f, -80f), new Vector2(-40f, -40f));
            eyebrow.text = $"SUNDOWN  ·  {seated} OF {players.Count} MADE IT INSIDE";
            eyebrow.characterSpacing = 16f;
            eyebrow.color = AccentColor;

            var verdict = SundownFonts.UseTitle(NewText("Verdict", panel, 84, FontStyles.Normal, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), Vector2.one, new Vector2(40f, -190f), new Vector2(-40f, -84f)));
            verdict.text = me == null ? "THE DOORS ARE CLOSED"
                : survived ? "YOU MADE IT INSIDE" : "YOU WERE LEFT OUTSIDE";
            verdict.color = me == null ? TextColor : survived ? Inside : OutsideText;
            verdict.enableAutoSizing = true;
            verdict.fontSizeMin = 40f;
            verdict.fontSizeMax = 84f;

            var why = NewText("Why", panel, 26, FontStyles.Normal, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), Vector2.one, new Vector2(40f, -236f), new Vector2(-40f, -190f));
            string streak = StreakLine();
            why.text = (me != null ? Reason(me) : "") + (streak.Length > 0 ? $"   ·   {streak}" : "");
            why.color = new Color(TextColor.r, TextColor.g, TextColor.b, 0.7f);

            // Everyone, survivors first
            var list = NewRect("Players", panel, Vector2.zero, Vector2.one, new Vector2(48f, 130f), new Vector2(-48f, -262f));
            var stack = list.gameObject.AddComponent<VerticalLayoutGroup>();
            stack.spacing = 10f;
            stack.childControlWidth = stack.childControlHeight = true;
            stack.childForceExpandWidth = true;
            stack.childForceExpandHeight = false;

            var rows = players.Select(p => Row(list, p, p == me)).ToList();

            var buttons = NewRect("Buttons", panel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-300f, 36f), new Vector2(300f, 104f));
            var line = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
            line.spacing = 14f;
            line.childControlWidth = line.childControlHeight = true;
            line.childForceExpandWidth = line.childForceExpandHeight = true;
            buttons.offsetMin = new Vector2(-420f, 36f);
            buttons.offsetMax = new Vector2(420f, 104f);
            if (!NetworkGameBridge.IsOnline) MakeButton(buttons, "Play again", UITheme.Brick, OnPlayAgainPressed, 26);
            if (GameManager.Instance != null && !NetworkGameBridge.IsOnline)
                MakeButton(buttons, "Show all hands", ButtonColor, () => ShowAllHands(canvas.rootCanvas.transform, players), 22);
            MakeButton(buttons, NetworkGameBridge.IsOnline ? "Leave table" : "Main menu",
                NetworkGameBridge.IsOnline ? AccentColor : ButtonColor, OnBackToMenuPressed, 26);

            // Fade in, then reveal the rows one by one
            foreach (CanvasGroup row in rows) row.alpha = 0f;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.4f)
            {
                fade.alpha = t;
                panel.anchoredPosition = new Vector2(0f, Mathf.Lerp(-30f, 0f, t));
                yield return null;
            }
            fade.alpha = 1f;
            panel.anchoredPosition = Vector2.zero;
            for (int i = 0; i < rows.Count; i++)
            {
                CanvasGroup row = rows[i];
                RectTransform rect = (RectTransform)row.transform;
                for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.3f)
                {
                    row.alpha = t;
                    rect.localPosition = new Vector3(Mathf.Lerp(60f, 0f, t), rect.localPosition.y, 0f);
                    yield return null;
                }
                row.alpha = 1f;
                if (i < bunker.Count) bunker[i].alpha = 1f;
                yield return new WaitForSecondsRealtime(0.7f);
            }
        }

        /// <summary>One player's line: a coloured marker, their name and why, and INSIDE or OUTSIDE.</summary>
        private static CanvasGroup Row(Transform parent, PlayerData player, bool isYou)
        {
            var row = NewRect(player.playerName, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 74f;
            Rounded(row.gameObject.AddComponent<Image>(), RowColor, 16).raycastTarget = false;
            Color fate = player.isSeated ? Inside : Outside;
            if (isYou)
            {
                var edge = row.gameObject.AddComponent<Outline>();
                edge.effectColor = UITheme.Gold;
                edge.effectDistance = new Vector2(3f, -3f);
            }

            var marker = NewRect("Marker", row, Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 10f), new Vector2(8f, -10f));
            Rounded(marker.gameObject.AddComponent<Image>(), fate, 4).raycastTarget = false;

            var name = NewText("Name", row, 30, FontStyles.Bold, TextAlignmentOptions.MidlineLeft,
                Vector2.zero, new Vector2(0.72f, 1f), new Vector2(30f, 0f), Vector2.zero);
            name.text = $"{player.playerName}{(isYou ? "  <size=65%><color=#E5A836>YOU</color></size>" : "")}" +
                        $"   <size=70%><color=#A9AEBD>{Reason(player)}</color></size>";
            name.color = TextColor;
            name.enableAutoSizing = true;
            name.fontSizeMin = 16f;
            name.fontSizeMax = 30f;

            var pill = NewRect("Fate", row, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-230f, -22f), new Vector2(-20f, 22f));
            Rounded(pill.gameObject.AddComponent<Image>(), fate, 22).raycastTarget = false;
            var label = NewText("Label", pill, 20, FontStyles.Bold, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            label.text = player.isSeated ? "SURVIVED" : "LEFT OUTSIDE";
            label.characterSpacing = 6f;
            label.color = player.isSeated ? UITheme.Charcoal : UITheme.Cream;

            return row.gameObject.AddComponent<CanvasGroup>();
        }

        // ---------- Board 09, exactly ----------

        /// <summary>
        /// Wireframe board 09 (html/09_SundownResults.html): night sky, ground, the bunker (130,280) with its
        /// glowing door and survivors standing in front of it, SUNDOWN (560,40), one row per seat (560, from top
        /// 170, 660 x 104, 120 apart) revealed a second apart, and Play again / Menu / Show all hands.
        /// </summary>
        private IEnumerator ShowBoard()
        {
            IGameView view = GameView.Current;
            Canvas canvas = FindAnyObjectByType<Canvas>();
            if (view == null || canvas == null) yield break;
            var players = view.Players.ToList();
            PlayerData me = view.LocalPlayer;

            RectTransform board = Board.Create(canvas.rootCanvas.transform, Board.Hex("#0B0E1A"), "Sundown");
            Transform fill = board.parent.Find("SundownFill");
            var fade = board.gameObject.AddComponent<CanvasGroup>();
            var fillFade = fill.gameObject.AddComponent<CanvasGroup>();

            var sky = NewRect("Sky", board, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<RawImage>();
            sky.texture = Board.Gradient((0f, Board.Hex("#05060C")), (0.5f, Board.Hex("#0B0E1A")), (1f, Board.Hex("#1A1012")));
            var ground = Board.Rect(board, "Ground", 0f, 560f, 1280f, 160f).gameObject.AddComponent<RawImage>();
            ground.texture = Board.Polygon(new[] { new Vector2(0f, .3f), new Vector2(.25f, .22f), new Vector2(.5f, .35f), new Vector2(.75f, .18f),
                new Vector2(1f, .3f), new Vector2(1f, 1f), new Vector2(0f, 1f) }, Board.Hex("#0E0A0B"), 1280, 160);

            // Bunker 130,280 300x320 (+6 border), round top; door 175,330 210x270 glowing
            Board.Box(board, "Bunker", 130f, 280f, 312f, 332f, Board.Hex("#232E33"), 156f, Board.Hex("#0E0A0B"), 6f, 0f);
            RectTransform door = Board.Box(board, "Door", 175f, 330f, 210f, 270f, Board.Hex("#B5782A"), 105f, radiusBottom: 0f);
            Board.Glow(door, "Light", 50f, 120f, 110f, 120f, 40f, 0f, Board.Hex("#FFD27A", 0.9f));
            Board.Text(board, "BunkerLabel", $"BUNKER · {view.BunkerCapacity} SEATS", 160f, 150f, 240f, 26f, 22f, UITheme.Gold, BoardFont.Title,
                letterSpacing: 2f, align: TextAlignmentOptions.Top);

            // Survivors stand at the door (big at 200,430 scale 1; the next at 290,440 scale .95; a third further right)
            var walkers = new List<CanvasGroup>();
            var survivors = players.Where(p => p.isSeated).ToList();
            (float left, float top, float scale)[] spots = { (200f, 430f, 1f), (290f, 440f, 0.95f), (110f, 444f, 0.9f) };
            for (int i = 0; i < players.Count; i++)
            {
                int s = survivors.IndexOf(players[i]);
                if (s < 0 || s >= spots.Length) { walkers.Add(null); continue; }
                bool big = i % 2 == 0;
                float w = big ? 124f : 94f, h = big ? 148f : 140f;
                var spot = spots[s];
                Puppet p = Puppet.Create(board, new Vector2((spot.left + w / 2f) / 1280f, 1f - (spot.top + h * spot.scale) / 720f), i + 1, h * spot.scale * Board.S, big);
                var g = p.gameObject.AddComponent<CanvasGroup>();
                g.alpha = 0f;
                walkers.Add(g);
            }

            Board.Text(board, "Title", "SUNDOWN", 560f, 36f, 500f, 70f, 64f, UITheme.Cream, BoardFont.Title, letterSpacing: 2f);
            string streak = StreakLine();
            Board.Text(board, "Subtitle", $"Day {view.SundownDay} is over. The hatch is closing.", 560f, 108f, 660f, 22f, 17f, Board.Hex("#B9AFA3"), BoardFont.Flavor);

            // Rows: 660 x 104, 120 apart from top 170 (tighter for 5-6 players)
            float step = Mathf.Min(120f, (634f - 170f) / players.Count);
            float rowH = Mathf.Min(104f, step - 8f);
            var rows = new List<CanvasGroup>();
            for (int i = 0; i < players.Count; i++)
            {
                PlayerData p = players[i];
                bool won = p.isSeated;
                RectTransform row = Board.Box(board, "Row", 560f, 170f + i * step, 660f, rowH, Board.Hex("#12171B"), 12f, won ? UITheme.Gold : UITheme.DarkRed, 3f);
                var clip = Board.Rect(row, "Clip", 3f, 3f, 654f, rowH - 6f);
                clip.gameObject.AddComponent<RectMask2D>();
                bool big = i % 2 == 0;
                float w = big ? 124f : 94f, h = big ? 148f : 140f;
                Puppet.Create(clip, new Vector2((1f + w * 0.72f / 2f + (big ? 0f : 15f)) / 654f, 1f - (-5f + h * 0.72f) / (rowH - 6f)), i + 1, h * 0.72f * Board.S, big);
                Board.Text(row, "Name", p == me ? "You" : p.playerName, 120f, rowH / 2f - 22f, 360f, 30f, 26f, UITheme.Cream, BoardFont.Title);
                Board.Text(row, "Reason", Reason(p) + (p == me && streak.Length > 0 ? $"   {streak}" : ""), 120f, rowH / 2f + 10f, 380f, 18f, 14f, Board.Hex("#B9AFA3"));
                string tagText = won ? "SURVIVED" : "LEFT OUTSIDE";
                float tagW = Board.Measure(row, tagText, 22f, BoardFont.Title, letterSpacing: 1f) + 28f;
                RectTransform tag = Board.Box(row, "Tag", 660f - 3f - 20f - tagW, rowH / 2f - 19f, tagW, 38f, won ? UITheme.Gold : UITheme.DarkRed, 6f);
                Board.Text(tag, "Label", tagText, 0f, 0f, tagW, 38f, 22f, won ? UITheme.Charcoal : UITheme.Cream, BoardFont.Title, letterSpacing: 1f,
                    align: TextAlignmentOptions.Center);
                var g = row.gameObject.AddComponent<CanvasGroup>();
                g.alpha = 0f;
                rows.Add(g);
            }

            // Buttons: left 560, bottom 26, gap 14
            float x = 560f;
            void Add(string text, Color fillColor, UnityEngine.Events.UnityAction action, bool outlined = false)
            {
                float bw = Board.Measure(board, text, 22f, BoardFont.Title, letterSpacing: 1f) + 36f + 6f;
                Board.Poster(board, text, x, 720f - 26f - 52f, bw, 52f, fillColor, UITheme.Cream, 22f, -1f, action,
                    border: outlined ? Board.Hex("#6A6058") : (Color?)null, shadow: !outlined);
                x += bw + 14f;
            }
            if (!NetworkGameBridge.IsOnline) Add("PLAY AGAIN", UITheme.Brick, OnPlayAgainPressed);
            Add(NetworkGameBridge.IsOnline ? "LEAVE TABLE" : "MENU", Board.Hex("#2B2F33"), OnBackToMenuPressed);
            if (GameManager.Instance != null && !NetworkGameBridge.IsOnline)
                Add("SHOW ALL HANDS", Board.Hex("#0D0F16"), () => ShowAllHands(canvas.rootCanvas.transform, players), outlined: true);

            // Fade in, then a row a second, survivors stepping up to the door as theirs appears
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.5f)
            {
                fade.alpha = fillFade.alpha = t;
                yield return null;
            }
            fade.alpha = fillFade.alpha = 1f;
            for (int i = 0; i < rows.Count; i++)
            {
                RectTransform rect = (RectTransform)rows[i].transform;
                Vector2 home = rect.anchoredPosition;
                for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.3f)
                {
                    rows[i].alpha = Mathf.Clamp01(t * 2f);
                    rect.anchoredPosition = home + new Vector2(Mathf.LerpUnclamped(60f, 0f, Motion.OutBack(t)), 0f);
                    yield return null;
                }
                rows[i].alpha = 1f;
                rect.anchoredPosition = home;
                if (walkers[i] != null)
                {
                    walkers[i].alpha = 1f;
                    // The puppet pops up from its feet
                    RectTransform walker = (RectTransform)walkers[i].transform;
                    Vector3 full = walker.localScale;
                    Motion.Run(0.4f, t => walker.localScale = new Vector3(full.x * Mathf.LerpUnclamped(0.6f, 1f, Motion.OutBack(t)),
                        full.y * Mathf.LerpUnclamped(0.2f, 1f, Motion.OutBack(t, 2.5f)), 1f), walker);
                }
                yield return new WaitForSecondsRealtime(0.7f);
            }
        }

        // ---------- 09-1 Bunker scene ----------

        /// <summary>
        /// Left of the results: the glowing hatch. Each player's puppet appears as their row is
        /// revealed: survivors in the light by the hatch, everyone else out in the dark.
        /// </summary>
        private static System.Collections.Generic.List<CanvasGroup> BuildBunker(RectTransform overlay, System.Collections.Generic.List<PlayerData> players)
        {
            var scene = NewRect("Bunker", overlay, Vector2.zero, new Vector2(0.3f, 1f), Vector2.zero, Vector2.zero);
            var glow = NewRect("Glow", scene, new Vector2(0.5f, 0.42f), new Vector2(0.5f, 0.42f), Vector2.zero, Vector2.zero);
            glow.sizeDelta = new Vector2(620f, 620f);
            var glowImage = glow.gameObject.AddComponent<RawImage>();
            glowImage.texture = PoolTexture();
            glowImage.color = UITheme.WithAlpha(UITheme.Gold, 0.35f);
            glowImage.raycastTarget = false;
            MenuBackground.Shape(scene, new Vector2(0.5f, 0.3f), new Vector2(380f, 130f), new Color32(0x2C, 0x37, 0x3C, 255), cornerScale: 120f, pivot: new Vector2(0.5f, 0f));
            MenuBackground.Shape(scene, new Vector2(0.5f, 0.42f), new Vector2(170f, 26f), UITheme.Gold, cornerScale: 6f);
            var ground = NewRect("Ground", scene, Vector2.zero, new Vector2(1f, 0.3f), Vector2.zero, Vector2.zero);
            ground.gameObject.AddComponent<Image>().color = new Color32(0x0E, 0x0A, 0x0C, 255);

            var title = SundownFonts.UseTitle(NewText("Title", scene, 40, FontStyles.Normal, TextAlignmentOptions.Center,
                new Vector2(0f, 0.72f), new Vector2(1f, 0.8f), Vector2.zero, Vector2.zero));
            title.text = "THE BUNKER";
            title.color = UITheme.Cream;

            var groups = new System.Collections.Generic.List<CanvasGroup>();
            int inside = 0, outside = 0;
            for (int i = 0; i < players.Count; i++)
            {
                bool seated = players[i].isSeated;
                float x = seated ? 0.5f + (inside++ - 1f) * 0.2f : 0.1f + outside++ * 0.13f;
                float y = seated ? 0.3f : 0.12f;
                Puppet puppet = Puppet.Create(scene, new Vector2(x, y), i + 1, seated ? 200f : 150f);
                var group = puppet.gameObject.AddComponent<CanvasGroup>();
                group.alpha = 0f;
                if (!seated)
                {
                    puppet.EyesClosed = false;
                    foreach (Image part in puppet.GetComponentsInChildren<Image>())
                        part.color = Color.Lerp(part.color, Color.black, 0.55f);
                }
                groups.Add(group);
            }
            return groups;
        }

        // ---------- 09-5 Show all hands ----------

        /// <summary>Offline only: flips every card so everyone can see the bluffs.</summary>
        private static void ShowAllHands(Transform canvas, System.Collections.Generic.List<PlayerData> players)
        {
            RectTransform overlay = MenuScreens.Overlay("AllHands", canvas);
            float half = Mathf.Min(500f, 110f + players.Count * 55f);
            var panel = NewPanel("Panel", overlay, new Vector2(-800f, -half), new Vector2(800f, half));
            var title = SundownFonts.UseTitle(NewText("Title", panel, 44, FontStyles.Normal, TextAlignmentOptions.TopLeft,
                new Vector2(0f, 1f), Vector2.one, new Vector2(40f, -90f), new Vector2(-40f, -26f)));
            title.text = "EVERY HAND, BACKS UP";
            title.color = UITheme.Cream;

            float y = -100f;
            foreach (PlayerData player in players)
            {
                var name = NewText("Name", panel, 22, FontStyles.Bold, TextAlignmentOptions.MidlineLeft,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, y - 104f), new Vector2(260f, y));
                name.text = player.playerName;
                name.color = player.isSeated ? UITheme.Gold : UITheme.Cream;
                for (int c = 0; c < player.hand.Count; c++)
                {
                    CardView card = CardView.Create(panel, new Vector2(70f, 98f));
                    var rect = (RectTransform)card.transform;
                    rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
                    rect.anchoredPosition = new Vector2(300f + c * 76f, y - 52f);
                    card.Bind(player.hand[c], true);
                }
                y -= 110f;
            }

            var close = NewRect("Close", panel, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-260f, 28f), new Vector2(-40f, 90f));
            MakeButton(close, "Close", AccentColor, () => Destroy(overlay.gameObject), 24);
        }

        private static string Reason(PlayerData player) =>
            string.IsNullOrEmpty(player.resultReason) ? "" : char.ToUpper(player.resultReason[0]) + player.resultReason.Substring(1);
    }
}
