using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TDTS.Managers;
using static TDTS.UI.SundownArt;

namespace TDTS.UI
{
    /// <summary>
    /// Wireframe board 07 (html/07_Rondo.html): the Rondo spin as a full overlay, to the board's numbers.
    /// The table dims (rgba(10,8,8,.6)); the 420 px wheel (10 px charcoal rim, 6 px gold ring) rises at
    /// 400,120 with its eight slices and names, the cream pointer on top and the RONDO hub; it spins
    /// 3 to 4 s with an ease-out and lands the result under the pointer. Then the result banner stamps in
    /// at 340,560 (orange for disasters, gold for Peaceful Day, dark red for the Doomsday Clock) with what
    /// it did to YOU, and stays 5 s. The whole show is named "RondoBanner", so the turn popup waits for it.
    /// TableRoom adds this in the room layout.
    /// </summary>
    public class RondoOverlay : MonoBehaviour
    {
        private const float ShowSeconds = 5f;

        // Slices clockwise from the top: (colour, share of the wheel, name), in RondoResult order
        private static readonly (string hex, float share, string name)[] Slices =
        {
            ("#632B29", .13f, "PURGE"), ("#3B5F67", .13f, "TRADING ONLY"), ("#D9822B", .13f, "HUNGER"), ("#4A4440", .13f, "TORNADO"),
            ("#B53B32", .13f, "DOOMSDAY"), ("#1E2230", .13f, "BLACKOUT"), ("#3E6B3A", .13f, "OUTBREAK"), ("#E5A836", .09f, "PEACEFUL"),
        };

        private IGameView view;
        private Transform canvas;

        private void Start()
        {
            view = GameView.Current;
            Canvas c = FindAnyObjectByType<Canvas>();
            if (view == null || c == null) { enabled = false; return; }
            canvas = c.rootCanvas.transform;
            view.OnRondoSpun += HandleSpun;
        }

        private void OnDestroy()
        {
            if (view != null) view.OnRondoSpun -= HandleSpun;
        }

        private void HandleSpun(RondoResult result) => StartCoroutine(Show(result));

        private IEnumerator Show(RondoResult result)
        {
            List<string> before = view.LocalPlayer?.hand.Select(h => h.FrontName).ToList() ?? new List<string>();
            int day = view.CurrentDay;

            // 08 comes first: let the morning recap close
            yield return null;
            while (GameObject.Find("MorningRecap") != null) yield return null;

            // Design feedback (Nov 26): the spin is part of the room (behind your cards and the HUD), centred, no dimming
            Transform holderParent = TableRoom.Current != null ? TableRoom.Current.BoardRect : canvas;
            RectTransform root = Board.Rect(holderParent, "RondoBanner", 0f, 0f, 1280f, 720f);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = Vector2.zero;
            root.SetAsLastSibling();
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;

            if (TableRoom.Current == null)
                Board.Rect(root, "Dim", -400f, -200f, 2080f, 1120f).gameObject.AddComponent<Image>().color = new Color(10f / 255f, 8f / 255f, 8f / 255f, 0.35f);

            // Wheel 400,120 420x420, border 10 charcoal, gold ring 6 (box-shadow 0 0 0 6px)
            RectTransform holder = Board.Rect(root, "WheelHolder", 414f, 134f, 452f, 452f); // centred on the screen
            Board.Ellipse(holder, "Gold", 0f, 0f, 452f, 452f, UITheme.Gold);
            Board.Ellipse(holder, "Rim", 6f, 6f, 440f, 440f, UITheme.Charcoal);
            RectTransform wheel = Board.Rect(holder, "Wheel", 16f, 16f, 420f, 420f);
            wheel.pivot = new Vector2(0.5f, 0.5f);
            wheel.anchoredPosition += new Vector2(210f * Board.S, -210f * Board.S);
            // The design team's painted wheel when it's in the project, so this spin matches the one on the wall
            Sprite face = ArtKit.Get("Wheel/wheel_face");
            if (face != null)
            {
                var art = Board.Rect(wheel, "Face", -18f, -18f, 456f, 456f).gameObject.AddComponent<Image>();
                art.sprite = face;
                art.preserveAspect = true;
                art.raycastTarget = false;
            }
            else BuildSlices(wheel);

            // Hub 580,300 80x80 (+5 border gold), pointer 598,96 (44 wide, 44 down), both above the wheel
            RectTransform hub = Board.Ellipse(root, "Hub", 595f, 315f, 90f, 90f, UITheme.Charcoal, UITheme.Gold, 5f);
            Board.Text(hub, "Label", "RONDO", 0f, 0f, 90f, 90f, 16f, UITheme.Gold, BoardFont.Title, align: TextAlignmentOptions.Center);
            var pointer = Board.Rect(root, "Pointer", 618f, 126f, 44f, 44f).gameObject.AddComponent<RawImage>();
            pointer.texture = Board.Polygon(new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 1f) }, UITheme.Cream, 64, 64);
            pointer.raycastTarget = false;

