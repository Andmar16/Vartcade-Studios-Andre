using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TDTS.Data;
using TDTS.Managers;
using TDTS.Networking;
using static TDTS.UI.SundownArt;

namespace TDTS.UI
{
    /// <summary>
    /// Quick chat (approved Dec 1): talk without talking. Tab, or the CHAT button by your portrait, opens a wheel of
    /// eight lines with four faces in the middle. Your character says it in a speech bubble and pulls the matching face
    /// (Puppet.Face). Online it goes to the host, which passes it to everyone (NetworkGameBridge.ChatRpc / HostSay);
    /// 3 s between your own lines. Settings > Quick chat > Hide turns off other players' bubbles.
    /// </summary>
    public class QuickChat : MonoBehaviour
    {
        private const float Cooldown = 3f, BubbleSeconds = 2.6f;

        // 0-7: lines on the ring; 8-11: faces in the middle (their bubble is a short sound)
        private static readonly (string text, Puppet.Face face)[] Entries =
        {
            ("Trade?", Puppet.Face.Thinking), ("Deal!", Puppet.Face.Happy), ("No deal.", Puppet.Face.Annoyed), ("Your turn!", Puppet.Face.Happy),
            ("Hurry up!", Puppet.Face.Angry), ("Nice move!", Puppet.Face.Laugh), ("Uh-oh!", Puppet.Face.Shocked), ("Good game!", Puppet.Face.Laugh),
            ("Haha!", Puppet.Face.Laugh), ("Whoa!", Puppet.Face.Shocked), ("Grr...", Puppet.Face.Angry), ("Hmm...", Puppet.Face.Thinking),
        };
        private const int RingCount = 8;

        private static QuickChat instance;
        private RectTransform layer, wheel;
        private float readyAt;
        private readonly Dictionary<PlayerData, GameObject> bubbles = new Dictionary<PlayerData, GameObject>();

        /// <summary>A valid line or face number (the host checks what clients send).</summary>
        public static bool IsLine(int line) => line >= 0 && line < Entries.Length;

        private static QuickChat Get()
        {
            if (instance != null) return instance;
            var go = new GameObject("QuickChat", typeof(RectTransform));
            instance = go.AddComponent<QuickChat>();
            instance.BuildLayer();
            return instance;
        }

        /// <summary>Makes sure Tab works from the start of a game (TableRoom calls this).</summary>
        public static void Ensure() => Get();

        /// <summary>Opens or closes the wheel (the CHAT button, your portrait, Tab).</summary>
        public static void Toggle() => Get().ToggleWheel();

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        /// <summary>Its own overlay canvas: above the table and the HUD, under the Rondo event and pop-ups.</summary>
        private void BuildLayer()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            layer = (RectTransform)transform;
        }

        private void Update()
        {
            Keyboard keys = Keyboard.current;
            if (keys == null) return;
            if (keys.tabKey.wasPressedThisFrame) ToggleWheel();
            if (wheel == null) return;
            if (keys.escapeKey.wasPressedThisFrame) { CloseWheel(); return; }
            // 1-8 say a ring line straight away while the wheel is open
            for (int i = 0; i < RingCount; i++)
                if (keys[Key.Digit1 + i].wasPressedThisFrame) { Say(i); return; }
        }

        // ---------- The wheel ----------

        private void ToggleWheel()
        {
            if (wheel != null) { CloseWheel(); return; }
            if (GameView.Current?.LocalPlayer == null) return;

            wheel = NewRect("ChatWheel", layer, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var dim = wheel.gameObject.AddComponent<Image>();
            dim.color = new Color(0.04f, 0.03f, 0.03f, 0.45f);
            wheel.gameObject.AddComponent<Button>().onClick.AddListener(CloseWheel); // a tap outside closes it

            var hub = NewRect("Hub", wheel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-170f, -170f), new Vector2(170f, 170f));
            var disc = hub.gameObject.AddComponent<Image>();
            disc.sprite = CircleSprite();
            disc.color = new Color(UITheme.Charcoal.r, UITheme.Charcoal.g, UITheme.Charcoal.b, 0.92f);
            disc.raycastTarget = true; // taps on the hub don't close
            var ring = hub.gameObject.AddComponent<Outline>();
            ring.effectColor = UITheme.Gold;
            ring.effectDistance = new Vector2(3f, -3f);
            var title = SundownFonts.UseTitle(NewText("Title", hub, 26, FontStyles.Normal, TextAlignmentOptions.Center,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -18f), new Vector2(0f, 18f)));
            float wait = readyAt - Time.unscaledTime;
            title.text = wait > 0f ? $"WAIT {Mathf.CeilToInt(wait)}" : "QUICK CHAT";
            title.color = UITheme.Gold;
            title.characterSpacing = 4f;

