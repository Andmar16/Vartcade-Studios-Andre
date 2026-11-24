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
    /// The HUD of wireframe board 03 (html/03_Table_Day.html), at its exact board positions:
    /// - 03-5 Day box (20,16): DAY n, "of 10", the DAY / NIGHT tag, and a dot per Day (gold up to today;
    ///   Days cut by the Doomsday Clock turn dark red).
    /// - 03-6 Bunker box and Pause (right 20, top 16).
    /// - 03-7 YOUR KINDS panel (20,140, 190 wide): only cards you've peeked count.
    /// - 03-11 Your portrait (24,560) with the YOU tag; eyes closed at Night unless it's your turn.
    /// - 03-8 The turn timer ring (812,124) on your turn. D-Q1 is open, so the ring only shows time; it
    ///   doesn't end your turn.
    /// - 03-12 The "Actions left" pill above the action column.
    /// TableHud adds this in the room layout.
    /// </summary>
    public class BoardHud : MonoBehaviour
    {
        private const float DayTurnSeconds = 30f, NightTurnSeconds = 20f;

        private IGameView view;
        private RectTransform board, dayBox, bunkerBox, kinds, actionsPill, timer;
        private TextMeshProUGUI dayTitle, ofLabel, phaseTag, kindsCount, timerText;
        private Image phaseTagBg, kindsFill, timerRing;
        private readonly List<Image> dots = new List<Image>();
        private readonly Dictionary<SupplyKind, (CanvasGroup row, TextMeshProUGUI mark)> kindRows = new Dictionary<SupplyKind, (CanvasGroup, TextMeshProUGUI)>();
        private Puppet portraitPuppet;
        private RectTransform portrait;
        private string hudShown = "", kindsShown = "", pillShown = "";
        private int timerTurn = -1;
        private float timerStart;

        private static readonly Color Panel = Board.Hex("#141A1E");
        private static readonly Color Muted = Board.Hex("#B9AFA3");

        private void Start()
        {
            view = GameView.Current;
            if (view == null || TableRoom.Current == null) { enabled = false; return; }
            Canvas canvas = GetComponentInParent<Canvas>();
            // An overlay board above the table pieces, but below pop-ups made later
            board = Board.Rect(canvas.rootCanvas.transform, "HudBoard", 0f, 0f, 1280f, 720f);
            board.anchorMin = board.anchorMax = new Vector2(0.5f, 0.5f);
            board.pivot = new Vector2(0.5f, 0.5f);
            board.anchoredPosition = Vector2.zero;

            BuildDayBox();
            BuildBunker();
            BuildKinds();
            BuildPortrait();
            BuildTimer();
            actionsPill = Board.Rect(board, "ActionsLeft", 0f, 0f, 10f, 10f);
            BuildWaiting();
            BuildEmotes();
            BuildTradePrompt();
            BuildNightHelp();
            view.OnLocalPeek += ShowPeek;
        }

        private void OnDestroy()
        {
            if (view != null) view.OnLocalPeek -= ShowPeek;
        }

        // ---------- 05-1 Whose turn banner, 05-3 turn order ----------

        private RectTransform waitBanner, turnOrder;
        private TextMeshProUGUI waitTitle, waitClock, waitStatus, waitNext;
        private RectTransform waitFill;
        private int waitTurn = -1;
        private float waitStart;
        private string orderShown = "";

        private void BuildWaiting()
        {
            // 400,24, 480 wide, padding 12 18, charcoal .95, 3 px orange border, radius 12
            waitBanner = Board.Box(board, "WaitBanner", 400f, 24f, 480f, 100.8f, Board.Hex("#12171B"), 12f, UITheme.Orange, 3f);
            waitTitle = Board.Text(waitBanner, "Title", "", 21f, 13f, 340f, 34f, 30f, UITheme.Cream, BoardFont.Title, letterSpacing: 1f);
            waitClock = Board.Text(waitBanner, "Clock", "0:30", 340f, 19f, 119f, 26f, 22f, UITheme.Gold, bold: true, align: TextAlignmentOptions.TopRight);
            Board.Box(waitBanner, "Bar", 21f, 53f, 438f, 8f, Board.Hex("#333333"), 4f);
            waitFill = Board.Box(waitBanner, "Fill", 21f, 53f, 438f, 8f, UITheme.Orange, 4f);
            waitStatus = Board.Text(waitBanner, "Status", "", 21f, 69f, 260f, 18f, 14f, UITheme.Cream);
            waitStatus.overflowMode = TextOverflowModes.Ellipsis;
            waitNext = Board.Text(waitBanner, "Next", "", 220f, 70f, 239f, 16f, 12f, Muted, align: TextAlignmentOptions.TopRight);
            // 1060,140, 200 wide, padding 12, charcoal .92, 2 px #4A4A4A, radius 10
            turnOrder = Board.Rect(board, "TurnOrder", 0f, 0f, 1280f, 720f);
        }

        private void RefreshWaiting()
        {
            bool offered = view.HasPendingTrade && view.TradeTo == view.LocalPlayer;
            bool show = !view.IsLocalTurn && view.ActivePlayer != null && view.CurrentState == GameState.DayPhase && !view.EyesClosed && !offered;
            waitBanner.gameObject.SetActive(show);
            turnOrder.gameObject.SetActive(show);
            portrait.GetComponent<Image>().color = show ? Board.Hex("#4A4A4A") : UITheme.Gold; // 05-5: grey ring while waiting
            emotes.gameObject.SetActive(show);
            if (!show) return;

            PlayerData active = view.ActivePlayer;
            if (view.TurnNumber != waitTurn) { waitTurn = view.TurnNumber; waitStart = Time.unscaledTime; }
            float left = Mathf.Max(0f, DayTurnSeconds - (Time.unscaledTime - waitStart));
            waitTitle.text = $"{active.playerName.ToUpperInvariant()}'S TURN";
            waitClock.text = $"0:{Mathf.CeilToInt(left):00}";
            waitFill.sizeDelta = new Vector2(438f * Board.S * left / DayTurnSeconds, 8f * Board.S);
            var log = view.PlayLog;
            string last = log.Count > 0 ? System.Text.RegularExpressions.Regex.Replace(log[log.Count - 1], "<.*?>", "") : "";
            waitStatus.text = string.IsNullOrEmpty(last) || last.StartsWith("Day ") ? "Thinking..." : last;

            List<PlayerData> order = TurnOrder();
            int at = order.IndexOf(active);
            string Name(PlayerData p) => p == view.LocalPlayer ? "You" : p.playerName;
            var next = new List<string>();
            for (int i = at + 1; i < order.Count && next.Count < 2; i++) next.Add(Name(order[i]));
            waitNext.text = next.Count == 0 ? "Last this phase" : "Next: " + string.Join(", then ", next);

            string key = $"{at}|{string.Join(",", order.ConvertAll(p => p.playerName))}";
            if (key == orderShown) return;
            orderShown = key;
            for (int i = turnOrder.childCount - 1; i >= 0; i--) Destroy(turnOrder.GetChild(i).gameObject);
            float height = 12f + 13.2f + order.Count * (13f + 8f) + 12f + 4f;
            RectTransform panel = Board.Box(turnOrder, "Panel", 1060f, 140f, 200f, height, Panel, 10f, Board.Hex("#4A4A4A"), 2f);
            Board.Text(panel, "Label", "TURN ORDER", 14f, 14f, 170f, 14f, 11f, UITheme.Gold, bold: true, letterSpacing: 1f);
            for (int i = 0; i < order.Count; i++)
            {
                int seat = view.Players is IList<PlayerData> all ? all.IndexOf(order[i]) + 1 : i + 1;
                string line = $"{seat:00} {Name(order[i])}" + (i < at ? " (done)" : i == at ? " · now" : "");
                Board.Text(panel, "Line", line, 14f, 35f + i * 21f, 172f, 15f, 13f,
                    i < at ? Board.Hex("#8A8178") : i == at ? UITheme.Orange : UITheme.Cream, bold: i == at);
            }
        }

        /// <summary>This phase's turn order from the first player, following Reverse Turn when it's on.</summary>
        private List<PlayerData> TurnOrder()
        {
            var players = new List<PlayerData>(view.Players);
            if (GameManager.Instance != null && GameManager.Instance.TurnOrderReversed && players.Count > 1)
            {
                PlayerData first = players[0];
                players.RemoveAt(0);
                players.Reverse();
                players.Insert(0, first);
            }
            return players;
        }

        // ---------- 05-5 Emotes ----------

        private RectTransform emotes;
        private float emoteReadyAt;

        private void BuildEmotes()
        {
            // left 160, bottom 30, gap 8: 44 high, padding 0 14, radius 22, charcoal .92, 2 px #4A4A4A, Roboto 500 13
            emotes = Board.Rect(board, "Emotes", 0f, 0f, 1280f, 720f);
            float x = 160f;
            foreach (string emote in new[] { "Angry", "Giddy", "Sad", "Thinking" })
            {
                float w = Board.Measure(emotes, emote, 13f) + 28f + 4f;
                string said = emote;
                Board.Chip(emotes, emote, x, 720f - 30f - 44f, w, 44f, Panel, UITheme.Cream, 13f, () => Emote(said), 22f, Board.Hex("#4A4A4A"), 2f);
                x += w + 8f;
            }
        }

        /// <summary>Your portrait says it for 2 s; 5 s cooldown so nobody spams (offline it stays on your screen).</summary>
        private void Emote(string emote)
        {
            if (Time.unscaledTime < emoteReadyAt) return;
            emoteReadyAt = Time.unscaledTime + 5f;
            float w = Board.Measure(board, emote, 14f, bold: true) + 18f + 4f;
            RectTransform bubble = Board.Box(board, "Emote", 118f, 540f, w, 21f, UITheme.Cream, 14f, UITheme.Charcoal, 2f);
            Board.Text(bubble, "Label", emote, 0f, 1f, w, 21f, 14f, UITheme.Charcoal, bold: true, align: TextAlignmentOptions.Top);
            Destroy(bubble.gameObject, 2f);
        }

        // ---------- 05-6 Incoming trade ----------

        private RectTransform tradePrompt;
        private TextMeshProUGUI tradeText;

        private void BuildTradePrompt()
        {
            // right 24, bottom 30, 300 wide, padding 12 14, cream, 3 px charcoal border, radius 10
            tradePrompt = Board.Box(board, "IncomingTrade", 1280f - 24f - 300f, 720f - 30f - 128f, 300f, 128f, UITheme.Cream, 10f, UITheme.Charcoal, 3f);
            Board.Text(tradePrompt, "Label", "INCOMING TRADE", 17f, 15f, 260f, 14f, 11f, UITheme.Brick, bold: true, letterSpacing: 1f);
            tradeText = Board.Text(tradePrompt, "Text", "", 17f, 36f, 266f, 36f, 13f, UITheme.Charcoal);
            tradeText.textWrappingMode = TextWrappingModes.Normal;
            Board.Chip(tradePrompt, "ACCEPT", 17f, 73f, 129f, 44f, UITheme.Brick, UITheme.Cream, 18f, () => view.AnswerTradeForLocalPlayer(true), 6f, UITheme.Charcoal, 2f)
                .GetComponentInChildren<TextMeshProUGUI>().font = SundownFonts.Title;
            Board.Chip(tradePrompt, "REFUSE", 154f, 73f, 129f, 44f, Board.Hex("#2B2F33"), UITheme.Cream, 18f, () => view.AnswerTradeForLocalPlayer(false), 6f, UITheme.Charcoal, 2f)
                .GetComponentInChildren<TextMeshProUGUI>().font = SundownFonts.Title;
        }

        private void RefreshTradePrompt()
        {
            bool offered = view.HasPendingTrade && view.TradeTo == view.LocalPlayer;
            tradePrompt.gameObject.SetActive(offered);
            if (!offered) return;
            var hand = view.LocalPlayer.hand;
            int wanted = view.TradeWantedIndex;
            string yours = wanted >= 0 && wanted < hand.Count ? hand[wanted].FrontName : "a card";
            string from = view.ActivePlayer != null ? view.ActivePlayer.playerName : "Someone";
            string theirs = GameManager.Instance?.PendingTrade?.card?.FrontName;
            tradeText.text = theirs != null
                ? $"{from} offers <b>{theirs}</b> for your <b>{yours}</b>.  <color=#6B5F55>({Mathf.CeilToInt(view.TradeSecondsLeft)}s)</color>"
                : $"{from} wants your <b>{yours}</b> for one of their cards.  <color=#6B5F55>({Mathf.CeilToInt(view.TradeSecondsLeft)}s)</color>";
        }

        // ---------- 04-3 Peek result, 04-5 the one-per-Night note ----------

        private RectTransform peekPanel, nightHelp;

        private void ShowPeek(int handIndex)
        {
            var hand = view.LocalPlayer?.hand;
            if (hand == null || handIndex < 0 || handIndex >= hand.Count) return;
            CardData card = hand[handIndex];
            if (peekPanel != null) Destroy(peekPanel.gameObject);

            // 470,150, 340 wide, padding 14 16, charcoal, 3 px teal border, radius 12
            peekPanel = Board.Box(board, "PeekResult", 470f, 150f, 340f, 154f, UITheme.Charcoal, 12f, UITheme.Teal, 3f);
            Color back = CardView.ColorFor(card, true);
            RectTransform thumb = Board.Box(peekPanel, "Thumb", 19f, 17f, 86f, 120f, back, 8f, UITheme.Cream, 2f);
            var name = Board.Text(thumb, "Back", card.BackName.ToUpperInvariant(), 0f, 0f, 86f, 120f, 22f, Board.Hex("#C9C2B8"), BoardFont.Title,
                align: TextAlignmentOptions.Center);
            name.enableAutoSizing = true;
            name.fontSizeMin = 10f;
            name.fontSizeMax = 22f * Board.S;
            name.rectTransform.localEulerAngles = new Vector3(0f, 0f, 10f);
            Board.Text(peekPanel, "Label", "YOU PEEKED · YOUR CARD", 119f, 30f, 210f, 14f, 11f, UITheme.Teal, bold: true, letterSpacing: 1f);
            var title = Board.Text(peekPanel, "Title", $"{card.FrontName.ToUpperInvariant()} (FRONT)\nIS {card.BackName.ToUpperInvariant()}", 119f, 50f, 205f, 52f, 24f,
                UITheme.Cream, BoardFont.Title);
            title.enableAutoSizing = true;
            title.fontSizeMin = 12f;
            title.fontSizeMax = 24f * Board.S;
            title.lineSpacing = -20f;
            Board.Text(peekPanel, "Note", "Only you see this. The card now shows an eye marker for you.", 119f, 106f, 205f, 34f, 12f, Muted)
                .textWrappingMode = TextWrappingModes.Normal;
            Destroy(peekPanel.gameObject, 3f);
        }

        private void BuildNightHelp()
        {
            // right 210, bottom 192, 190 wide, padding 8 10, cream, 2 px charcoal, radius 8, Roboto 12
            nightHelp = Board.Box(board, "OnePerNight", 1280f - 210f - 190f, 720f - 192f - 52.4f, 190f, 52.4f, UITheme.Cream, 8f, UITheme.Charcoal, 2f);
            Board.Text(nightHelp, "Text", "Only one Steal or Swap per Night. Using one locks the other.", 12f, 10f, 166f, 34f, 12f, UITheme.Charcoal)
                .textWrappingMode = TextWrappingModes.Normal;
        }

        private void Update()
        {
            if (view == null) return;
            bool sundown = view.CurrentState == GameState.Sundown;
            board.gameObject.SetActive(!sundown);
            if (sundown) return;

            RefreshDayBox();
            RefreshKinds();
            RefreshPill();
            RefreshTimer();
            RefreshWaiting();
            RefreshTradePrompt();
            nightHelp.gameObject.SetActive(view.IsLocalTurn && view.CurrentState == GameState.NightPhase);
            if (portraitPuppet != null) portraitPuppet.EyesClosed = view.EyesClosed && !view.IsLocalTurn;
        }

        // ---------- 03-5 Day box ----------

        private void BuildDayBox()
        {
            dayBox = Board.Box(board, "DayBox", 20f, 16f, 217f, 76f, Panel, 10f, UITheme.Orange, 2f);
            dayTitle = Board.Text(dayBox, "Day", "DAY 1", 16f, 10f, 120f, 34f, 30f, UITheme.Cream, BoardFont.Title, letterSpacing: 1f);
            ofLabel = Board.Text(dayBox, "Of", "OF 10", 90f, 26f, 60f, 14f, 11f, Muted, bold: true, letterSpacing: 1f);
            RectTransform tag = Board.Box(dayBox, "Tag", 146f, 20f, 52f, 18f, UITheme.Orange, 4f);
            phaseTagBg = tag.GetComponent<Image>();
            phaseTag = Board.Text(tag, "Label", "DAY", 0f, 0f, 52f, 18f, 12f, UITheme.Charcoal, bold: true, letterSpacing: 1f, align: TextAlignmentOptions.Center);
            for (int i = 0; i < 10; i++)
            {
                RectTransform dot = Board.Ellipse(dayBox, "Dot", 16f + i * 19f, 52f, 14f, 14f, UITheme.Gold, UITheme.Cream, 2f);
                dots.Add(dot.Find("Fill").GetComponent<Image>());
            }
        }

        private void RefreshDayBox()
        {
            bool night = view.CurrentState == GameState.NightPhase;
            string key = $"{view.CurrentDay}|{view.SundownDay}|{night}|{view.CurrentDayRule}";
            if (key == hudShown) return;
            hudShown = key;
            dayTitle.text = $"DAY {view.CurrentDay}";
            float dayWidth = Board.Measure(dayBox, dayTitle.text, 30f, BoardFont.Title, letterSpacing: 1f);
            Board.At(ofLabel.rectTransform, 16f + dayWidth + 10f, 26f, 60f, 14f);
            ofLabel.text = $"OF {view.SundownDay}";
            phaseTag.text = night ? "NIGHT" : view.CurrentDayRule == DayRule.Blackout ? "BLACKOUT" : "DAY";
            phaseTagBg.color = night ? UITheme.Teal : UITheme.Orange;
            phaseTag.color = night ? UITheme.Cream : UITheme.Charcoal;
            for (int i = 0; i < dots.Count; i++)
            {
                int day = i + 1;
                dots[i].color = day > view.SundownDay ? UITheme.DarkRed // cut by the Doomsday Clock
                    : day <= view.CurrentDay ? UITheme.Gold : Panel;
            }
        }

        // ---------- 03-6 Bunker box and Pause ----------

        private void BuildBunker()
        {
            int seats = Mathf.Max(2, view.BunkerCapacity);
            float icons = seats * 18f + (seats - 1) * 4f;
            float width = 2f + 14f + icons + 10f + 52f + 14f + 2f;
            float left = 1280f - 20f - 48f - 10f - width;
            bunkerBox = Board.Box(board, "Bunker", left, 16f, width, 48f, Panel, 10f, Board.Hex("#4A4A4A"), 2f);
            for (int i = 0; i < seats; i++)
                Board.Box(bunkerBox, "Seat", 14f + i * 22f, 10f, 18f, 24f, Panel, 9f, UITheme.Gold, 2f, 2f);
            Board.Text(bunkerBox, "Label", "BUNKER", 16f + icons + 10f, 10f, 60f, 14f, 11f, UITheme.Gold, bold: true, letterSpacing: 1f);
            Board.Text(bunkerBox, "Seats", $"{seats} seats", 16f + icons + 10f, 26f, 60f, 15f, 13f, UITheme.Cream);

            RectTransform pause = Board.Box(board, "Pause", 1280f - 20f - 48f, 16f, 48f, 48f, Panel, 10f, Board.Hex("#4A4A4A"), 2f);
            pause.GetComponent<Image>().raycastTarget = true;
            Board.Box(pause, "Bar", 17f, 15f, 3f, 18f, UITheme.Cream, 1.5f);
            Board.Box(pause, "Bar", 28f, 15f, 3f, 18f, UITheme.Cream, 1.5f);
            pause.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (PauseManager.Instance != null) PauseManager.Instance.TogglePause(); });
        }

        // ---------- 03-7 YOUR KINDS ----------

        private void BuildKinds()
        {
            kinds = Board.Box(board, "Kinds", 20f, 140f, 190f, 182f, Panel, 10f, UITheme.Gold, 2f);
            Board.Text(kinds, "Label", "YOUR KINDS", 16f, 19f, 120f, 14f, 11f, UITheme.Gold, bold: true, letterSpacing: 1f);
            kindsCount = Board.Text(kinds, "Count", "0/3", 100f, 12f, 74f, 22f, 20f, UITheme.Cream, BoardFont.Title, align: TextAlignmentOptions.TopRight);
            Board.Box(kinds, "Bar", 16f, 42f, 158f, 6f, Board.Hex("#333333"), 3f);
            kindsFill = Board.Box(kinds, "Fill", 16f, 42f, 158f, 6f, UITheme.Gold, 3f).GetComponent<Image>();
            float y = 56f;
            foreach (SupplyKind kind in TableHud.KindNames.Keys)
            {
                var row = Board.Rect(kinds, kind + "Row", 16f, y, 158f, 22f);
                var group = row.gameObject.AddComponent<CanvasGroup>();
                RectTransform box = Board.Box(row, "Box", 0f, 0f, 22f, 22f, TableHud.KindColor(kind), 5f, UITheme.Charcoal, 2f);
                Board.Text(box, "Symbol", TableHud.KindSymbol(kind), 0f, 0f, 22f, 22f, 13f, UITheme.Charcoal, bold: true, align: TextAlignmentOptions.Center);
                Board.Text(row, "Name", TableHud.KindNames[kind], 30f, 4f, 110f, 16f, 13f, UITheme.Cream);
                var mark = Board.Text(row, "Mark", "", 140f, 2f, 18f, 18f, 14f, UITheme.Gold, bold: true, align: TextAlignmentOptions.TopRight);
                kindRows[kind] = (group, mark);
                y += 30f;
            }
        }

        private void RefreshKinds()
        {
            var known = new HashSet<SupplyKind>();
            bool key = false;
            var hand = view.LocalPlayer?.hand;
            if (hand != null)
                foreach (CardData c in hand)
                {
                    if (!c.peeked) continue;
                    if (c.back == BackType.Supply) known.Add(c.backSupply);
                    if (c.back == BackType.BunkerKey) key = true;
                }
            string summary = $"{string.Join(",", known)}|{key}";
            if (summary == kindsShown) return;
            kindsShown = summary;

            int count = Mathf.Min(3, known.Count);
            kindsCount.text = key ? "KEY" : $"{count}/3";
            kindsFill.rectTransform.sizeDelta = new Vector2(158f * Board.S * (key ? 1f : count / 3f), 6f * Board.S);
            foreach (var pair in kindRows)
            {
                bool have = known.Contains(pair.Key);
                pair.Value.row.alpha = have ? 1f : 0.55f;
                pair.Value.mark.text = have ? "✓" : "·";
                pair.Value.mark.color = have ? UITheme.Gold : Board.Hex("#8A8178");
            }
        }

        // ---------- 03-11 Portrait ----------

        private void BuildPortrait()
        {
            portrait = Board.Ellipse(board, "Portrait", 24f, 560f, 128f, 128f, Board.Hex("#26323A"), UITheme.Gold, 4f);
            var window = Board.Rect(portrait, "Window", 4f, 4f, 120f, 120f);
            window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            window.gameObject.AddComponent<Image>().sprite = CircleSprite();
            int seat = 1;
            for (int i = 0; i < view.Players.Count; i++) if (view.Players[i] == view.LocalPlayer) seat = i + 1;
            // Big body at (-2,18), scale .78, origin top centre
            portraitPuppet = Puppet.Create(window, new Vector2((-2f + 62f) / 120f, 1f - (18f + 148f * 0.78f) / 120f), seat, 148f * 0.78f * Board.S, big: true);
            RectTransform you = Board.Box(board, "You", 54f, 668f, 44f, 19.6f, UITheme.Gold, 4f);
            Board.Text(you, "Label", "YOU", 0f, 0f, 44f, 19.6f, 12f, UITheme.Charcoal, bold: true, align: TextAlignmentOptions.Center);
        }

        // ---------- 03-8 Timer ring ----------

        private void BuildTimer()
        {
            timer = Board.Ellipse(board, "Timer", 812f, 124f, 62f, 62f, Board.Hex("#2B2F33"));
            timerRing = Board.Ellipse(timer, "Ring", 0f, 0f, 62f, 62f, UITheme.Gold).GetComponent<Image>();
            timerRing.type = Image.Type.Filled;
            timerRing.fillMethod = Image.FillMethod.Radial360;
            timerRing.fillOrigin = (int)Image.Origin360.Top;
            timerRing.fillClockwise = true;
            RectTransform inner = Board.Ellipse(timer, "Inner", 8f, 8f, 46f, 46f, UITheme.Charcoal);
            timerText = Board.Text(inner, "Seconds", "30", 0f, 0f, 46f, 46f, 16f, UITheme.Cream, bold: true, align: TextAlignmentOptions.Center);
        }

        private void RefreshTimer()
        {
            bool mine = view.IsLocalTurn && (view.CurrentState == GameState.DayPhase || view.CurrentState == GameState.NightPhase);
            timer.gameObject.SetActive(mine);
            if (!mine) return;
            if (view.TurnNumber != timerTurn) { timerTurn = view.TurnNumber; timerStart = Time.unscaledTime; }
            float total = view.CurrentState == GameState.NightPhase ? NightTurnSeconds : DayTurnSeconds;
            float left = Mathf.Max(0f, total - (Time.unscaledTime - timerStart));
            timerRing.fillAmount = left / total;
            timerRing.color = left < 5f ? UITheme.Brick : UITheme.Gold;
            timerText.text = Mathf.CeilToInt(left).ToString();
        }

        // ---------- 03-12 Actions left ----------

        private void RefreshPill()
        {
            bool mine = view.IsLocalTurn && view.LimitActions;
            int n = mine ? view.ActionsLeft : 0;
            bool night = view.CurrentState == GameState.NightPhase;
            int buttons = night ? 4 : 3;
            string key = $"{mine}|{n}|{buttons}";
            if (key == pillShown) return;
            pillShown = key;
            for (int i = actionsPill.childCount - 1; i >= 0; i--) Destroy(actionsPill.GetChild(i).gameObject);
            if (!mine) return;

            float labelW = Board.Measure(actionsPill, "ACTIONS LEFT", 11f, bold: true, letterSpacing: 1f);
            int dotsShown = night ? 2 : n;
            float width = 12f + labelW + 8f + dotsShown * 16f + (dotsShown - 1) * 4f + 12f;
            float top = 720f - 24f - (buttons * 66f + (buttons - 1) * 10f) - 10f - 28f;
            RectTransform pill = Board.Box(actionsPill, "Pill", 1280f - 24f - width, top, width, 28f, Panel, 14f);
            Board.Text(pill, "Label", "ACTIONS LEFT", 12f, 8f, labelW + 4f, 14f, 11f, UITheme.Cream, bold: true, letterSpacing: 1f);
            for (int i = 0; i < n; i++)
                Board.Ellipse(pill, "Dot", 12f + labelW + 8f + i * 20f, 6f, 16f, 16f, night ? UITheme.Teal : UITheme.Gold, UITheme.Cream, 2f);
            // Board 04: at Night the used action shows as a grey dot first
            if (night)
                for (int i = 0; i < 2 - n; i++)
                    Board.Ellipse(pill, "Used", 12f + labelW + 8f + (n + i) * 20f, 6f, 16f, 16f, Board.Hex("#555555"), UITheme.Cream, 2f);
        }
    }
}
