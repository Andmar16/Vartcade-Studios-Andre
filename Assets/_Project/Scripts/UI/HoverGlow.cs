using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static TDTS.UI.SundownArt;

namespace TDTS.UI
{
    /// <summary>
    /// Design feedback (Nov 25): everything you can press glows white when the pointer is on it.
    /// Hand cards also grow and lift so they're easy to read (the tooltip shows with them).
    /// A glow can also be switched on from code, e.g. on opponents you can drop a card on.
    /// </summary>
    public class HoverGlow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private RawImage glow;
        private bool hover;
        private float grow = 1f, lift;
        private Vector3 baseScale = Vector3.one;
        private RectTransform rect;

        /// <summary>Glow forced on from code (drag targets), on top of hover.</summary>
        public bool Highlight { get; set; }

        /// <summary>Adds a white glow behind target. grow/lift make it bigger and raise it while hovered (cards).</summary>
        public static HoverGlow Add(GameObject target, float grow = 1f, float lift = 0f, float spread = 0.35f)
        {
            var hg = target.GetComponent<HoverGlow>() ?? target.AddComponent<HoverGlow>();
            hg.grow = grow;
            hg.lift = lift;
            hg.rect = (RectTransform)target.transform;
            if (hg.glow == null)
            {
                var g = NewRect("HoverGlow", target.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                g.SetAsFirstSibling();
                Vector2 size = hg.rect.rect.size;
                float pad = Mathf.Max(24f, Mathf.Min(size.x, size.y) * spread);
                g.offsetMin = new Vector2(-pad, -pad);
                g.offsetMax = new Vector2(pad, pad);
                hg.glow = g.gameObject.AddComponent<RawImage>();
                hg.glow.texture = PoolTexture();
                hg.glow.color = new Color(1f, 1f, 1f, 0f);
                hg.glow.raycastTarget = false;
            }
            return hg;
        }

        public void OnPointerEnter(PointerEventData e)
        {
            hover = true;
            baseScale = rect.localScale;
            if (grow > 1f) transform.SetAsLastSibling();
        }

        public void OnPointerExit(PointerEventData e)
        {
            hover = false;
        }

        private void Update()
        {
            if (glow == null) return;
            float want = hover ? 0.55f : Highlight ? 0.4f + 0.15f * Mathf.Sin(Time.unscaledTime * 6f) : 0f;
            Color c = glow.color;
            c.a = Mathf.MoveTowards(c.a, want, Time.unscaledDeltaTime * 4f);
            glow.color = c;

            if (grow > 1f)
            {
                // Hover makes the card bigger and lifts it. With a CardMotion the card reads these values
                // itself; otherwise they go on top of whatever layout placed it.
                float k = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
                bool on = hover && !CardDrag.Dragging;
                HoverAmount = Mathf.Lerp(HoverAmount, on ? 1f : 0f, k);
                CurrentLift = new Vector2(0f, lift * HoverAmount);
                CurrentGrow = Mathf.Lerp(1f, grow, HoverAmount);
                if (motion == null) motion = GetComponent<CardMotion>();
                if (motion == null)
                {
                    rect.anchoredPosition += CurrentLift - appliedLift;
                    appliedLift = CurrentLift;
                    rect.localScale = new Vector3(BaseScale() * CurrentGrow, BaseScale() * CurrentGrow, 1f);
                }
            }
        }

        private Vector2 appliedLift;
        private CardMotion motion;

        /// <summary>0 to 1: how far into its hover the card is.</summary>
        public float HoverAmount { get; private set; }
        public Vector2 CurrentLift { get; private set; }
        public float CurrentGrow { get; private set; } = 1f;

        // The layout's own scale (the hand shrinks while you wait); hover multiplies it
        private float layoutScale = 1f;
        public void SetLayoutScale(float s) { layoutScale = s; appliedLift = Vector2.zero; }
        private float BaseScale() => layoutScale;
    }
}
