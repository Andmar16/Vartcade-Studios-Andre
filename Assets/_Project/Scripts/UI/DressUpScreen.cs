using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TDTS.Audio;
using TDTS.Networking;
using static TDTS.UI.SundownArt;

namespace TDTS.UI
{
    /// <summary>
    /// DRESS UP / TINDAHAN (design board V3_DressUp, approved Nov 30). Full screen over the menu or the lobby:
    ///   left   your puppet in the mirror, trying on whatever you pick; arrows change character
    ///   right  tabs (clothes, accessories, frames, table mats) and a page of item cards:
    ///          tier band, picture, name, price in CANS, and OWNED / WEARING / NEED x MORE
    ///   bottom BACK (drop changes), SAVE LOOK (wear it), BUY (spend cans on the picked item)
    /// Buying doesn't put it on for good until you SAVE. Laid out on the 1920 x 1080 reference frame.
    /// </summary>
    public class DressUpScreen : MonoBehaviour
    {
        private static readonly Color Ink = new Color32(0x1E, 0x14, 0x11, 255);
        private static readonly Color Paper = new Color32(0xEF, 0xE4, 0xC8, 255);
        private static readonly Color CardPaper = new Color32(0xFB, 0xF5, 0xE4, 255);
        private static readonly Color Picture = new Color32(0xDE, 0xD3, 0xB8, 255);
        private static readonly Color Yellow = new Color32(0xF4, 0xD6, 0x5A, 255);
        private static readonly Color Green = new Color32(0x3E, 0x7A, 0x34, 255);
        private static readonly Color Red = new Color32(0xA8, 0x39, 0x2F, 255);
        private const int PerPage = 8;

        private static readonly (Wardrobe.Kind kind, string label)[] Tabs =
        {
            (Wardrobe.Kind.Outfit, "CLOTHES"), (Wardrobe.Kind.Accessory, "ACCESSORIES"), (Wardrobe.Kind.Frame, "FRAMES"), (Wardrobe.Kind.Mat, "TABLE MAT"),
        };

        private Action onClose;
        private Wardrobe.Look preview;
        private Wardrobe.Kind tab = Wardrobe.Kind.Outfit;
        private int page;
        private Wardrobe.Item picked;

        private RectTransform root, glass, grid, tabRow, mirrorFrame;
        private Image frameImage, matPreview;
        private Puppet puppet;
        private TextMeshProUGUI walletText, tryText, lookText, pageText;
        private Button buyButton;
        private TextMeshProUGUI buyLabel;
        private GameObject pager;

