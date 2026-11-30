using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TDTS.UI
{
    /// <summary>
    /// Wireframe 01 button states: hover tilts 2 degrees and grows to 1.03, press moves the face
    /// down 4 px onto its hard shadow. Add it after the button is placed; it remembers that spot.
    /// </summary>
    public class MenuButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private RectTransform face;
        private Selectable selectable;
        private Vector2 home;
        private bool hover, pressed;
        private float tilt = 2f;

        private void Awake()
        {
            face = (RectTransform)transform;
            selectable = GetComponent<Selectable>();
            home = face.anchoredPosition;
            tilt = Random.value < 0.5f ? 2f : -2f;
        }

        private static int frameMade = -1, madeThisFrame;

        /// <summary>Buttons rise into place as they appear; ones made together come in one after another.</summary>
        private void Start()
        {
            if (Motion.Off) return;
            if (Time.frameCount != frameMade) { frameMade = Time.frameCount; madeThisFrame = 0; }
            float delay = Mathf.Min(madeThisFrame++, 6) * 0.05f;
            face.localScale = new Vector3(0.85f, 0.85f, 1f);
            face.anchoredPosition = home + new Vector2(0f, -16f * Board.S);
            CanvasGroup g = gameObject.Ensure<CanvasGroup>();
            enterUntil = Time.unscaledTime + delay;
            Motion.FadeIn(g, 0.2f, delay);
        }

        private float enterUntil;

        private bool Active => selectable == null || selectable.IsInteractable();

        public void OnPointerEnter(PointerEventData e)
        {
            hover = Active;
            if (hover) TDTS.Audio.Sfx.Play("ui_hover", 0.5f, 0.08f); // a faint paper tick
        }

        public void OnPointerExit(PointerEventData e) => hover = pressed = false;

        public void OnPointerDown(PointerEventData e)
        {
            pressed = Active;
            if (pressed) TDTS.Audio.Sfx.Play("ui_click", 0.7f); // wooden thock
        }

        public void OnPointerUp(PointerEventData e) => pressed = false;

        private void Update()
        {
            if (Time.unscaledTime < enterUntil) return; // waiting its turn to come in
            float k = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);
            float scale = hover && !pressed ? 1.03f : 1f;
            face.localScale = Vector3.Lerp(face.localScale, new Vector3(scale, scale, 1f), k);
            float angle = Mathf.LerpAngle(face.localEulerAngles.z, hover && !pressed ? tilt : 0f, k);
            face.localEulerAngles = new Vector3(0f, 0f, angle);
            face.anchoredPosition = Vector2.Lerp(face.anchoredPosition, home + new Vector2(0f, pressed ? -4f * Board.S : 0f), k);
        }
    }
}
