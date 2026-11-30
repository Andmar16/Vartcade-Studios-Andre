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

        // ---------- The design team's characters (Resources/Puppets) ----------
        // Parts from the team's PSD drafts (head, torso, front arm), coloured and set in a teal Silong jumpsuit.
        // Each part sits in its box inside the puppet (0 to 1, y up), so the rig scales to any height.
        private struct Rect4
        {
            public readonly float x0, y0, x1, y1;
            public Rect4(float x0, float y0, float x1, float y1) { this.x0 = x0; this.y0 = y0; this.x1 = x1; this.y1 = y1; }
            public static readonly Rect4 None = new Rect4(0f, 0f, 0f, 0f);
        }

        private class Variant
        {
            public readonly string key;
            public readonly float aspect; // width / height
            public readonly Color skin;   // for the eyelids
            public readonly Rect4 torso, arm, head, hairBack, eyeLeft, eyeRight; // eyes are inside the head box

            public Variant(string key, float aspect, Color skin, Rect4 torso, Rect4 arm, Rect4 head, Rect4 hairBack, Rect4 eyeLeft, Rect4 eyeRight)
            {
                this.key = key; this.aspect = aspect; this.skin = skin;
                this.torso = torso; this.arm = arm; this.head = head; this.hairBack = hairBack; this.eyeLeft = eyeLeft; this.eyeRight = eyeRight;
            }

            public bool HasHairBack => hairBack.x1 > hairBack.x0;
        }

        // The cast, C1 to C6 (Docs/assets/characters/puppets): bigger heads use the big body, smaller heads the thin one.
        // C1 and C4 have their long hair on its own layer (hairback) so it can sway behind the shoulders.
        private static readonly Variant[] Variants =
        {
            new Variant("c1", 0.5908f, new Color32(198, 138, 94, 255),
                new Rect4(0.0000f, 0.0508f, 0.9735f, 0.6041f), new Rect4(0.6215f, 0.0000f, 1.0000f, 0.4868f), new Rect4(0.1011f, 0.4804f, 0.8863f, 1.0000f), new Rect4(0.1011f, 0.4281f, 0.8871f, 1.0000f),
                new Rect4(0.1696f, 0.4849f, 0.2853f, 0.5453f), new Rect4(0.4268f, 0.4705f, 0.5908f, 0.5280f)),
            new Variant("c2", 0.5785f, new Color32(232, 176, 134, 255),
                new Rect4(0.0000f, 0.0398f, 0.9821f, 0.5862f), new Rect4(0.6175f, 0.0000f, 1.0000f, 0.4808f), new Rect4(0.0663f, 0.4986f, 0.7882f, 1.0000f), Rect4.None,
                new Rect4(0.1989f, 0.4111f, 0.3578f, 0.4699f), new Rect4(0.4779f, 0.4258f, 0.6404f, 0.4846f)),
            new Variant("c3", 0.5785f, new Color32(160, 104, 66, 255),
                new Rect4(0.0000f, 0.0398f, 0.9821f, 0.5862f), new Rect4(0.6175f, 0.0000f, 1.0000f, 0.4808f), new Rect4(0.0991f, 0.4986f, 0.7555f, 1.0000f), Rect4.None,
                new Rect4(0.0889f, 0.4638f, 0.2002f, 0.5081f), new Rect4(0.3467f, 0.4638f, 0.5381f, 0.5141f)),
            new Variant("c4", 0.4815f, new Color32(185, 130, 86, 255),
                new Rect4(0.0360f, 0.0083f, 1.0000f, 0.6635f), new Rect4(0.6360f, 0.0000f, 0.9655f, 0.5096f), new Rect4(0.0000f, 0.5463f, 0.8935f, 1.0000f), new Rect4(0.0000f, 0.5463f, 0.8937f, 1.0000f),
                new Rect4(0.1939f, 0.4125f, 0.3434f, 0.5059f), new Rect4(0.4577f, 0.4125f, 0.6301f, 0.4892f)),
            new Variant("c5", 0.4585f, new Color32(141, 90, 59, 255),
                new Rect4(0.0000f, 0.0186f, 1.0000f, 0.6917f), new Rect4(0.6578f, 0.0000f, 1.0000f, 0.5032f), new Rect4(0.0666f, 0.5564f, 0.7352f, 1.0000f), Rect4.None,
                new Rect4(0.1153f, 0.5092f, 0.2561f, 0.5696f), new Rect4(0.4066f, 0.5428f, 0.5886f, 0.5948f)),
            new Variant("c6", 0.4642f, new Color32(214, 160, 118, 255),
                new Rect4(0.0000f, 0.0083f, 1.0000f, 0.6635f), new Rect4(0.6224f, 0.0000f, 0.9643f, 0.5096f), new Rect4(0.0137f, 0.5463f, 0.8384f, 1.0000f), Rect4.None,
                new Rect4(0.2213f, 0.3560f, 0.3698f, 0.4329f), new Rect4(0.5009f, 0.3471f, 0.6581f, 0.4181f)),
        };

        private bool drawn;            // built from the team's art rather than shapes
        private Variant variant;       // which of the cast (drawn puppets only)
        private Image bodyImage, armImage;
        private Sprite bareTorso, bareArm;
        private TMP_Text seatNumber;
        private readonly System.Collections.Generic.List<GameObject> worn = new System.Collections.Generic.List<GameObject>();
        private GameObject lidLeft, lidRight;
        private RectTransform hairBack;
        private bool mirrored;

        // Seat 1 gets C1, seat 2 C4, and so on, so big and thin bodies alternate round the table
        private static readonly int[] SeatOrder = { 0, 3, 1, 4, 2, 5 };

        /// <summary>Each seat number has its own character from the cast.</summary>
        private static Variant PickVariant(int seat, bool big)
        {
            return Variants[SeatOrder[((seat - 1) % 6 + 6) % 6]];
        }

        /// <summary>
        /// Turns the puppet to face the other way (the art faces left). Used for seats on the left of
        /// the table so they look in toward the middle. The seat number stays readable.
        /// </summary>
        public void FaceRight()
        {
            mirrored = true;
            transform.localScale = new Vector3(-1f, 1f, 1f);
            foreach (TMP_Text text in GetComponentsInChildren<TMP_Text>(true))
                text.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
        }

        private static Sprite PartSprite(Variant v, string part) => Resources.Load<Sprite>($"Puppets/{v.key}_{part}");

        private RectTransform watchArm;
        private float nextWatch, watchUntil;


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
        public void Hop()
        {
            if (faceRig) ShowFace(Face.Happy, 1f);
            if (!GameSettings.ReduceMotion) { Lift(); hopStart = Time.unscaledTime; }
        }

        /// <summary>A startled shake with a gasp (they just lost a card).</summary>
        public void Flinch()
        {
            if (faceRig) ShowFace(Face.Shocked, 0.9f);
            if (!GameSettings.ReduceMotion) { Lift(); flinchStart = Time.unscaledTime; }
        }

        // ---------- Faces (Resources/Puppets/Face) ----------
        // The brows are lifted off the head art so they can move; each eye state and each mouth is its own layer the
        // size of the head sprite (a skin patch over the drawn eye or mouth, with new linework). See Docs/.../src (face.py,
        // mouth.py). The neutral face is the head art itself.

        /// <summary>A whole face: which eyes, which mouth, and where the brows go.</summary>
        public enum Face { Neutral, Thinking, Happy, Laugh, Shocked, Scared, Annoyed, Angry, Calm }

        private static readonly string[] EyeStates = { "closed", "happy", "shocked", "angry" };
        private static readonly string[] MouthStates = { "smile", "grin", "o", "frown", "shout", "wavy" };

        /// <summary>
        /// Eyes and mouth ("" = as drawn), then each brow's move: up/down in % of the head's height (negative is up)
        /// and its turn in degrees (clockwise, as seen with the art facing left).
        /// </summary>
        private static (string eyes, string mouth, float farDy, float farDeg, float nearDy, float nearDeg) LookOf(Face face) => face switch
        {
            Face.Thinking => ("closed", "", -9f, -10f, 3f, 6f),
            Face.Happy => ("happy", "smile", -6f, -4f, -6f, 4f),
            Face.Laugh => ("happy", "grin", -8f, -6f, -8f, 6f),
            Face.Shocked => ("shocked", "o", -11f, 8f, -11f, -8f),
            Face.Scared => ("shocked", "wavy", -8f, -14f, -8f, 14f),   // the inner ends up: worried
            Face.Annoyed => ("angry", "frown", 4f, 12f, 4f, -12f),
            Face.Angry => ("angry", "shout", 5f, 16f, 5f, -16f),       // the inner ends down
            Face.Calm => ("closed", "smile", -4f, -2f, -4f, 2f),
            _ => ("", "", 0f, 0f, 0f, 0f),
        };

        // Each brow's centre on its head sprite (x, y from the bottom), from brows.json; C1's near brow is under his fringe
        private static Vector2? BrowCentre(string key, bool far) => (key, far) switch
        {
            ("c1", true) => new Vector2(0.2373f, 0.5753f),
            ("c2", true) => new Vector2(0.2625f, 0.5101f), ("c2", false) => new Vector2(0.5485f, 0.5162f),
            ("c3", true) => new Vector2(0.1566f, 0.5627f), ("c3", false) => new Vector2(0.4466f, 0.5731f),
            ("c4", true) => new Vector2(0.2902f, 0.5405f), ("c4", false) => new Vector2(0.5018f, 0.5150f),
            ("c5", true) => new Vector2(0.1366f, 0.6369f), ("c5", false) => new Vector2(0.4912f, 0.6290f),
            ("c6", true) => new Vector2(0.2784f, 0.4862f), ("c6", false) => new Vector2(0.5621f, 0.4659f),
            _ => null,
        };

        private readonly System.Collections.Generic.Dictionary<string, GameObject> eyeLayers = new System.Collections.Generic.Dictionary<string, GameObject>();
        private readonly System.Collections.Generic.Dictionary<string, GameObject> mouthLayers = new System.Collections.Generic.Dictionary<string, GameObject>();
        private RectTransform browFar, browNear;
        private Vector2 browFarNow, browNearNow; // (dy %, degrees) as shown
        private bool faceRig;
        private Face face = Face.Neutral, held = Face.Neutral;
        private float faceStart, faceUntil, nextIdleFace;

        /// <summary>True when this character has the face layers (the team's cast with Resources/Puppets/Face).</summary>
        public bool HasFace => faceRig;

        /// <summary>Pulls a face for a while (quick chat, reactions). It pops a little past and settles, then goes back.</summary>
        public void ShowFace(Face f, float seconds = 2.5f)
        {
            face = f;
            faceStart = Time.unscaledTime;
            faceUntil = faceStart + seconds;
        }

        /// <summary>A face that stays until changed (the Rondo: scared while it spins). Neutral lets go.</summary>
        public void HoldFace(Face f)
        {
            if (held != f) faceStart = Time.unscaledTime;
            held = f;
        }

        private void BuildFace(Variant v)
        {
            foreach (string s in EyeStates)
            {
                GameObject layer = FaceLayer("Eyes_" + s, $"{v.key}_eyes_{s}");
                if (layer != null) eyeLayers[s] = layer;
            }
            foreach (string s in MouthStates)
            {
                GameObject layer = FaceLayer("Mouth_" + s, $"{v.key}_mouth_{s}");
                if (layer != null) mouthLayers[s] = layer;
            }
            browFar = BrowLayer(v, true);
            browNear = BrowLayer(v, false);
            faceRig = eyeLayers.ContainsKey("closed") && (browFar != null || browNear != null);
            if (browFar != null) browFar.gameObject.SetActive(true);
            if (browNear != null) browNear.gameObject.SetActive(true);
            nextIdleFace = Time.unscaledTime + Random.Range(8f, 20f);
        }

        private GameObject FaceLayer(string name, string sprite)
        {
            Sprite art = Resources.Load<Sprite>("Puppets/Face/" + sprite);
            if (art == null) return null;
            var rect = NewRect(name, head, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = art;
            image.raycastTarget = false;
            rect.gameObject.SetActive(false);
            return rect.gameObject;
        }

        /// <summary>A brow: a head-sized layer that turns about the brow's own centre.</summary>
        private RectTransform BrowLayer(Variant v, bool far)
        {
            Vector2? centre = BrowCentre(v.key, far);
            GameObject layer = centre.HasValue ? FaceLayer(far ? "BrowFar" : "BrowNear", $"{v.key}_brow_{(far ? "far" : "near")}") : null;
            if (layer == null) return null;
            var rect = (RectTransform)layer.transform;
            rect.pivot = centre.Value;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        /// <summary>Shows the face's eyes, mouth and brows; blinks use the drawn closed eye; scared trembles.</summary>
        private void UpdateFace(float t, bool still, bool blinking)
        {
            Face f = t < faceUntil ? face : held;
            var look = LookOf(f);
            string eyes = look.eyes;
            if (EyesClosed) eyes = "closed";
            else if (blinking && eyes != "happy" && eyes != "closed") eyes = "closed";
            foreach (var pair in eyeLayers) pair.Value.SetActive(pair.Key == eyes);
            foreach (var pair in mouthLayers) pair.Value.SetActive(pair.Key == look.mouth);

            // Brows pop 25% past their mark in 0.18 s, then settle
            float since = t - faceStart;
            float pop = f == Face.Neutral ? 1f : since < 0.18f ? Mathf.Lerp(1f, 1.25f, since / 0.18f) : Mathf.Lerp(1.25f, 1f, Mathf.Clamp01((since - 0.18f) / 0.17f));
            float k = still ? 1f : 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime);
            browFarNow = Vector2.Lerp(browFarNow, new Vector2(look.farDy, look.farDeg) * pop, k);
            browNearNow = Vector2.Lerp(browNearNow, new Vector2(look.nearDy, look.nearDeg) * pop, k);
            float lift = blinking && !still ? -1.5f : 0f; // a little brow lift with each blink, so the face never freezes
            PlaceBrow(browFar, browFarNow + new Vector2(lift, 0f));
            PlaceBrow(browNear, browNearNow + new Vector2(lift, 0f));

            if (f == Face.Scared && !still)
                head.anchoredPosition += new Vector2(Mathf.Sin(t * 47f) * 0.004f * root.rect.height, 0f);

            // Now and then a small idle face, so nobody sits frozen
            if (!still && !EyesClosed && held == Face.Neutral && t >= faceUntil && t >= nextIdleFace)
            {
                Face[] idle = { Face.Thinking, Face.Happy, Face.Calm, Face.Thinking };
                ShowFace(idle[Random.Range(0, idle.Length)], Random.Range(1.1f, 1.8f));
                nextIdleFace = t + Random.Range(14f, 28f);
            }
        }

        private void PlaceBrow(RectTransform brow, Vector2 move)
        {
            if (brow == null) return;
            brow.anchoredPosition = new Vector2(0f, -move.x * head.rect.height / 100f);
            brow.localEulerAngles = new Vector3(0f, 0f, -move.y);
        }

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
            => Create(parent, anchor, seat, height, big, false);

        /// <summary>
        /// As above. With the design team's cast in Resources/Puppets the puppet is their paper character
        /// (C1-C6 by seat); otherwise the wireframe's shape puppet. faceRight turns it to look the other way.
        /// </summary>
        public static Puppet Create(Transform parent, Vector2 anchor, int seat, float height, bool big, bool faceRight)
            => Create(parent, anchor, seat, height, big, faceRight, -1);

        /// <summary>As above, as a chosen character (PlayerLook, 0-5); -1 uses the seat's character.</summary>
        public static Puppet Create(Transform parent, Vector2 anchor, int seat, float height, bool big, bool faceRight, int look)
            => Create(parent, anchor, seat, height, big, faceRight, look, null);

        /// <summary>As above, dressed in a shop look (Wardrobe.Look; null = the default top).</summary>
        public static Puppet Create(Transform parent, Vector2 anchor, int seat, float height, bool big, bool faceRight, int look, Wardrobe.Look wear)
        {
            float w = big ? 124f : 94f, h = big ? 148f : 140f;
            var root = NewRect($"Puppet{seat:00}", parent, anchor, anchor, Vector2.zero, Vector2.zero);
            root.pivot = new Vector2(0.5f, 0f);
            var puppet = root.gameObject.AddComponent<Puppet>();

            Variant variant = look >= 0 ? Variants[look % Variants.Length] : PickVariant(seat, big);
            Sprite torso = PartSprite(variant, "torso"), arm = PartSprite(variant, "arm"), headArt = PartSprite(variant, "head");
            if (torso != null && arm != null && headArt != null)
            {
                root.sizeDelta = new Vector2(height * variant.aspect, height);
                puppet.BuildDrawn(root, seat, height, variant, torso, arm, headArt);
            }
            else
            {
                root.sizeDelta = new Vector2(w * Board.S, h * Board.S);
                float scale = height / (h * Board.S);
                root.localScale = new Vector3(scale, scale, 1f);
                puppet.Build(root, seat, big);
            }
            if (wear != null) puppet.Dress(wear);
            if (faceRight) puppet.FaceRight();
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

        private void BuildDrawn(RectTransform root, int seat, float height, Variant v, Sprite torso, Sprite arm, Sprite headSprite)
        {
            drawn = true;
            variant = v;
            bareTorso = torso;
            bareArm = arm;
            this.root = root;
            phase = seat * 1.7f;

            // Long hair hangs behind the shoulders; it turns about the same neck point as the head
            Sprite hair = v.HasHairBack ? PartSprite(v, "hairback") : null;
            if (hair != null)
            {
                float px = v.head.x0 + 0.5f * (v.head.x1 - v.head.x0), py = v.head.y0 + 0.06f * (v.head.y1 - v.head.y0);
                hairBack = ArtPart(root, "HairBack", v.hairBack, hair,
                    new Vector2((px - v.hairBack.x0) / (v.hairBack.x1 - v.hairBack.x0), (py - v.hairBack.y0) / (v.hairBack.y1 - v.hairBack.y0)));
            }

            body = ArtPart(root, "Body", v.torso, torso, new Vector2(0.5f, 0f));
            // Default outfit is a dark grey tank top; the seat number is printed on it like a stencil
            var number = NewText("Seat", body, height * 0.07f, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0.14f, 0.5f), new Vector2(0.48f, 0.72f), Vector2.zero, Vector2.zero);
            number.text = seat.ToString("00");
            number.color = UITheme.WithAlpha(UITheme.Cream, 0.55f);
            seatNumber = number;
            bodyImage = body.GetComponent<Image>();

            watchArm = ArtPart(root, "Arm", v.arm, arm, new Vector2(0.5f, 0.95f)); // swings from the shoulder
            armImage = watchArm.GetComponent<Image>();
            head = ArtPart(root, "Head", v.head, headSprite, new Vector2(0.5f, 0.06f)); // nods from the neck

            lidLeft = Lid(head, v.eyeLeft, v.skin);
            lidRight = Lid(head, v.eyeRight, v.skin);
            BuildFace(v);

            nextBlink = Time.unscaledTime + Random.Range(1.5f, 4f);
            nextWatch = Time.unscaledTime + Random.Range(10f, 18f);
        }

        // ---------- Clothes from the shop (Wardrobe, Resources/Dress) ----------

        /// <summary>Head pieces are drawn on the head sprite padded this many pixels left, right and on top.</summary>
        private const float HeadPad = 35f;

        /// <summary>
        /// Puts on a shop look: the outfit swaps the torso and arm art (drawn to the same size, so the rig still
        /// fits), head pieces ride on the head (so they nod and tilt with it), neck pieces lie on the torso.
        /// Calling it again replaces the previous look. Shape puppets (no art) ignore it.
        /// </summary>
        public void Dress(Wardrobe.Look look)
        {
            if (!drawn || variant == null) return;
            foreach (GameObject piece in worn) if (piece != null) Destroy(piece);
            worn.Clear();
            look ??= new Wardrobe.Look();

            Sprite torso = null, arm = null;
            if (look.outfit != Wardrobe.DefaultOutfit)
            {
                torso = Resources.Load<Sprite>($"Dress/Outfits/{look.outfit}_{variant.key}_torso");
                arm = Resources.Load<Sprite>($"Dress/Outfits/{look.outfit}_{variant.key}_arm");
            }
            bool dressed = torso != null && arm != null;
            bodyImage.sprite = dressed ? torso : bareTorso;
            armImage.sprite = dressed ? arm : bareArm;
            if (seatNumber != null) seatNumber.gameObject.SetActive(!dressed); // the stencilled number is on the default top only

            foreach (string id in look.accessories)
            {
                Wardrobe.Item item = Wardrobe.Find(id);
                Sprite sprite = item != null ? Resources.Load<Sprite>($"Dress/Acc/{id}_{variant.key}") : null;
                if (sprite == null) continue;
                RectTransform piece;
                if (item.IsHeadPiece)
                {
                    Rect bare = head.GetComponent<Image>().sprite.rect;
                    float px = HeadPad / bare.width, py = HeadPad / bare.height;
                    piece = NewRect("Wear_" + id, head, new Vector2(-px, 0f), new Vector2(1f + px, 1f + py), Vector2.zero, Vector2.zero);
                }
                else piece = NewRect("Wear_" + id, body, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                Image image = piece.gameObject.AddComponent<Image>();
                image.sprite = sprite;
                image.raycastTarget = false;
                worn.Add(piece.gameObject);
            }
        }

        private static RectTransform ArtPart(Transform parent, string name, Rect4 box, Sprite sprite, Vector2 pivot)
        {
            var rect = NewRect(name, parent, new Vector2(box.x0, box.y0), new Vector2(box.x1, box.y1), Vector2.zero, Vector2.zero);
            rect.pivot = pivot;
            rect.anchoredPosition = Vector2.zero;
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            // Paper cut-out look: each part casts a soft dark copy of itself down and to the side
            var shadow = rect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.05f, 0.03f, 0.02f, 0.38f);
            shadow.effectDistance = new Vector2(9f, -9f);
            return rect;
        }

        /// <summary>
        /// Paper puppets seated at the side of the table turn a little toward the middle: the cut-out is
        /// squashed sideways (amount 0..1), like a card seen at an angle.
        /// </summary>
        public void Turn(float amount)
        {
            Vector3 s = transform.localScale;
            transform.localScale = new Vector3(s.x * (1f - 0.08f * Mathf.Clamp01(amount)), s.y, s.z);
        }

        /// <summary>A skin-coloured eyelid with a dark lash line, shown over one eye when it closes.</summary>
        private static GameObject Lid(RectTransform head, Rect4 eye, Color skin)
        {
            var lid = NewRect("Lid", head, new Vector2(eye.x0, eye.y0), new Vector2(eye.x1, eye.y1), new Vector2(-3f, -3f), new Vector2(3f, 3f));
            // a shade darker than the flat skin colour: the textured skin around the eyes sits in the lid's shadow
            Image image = Rounded(lid.gameObject.AddComponent<Image>(), new Color(skin.r * 0.9f, skin.g * 0.87f, skin.b * 0.85f, skin.a), 40);
            image.raycastTarget = false;
            var lash = NewRect("Lash", lid, new Vector2(0.05f, 0.2f), new Vector2(0.95f, 0.2f), new Vector2(0f, -1.5f), new Vector2(0f, 1.5f));
            Image line = lash.gameObject.AddComponent<Image>();
            line.color = UITheme.Charcoal;
            line.raycastTarget = false;
            lid.gameObject.SetActive(false);
            return lid.gameObject;
        }

        private void UpdateDrawn(float t, bool still)
        {
            float breath = still ? 0f : Mathf.Sin(t * 1.6f + phase);
            active = Mathf.MoveTowards(active, Active && !still ? 1f : 0f, Time.unscaledDeltaTime * 3f);
            float tilt = Reactions(t, out float squash, out float gasp);
            float bob = active * Mathf.Abs(Mathf.Sin(t * 4.4f + phase)) * 0.012f * root.rect.height;
            body.localScale = new Vector3(1f + squash, (1f + breath * 0.012f + active * 0.025f * Mathf.Sin(t * 5f + phase)) * (1f - squash), 1f);
            head.anchoredPosition = new Vector2(0f, breath * 2f + bob);

            if (t >= nextBlink)
            {
                blinkUntil = t + 0.12f;
                nextBlink = t + Random.Range(2f, 5f);
            }
            if (faceRig)
            {
                lidLeft.SetActive(false);
                lidRight.SetActive(false);
                UpdateFace(t, still, t < blinkUntil);
            }
            else
            {
                bool closed = EyesClosed || t < blinkUntil || gasp > 0.6f;
                lidLeft.SetActive(closed);
                lidRight.SetActive(closed);
            }

            // The head tilts toward whoever is playing (or the pointer), and wobbles on their own turn
            float look = 0f;
            if (!still && !EyesClosed)
            {
                Vector2 headScreen = RectTransformUtility.WorldToScreenPoint(null, head.position);
                if (LookTarget.HasValue)
                    look = Mathf.Clamp((RectTransformUtility.WorldToScreenPoint(null, LookTarget.Value).x - headScreen.x) / 400f, -1f, 1f) * (mirrored ? 6f : -6f);
                else if (Mouse.current != null)
                    look = Mathf.Clamp((Mouse.current.position.ReadValue().x - headScreen.x) / 400f, -1f, 1f) * (mirrored ? 4f : -4f);
            }
            look += active * Mathf.Sin(t * 2.2f + phase) * 6f + tilt;
            float z = Mathf.LerpAngle(head.localEulerAngles.z, look + breath * 0.6f, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
            head.localEulerAngles = new Vector3(0f, 0f, z);

            // The long hair follows the head and swings a little behind it
            if (hairBack != null)
            {
                hairBack.anchoredPosition = head.anchoredPosition;
                float sway = still ? 0f : Mathf.Sin(t * 1.1f + phase) * 1.8f;
                hairBack.localEulerAngles = new Vector3(0f, 0f, z + sway);
            }

            // Now and then the arm lifts a little, as if checking a watch
            if (!still && t >= nextWatch)
            {
                watchUntil = t + 1.6f;
                nextWatch = t + Random.Range(12f, 20f);
            }
            float lift = t < watchUntil ? Mathf.Sin(Mathf.InverseLerp(watchUntil - 1.6f, watchUntil, t) * Mathf.PI) : 0f;
            watchArm.localEulerAngles = new Vector3(0f, 0f, lift * 28f + gasp * 18f);
        }

        /// <summary>Hop and flinch: moves the whole puppet; returns extra head tilt, the landing squash and the gasp (0..1).</summary>
        private float Reactions(float t, out float squash, out float gasp)
        {
            float hop = 0f, shake = 0f, tilt = 0f;
            squash = gasp = 0f;
            float unit = root.rect.height / 160f; // the same feel at any puppet size
            float ht = (t - hopStart) / 0.45f;
            if (ht >= 0f && ht < 1f) { hop = Mathf.Sin(ht * Mathf.PI) * 26f * unit; squash = ht > 0.8f ? Mathf.Sin((ht - 0.8f) / 0.2f * Mathf.PI) * 0.08f : 0f; }
            float ft = (t - flinchStart) / 0.6f;
            if (ft >= 0f && ft < 1f) { shake = Mathf.Sin(ft * Mathf.PI * 7f) * (1f - ft) * 7f * unit; gasp = 1f - ft; tilt = (1f - ft) * 12f; }
            if (homeSet)
            {
                root.anchoredPosition = rootHome + new Vector2(shake, hop);
                if ((ht < 0f || ht >= 1f) && (ft < 0f || ft >= 1f)) { root.anchoredPosition = rootHome; homeSet = false; }
            }
            return tilt;
        }

        private void Update()
        {
            if (drawn)
            {
                UpdateDrawn(Time.unscaledTime, GameSettings.ReduceMotion);
                return;
            }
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
