using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TDTS.Managers;
using static TDTS.UI.SundownArt;

namespace TDTS.UI
{
    /// <summary>
    /// The Rondo as a full-screen event (approved Dec 1). When the wheel is spun, the small wheel in the wall frame
    /// pops out to the middle of the screen, over everything: the room dims, it spins with a click on every peg, slows
    /// right down for suspense (the pointer teeters on the last peg), tips over and lands with a flash. Everyone at the
    /// table looks scared while it spins, then shocked at a disaster or calm on a Peaceful Day. A banner names the result
    /// and what it did to you; then the wheel shrinks back into the wall frame, which keeps showing today's result
    /// without covering anyone's cards. The whole show is named "RondoBanner", so the turn popup waits for it.
    /// TableRoom adds this in the room layout.
    /// </summary>
    public class RondoOverlay : MonoBehaviour
    {
        private const float Size = 600f;          // the big wheel's wedges, in 1920 x 1080 reference pixels (clear of the banner)
        private const float PopSeconds = 0.6f, FastSeconds = 3.2f, CreepSeconds = 2.6f, HoldSeconds = 3.4f;
        private const float Wedge = 45f, Peg = 22.5f; // 8 wedges, 16 pegs on the painted wheel

        // Fallback slices (no Wheel art): colour and name, in RondoResult order
        private static readonly (string hex, string name)[] Slices =
        {
            ("#632B29", "PURGE"), ("#3B5F67", "TRADING ONLY"), ("#D9822B", "HUNGER"), ("#4A4440", "TORNADO"),
            ("#B53B32", "DOOMSDAY"), ("#1E2230", "BLACKOUT"), ("#3E6B3A", "OUTBREAK"), ("#E5A836", "PEACEFUL"),
        };

        /// <summary>True while the event is on screen (the wall wheel stays quiet so the clicks aren't doubled).</summary>
        public static bool Showing { get; private set; }

        private IGameView view;
        private bool skip;

        private void Start()
        {
            view = GameView.Current;
            if (view == null) { enabled = false; return; }
            view.OnRondoSpun += HandleSpun;
        }

        private void OnDestroy()
        {
            if (view != null) view.OnRondoSpun -= HandleSpun;
            Showing = false;
        }

        private void HandleSpun(RondoResult result) => StartCoroutine(Show(result));

