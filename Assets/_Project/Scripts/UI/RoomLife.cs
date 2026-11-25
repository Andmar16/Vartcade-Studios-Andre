using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TDTS.Data;
using TDTS.Managers;
using static TDTS.UI.SundownArt;

namespace TDTS.UI
{
    /// <summary>
    /// Keeps the bunker room alive between moves (design feedback, Nov 25: "it's so boring"):
    /// - The hanging lamp sways on its cord, its pool of light swinging over the table, and flickers now and then.
    /// - Dust drifts in the lamp light.
    /// - In the window, clouds drift past the setting sun, birds cross now and then, stars twinkle at Night.
    /// - The dashes around the play space creep slowly round.
    /// - On your Day turn the top card of the draw pile bobs, asking to be drawn.
    /// Everything holds still with Reduce motion on. TableRoom adds this.
    /// </summary>
    public class RoomLife : MonoBehaviour
    {
        private RectTransform board, glowRig, lampRig, dust, clouds, birds, stars, oval, pileTop;
        private RawImage lampGlow;
        private Graphic sunGlow;
        private Image[] bulb;
        private Vector2 pileHome;
        private float pileRot;
        private readonly List<Mote> motes = new List<Mote>();
        private readonly List<(RectTransform rect, float speed)> cloudList = new List<(RectTransform, float)>();
        private readonly List<(Image dot, float phase, float speed)> starList = new List<(Image, float, float)>();
        private readonly List<RectTransform> ovalDashes = new List<RectTransform>();
        private float nextFlicker, flickerUntil, nextBirds, lampNight;

        private class Mote
        {
            public RectTransform rect;
            public RawImage image;
            public Vector2 pos, drift;
            public float phase, size;
        }

        private float kickStart = -100f;

        /// <summary>Someone knocked the lamp: it swings wide and slowly settles.</summary>
        public void Kick()
        {
            float since = Time.unscaledTime - kickStart;
            kickStart = since < 2f ? kickStart : Time.unscaledTime; // knocking it mid-swing doesn't restart it
            flickerUntil = Time.unscaledTime + 0.4f;
        }

        private static readonly Vector2 Ceiling = new Vector2(639.5f, 0f);

        public void Build(RectTransform board)
        {
            this.board = board;
            BuildLamp();
            BuildDust();
            BuildWindow();
            oval = (RectTransform)board.Find("Oval");
            if (oval != null) foreach (Transform d in oval) ovalDashes.Add((RectTransform)d);
            foreach (Transform t in board) if (t.name == "PileCard") pileTop = (RectTransform)t;
            if (pileTop != null) { pileHome = pileTop.anchoredPosition; pileRot = pileTop.localEulerAngles.z; }
            nextFlicker = Time.unscaledTime + Random.Range(4f, 9f);
            nextBirds = Time.unscaledTime + Random.Range(3f, 7f);
        }

        // ---------- Lamp ----------

        /// <summary>The glow (behind the seats) and the cord, shade and bulb (in front) hang from one point and turn together.</summary>
        private void BuildLamp()
        {
            Transform glow = board.Find("LampGlow"), cord = board.Find("Cord"), shade = board.Find("Shade"), bulbT = board.Find("Bulb");
            if (glow == null || cord == null) return;
            lampGlow = glow.GetComponent<RawImage>();
            glowRig = Rig("GlowRig", glow.GetSiblingIndex());
            glow.SetParent(glowRig, true);
            lampRig = Rig("LampRig", cord.GetSiblingIndex());
            cord.SetParent(lampRig, true);
            if (shade != null) shade.SetParent(lampRig, true);
            if (bulbT != null) { bulbT.SetParent(lampRig, true); bulb = bulbT.GetComponentsInChildren<Image>(); }
        }

        private RectTransform Rig(string name, int index)
        {
            RectTransform rig = Board.Rect(board, name, Ceiling.x, Ceiling.y, 1f, 1f);
            rig.pivot = new Vector2(0f, 1f);
            rig.SetSiblingIndex(index);
            return rig;
        }

