using System;
using UnityEngine;

namespace TDTS.UI
{
    /// <summary>
    /// Moves a hand card smoothly to where the layout wants it instead of snapping: cards slide when the
    /// hand changes, new cards fly in from where they came from, and a peek turns the card over (it
    /// narrows to nothing, the face changes, it widens again). Hover lift and grow come from HoverGlow and
    /// sit on top; a hovered card also straightens up.
    /// </summary>
    public class CardMotion : MonoBehaviour
    {
        private RectTransform rect;
        private HoverGlow hover;
        private Vector2 basePos, targetPos;
        private float baseRot, targetRot, baseScale = 1f, targetScale = 1f;
        private float flip = 1f;       // horizontal squash while turning over
        private float dealScale = 1f;  // starts small for a card that flew in
        private bool placed;

        public static CardMotion On(GameObject go)
        {
            var m = go.GetComponent<CardMotion>() ?? go.AddComponent<CardMotion>();
            m.rect = (RectTransform)go.transform;
            m.hover = go.GetComponent<HoverGlow>();
            return m;
        }

        /// <summary>Where the layout wants the card. The first call (or Reduce motion) puts it straight there.</summary>
        public void SetTarget(Vector2 pos, float rot, float scale)
        {
            targetPos = pos;
            targetRot = rot;
            targetScale = scale;
            if (!placed || Motion.Off)
            {
                basePos = pos;
                baseRot = rot;
                baseScale = scale;
                placed = true;
                Apply();
            }
        }

        /// <summary>The card's resting point in world space (without hover), for cards moving between slots.</summary>
        public Vector3 RestWorld => rect.parent.TransformPoint(RestLocal());
        public float RestRotation => baseRot;

        private Vector3 RestLocal()
        {
            // localPosition of the resting point = current local position minus what Apply added on top
            Vector2 offset = basePos - rect.anchoredPosition;
            return rect.localPosition + (Vector3)offset;
        }

        /// <summary>Starts the card at a world point (where it was, or where it came from) and lets it glide home.</summary>
        public void StartFrom(Vector3 world, float rot, float startScale = 1f)
        {
            if (Motion.Off || rect == null) return;
            Vector3 local = rect.parent.InverseTransformPoint(world);
            Vector3 restLocal = RestLocal();
            basePos += (Vector2)(local - restLocal);
            baseRot = rot;
            dealScale = startScale;
            placed = true;
            Apply();
        }

        /// <summary>A little jump in size that settles (a card just played).</summary>
        public void Bump(float size = 1.18f)
        {
            if (!Motion.Off) dealScale = size;
        }

        /// <summary>Turns the card over; midway (when it's edge-on) the face swaps via atMiddle.</summary>
        public void Flip(Action atMiddle)
        {
            if (Motion.Off) { atMiddle?.Invoke(); return; }
            bool swapped = false;
            Motion.Run(0.34f, t =>
            {
                if (!swapped && t >= 0.5f) { swapped = true; atMiddle?.Invoke(); }
                flip = Mathf.Max(0.02f, Mathf.Abs(Mathf.Cos(t * Mathf.PI)));
            }, this, 0f, () => { flip = 1f; if (!swapped) atMiddle?.Invoke(); });
        }

        private void LateUpdate()
        {
            if (!placed) return;
            float k = 1f - Mathf.Exp(-13f * Time.unscaledDeltaTime);
            basePos = Vector2.Lerp(basePos, targetPos, k);
            baseRot = Mathf.LerpAngle(baseRot, targetRot, k);
            baseScale = Mathf.Lerp(baseScale, targetScale, k);
            dealScale = Mathf.Lerp(dealScale, 1f, 1f - Mathf.Exp(-9f * Time.unscaledDeltaTime));
            Apply();
        }

        private float idlePhase = -1f;

        private void Apply()
        {
            if (rect == null) return;
            if (hover == null) hover = GetComponent<HoverGlow>();
            float h = hover != null ? hover.HoverAmount : 0f;
            Vector2 lift = hover != null ? hover.CurrentLift : Vector2.zero;
            float grow = hover != null ? hover.CurrentGrow : 1f;
            // At rest the cards float a little, each to its own rhythm, so the hand never looks frozen
            if (idlePhase < 0f) idlePhase = UnityEngine.Random.Range(0f, 6.28f);
            float idle = Motion.Off ? 0f : 1f - h, phase = idlePhase, t = Time.unscaledTime;
            Vector2 drift = new Vector2(0f, Mathf.Sin(t * 1.3f + phase) * 3f * Board.S * idle);
            float sway = Mathf.Sin(t * 0.8f + phase * 1.3f) * 0.9f * idle;
            rect.anchoredPosition = basePos + lift + drift;
            rect.localEulerAngles = new Vector3(0f, 0f, Mathf.LerpAngle(baseRot, 0f, h) + sway); // straightens when hovered
            float s = baseScale * grow * dealScale;
            rect.localScale = new Vector3(s * flip, s, 1f);
        }
    }
}
