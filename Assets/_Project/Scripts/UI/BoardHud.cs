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
            int buttons = view.CurrentState == GameState.NightPhase ? 4 : 3;
            string key = $"{mine}|{n}|{buttons}";
            if (key == pillShown) return;
            pillShown = key;
            for (int i = actionsPill.childCount - 1; i >= 0; i--) Destroy(actionsPill.GetChild(i).gameObject);
            if (!mine) return;

            float labelW = Board.Measure(actionsPill, "ACTIONS LEFT", 11f, bold: true, letterSpacing: 1f);
            float width = 12f + labelW + 8f + n * 16f + (n - 1) * 4f + 12f;
            float top = 720f - 24f - (buttons * 66f + (buttons - 1) * 10f) - 10f - 28f;
            RectTransform pill = Board.Box(actionsPill, "Pill", 1280f - 24f - width, top, width, 28f, Panel, 14f);
            Board.Text(pill, "Label", "ACTIONS LEFT", 12f, 8f, labelW + 4f, 14f, 11f, UITheme.Cream, bold: true, letterSpacing: 1f);
            for (int i = 0; i < n; i++)
                Board.Ellipse(pill, "Dot", 12f + labelW + 8f + i * 20f, 6f, 16f, 16f, UITheme.Gold, UITheme.Cream, 2f);
        }
    }
}
