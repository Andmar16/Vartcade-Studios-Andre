using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TDTS.Managers;
using static TDTS.UI.SundownArt;

namespace TDTS.UI
{
    /// <summary>
    /// The placeholder puppet from the wireframe boards, built to the same numbers as the HTML rig:
    /// thin body 94 x 140 or big body 124 x 148 (board px), a teal jumpsuit with a grey zip and the seat
    /// number in red, a round head with a hair cap, dot eyes and a flat mouth, all outlined in charcoal.
    /// It breathes, blinks, looks toward the pointer and closes its eyes at Night. Final avatar art
    /// replaces it later.
    /// </summary>
    public class Puppet : MonoBehaviour
    {
        private RectTransform body, head, eyes, leftEye, rightEye;
        private float nextBlink, blinkUntil, phase;

        public bool EyesClosed { get; set; }

        /// <summary>Their turn: they bob and tilt their head, thinking it over.</summary>
        public bool Active { get; set; }

        /// <summary>Where they look (world point). Null: they follow your pointer.</summary>
        public Vector3? LookTarget { get; set; }

        private RectTransform root, mouth;
        private Vector2 headHome, rootHome;
        private bool homeSet;
        private float hopStart = -10f, flinchStart = -10f, active;

        /// <summary>Changes the number printed on their suit.</summary>
        public void SetNumber(int number)
        {
            var label = body != null ? body.Find("Seat")?.GetComponent<TMPro.TextMeshProUGUI>() : null;
            if (label != null) label.text = number.ToString("00");
        }

        /// <summary>No number on the suit (your own portrait).</summary>
        public void HideNumber()
        {
            var label = body != null ? body.Find("Seat")?.GetComponent<TMPro.TextMeshProUGUI>() : null;
            if (label != null) label.text = "";
        }

        /// <summary>A happy little jump (they just got a card).</summary>
        public void Hop() { if (!GameSettings.ReduceMotion) { Lift(); hopStart = Time.unscaledTime; } }

        /// <summary>A startled shake with a gasp (they just lost a card).</summary>
        public void Flinch() { if (!GameSettings.ReduceMotion) { Lift(); flinchStart = Time.unscaledTime; } }

        // The puppet's own spot, noted when a hop or flinch starts (something else may have placed it)
        private void Lift()
        {
            if (!homeSet) rootHome = root.anchoredPosition;
            homeSet = true;
        }

        private RectTransform bubble;
        private bool big;

        /// <summary>
        /// Board 05-2: the active player's "..." thought bubble (cream, 2 px border, radius 14, bold 14),
        /// at left 88 (big 118), top -14 of the puppet box.
        /// </summary>
        public bool Thinking
        {
            get => bubble != null && bubble.gameObject.activeSelf;
            set
            {
                if (value && bubble == null)
                {
                    bubble = Board.Box(transform, "Thinking", big ? 118f : 88f, -14f, 36f, 21f, UITheme.Cream, 14f, UITheme.Charcoal, 2f);
                    Board.Text(bubble, "Dots", "...", 0f, -4f, 36f, 21f, 14f, UITheme.Charcoal, bold: true, align: TextAlignmentOptions.Top);
                }
                if (bubble != null) bubble.gameObject.SetActive(value);
            }
        }

        private static readonly Color Outline = Board.Hex("#13191D");
        private static readonly Color Suit = Board.Hex("#4E7C86");
        private static readonly Color Zip = Board.Hex("#7A8C90");
        private static readonly Color Number = Board.Hex("#E0303A");
        private static readonly Color[] Skins = { Board.Hex("#B98256"), Board.Hex("#E0B08A") };
        private static readonly Color[] Hair = { Board.Hex("#2A1A12"), Board.Hex("#2A2A2A"), Board.Hex("#7A4A2A") };

        /// <summary>
        /// Builds a puppet standing at the anchor point (bottom centre). Height is in reference pixels;
        /// the board's own puppets are 210 (thin) and 222 (big) at scale 1.
        /// </summary>
        public static Puppet Create(Transform parent, Vector2 anchor, int seat, float height = 210f, bool big = false)
        {
            float w = big ? 124f : 94f, h = big ? 148f : 140f;
            var root = NewRect($"Puppet{seat:00}", parent, anchor, anchor, Vector2.zero, Vector2.zero);
            root.pivot = new Vector2(0.5f, 0f);
            root.sizeDelta = new Vector2(w * Board.S, h * Board.S);
            float scale = height / (h * Board.S);
            root.localScale = new Vector3(scale, scale, 1f);

            var puppet = root.gameObject.AddComponent<Puppet>();
            puppet.Build(root, seat, big);
            return puppet;
        }