        /// <summary>Opens the screen on top of everything in this canvas; onClose runs after BACK or SAVE.</summary>
        public static DressUpScreen Open(Transform canvas, Action onClose = null)
        {
            var rect = NewRect("DressUp", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            rect.SetAsLastSibling();
            var screen = rect.gameObject.AddComponent<DressUpScreen>();
            screen.onClose = onClose;
            screen.preview = Wardrobe.Current;
            screen.Build();
            return screen;
        }

        // ---------- Building ----------

        private void Build()
        {
            root = (RectTransform)transform;
            var block = root.gameObject.AddComponent<Image>();
            block.color = Color.black; // blocks clicks to whatever is behind

            Sprite room = ArtKit.Get("RoomV3/room_day1");
            if (room != null) ArtKit.Full(root, "Room", room, new Color(0.55f, 0.5f, 0.47f, 1f));
            var shade = NewRect("Shade", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var shadeImage = shade.gameObject.AddComponent<RawImage>();
            shadeImage.texture = VignetteTexture(); // darker toward the edges, the mirror side a little lighter
            shadeImage.color = Color.white;
            shadeImage.raycastTarget = false;

            var title = SundownFonts.Poster(Label(root, "Title", 76, true, TextAlignmentOptions.TopLeft, 110, 34, 600, 90, Yellow));
            title.text = "DRESS UP";
            title.rectTransform.localEulerAngles = new Vector3(0f, 0f, 1.5f);
            Label(root, "Hint", 22, false, TextAlignmentOptions.TopLeft, 112, 126, 640, 30, UITheme.Cream).text =
                "Try anything on in the mirror. Pay in cans you bring home from each game.";

            // The mirror: 520 x 720, glass ellipse centred 410 px from its top
            mirrorFrame = Px(root, "Mirror", 140, 180, 520, 720);
            Image back = ArtKit.Full(mirrorFrame, "Glass", ArtKit.Get("UI3/mirror_back"));
            back.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            glass = (RectTransform)back.transform;
            ArtKit.Full(mirrorFrame, "Reflection", ArtKit.Get("UI3/mirror_glass"));
            frameImage = ArtKit.Full(mirrorFrame, "Frame", Wardrobe.FrameSprite(preview.frame));

            Arrow("‹", 56, 480, () => StepCharacter(-1));
            Arrow("›", 680, 480, () => StepCharacter(+1));

            RectTransform plaque = Px(root, "Plaque", 220, 900, 360, 110);
            Image plate = plaque.gameObject.AddComponent<Image>();
            plate.sprite = ArtKit.Get("UI3/plaque");
            plate.raycastTarget = false;
            var name = SundownFonts.UseTitle(NewText("Name", plaque, 34, FontStyles.Normal, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(36f, 6f), new Vector2(-36f, -6f)));
            name.text = MenuScreens.ProfileName.ToUpperInvariant();
            name.color = Ink;
            name.enableAutoSizing = true;
            name.fontSizeMin = 18f;
            name.fontSizeMax = 34f;
            lookText = Label(root, "LookLine", 22, true, TextAlignmentOptions.Center, 160, 1018, 480, 30, UITheme.Cream);

            // Your table mat, lying on a strip of table under the mirror (only while the mat tab is open)
            RectTransform matBox = Px(root, "MatPreview", 120, 760, 560, 150);
            matPreview = matBox.gameObject.AddComponent<Image>();
            matPreview.preserveAspect = true;
            matPreview.raycastTarget = false;

            // Tabs, wallet, the paper panel with the cards
            tabRow = Px(root, "Tabs", 760, 64, 1000, 70);
            Wallet();
            RectTransform panel = Px(root, "Panel", 760, 128, 1080, 800);
            Rounded(panel.gameObject.AddComponent<Image>(), Paper, 14).raycastTarget = false;
            Edge(panel.gameObject, 5f);
            var drop = panel.gameObject.AddComponent<Shadow>();
            drop.effectColor = new Color(0f, 0f, 0f, 0.45f);
            drop.effectDistance = new Vector2(10f, -14f);

            grid = Px(root, "Grid", 792, 152, 1030, 700);
            tryText = Label(root, "Trying", 24, false, TextAlignmentOptions.MidlineLeft, 792, 872, 760, 44, Ink);
            pager = Px(root, "Pager", 1580, 872, 240, 44).gameObject;
            SmallButton(pager.transform, "‹", 0f, 0.25f, () => Page(-1));
            pageText = NewText("Page", pager.transform, 22, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(0.25f, 0f), new Vector2(0.75f, 1f), Vector2.zero, Vector2.zero);
            pageText.color = Ink;
            SmallButton(pager.transform, "›", 0.75f, 1f, () => Page(+1));

            PaperButton("UI3/btn_quit", "‹ BACK", 32, 780, 966, 260, 90, Back);
            PaperButton("UI3/btn_small", "SAVE LOOK", 32, 1080, 966, 290, 90, Save);
            buyButton = PaperButton("UI3/btn_play", "BUY", 40, 1400, 956, 440, 104, Buy);
            buyLabel = buyButton.GetComponentInChildren<TextMeshProUGUI>();

            ScreenFrame();
            Wardrobe.Changed += RefreshAll;
            RefreshAll();
        }

        private void OnDestroy() => Wardrobe.Changed -= RefreshAll;

        private void ScreenFrame()
        {
            Sprite frame = ArtKit.Get("UI3/screen_frame");
            if (frame != null) ArtKit.Full(root, "ScreenFrame", frame);
        }

        // ---------- Refresh ----------

        private void RefreshAll()
        {
            if (root == null) return;
            RefreshTabs();
            RefreshGrid();
            RefreshMirror();
            RefreshFooter();
            walletText.text = Wardrobe.Cans.ToString();
        }

        private void RefreshTabs()
        {
            foreach (Transform child in tabRow) Destroy(child.gameObject);
            float x = 0f;
            foreach ((Wardrobe.Kind kind, string label) in Tabs)
            {
                bool on = kind == tab;
                float w = 46f + label.Length * 17f;
                var t = NewRect(label, tabRow, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(x, on ? -6f : 0f), new Vector2(x + w, on ? 0f : -4f));
                Image face = Rounded(t.gameObject.AddComponent<Image>(), on ? Paper : new Color32(0xCD, 0xBF, 0x9E, 255), 12);
                Edge(t.gameObject, 3f);
                var button = t.gameObject.AddComponent<Button>();
                button.targetGraphic = face;
                button.colors = Tints(Color.white);
                Wardrobe.Kind pick = kind;
                button.onClick.AddListener(() => { tab = pick; page = 0; picked = null; Sfx.Play("ui_click", 0.6f); RefreshAll(); });
                var text = SundownFonts.UseTitle(NewText("Label", t, 28, FontStyles.Normal, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero));
                text.text = label;
                text.color = on ? Ink : new Color32(0x4A, 0x3A, 0x2E, 255);
                x += w + 10f;
            }
        }

        private List<Wardrobe.Item> TabItems() => Wardrobe.OfKind(tab).ToList();

        private void RefreshGrid()
        {
            foreach (Transform child in grid) Destroy(child.gameObject);
            List<Wardrobe.Item> items = TabItems();
            int pages = Mathf.Max(1, (items.Count + PerPage - 1) / PerPage);
            page = Mathf.Clamp(page, 0, pages - 1);
            pager.SetActive(pages > 1);
            pageText.text = $"{page + 1} / {pages}";

            for (int i = 0; i < PerPage && page * PerPage + i < items.Count; i++)
            {
                Wardrobe.Item item = items[page * PerPage + i];
                float x = (i % 4) * 262f, y = (i / 4) * 348f;
                Card(item, x, y);
            }
        }

        private void Card(Wardrobe.Item item, float x, float y)
        {
            bool sel = picked == item;
            var card = NewRect(item.id, grid, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y - 330f), new Vector2(x + 240f, -y));
            if (sel) card.anchoredPosition += new Vector2(0f, 6f);
            Image face = Rounded(card.gameObject.AddComponent<Image>(), CardPaper, 10);
            Edge(card.gameObject, sel ? 6f : 4f, sel ? Yellow : Ink);
            var shadow = card.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.3f);
            shadow.effectDistance = new Vector2(4f, -6f);
            var button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.colors = Tints(Color.white);
            button.onClick.AddListener(() => Pick(item));
            card.gameObject.AddComponent<MenuButtonFx>();

            var band = NewRect("Tier", card, new Vector2(0f, 1f), Vector2.one, new Vector2(4f, -32f), new Vector2(-4f, -4f));
            band.gameObject.AddComponent<Image>().color = Wardrobe.TierColor(item.tier);
            band.GetComponent<Image>().raycastTarget = false;
            var tier = SundownFonts.UseTitle(NewText("Label", band, 18, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, Vector2.zero, Vector2.one, new Vector2(12f, 0f), Vector2.zero));
            tier.text = item.tier.ToString().ToUpperInvariant();
            tier.characterSpacing = 8f;
            tier.color = UITheme.Cream;

            var pic = NewRect("Picture", card, new Vector2(0f, 1f), Vector2.one, new Vector2(10f, -222f), new Vector2(-10f, -36f));
            Rounded(pic.gameObject.AddComponent<Image>(), Picture, 6).raycastTarget = false;
            var art = NewRect("Art", pic, Vector2.zero, Vector2.one, new Vector2(6f, 4f), new Vector2(-6f, -4f));
            Image artImage = art.gameObject.AddComponent<Image>();
            artImage.sprite = Wardrobe.Thumb(item);
            artImage.preserveAspect = true;
            artImage.raycastTarget = false;
            if (artImage.sprite == null) artImage.color = Color.clear;

            var label = SundownFonts.UseTitle(NewText("Name", card, 24, FontStyles.Normal, TextAlignmentOptions.TopLeft,
                new Vector2(0f, 1f), Vector2.one, new Vector2(12f, -290f), new Vector2(-8f, -228f)));
            label.text = item.name.ToUpperInvariant();
            label.color = Ink;
            label.enableAutoSizing = true;
            label.fontSizeMin = 16f;
            label.fontSizeMax = 24f;

            bool owns = Wardrobe.Owns(item);
            bool wearing = Wardrobe.Current.Wears(item);
            bool trying = preview.Wears(item);
            Price(card, item, owns);
            string state = wearing ? "WEARING" : owns ? "OWNED" : !Wardrobe.OnSale(item) ? "OUT OF SEASON" : Wardrobe.Cans < item.price ? $"NEED {item.price - Wardrobe.Cans} MORE" : "";
            var stateText = NewText("State", card, 14, FontStyles.Bold, TextAlignmentOptions.BottomRight, new Vector2(0.4f, 0f), new Vector2(1f, 0f), new Vector2(0f, 12f), new Vector2(-10f, 34f));
            stateText.text = state;
            stateText.characterSpacing = 4f;
            stateText.color = state.StartsWith("NEED") || state.StartsWith("OUT") ? Red : Green;
            if (trying && !wearing)
            {
                var stamp = SundownFonts.UseTitle(NewText("Trying", card, 22, FontStyles.Normal, TextAlignmentOptions.Center,
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-122f, -82f), new Vector2(-12f, -46f)));
                stamp.text = "TRYING ON";
                stamp.color = Green;
                stamp.rectTransform.localEulerAngles = new Vector3(0f, 0f, -10f);
            }
        }