            // Rise 0.4 s, then spin with an ease-out and land the result's slice under the pointer
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.4f)
            {
                group.alpha = t;
                holder.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, t);
                yield return null;
            }
            group.alpha = 1f;
            holder.localScale = Vector3.one;

            float middle = face != null ? ((int)result + 0.5f) / 8f : SliceMiddle((int)result); // the painted wheel has 8 equal wedges
            float target = middle * 360f + 360f * 5f;
            float spin = Mathf.Max(3f, RondoDial.SpinSeconds);
            for (float t = 0f; t < 1f; t += Time.deltaTime / spin)
            {
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                wheel.localEulerAngles = new Vector3(0f, 0f, target * eased);
                yield return null;
            }
            wheel.localEulerAngles = new Vector3(0f, 0f, target);

            // What it did to you: compare your hand now with before the spin
            List<string> after = view.LocalPlayer?.hand.Select(h => h.FrontName).ToList() ?? new List<string>();
            var lost = new List<string>(before);
            foreach (string a in after) lost.Remove(a);
            BuildResultBanner(root, result, day, lost);

            yield return new WaitForSeconds(ShowSeconds);
            for (float t = 1f; t > 0f; t -= Time.deltaTime / 0.4f)
            {
                group.alpha = t;
                yield return null;
            }
            Destroy(root.gameObject);
        }

        private static float SliceStart(int index)
        {
            float start = 0f;
            for (int i = 0; i < index; i++) start += Slices[i].share;
            return start;
        }

        private static float SliceMiddle(int index) => SliceStart(index) + Slices[index].share / 2f;

        /// <summary>conic-gradient as stacked radial fills, the last slice first; names at their slice's middle.</summary>
        private static void BuildSlices(RectTransform wheel)
        {
            for (int i = Slices.Length - 1; i >= 0; i--)
            {
                Image slice = Board.Ellipse(wheel, "Slice", 0f, 0f, 420f, 420f, Board.Hex(Slices[i].hex)).GetComponent<Image>();
                slice.type = Image.Type.Filled;
                slice.fillMethod = Image.FillMethod.Radial360;
                slice.fillOrigin = (int)Image.Origin360.Top;
                slice.fillClockwise = true;
                slice.fillAmount = SliceStart(i) + Slices[i].share;
            }
            for (int i = 0; i < Slices.Length; i++)
            {
                float a = SliceMiddle(i) * Mathf.PI * 2f;
                float cx = 210f + Mathf.Sin(a) * 150f, cy = 210f - Mathf.Cos(a) * 150f;
                var label = Board.Text(wheel, "Name", Slices[i].name, cx - 50f, cy - 8f, 100f, 16f, 14f, UITheme.Cream, BoardFont.Title,
                    letterSpacing: 0.5f, align: TextAlignmentOptions.Top, shadow: new Vector2(1f, 1f));
                label.textWrappingMode = TextWrappingModes.Normal;
            }
        }

        /// <summary>07-3: 340,560, 540 wide, padding 14 20, 4 px border, radius 10, shadow 0 6; icon, caps line, name, effect.</summary>
        private static void BuildResultBanner(RectTransform root, RondoResult result, int day, List<string> lost)
        {
            Color fill = result == RondoResult.PeacefulDay ? UITheme.Gold : result == RondoResult.DoomsdayClock ? UITheme.DarkRed : UITheme.Orange;
            Color ink = result == RondoResult.DoomsdayClock ? UITheme.Cream : UITheme.Charcoal;
            RectTransform banner = Board.Box(root, "Result", 340f, 560f, 540f, 100f, fill, 10f, UITheme.Charcoal, 4f, shadow: new Vector2(0f, 6f));
            RectTransform icon = Board.Box(banner, "Icon", 24f, 18f, 64f, 64f, UITheme.Charcoal, 10f);
            Board.Text(icon, "Symbol", Symbol(result), 0f, 0f, 64f, 64f, 30f, fill, bold: true, align: TextAlignmentOptions.Center);
            Board.Text(banner, "Label", $"DAY {day} · THE RONDO SAYS", 104f, 16f, 410f, 14f, 11f, ink, bold: true, letterSpacing: 1f);
            Board.Text(banner, "Name", BoardController.RondoName(result).ToUpperInvariant(), 104f, 33f, 420f, 36f, 34f, ink, BoardFont.Title, letterSpacing: 1f);
            string you = lost.Count > 0 ? $" You lose: {string.Join(", ", lost)} (front)." : "";
            Board.Text(banner, "Effect", RondoDial.Effect(result) + you, 104f, 70f, 420f, 18f, 14f, ink).overflowMode = TextOverflowModes.Ellipsis;
            banner.localScale = Vector3.one * 1.08f;
            banner.gameObject.AddComponent<StampIn>();
        }

        private static string Symbol(RondoResult result) => result switch
        {
            RondoResult.Purge => "X",
            RondoResult.TradingOnly => "<>",
            RondoResult.HungerDisaster => "●",
            RondoResult.Tornado => "@",
            RondoResult.DoomsdayClock => "!",
            RondoResult.Blackout => "●",
            RondoResult.Outbreak => "+",
            _ => "~",
        };

        /// <summary>The banner thumps down from 1.08 to 1.</summary>
        private class StampIn : MonoBehaviour
        {
            private void Update()
            {
                transform.localScale = Vector3.MoveTowards(transform.localScale, Vector3.one, Time.deltaTime * 0.5f);
                if (transform.localScale == Vector3.one) Destroy(this);
            }
        }
    }
}