        private void Update()
        {
            // After it lands, a tap or a key moves on
            if (!Showing) return;
            if ((Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) || (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                || (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame))
                skip = true;
        }

        private IEnumerator Show(RondoResult result)
        {
            Showing = true;
            List<string> before = view.LocalPlayer?.hand.Select(h => h.FrontName).ToList() ?? new List<string>();
            int day = view.CurrentDay;

            // 08 comes first: let the morning recap close
            yield return null;
            while (GameObject.Find("MorningRecap") != null) yield return null;
            bool still = GameSettings.ReduceMotion;

            // Its own canvas, above the table, the HUD and the quick chat
            var host = new GameObject("RondoBanner", typeof(RectTransform));
            var canvas = host.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = host.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            host.AddComponent<GraphicRaycaster>();
            var root = (RectTransform)host.transform;
            yield return null; // the canvas scaler sizes the layer this frame
            // Wide phones are shorter in reference pixels (2340 x 1080 is about 978 tall): the wheel shrinks to leave room for the banner
            float fit = Mathf.Clamp(((root.rect.height > 1f ? root.rect.height : 1080f) - 250f) / (Size * 1.25f + 80f), 0.6f, 1f);

            // The room dims, darker at the edges
            var dim = NewRect("Dim", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            dim.color = new Color(0.04f, 0.03f, 0.03f, 0f);
            var vignette = NewRect("Vignette", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<RawImage>();
            vignette.texture = VignetteTexture();
            vignette.color = new Color(1f, 1f, 1f, 0f);
            vignette.raycastTarget = false;
            var light = NewRect("Light", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-700f, -640f), new Vector2(700f, 640f)).gameObject.AddComponent<RawImage>();
            light.texture = GlowTexture();
            light.color = new Color(1f, 0.82f, 0.5f, 0f);
            light.raycastTarget = false;

            // The big wheel: rims (two, so the bulbs chase), face, hub and pointer
            RectTransform group = NewRect("Wheel", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            group.anchoredPosition = new Vector2(0f, 70f);
            bool art = ArtKit.Has("Wheel/wheel_face");
            Image rimA = null, rimB = null;
            RectTransform face, pointer;
            if (art)
            {
                rimA = ArtImage("RimA", group, "Wheel/wheel_rim_a", Size * 512f / 448f);
                rimB = ArtImage("RimB", group, "Wheel/wheel_rim_b", Size * 512f / 448f);
                rimB.enabled = false;
                face = NewRect("Face", group, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                face.sizeDelta = new Vector2(Size, Size);
                ArtImage("Art", face, "Wheel/wheel_face", Size * 512f / 452f);
                ArtImage("Hub", group, "Wheel/wheel_hub", Size * 0.3f);
                pointer = ArtImage("Pointer", group, "Wheel/wheel_pointer", 120f).rectTransform;
                pointer.sizeDelta = new Vector2(120f, 150f);
            }
            else
            {
                face = NewRect("Face", group, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                face.sizeDelta = new Vector2(Size, Size);
                BuildSlices(face);
                var hub = NewRect("Hub", group, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-70f, -70f), new Vector2(70f, 70f));
                var hubImage = hub.gameObject.AddComponent<Image>();
                hubImage.sprite = CircleSprite();
                hubImage.color = UITheme.Charcoal;
                pointer = NewRect("Pointer", group, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-40f, -50f), new Vector2(40f, 50f));
                var tri = pointer.gameObject.AddComponent<RawImage>();
                tri.texture = Board.Polygon(new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 1f) }, UITheme.Cream, 64, 64);
                tri.raycastTarget = false;
            }
            pointer.pivot = new Vector2(0.5f, 0.85f);
            pointer.anchoredPosition = new Vector2(0f, Size / 2f + 40f);
            face.localEulerAngles = Vector3.zero;

            // It starts as the small wheel in the wall frame and pops out to the middle
            RondoDial wall = FindAnyObjectByType<RondoDial>();
            Vector2 from = WallPoint(root, wall, out float fromScale);
            float startAngle = wall != null ? wall.WheelAngle : 0f;
            face.localEulerAngles = new Vector3(0f, 0f, startAngle);
            TDTS.Audio.Sfx.Play("paper_whoosh", 0.7f);
            TDTS.Audio.Sfx.Play("rondo_spin", 0.7f);
            foreach (Puppet p in FindObjectsByType<Puppet>(FindObjectsSortMode.None)) p.HoldFace(Puppet.Face.Scared);
            Vector2 centre = group.anchoredPosition;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / PopSeconds)
            {
                float k = still ? 1f : Back(t);
                group.anchoredPosition = Vector2.LerpUnclamped(from, centre, still ? 1f : EaseOut(t));
                group.localScale = Vector3.one * Mathf.LerpUnclamped(fromScale, fit, k);
                group.localEulerAngles = new Vector3(0f, 0f, (1f - t) * -12f);
                dim.color = new Color(dim.color.r, dim.color.g, dim.color.b, 0.62f * t);
                vignette.color = new Color(1f, 1f, 1f, t);
                light.color = new Color(light.color.r, light.color.g, light.color.b, 0.22f * t);
                yield return null;
            }
            group.anchoredPosition = centre;
            group.localScale = Vector3.one * fit;
            group.localEulerAngles = Vector3.zero;

            // The spin: fast, then a long creep through the last wedge and a half, a teeter on the last peg, and over
            float target = ((int)result + 0.5f) * Wedge;
            float end = startAngle + Mathf.Repeat(target - startAngle, 360f) + 360f * 5f;
            float edge = end - Peg;                     // the peg before the result's middle
            float creepFrom = end - Wedge * 1.6f;
            float total = still ? 0.01f : FastSeconds + CreepSeconds;
            int lastPeg = Mathf.FloorToInt(startAngle / Peg);
            for (float t = 0f; t < total; t += Time.unscaledDeltaTime)
            {
                float angle;
                if (t < FastSeconds)
                    angle = Mathf.Lerp(startAngle, creepFrom, 1f - Mathf.Pow(1f - t / FastSeconds, 2.2f));
                else
                {
                    float u = (t - FastSeconds) / CreepSeconds;
                    if (u < 0.62f) angle = Mathf.Lerp(creepFrom, edge - 2.5f, EaseOut(u / 0.62f));              // slowing...
                    else if (u < 0.86f) angle = edge - 2.5f + 3.2f * Mathf.Sin((u - 0.62f) / 0.24f * Mathf.PI * 0.5f) // teetering on the peg
                                               - Mathf.Sin((u - 0.62f) / 0.24f * Mathf.PI * 3f) * 0.6f;
                    else angle = Mathf.Lerp(edge + 0.7f, end, Smooth((u - 0.86f) / 0.14f));                       // ...and over
                }
                face.localEulerAngles = new Vector3(0f, 0f, angle);
                int peg = Mathf.FloorToInt(angle / Peg);
                float speed = t < FastSeconds ? 1f - t / FastSeconds : 0f;
                if (peg != lastPeg)
                {
                    lastPeg = peg;
                    TDTS.Audio.Sfx.Play("rondo_tick", 0.35f + 0.3f * (1f - speed), 0.06f);
                }
                // The pointer flicks back as each peg passes, harder as the wheel slows; the bulbs chase
                float into = Mathf.Repeat(angle, Peg) / Peg;
                pointer.localEulerAngles = new Vector3(0f, 0f, -18f * (1f - into) * (0.4f + 0.6f * (1f - speed)));
                if (rimA != null)
                {
                    bool flip = Mathf.FloorToInt(Time.unscaledTime / Mathf.Lerp(0.35f, 0.06f, speed)) % 2 == 0;
                    rimA.enabled = !flip;
                    rimB.enabled = flip;
                }
                // Lean in as it creeps: the wheel grows a touch and the room gets darker
                float creep = t < FastSeconds ? 0f : Mathf.Clamp01((t - FastSeconds) / CreepSeconds);
                group.localScale = Vector3.one * fit * (1f + 0.07f * Smooth(creep));
                dim.color = new Color(dim.color.r, dim.color.g, dim.color.b, 0.62f + 0.18f * creep);
                yield return null;
            }
            face.localEulerAngles = new Vector3(0f, 0f, end);
            pointer.localEulerAngles = Vector3.zero;

            // Lands: a flash, a thump, the result
            TDTS.Audio.Sfx.Play("rondo_land", 0.9f);
            var flash = NewRect("Flash", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            flash.color = new Color(1f, 0.95f, 0.85f, still ? 0f : 0.55f);
            flash.raycastTarget = false;
            bool peaceful = result == RondoResult.PeacefulDay;
            foreach (Puppet p in FindObjectsByType<Puppet>(FindObjectsSortMode.None))
            {
                p.HoldFace(Puppet.Face.Neutral);
                if (!peaceful) p.Flinch();
                p.ShowFace(peaceful ? Puppet.Face.Calm : Puppet.Face.Shocked, 2.8f); // relief, or a gasp
            }
            List<string> after = view.LocalPlayer?.hand.Select(h => h.FrontName).ToList() ?? new List<string>();
            var lost = new List<string>(before);
            foreach (string a in after) lost.Remove(a);
            RectTransform banner = BuildBanner(root, result, day, lost);
            Vector2 home = group.anchoredPosition;
            skip = false;
            for (float t = 0f; t < HoldSeconds && !(skip && t > 1f); t += Time.unscaledDeltaTime)
            {
                if (!still)
                {
                    float shake = t < 0.4f ? (1f - t / 0.4f) * 14f : 0f;
                    group.anchoredPosition = home + Random.insideUnitCircle * shake;
                    group.localScale = Vector3.one * fit * (1.07f + (t < 0.25f ? Mathf.Sin(t / 0.25f * Mathf.PI) * 0.05f : 0f));
                    banner.localScale = Vector3.one * (t < 0.3f ? Mathf.Lerp(1.25f, 1f, Back(t / 0.3f)) : 1f);
                    if (rimA != null)
                    {
                        bool flip = Mathf.FloorToInt(Time.unscaledTime / 0.12f) % 2 == 0; // the bulbs flash for the result
                        rimA.enabled = !flip;
                        rimB.enabled = flip;
                    }
                }
                flash.color = new Color(flash.color.r, flash.color.g, flash.color.b, Mathf.MoveTowards(flash.color.a, 0f, Time.unscaledDeltaTime * 2f));
                yield return null;
            }

            // Back into the wall frame: the small wheel there keeps showing today's result
            Vector2 to = WallPoint(root, wall, out float toScale);
            var bannerGroup = banner.gameObject.AddComponent<CanvasGroup>();
            Vector2 at = group.anchoredPosition;
            float scaleAt = group.localScale.x;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / (still ? 0.2f : 0.5f))
            {
                float k = EaseIn(t);
                group.anchoredPosition = Vector2.Lerp(at, to, k);
                group.localScale = Vector3.one * Mathf.Lerp(scaleAt, toScale, k);
                dim.color = new Color(dim.color.r, dim.color.g, dim.color.b, Mathf.Lerp(0.8f, 0f, t));
                vignette.color = new Color(1f, 1f, 1f, 1f - t);
                light.color = new Color(light.color.r, light.color.g, light.color.b, 0.22f * (1f - t));
                bannerGroup.alpha = 1f - t * 1.6f;
                yield return null;
            }
            Destroy(host);
            Showing = false;
        }