        /// <summary>The price tag: a yellow ticket with the number and a can, or FREE.</summary>
        private void Price(RectTransform card, Wardrobe.Item item, bool owns)
        {
            bool free = item.price == 0;
            var tag = NewRect("Price", card, Vector2.zero, Vector2.zero, new Vector2(12f, 10f), new Vector2(free ? 92f : 112f, 50f));
            Color fill = free ? new Color32(0xD8, 0xCC, 0xAE, 255) : !owns && Wardrobe.Cans < item.price ? new Color32(0xE3, 0xB0, 0xA8, 255) : Yellow;
            Rounded(tag.gameObject.AddComponent<Image>(), fill, 8).raycastTarget = false;
            Edge(tag.gameObject, 3f);
            var text = SundownFonts.UseTitle(NewText("Label", tag, 26, FontStyles.Normal, free ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft,
                Vector2.zero, Vector2.one, new Vector2(free ? 0f : 10f, 0f), Vector2.zero));
            text.text = free ? "FREE" : item.price.ToString();
            text.color = Ink;
            if (!free) Can(tag, new Vector2(1f, 0.5f), new Vector2(-38f, -16f), 32f);
        }

        private void RefreshMirror()
        {
            if (puppet != null) Destroy(puppet.gameObject);
            int look = PlayerLook.Saved < 0 ? 0 : PlayerLook.Saved;
            puppet = Puppet.Create(glass, new Vector2(0.5f, (720f - 665f) / 720f), 1, 470f, false, false, look, preview);
            frameImage.sprite = Wardrobe.FrameSprite(preview.frame);
            bool matTab = tab == Wardrobe.Kind.Mat;
            matPreview.sprite = matTab ? Wardrobe.MatSprite(preview.mat) : null;
            matPreview.color = matTab && matPreview.sprite != null ? Color.white : Color.clear;
            Wardrobe.Item frame = Wardrobe.Find(preview.frame);
            lookText.text = $"CHARACTER {look + 1} OF {PlayerLook.Count}  ·  {(frame != null ? frame.name.ToUpperInvariant() : "")}";
        }