        // ---------- Dust in the light ----------

        private void BuildDust()
        {
            if (glowRig == null) return;
            dust = Board.Rect(board, "Dust", 0f, 0f, 1280f, 720f);
            dust.SetSiblingIndex(glowRig.GetSiblingIndex() + 1);
            for (int i = 0; i < 34; i++)
            {
                var m = new Mote
                {
                    pos = new Vector2(Random.Range(500f, 780f), Random.Range(90f, 330f)),
                    drift = new Vector2(Random.Range(-4f, 4f), Random.Range(-7f, -2f)),
                    phase = Random.Range(0f, 10f),
                    size = Random.Range(2.5f, 5.5f),
                };
                m.rect = Board.Rect(dust, "Mote", m.pos.x, m.pos.y, m.size, m.size);
                m.image = m.rect.gameObject.AddComponent<RawImage>();
                m.image.texture = PoolTexture();
                m.image.raycastTarget = false;
                motes.Add(m);
            }
        }

        // ---------- Window ----------

        private void BuildWindow()
        {
            Transform glass = board.Find("Window/Glass");
            if (glass == null) return;
            Transform sky = glass.Find("Sky"), sun = glass.Find("Sun"), hills = glass.Find("Hills");
            sunGlow = sun != null ? sun.Find("SunGlow")?.GetComponent<Graphic>() : null;

            stars = Board.Rect(glass, "Stars", 0f, 0f, 240f, 150f);
            if (sky != null) stars.SetSiblingIndex(sky.GetSiblingIndex() + 1);
            for (int i = 0; i < 16; i++)
            {
                float s = Random.Range(1.5f, 3f);
                Image dot = Board.Ellipse(stars, "Star", Random.Range(4f, 236f), Random.Range(4f, 100f), s, s, UITheme.Cream).GetComponent<Image>();
                dot.raycastTarget = false;
                starList.Add((dot, Random.Range(0f, 6f), Random.Range(1.5f, 4f)));
            }

            clouds = Board.Rect(glass, "Clouds", 0f, 0f, 240f, 150f);
            if (hills != null) clouds.SetSiblingIndex(hills.GetSiblingIndex());
            for (int i = 0; i < 3; i++)
            {
                float w = Random.Range(50f, 80f);
                RectTransform cloud = Board.Rect(clouds, "Cloud", Random.Range(-40f, 220f), 14f + i * 26f + Random.Range(-6f, 6f), w, 20f);
                Puff(cloud, 0f, 8f, w, 12f);
                Puff(cloud, w * 0.15f, 2f, w * 0.45f, 16f);
                Puff(cloud, w * 0.45f, 0f, w * 0.4f, 18f);
                cloudList.Add((cloud, Random.Range(4f, 10f)));
            }

            birds = Board.Rect(glass, "Birds", 0f, 0f, 240f, 150f);
            if (hills != null) birds.SetSiblingIndex(hills.GetSiblingIndex());
        }

        private static void Puff(RectTransform cloud, float left, float top, float w, float h)
        {
            Image puff = Board.Ellipse(cloud, "Puff", left, top, w, h, Color.white).GetComponent<Image>();
            puff.raycastTarget = false;
        }

