using System;
using System.Collections;
using UnityEngine;
using TDTS.Data;
using TDTS.Managers;

namespace TDTS.UI
{
    /// <summary>
    /// Small tween kit for the table's animations: eases, pop-ins, punches, staggered cascades and cards
    /// flying between places. Everything runs on unscaled time and snaps straight to the end when the
    /// Reduce motion setting is on. A tween stops by itself when the thing it moves is destroyed.
    /// </summary>
    public static class Motion
    {
        public static bool Off => GameSettings.ReduceMotion;

        // ---------- Eases ----------

        public static float OutCubic(float t) { t = 1f - t; return 1f - t * t * t; }
        public static float InOutSine(float t) => -(Mathf.Cos(Mathf.PI * t) - 1f) / 2f;
        public static float OutBack(float t, float s = 1.70158f) { t -= 1f; return 1f + (s + 1f) * t * t * t + s * t * t; }
        public static float OutElastic(float t)
        {
            if (t <= 0f || t >= 1f) return Mathf.Clamp01(t);
            return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * (2f * Mathf.PI / 3f)) + 1f;
        }

        // ---------- Runner ----------

        private class Runner : MonoBehaviour { }
        private static Runner runner;

        private static Runner Host
        {
            get
            {
                if (runner == null)
                {
                    var go = new GameObject("MotionRunner") { hideFlags = HideFlags.HideAndDontSave };
                    UnityEngine.Object.DontDestroyOnLoad(go);
                    runner = go.AddComponent<Runner>();
                }
                return runner;
            }
        }

        /// <summary>Calls step(t) with t from 0 to 1 over duration seconds, after delay. Stops if owner is destroyed.</summary>
        public static Coroutine Run(float duration, Action<float> step, UnityEngine.Object owner, float delay = 0f, Action done = null)
        {
            if (Off || duration <= 0f)
            {
                step(1f);
                done?.Invoke();
                return null;
            }
            return Host.StartCoroutine(Play(duration, step, owner, delay, done));
        }

        private static IEnumerator Play(float duration, Action<float> step, UnityEngine.Object owner, float delay, Action done)
        {
            bool watch = owner != null;
            if (delay > 0f)
            {
                step(0f);
                float wait = Time.unscaledTime + delay;
                while (Time.unscaledTime < wait)
                {
                    if (watch && owner == null) yield break;
                    yield return null;
                }
            }
            float start = Time.unscaledTime;
            while (true)
            {
                if (watch && owner == null) yield break;
                float t = Mathf.Clamp01((Time.unscaledTime - start) / duration);
                step(t);
                if (t >= 1f) break;
                yield return null;
            }
            done?.Invoke();
        }

        // ---------- Ready-made moves ----------

        /// <summary>Moves the pivot to the middle without moving the thing, so it grows and shrinks from its centre.</summary>
        public static RectTransform Centre(RectTransform r)
        {
            if (r == null) return r;
            Vector2 delta = new Vector2(0.5f, 0.5f) - r.pivot;
            r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition += Vector2.Scale(delta, r.rect.size);
            return r;
        }

        /// <summary>Grows from `from` to full size with a little overshoot, fading in.</summary>
        public static void PopIn(RectTransform r, float duration = 0.32f, float delay = 0f, float from = 0.8f)
        {
            if (r == null) return;
            Vector3 end = r.localScale;
            CanvasGroup g = r.GetComponent<CanvasGroup>() ?? r.gameObject.AddComponent<CanvasGroup>();
            Run(duration, t =>
            {
                float s = Mathf.LerpUnclamped(from, 1f, OutBack(t));
                r.localScale = end * s;
                g.alpha = Mathf.Clamp01(t * 2.5f);
            }, r, delay);
        }

        /// <summary>Fades a group from 0 to 1.</summary>
        public static void FadeIn(CanvasGroup g, float duration = 0.22f, float delay = 0f)
        {
            if (g == null) return;
            Run(duration, t => g.alpha = OutCubic(t), g, delay);
        }

        /// <summary>Drops in from above (offset in board px), settling with a bounce, fading in.</summary>
        public static void DropIn(RectTransform r, float duration = 0.42f, float delay = 0f, float offset = 60f)
        {
            if (r == null) return;
            Vector2 end = r.anchoredPosition;
            Vector3 rot = r.localEulerAngles;
            CanvasGroup g = r.GetComponent<CanvasGroup>() ?? r.gameObject.AddComponent<CanvasGroup>();
            Run(duration, t =>
            {
                float e = OutBack(t, 2f);
                r.anchoredPosition = end + new Vector2(0f, offset * Board.S * (1f - e));
                r.localEulerAngles = rot + new Vector3(0f, 0f, 12f * (1f - OutCubic(t)));
                g.alpha = Mathf.Clamp01(t * 3f);
            }, r, delay);
        }