            // Eight lines round the ring, from the top, clockwise; 1-8 on the keyboard
            for (int i = 0; i < RingCount; i++)
            {
                float a = (90f - i * 45f) * Mathf.Deg2Rad;
                Vector2 at = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 300f;
                RectTransform chip = Chip(wheel, Entries[i].text, $"{i + 1}", at, new Vector2(230f, 74f), UITheme.Cream, UITheme.Charcoal, 34, i);
                StartCoroutine(PopIn(chip, i * 0.025f));
            }
            // Four faces inside the hub
            for (int i = 0; i < 4; i++)
            {
                float a = (135f - i * 90f) * Mathf.Deg2Rad;
                Vector2 at = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 104f;
                RectTransform chip = Chip(hub, Entries[RingCount + i].text.ToUpperInvariant(), "", at, new Vector2(118f, 54f), UITheme.Gold, UITheme.Charcoal, 24, RingCount + i);
                StartCoroutine(PopIn(chip, 0.2f + i * 0.03f));
            }
            TDTS.Audio.Sfx.Play("paper_whoosh", 0.4f);
        }

        private RectTransform Chip(RectTransform parent, string text, string key, Vector2 at, Vector2 size, Color fill, Color ink, float fontSize, int line)
        {
            var rect = NewRect(text, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), at - size / 2f, at + size / 2f);
            Image back = rect.gameObject.AddComponent<Image>();
            Rounded(back, fill, 10);
            var edge = rect.gameObject.AddComponent<Outline>();
            edge.effectColor = UITheme.Charcoal;
            edge.effectDistance = new Vector2(3f, -3f);
            var shadow = rect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.5f);
            shadow.effectDistance = new Vector2(4f, -6f);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.colors = Tints(fill);
            button.onClick.AddListener(() => Say(line));
            rect.gameObject.AddComponent<MenuButtonFx>();
            var label = SundownFonts.UseTitle(NewText("Label", rect, fontSize, FontStyles.Normal, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(8f, 2f), new Vector2(-8f, 0f)));
            label.text = text;
            label.color = ink;
            label.enableAutoSizing = true;
            label.fontSizeMin = 14f;
            label.fontSizeMax = fontSize;
            if (key.Length > 0)
            {
                var keyCap = NewRect("Key", rect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(-12f, -16f), new Vector2(16f, 12f));
                Rounded(keyCap.gameObject.AddComponent<Image>(), UITheme.Charcoal, 6).raycastTarget = false;
                var keyText = NewText("Label", keyCap, 18, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                keyText.text = key;
                keyText.color = UITheme.Gold;
            }
            return rect;
        }

        private static IEnumerator PopIn(RectTransform rect, float delay)
        {
            if (GameSettings.ReduceMotion) yield break;
            rect.localScale = Vector3.zero;
            for (float t = 0f; t < delay; t += Time.unscaledDeltaTime) yield return null;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.22f)
            {
                if (rect == null) yield break;
                const float c = 1.7f;
                rect.localScale = Vector3.one * (1f + (c + 1f) * Mathf.Pow(t - 1f, 3f) + c * Mathf.Pow(t - 1f, 2f));
                yield return null;
            }
            if (rect != null) rect.localScale = Vector3.one;
        }

        private void CloseWheel()
        {
            if (wheel != null) Destroy(wheel.gameObject);
            wheel = null;
        }

        // ---------- Saying it ----------

        private void Say(int line)
        {
            CloseWheel();
            IGameView view = GameView.Current;
            if (view?.LocalPlayer == null || !IsLine(line)) return;
            if (Time.unscaledTime < readyAt)
            {
                TDTS.Audio.Sfx.Play("ui_back", 0.4f);
                return;
            }
            readyAt = Time.unscaledTime + Cooldown;

            NetworkGameBridge bridge = NetworkGameBridge.Instance;
            if (NetworkGameBridge.IsOnlineClient && bridge != null) bridge.ChatRpc(line);
            else if (NetworkGameBridge.IsOnlineHost && bridge != null) bridge.HostSay(IndexOf(view, view.LocalPlayer), line);
            else Show(view.LocalPlayer, line);
        }

        private static int IndexOf(IGameView view, PlayerData player)
        {
            for (int i = 0; i < view.Players.Count; i++) if (view.Players[i] == player) return i;
            return -1;
        }

        /// <summary>Shows a line on this device: the speaker's face and a speech bubble over their character.</summary>
        public static void Show(PlayerData speaker, int line)
        {
            if (speaker == null || !IsLine(line)) return;
            Get().ShowLine(speaker, line);
        }

        private void ShowLine(PlayerData speaker, int line)
        {
            IGameView view = GameView.Current;
            bool mine = view != null && speaker == view.LocalPlayer;
            Puppet puppet = mine ? BoardHud.LocalPortrait : SeatedPuppet(speaker);
            if (puppet != null && puppet.HasFace) puppet.ShowFace(Entries[line].face, BubbleSeconds);
            if (!mine && !GameSettings.ShowChat) return;

            if (bubbles.TryGetValue(speaker, out GameObject old) && old != null) Destroy(old);
            RectTransform bubble = Bubble(Entries[line].text, line >= RingCount);
            bubbles[speaker] = bubble.gameObject;
            StartCoroutine(Follow(bubble, puppet, mine));
            TDTS.Audio.Sfx.Play("ui_pin", 0.45f, 0.12f);
        }

        private static Puppet SeatedPuppet(PlayerData player)
        {
            foreach (PlayerZoneController zone in FindObjectsByType<PlayerZoneController>(FindObjectsSortMode.None))
                if (zone.Player == player) return zone.Seated;
            return null;
        }

        /// <summary>A cream speech bubble with a charcoal edge and a tail pointing down at the speaker.</summary>
        private RectTransform Bubble(string text, bool face)
        {
            var root = NewRect("Bubble", layer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            root.pivot = new Vector2(0.5f, 0f);
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;

            var label = SundownFonts.UseTitle(NewText("Label", root, face ? 30 : 36, FontStyles.Normal, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(18f, 20f), new Vector2(-18f, -6f)));
            label.text = text;
            label.color = UITheme.Charcoal;
            float width = Mathf.Max(120f, label.GetPreferredValues(text).x + 40f);
            root.sizeDelta = new Vector2(width, 78f);

            var box = NewRect("Box", root, Vector2.zero, Vector2.one, new Vector2(0f, 14f), Vector2.zero);
            box.SetAsFirstSibling();
            Rounded(box.gameObject.AddComponent<Image>(), UITheme.Cream, 16).raycastTarget = false;
            var edge = box.gameObject.AddComponent<Outline>();
            edge.effectColor = UITheme.Charcoal;
            edge.effectDistance = new Vector2(3f, -3f);
            var tail = NewRect("Tail", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-12f, 0f), new Vector2(12f, 20f));
            tail.SetSiblingIndex(1);
            var tailImage = tail.gameObject.AddComponent<Image>();
            tailImage.color = UITheme.Cream;
            tailImage.raycastTarget = false;
            tail.localEulerAngles = new Vector3(0f, 0f, 45f);
            tail.gameObject.AddComponent<Outline>().effectColor = UITheme.Charcoal;
            root.localEulerAngles = new Vector3(0f, 0f, Random.Range(-3f, 3f));
            return root;
        }

        /// <summary>The bubble pops up over the speaker's head, follows them, floats a little and fades.</summary>
        private IEnumerator Follow(RectTransform bubble, Puppet puppet, bool mine)
        {
            var group = bubble.GetComponent<CanvasGroup>();
            bool still = GameSettings.ReduceMotion;
            for (float t = 0f; t < BubbleSeconds; t += Time.unscaledDeltaTime)
            {
                if (bubble == null) yield break;
                bubble.anchoredPosition = Anchor(puppet, mine) + new Vector2(0f, still ? 0f : t * 6f);
                float pop = still || t > 0.25f ? 1f : 1f + 1.7f * Mathf.Pow(t / 0.25f - 1f, 2f) + 2.7f * Mathf.Pow(t / 0.25f - 1f, 3f);
                bubble.localScale = Vector3.one * pop;
                group.alpha = t > BubbleSeconds - 0.3f ? (BubbleSeconds - t) / 0.3f : 1f;
                yield return null;
            }
            if (bubble != null) Destroy(bubble.gameObject);
        }

        /// <summary>Just above the speaker's head (your own: beside your portrait), in this layer's coordinates.</summary>
        private Vector2 Anchor(Puppet puppet, bool mine)
        {
            if (puppet == null) return new Vector2(0f, 200f);
            var rect = (RectTransform)puppet.transform;
            Vector3 world = rect.TransformPoint(new Vector3(rect.rect.center.x, rect.rect.yMax, 0f));
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screen, null, out Vector2 local);
            return mine ? local + new Vector2(150f, -60f) : local + new Vector2(0f, 12f);
        }
    }
}