        /// <summary>Two or three birds, two strokes each, flapping across the window from right to left.</summary>
        private void LaunchBirds()
        {
            if (birds == null) return;
            int n = Random.Range(2, 4);
            float y = Random.Range(18f, 70f), speed = Random.Range(0.12f, 0.2f);
            for (int i = 0; i < n; i++)
            {
                RectTransform bird = Board.Rect(birds, "Bird", 250f + i * 16f, y + Random.Range(-8f, 8f), 12f, 6f);
                bird.pivot = new Vector2(0.5f, 0.5f);
                var wings = new RectTransform[2];
                for (int k = 0; k < 2; k++)
                {
                    RectTransform wing = Board.Rect(bird, "Wing", k == 0 ? 0f : 6f, 2f, 6f, 1.6f);
                    wing.pivot = new Vector2(k == 0 ? 1f : 0f, 0.5f);
                    wing.anchoredPosition += new Vector2(k == 0 ? 6f * Board.S : 0f, -0.8f * Board.S);
                    Image ink = wing.gameObject.AddComponent<Image>();
                    ink.color = Board.Hex("#120E0C");
                    ink.raycastTarget = false;
                    wings[k] = wing;
                }
                Vector2 start = bird.anchoredPosition;
                float phase = Random.Range(0f, 6f), delay = i * 0.25f;
                Motion.Run(1f / speed, t =>
                {
                    float x = Mathf.Lerp(0f, -330f, t) * Board.S;
                    bird.anchoredPosition = start + new Vector2(x, Mathf.Sin(t * 9f + phase) * 3f * Board.S);
                    float flap = Mathf.Sin(Time.unscaledTime * 14f + phase) * 30f;
                    wings[0].localEulerAngles = new Vector3(0f, 0f, -20f - flap);
                    wings[1].localEulerAngles = new Vector3(0f, 0f, 20f + flap);
                }, bird, delay, () => { if (bird != null) Destroy(bird.gameObject); });
            }
        }

        // ---------- Every frame ----------

        private void LateUpdate()
        {
            if (board == null) return;
            IGameView view = GameView.Current;
            bool still = Motion.Off;
            float t = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            bool isNight = view != null && view.EyesClosed;
            lampNight = Mathf.MoveTowards(lampNight, isNight ? 1f : 0f, dt / 1.2f);

            // Lamp: a slow sway with a second, smaller swing mixed in
            float angle = still ? 0f : Mathf.Sin(t * 0.9f) * 2.2f + Mathf.Sin(t * 2.3f + 1f) * 0.6f;
            float since = t - kickStart;
            if (!still && since < 12f) angle += 16f * Mathf.Exp(-since * 0.45f) * Mathf.Sin(since * 2.6f); // knocked: a big swing that dies down
            if (glowRig != null) glowRig.localEulerAngles = new Vector3(0f, 0f, angle);
            if (lampRig != null) lampRig.localEulerAngles = new Vector3(0f, 0f, angle);

            // Flicker: a soft shimmer, and every few seconds a quick stutter
            float flicker = 0.92f + 0.08f * Mathf.PerlinNoise(t * 2.5f, 0.3f);
            if (!still && t >= nextFlicker)
            {
                flickerUntil = t + Random.Range(0.25f, 0.5f);
                nextFlicker = t + Random.Range(6f, 14f);
            }
            if (!still && t < flickerUntil) flicker *= Mathf.PerlinNoise(t * 40f, 2f) > 0.5f ? 1f : 0.45f;
            if (still) flicker = 1f;
            if (lampGlow != null)
            {
                Color c = lampGlow.color; // TableRoom sets it each frame; this dims it on top
                c.a *= flicker;
                lampGlow.color = c;
            }
            if (bulb != null && !isNight)
                foreach (Image b in bulb) b.color = Color.Lerp(Board.Hex("#8A6A3A"), Board.Hex("#FFD27A"), Mathf.InverseLerp(0.4f, 1f, flicker));

            UpdateDust(t, dt, angle, flicker, still);
            UpdateWindow(t, dt, isNight, still);
            UpdateOval(t, still);
            UpdatePile(view, t, still);
        }