        /// <summary>Slides in from the left (board px), fading in.</summary>
        public static void SlideIn(RectTransform r, float duration = 0.3f, float delay = 0f, float offset = -30f)
        {
            if (r == null) return;
            Vector2 end = r.anchoredPosition;
            Vector3 scale = r.localScale;
            CanvasGroup g = r.GetComponent<CanvasGroup>() ?? r.gameObject.AddComponent<CanvasGroup>();
            Run(duration, t =>
            {
                float e = OutBack(t);
                r.anchoredPosition = end + new Vector2(offset * Board.S * (1f - e), 0f);
                r.localScale = scale * Mathf.LerpUnclamped(0.4f, 1f, e);
                g.alpha = Mathf.Clamp01(t * 2.5f);
            }, r, delay);
        }

        /// <summary>A quick squash-and-grow, for something that just changed.</summary>
        public static void Punch(Transform t, float amount = 0.18f, float duration = 0.38f)
        {
            if (t == null) return;
            // A second punch before the first ends grows from the same resting size, not the swollen one
            if (!punchRest.TryGetValue(t, out Vector3 end)) punchRest[t] = end = t.localScale;
            int id = ++punchIds;
            punchOwner[t] = id;
            Run(duration, k =>
            {
                if (punchOwner.TryGetValue(t, out int owner) && owner != id) return;
                float s = 1f + amount * Mathf.Sin(k * Mathf.PI) * (1f - k) * 1.6f;
                t.localScale = end * s;
            }, t, 0f, () =>
            {
                if (!punchOwner.TryGetValue(t, out int owner) || owner != id) return;
                punchOwner.Remove(t);
                punchRest.Remove(t);
                if (t != null) t.localScale = end;
            });
        }

        private static readonly System.Collections.Generic.Dictionary<Transform, Vector3> punchRest = new System.Collections.Generic.Dictionary<Transform, Vector3>();
        private static readonly System.Collections.Generic.Dictionary<Transform, int> punchOwner = new System.Collections.Generic.Dictionary<Transform, int>();
        private static int punchIds;

        /// <summary>A gentle side-to-side wiggle (a "no").</summary>
        public static void Shake(RectTransform r, float amount = 8f, float duration = 0.35f)
        {
            if (r == null) return;
            Vector2 end = r.anchoredPosition;
            Run(duration, k => r.anchoredPosition = end + new Vector2(Mathf.Sin(k * Mathf.PI * 6f) * amount * Board.S * (1f - k), 0f),
                r, 0f, () => { if (r != null) r.anchoredPosition = end; });
        }

        /// <summary>
        /// A card face flies from one point to another across the whole canvas (world positions), arcing up
        /// and spinning a little, then lands at the end scale and fades out.
        /// </summary>
        public static void FlyCard(Transform canvas, CardData card, Vector3 fromWorld, Vector3 toWorld, float fromScale = 1f, float toScale = 0.45f,
            bool faceDown = false, float duration = 0.55f, float delay = 0f)
        {
            if (Off || canvas == null || card == null) return;
            RectTransform ghost = Board.Rect(canvas, "FlyingCard", 0f, 0f, 104f, 146f);
            ghost.anchorMin = ghost.anchorMax = new Vector2(0.5f, 0.5f);
            ghost.pivot = new Vector2(0.5f, 0.5f);
            CanvasGroup g = ghost.gameObject.AddComponent<CanvasGroup>();
            g.blocksRaycasts = false;
            if (faceDown) CardFace.DrawBack(ghost, card, 104f, 146f);
            else CardFace.Draw(ghost, card, 104f, 146f, false);
            ghost.SetAsLastSibling();
            ghost.position = fromWorld;
            float spin = UnityEngine.Random.Range(-1f, 1f) > 0f ? 14f : -14f;
            float lift = Vector3.Distance(fromWorld, toWorld) * 0.25f;
            Run(duration, t =>
            {
                float e = InOutSine(t);
                Vector3 p = Vector3.Lerp(fromWorld, toWorld, e);
                p.y += Mathf.Sin(t * Mathf.PI) * lift;
                ghost.position = p;
                ghost.localScale = Vector3.one * Mathf.Lerp(fromScale, toScale, e);
                ghost.localEulerAngles = new Vector3(0f, 0f, spin * Mathf.Sin(t * Mathf.PI));
                g.alpha = t < 0.8f ? 1f : 1f - (t - 0.8f) / 0.2f;
            }, ghost, delay, () => { if (ghost != null) UnityEngine.Object.Destroy(ghost.gameObject); });
        }

        /// <summary>A soft breathing scale, for things waiting on you. Call from Update.</summary>
        public static float Pulse(float speed = 4f, float amount = 0.04f) => Off ? 1f : 1f + amount * Mathf.Sin(Time.unscaledTime * speed);
    }
}