        private void Build(RectTransform root, int seat, bool big)
        {
            phase = seat * 1.7f;
            this.big = big;
            this.root = root;
            Color skin = Skins[(seat + 1) % Skins.Length];
            Color hair = Hair[seat % Hair.Length];

            // Body: border-box 74 x 84 (big 104 x 84), corners 26 on top and 6 below, 3 px outline
            float bodyW = big ? 104f : 74f, bodyTop = big ? 56f : 48f;
            body = Board.Box(root, "Body", 10f, bodyTop, bodyW, 84f, Suit, 26f, Outline, 3f, 6f);
            body.pivot = new Vector2(0.5f, 0f);
            body.anchoredPosition += new Vector2(body.sizeDelta.x / 2f, -body.sizeDelta.y);
            Board.Rect(body, "Zip", 3f + (bodyW - 6f) / 2f, 9f, 3f, 70f).gameObject.AddComponent<Image>().color = Zip;
            Board.Text(body, "Seat", seat.ToString("00"), 13f, 23f, 40f, 20f, 15f, Number, BoardFont.Body, bold: true);

            // Head: 56 (big 64) round, 3 px outline; hair cap over the top
            float headSize = big ? 64f : 56f, headLeft = big ? 30f : 19f;
            head = Board.Ellipse(root, "Head", headLeft, 0f, headSize, headSize, skin, Outline, 3f);
            float hairH = big ? 26.88f : 23.52f;
            Board.Box(head, "Hair", 0f, 0f, headSize, hairH + 3f, hair, headSize / 2f, Outline, 3f, 8f);

            eyes = Board.Rect(head, "Eyes", 0f, 0f, headSize, headSize);
            float eyeY = (big ? 24.32f : 25.2f) + 3f;
            leftEye = Board.Ellipse(eyes, "EyeL", (big ? 19.2f : 15.68f) + 3f, eyeY, 7f, 7f, Outline);
            rightEye = Board.Ellipse(eyes, "EyeR", (big ? 39.68f : 33.6f) + 3f, eyeY, 7f, 7f, Outline);
            foreach (RectTransform eye in new[] { leftEye, rightEye }) eye.pivot = new Vector2(0.5f, 0.5f);
            leftEye.anchoredPosition += new Vector2(3.5f * Board.S, -3.5f * Board.S);
            rightEye.anchoredPosition += new Vector2(3.5f * Board.S, -3.5f * Board.S);
            Board.Box(head, "Mouth", (big ? 24.32f : 21.28f) + 3f, (big ? 46.08f : 40.32f) + 3f, big ? 16.64f : 14.56f, 3f, Outline, 1.5f);

            nextBlink = Time.unscaledTime + Random.Range(1.5f, 4f);
            mouth = (RectTransform)head.Find("Mouth");
            if (mouth != null) mouth.pivot = new Vector2(0.5f, 0.5f);
            if (mouth != null) mouth.anchoredPosition += new Vector2(mouth.sizeDelta.x / 2f, -mouth.sizeDelta.y / 2f);
            headHome = head.anchoredPosition;
            head.pivot = new Vector2(0.5f, 0.5f);
            head.anchoredPosition += new Vector2(head.sizeDelta.x / 2f, -head.sizeDelta.y / 2f);
            headHome = head.anchoredPosition;
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            bool still = GameSettings.ReduceMotion;

            float breath = still ? 0f : Mathf.Sin(t * 1.6f + phase);
            active = Mathf.MoveTowards(active, Active && !still ? 1f : 0f, Time.unscaledDeltaTime * 3f);
            body.localScale = new Vector3(1f, 1f + breath * 0.015f + active * 0.03f * Mathf.Sin(t * 5f + phase), 1f);

            // Their turn: the head bobs and tilts side to side; idle heads drift a touch
            float tilt = still ? 0f : Mathf.Sin(t * 0.7f + phase) * 2f + active * Mathf.Sin(t * 2.2f + phase) * 7f;
            float bob = active * Mathf.Abs(Mathf.Sin(t * 4.4f + phase)) * 5f * Board.S;

            // Hop: up and back down in 0.45 s with a squash on landing
            float hop = 0f, squash = 0f;
            float ht = (t - hopStart) / 0.45f;
            if (ht >= 0f && ht < 1f) { hop = Mathf.Sin(ht * Mathf.PI) * 26f * Board.S; squash = ht > 0.8f ? Mathf.Sin((ht - 0.8f) / 0.2f * Mathf.PI) * 0.08f : 0f; }
            // Flinch: a shake that dies away, head thrown back, mouth an "O"
            float shake = 0f, gasp = 0f;
            float ft = (t - flinchStart) / 0.6f;
            if (ft >= 0f && ft < 1f) { shake = Mathf.Sin(ft * Mathf.PI * 7f) * (1f - ft) * 7f * Board.S; gasp = 1f - ft; tilt += (1f - ft) * 12f; }

            if (homeSet)
            {
                root.anchoredPosition = rootHome + new Vector2(shake, hop);
                if ((ht < 0f || ht >= 1f) && (ft < 0f || ft >= 1f)) { root.anchoredPosition = rootHome; homeSet = false; }
            }
            body.localScale = new Vector3(body.localScale.x * (1f + squash), body.localScale.y * (1f - squash), 1f);
            head.anchoredPosition = headHome + new Vector2(0f, bob);
            head.localEulerAngles = new Vector3(0f, 0f, tilt);
            if (mouth != null) mouth.localScale = new Vector3(1f - gasp * 0.4f, 1f + gasp * 2.2f, 1f);

            if (t >= nextBlink)
            {
                blinkUntil = t + 0.12f;
                nextBlink = t + Random.Range(2f, 5f);
            }
            float open = EyesClosed || t < blinkUntil ? 0.15f : 1f;
            leftEye.localScale = rightEye.localScale = new Vector3(EyesClosed ? 1.6f : 1f, open, 1f);

            Vector2 look = Vector2.zero;
            if (LookTarget.HasValue && !EyesClosed && !still)
            {
                Vector3 local = root.InverseTransformPoint(LookTarget.Value) - root.InverseTransformPoint(head.position);
                look = Vector2.ClampMagnitude((Vector2)local / 120f, 1f);
            }
            else if (Mouse.current != null && !EyesClosed && !still)
            {
                Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, head.position);
                look = Vector2.ClampMagnitude((Mouse.current.position.ReadValue() - screen) / 300f, 1f);
            }
            eyes.anchoredPosition = Vector2.Lerp(eyes.anchoredPosition, look * 3f * Board.S, 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
        }
    }
}