        private void RefreshFooter()
        {
            Wardrobe.Item item = picked;
            if (item == null)
            {
                tryText.text = "Pick something to try it on.";
                buyButton.gameObject.SetActive(false);
                return;
            }
            bool owns = Wardrobe.Owns(item);
            string price = item.price == 0 ? "free" : $"{item.price} cans";
            tryText.text = $"Trying on: <b>{item.name.ToUpperInvariant()}</b>  ·  {price}  ·  you have {Wardrobe.Cans} cans";
            buyButton.gameObject.SetActive(!owns);
            if (!owns)
            {
                bool can = Wardrobe.Cans >= item.price && Wardrobe.OnSale(item);
                buyLabel.text = !Wardrobe.OnSale(item) ? "OUT OF SEASON" : can ? $"BUY · {item.price}" : $"NEED {item.price - Wardrobe.Cans} MORE";
                buyButton.interactable = can;
                buyButton.GetComponent<Image>().color = can ? Color.white : new Color(0.6f, 0.6f, 0.6f, 1f);
            }
        }

        // ---------- Actions ----------

        private void Pick(Wardrobe.Item item)
        {
            picked = item;
            preview.Toggle(item);
            Sfx.Play("ui_click", 0.7f);
            RefreshAll();
        }

        private void Page(int step)
        {
            page += step;
            Sfx.Play("paper_whoosh", 0.4f);
            RefreshGrid();
        }