        private void UpdateDust(float t, float dt, float angle, float flicker, bool still)
        {
            if (dust == null) return;
            // The light's centre follows the swinging lamp
            Vector2 centre = Ceiling + (Vector2)(Quaternion.Euler(0f, 0f, angle) * new Vector2(0.5f, -190f));
            centre.y = -centre.y;
            foreach (Mote m in motes)
            {
                if (!still)
                {
                    m.pos += (m.drift + new Vector2(Mathf.Sin(t * 0.7f + m.phase) * 5f, Mathf.Cos(t * 0.5f + m.phase) * 2f)) * dt;
                    if (m.pos.y < 70f) { m.pos.y = 340f; m.pos.x = Random.Range(500f, 780f); }
                    if (m.pos.x < 470f) m.pos.x = 810f;
                    if (m.pos.x > 810f) m.pos.x = 470f;
                }
                Board.At(m.rect, m.pos.x, m.pos.y, m.size, m.size);
                float near = 1f - Mathf.Clamp01(Vector2.Distance(m.pos, centre) / 160f);
                float twinkle = 0.6f + 0.4f * Mathf.Sin(t * 2f + m.phase * 3f);
                m.image.color = new Color(1f, 0.92f, 0.75f, 0.55f * near * twinkle * flicker * (1f - lampNight));
            }
        }

        private void UpdateWindow(float t, float dt, bool isNight, bool still)
        {
            foreach (var (rect, speed) in cloudList)
            {
                if (!still)
                {
                    rect.anchoredPosition += new Vector2(speed * Board.S * dt, 0f);
                    if (rect.anchoredPosition.x > 250f * Board.S) rect.anchoredPosition = new Vector2(-90f * Board.S, rect.anchoredPosition.y);
                }
                Color tint = isNight ? new Color(0.16f, 0.2f, 0.3f, 0.55f) : new Color(0.33f, 0.18f, 0.24f, 0.5f);
                foreach (Image puff in rect.GetComponentsInChildren<Image>()) puff.color = tint;
            }
            if (stars != null)
            {
                stars.gameObject.SetActive(isNight);
                if (isNight)
                    foreach (var (dot, phase, speed) in starList)
                        dot.color = UITheme.WithAlpha(UITheme.Cream, still ? 0.8f : 0.35f + 0.6f * Mathf.Abs(Mathf.Sin(t * speed * 0.5f + phase)));
            }
            if (sunGlow != null) sunGlow.color = UITheme.WithAlpha(UITheme.Sun, still ? 0.8f : 0.65f + 0.25f * Mathf.Sin(t * 1.4f));
            if (!still && !isNight && t >= nextBirds)
            {
                LaunchBirds();
                nextBirds = t + Random.Range(9f, 18f);
            }
        }

        /// <summary>The dashed ring around the play space creeps round, like marching ants.</summary>
        private void UpdateOval(float t, bool still)
        {
            if (oval == null || still) return;
            float w = oval.rect.width / Board.S, h = oval.rect.height / Board.S;
            int n = ovalDashes.Count;
            float offset = t * 0.06f;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n + offset;
                Vector2 p = new Vector2(Mathf.Cos(a) * (w - 3f) / 2f, Mathf.Sin(a) * (h - 3f) / 2f);
                Vector2 tangent = new Vector2(-Mathf.Sin(a) * w, Mathf.Cos(a) * h).normalized;
                ovalDashes[i].anchoredPosition = p * Board.S;
                ovalDashes[i].localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg);
            }
        }

        /// <summary>Your Day turn with a draw available: the top card lifts and bobs, asking to be drawn.</summary>
        private void UpdatePile(IGameView view, float t, bool still)
        {
            if (pileTop == null || view == null) return;
            bool call = !still && view.IsLocalTurn && view.CurrentState == GameState.DayPhase && view.ActionsLeft > 0
                        && view.CurrentDayRule != DayRule.TradingOnly && view.DeckCount > 0 && !view.HasPendingTrade;
            float lift = call ? (6f + Mathf.Sin(t * 3.2f) * 4f) * Board.S : 0f;
            Vector2 want = pileHome + new Vector2(0f, lift);
            pileTop.anchoredPosition = Vector2.Lerp(pileTop.anchoredPosition, want, 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
            pileTop.localEulerAngles = new Vector3(0f, 0f, pileRot + (call ? Mathf.Sin(t * 2.1f) * 3f : 0f));
        }
    }
}