        /// <summary>Where the wall wheel is, in the overlay's coordinates, and how big it is next to the big one.</summary>
        private static Vector2 WallPoint(RectTransform overlay, RondoDial wall, out float scale)
        {
            scale = 0.25f;
            if (wall == null) return new Vector2(0f, 40f);
            var rect = (RectTransform)wall.transform;
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay, screen, null, out Vector2 local);
            Vector2 c0 = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(new Vector3(rect.rect.xMin, 0f, 0f)));
            Vector2 c1 = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(new Vector3(rect.rect.xMax, 0f, 0f)));
            float screenWidth = Mathf.Abs(c1.x - c0.x);
            float perUnit = overlay.rect.width > 0f ? Screen.width / overlay.rect.width : 1f;
            scale = Mathf.Clamp(screenWidth / perUnit / Size, 0.08f, 0.6f);
            return local;
        }

        /// <summary>The result: its badge, its name and what it does, and what you lost to it.</summary>
        private static RectTransform BuildBanner(RectTransform root, RondoResult result, int day, List<string> lost)
        {
            Color fill = result == RondoResult.PeacefulDay ? UITheme.Gold : result == RondoResult.DoomsdayClock ? UITheme.DarkRed : UITheme.Orange;
            Color ink = result == RondoResult.DoomsdayClock ? UITheme.Cream : UITheme.Charcoal;
            var banner = NewRect("Result", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-560f, 30f), new Vector2(560f, 210f));
            banner.localEulerAngles = new Vector3(0f, 0f, -1.2f);
            var shadow = NewRect("Shadow", banner, Vector2.zero, Vector2.one, new Vector2(8f, -10f), new Vector2(8f, -10f));
            Rounded(shadow.gameObject.AddComponent<Image>(), UITheme.Charcoal, 14).raycastTarget = false;
            var faceRect = NewRect("Face", banner, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Rounded(faceRect.gameObject.AddComponent<Image>(), fill, 14).raycastTarget = false;
            bool badge = RondoBadge.Create(banner, result, new Vector2(0f, 0.5f), new Vector2(40f, 0f), 230f) != null;
            float left = badge ? 190f : 36f;

            var eyebrow = NewText("Eyebrow", banner, 22, FontStyles.Bold, TextAlignmentOptions.Left,
                new Vector2(0f, 1f), Vector2.one, new Vector2(left, -54f), new Vector2(-30f, -16f));
            eyebrow.text = $"DAY {day}  ·  THE RONDO LANDS ON";
            eyebrow.characterSpacing = 10f;
            eyebrow.color = ink;
            var name = SundownFonts.UseTitle(NewText("Name", banner, 72, FontStyles.Normal, TextAlignmentOptions.Left,
                new Vector2(0f, 0f), Vector2.one, new Vector2(left, 56f), new Vector2(-30f, -48f)));
            name.text = BoardController.RondoName(result).ToUpperInvariant();
            name.color = ink;
            var effect = NewText("Effect", banner, 24, FontStyles.Normal, TextAlignmentOptions.Left,
                Vector2.zero, new Vector2(1f, 0f), new Vector2(left, 14f), new Vector2(-30f, 58f));
            effect.text = RondoDial.Effect(result) + (lost.Count > 0 ? $"  <b>You lose: {string.Join(", ", lost)}.</b>" : "");
            effect.color = ink;
            effect.enableAutoSizing = true;
            effect.fontSizeMin = 16f;
            effect.fontSizeMax = 24f;
            return banner;
        }

        private static void BuildSlices(RectTransform wheel)
        {
            for (int i = 0; i < Slices.Length; i++)
            {
                var rect = NewRect("Slice", wheel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                Image slice = rect.gameObject.AddComponent<Image>();
                slice.sprite = CircleSprite();
                slice.color = Board.Hex(Slices[i].hex);
                slice.type = Image.Type.Filled;
                slice.fillMethod = Image.FillMethod.Radial360;
                slice.fillOrigin = (int)Image.Origin360.Top;
                slice.fillClockwise = true;
                slice.fillAmount = 1f / Slices.Length;
                rect.localEulerAngles = new Vector3(0f, 0f, -i * Wedge);
                slice.raycastTarget = false;
            }
            for (int i = 0; i < Slices.Length; i++)
            {
                // the slice's middle is (i + 0.5) wedges clockwise from the top
                float a = (i + 0.5f) * Wedge * Mathf.Deg2Rad;
                var label = SundownFonts.UseTitle(NewText("Name", wheel, 30, FontStyles.Normal, TextAlignmentOptions.Center,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-110f, -20f), new Vector2(110f, 20f)));
                label.text = Slices[i].name;
                label.color = UITheme.Cream;
                label.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(a) * 240f, Mathf.Cos(a) * 240f);
                label.rectTransform.localEulerAngles = new Vector3(0f, 0f, -(i + 0.5f) * Wedge);
            }
        }

        private static Image ArtImage(string name, Transform parent, string sprite, float size)
        {
            var rect = NewRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rect.sizeDelta = new Vector2(size, size);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = ArtKit.Get(sprite);
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private static float EaseOut(float t) => 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);
        private static float EaseIn(float t) => Mathf.Pow(Mathf.Clamp01(t), 2.2f);
        private static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
        private static float Back(float t) { const float c = 1.6f; t = Mathf.Clamp01(t); return 1f + (c + 1f) * Mathf.Pow(t - 1f, 3f) + c * Mathf.Pow(t - 1f, 2f); }
    }
}