        private async void StepCharacter(int step)
        {
            int current = PlayerLook.Saved < 0 ? 0 : PlayerLook.Saved;
            PlayerLook.Saved = (current + step + PlayerLook.Count) % PlayerLook.Count;
            Sfx.Play("ui_click", 0.7f);
            RefreshMirror();
            SessionManager sessions = SessionManager.Instance;
            if (sessions != null && sessions.InSession) await sessions.SetLookAsync(PlayerLook.Saved);
        }

        private void Buy()
        {
            if (picked == null || !Wardrobe.Buy(picked)) return;
            Sfx.Play("ui_stamp", 0.9f);
            RefreshAll();
        }

        private async void Save()
        {
            Wardrobe.Current = preview; // drops anything you're only trying on and don't own
            Sfx.Play("ui_stamp", 0.9f);
            SessionManager sessions = SessionManager.Instance;
            Close();
            if (sessions != null && sessions.InSession) await sessions.SetWearAsync(Wardrobe.Current.ToString());
        }

        private void Back()
        {
            Sfx.Play("ui_back", 0.8f);
            Close();
        }

        private void Close()
        {
            Action done = onClose;
            Destroy(gameObject);
            done?.Invoke();
        }

        // ---------- Small builders ----------

        private void Wallet()
        {
            RectTransform wallet = Px(root, "Wallet", 1600, 60, 240, 64);
            Rounded(wallet.gameObject.AddComponent<Image>(), Yellow, 30).raycastTarget = false;
            Edge(wallet.gameObject, 4f);
            Can(wallet, new Vector2(0f, 0.5f), new Vector2(14f, -22f), 44f);
            walletText = SundownFonts.UseTitle(NewText("Cans", wallet, 36, FontStyles.Normal, TextAlignmentOptions.MidlineLeft,
                Vector2.zero, Vector2.one, new Vector2(66f, 0f), new Vector2(-80f, 0f)));
            walletText.color = Ink;
            var unit = NewText("Unit", wallet, 16, FontStyles.Bold, TextAlignmentOptions.MidlineRight, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-18f, -2f));
            unit.text = "CANS";
            unit.characterSpacing = 6f;
            unit.color = Ink;
        }

        private static void Can(RectTransform parent, Vector2 anchor, Vector2 offset, float size)
        {
            var can = NewRect("Can", parent, anchor, anchor, offset, offset + new Vector2(size, size));
            Image image = can.gameObject.AddComponent<Image>();
            image.sprite = Wardrobe.CanIcon;
            image.preserveAspect = true;
            image.raycastTarget = false;
            if (image.sprite == null) image.color = Color.clear;
        }

        private static void Edge(GameObject target, float width, Color? color = null)
        {
            var edge = target.AddComponent<Outline>();
            edge.effectColor = color ?? Ink;
            edge.effectDistance = new Vector2(width * 0.5f, -width * 0.5f);
        }

        private void Arrow(string glyph, float x, float y, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform a = Px(root, "Arrow" + glyph, x, y, 64, 90);
            Image face = Rounded(a.gameObject.AddComponent<Image>(), new Color32(0x5B, 0x3D, 0x2C, 255), 12);
            Edge(a.gameObject, 4f);
            var button = a.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.colors = Tints(Color.white);
            button.onClick.AddListener(onClick);
            a.gameObject.AddComponent<MenuButtonFx>();
            var text = SundownFonts.UseTitle(NewText("Glyph", a, 60, FontStyles.Normal, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0f, 8f)));
            text.text = glyph;
            text.color = Yellow;
        }

        private static void SmallButton(Transform parent, string glyph, float x0, float x1, UnityEngine.Events.UnityAction onClick)
        {
            var b = NewRect(glyph, parent, new Vector2(x0, 0f), new Vector2(x1, 1f), Vector2.zero, Vector2.zero);
            Image face = Rounded(b.gameObject.AddComponent<Image>(), new Color32(0x5B, 0x3D, 0x2C, 255), 10);
            var button = b.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.colors = Tints(Color.white);
            button.onClick.AddListener(onClick);
            var text = SundownFonts.UseTitle(NewText("Glyph", b, 32, FontStyles.Normal, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0f, 4f)));
            text.text = glyph;
            text.color = Yellow;
        }

        private Button PaperButton(string sprite, string text, float size, float x, float y, float w, float h, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform rect = Px(root, text, x, y, w, h);
            Image image = rect.gameObject.AddComponent<Image>();
            Sprite art = ArtKit.Get(sprite);
            if (art != null) ArtKit.Skin(image, art);
            else Rounded(image, UITheme.Brick, 14);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.colors = Tints(Color.white);
            button.onClick.AddListener(onClick);
            rect.gameObject.AddComponent<MenuButtonFx>();
            var label = SundownFonts.UseTitle(NewText("Label", rect, size, FontStyles.Normal, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(12f, 8f), new Vector2(-12f, 0f)));
            label.text = text;
            label.color = new Color32(0xF4, 0xEC, 0xD2, 255);
            return button;
        }

        private static RectTransform Px(Transform parent, string name, float x, float y, float w, float h)
            => NewRect(name, parent, new Vector2(x / 1920f, 1f - (y + h) / 1080f), new Vector2((x + w) / 1920f, 1f - y / 1080f), Vector2.zero, Vector2.zero);

        private static TextMeshProUGUI Label(Transform parent, string name, float size, bool title, TextAlignmentOptions align,
            float x, float y, float w, float h, Color color)
        {
            RectTransform box = Px(parent, name, x, y, w, h);
            var text = NewText("Text", box, size, FontStyles.Normal, align, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            if (title) SundownFonts.UseTitle(text);
            text.color = color;
            return text;
        }
    }
}
