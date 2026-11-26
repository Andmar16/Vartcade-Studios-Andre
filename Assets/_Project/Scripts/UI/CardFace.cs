using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TDTS.Data;
using static TDTS.UI.SundownArt;

namespace TDTS.UI
{
    /// <summary>
    /// The card anatomy from wireframe boards 03 and 06, drawn in code. Sizes are board px (the hand
    /// card is 104 x 146, an opponent's card 46 x 64, everything else in proportion):
    /// - Supply front: cream card, 2 px charcoal border, radius 8; a band in the kind's colour across
    ///   the top 22%, the kind's symbol top-left, a dashed "ART" slot, the kind name in Anton at the bottom.
    /// - Morning front: a charcoal header with MORNING in gold, the card name in Roboto bold, a circle icon.
    /// - Back: the Sundown card back (dark stripes, rust frame, half sun), or a peeked back in its colour.
    /// - USED: grey veil and a red USED stamp, rotated.
    /// </summary>
    public static class CardFace
    {
        private static readonly Color Ink = Board.Hex("#13191D");
        private static readonly Color ArtInk = Board.Hex("#7a6d60");

        /// <summary>Builds a card at board px inside parent (top-left placement). Pivot is bottom centre, like the boards' fans.</summary>
        public static RectTransform Front(Transform parent, CardData card, float left, float top, float w, float h, bool selected = false)
        {
            RectTransform root = Board.Rect(parent, "Card", left, top, w, h);
            root.pivot = new Vector2(0.5f, 0f);
            root.anchoredPosition += new Vector2(w / 2f * Board.S, -h * Board.S);
            Draw(root, card, w, h, selected);
            return root;
        }

        /// <summary>Draws the card into an existing rect of w x h board px (clears what was there).</summary>
        public static void Draw(RectTransform root, CardData card, float w, float h, bool selected = false, bool showBack = false)
        {
            for (int i = root.childCount - 1; i >= 0; i--) Object.Destroy(root.GetChild(i).gameObject);
            bool small = w < 60f;

            // Soft drop shadow (box-shadow 0 4px 10px rgba(0,0,0,.4))
            var shadow = Board.Rect(root, "Shadow", -4f, 0f, w + 8f, h + 8f).gameObject.AddComponent<RawImage>();
            shadow.texture = PoolTexture();
            shadow.color = new Color(0f, 0f, 0f, 0.35f);
            shadow.raycastTarget = false;

            if (selected) Board.Box(root, "Ring", -3f, -3f, w + 6f, h + 6f, UITheme.Gold, 11f);

            // The design team's illustration when it's in the project (Resources/Cards); the drawn card otherwise
            Sprite picture = card != null ? CardArt.Side(card, showBack) : null;
            if (picture != null)
            {
                ArtFace(root, picture, w, h);
                if (!showBack && card.HasMorningFront && card.frontUsed) UsedStamp(root, w, h);
                return;
            }
            if (showBack)
            {
                DrawBack(root, card, w, h);
                return;
            }

            RectTransform face = Board.Box(root, "Face", 0f, 0f, w, h, UITheme.Cream, 8f, selected ? UITheme.Gold : Ink, selected ? 3f : 2f);
            float inset = selected ? 3f : 2f;
            var inner = Board.Rect(face, "Inner", inset, inset, w - 2 * inset, h - 2 * inset);
            inner.gameObject.AddComponent<RectMask2D>();
            float iw = w - 2 * inset, ih = h - 2 * inset;

            if (card.HasMorningFront)
            {
                // MORNING header (26% high), the name, a circle icon near the bottom
                Board.Rect(inner, "Header", 0f, 0f, iw, h * 0.26f).gameObject.AddComponent<Image>().color = Ink;
                Board.Text(inner, "Morning", "MORNING", 0f, 0f, iw, h * 0.26f, w * 0.13f, UITheme.Gold, BoardFont.Title, letterSpacing: 0.5f,
                    align: TextAlignmentOptions.Center);
                var name = Board.Text(inner, "Name", card.FrontName, 6f, h * 0.34f - inset, iw - 12f, h * 0.3f, w * 0.13f, Ink, bold: true,
                    align: TextAlignmentOptions.Top);
                name.textWrappingMode = TextWrappingModes.Normal;
                float icon = w * 0.4f;
                Board.Ellipse(inner, "Icon", (iw - icon) / 2f, ih - 10f - icon, icon, icon, Ink);
                Board.Ellipse(inner, "IconHole", (iw - icon) / 2f + 3f, ih - 10f - icon + 3f, icon - 6f, icon - 6f, UITheme.Cream);
            }
            else
            {
                SupplyKind kind = card.frontSupply;
                Color kc = TableHud.KindColor(kind);
                Board.Rect(inner, "Band", 0f, 0f, iw, h * 0.22f).gameObject.AddComponent<Image>().color = kc;
                Board.Text(inner, "Symbol", TableHud.KindSymbol(kind), 5f - inset, 3f - inset, 30f, 20f, small ? 11f : w * 0.16f, Ink, bold: true);
                float art = w * 0.56f;
                Board.Dashed(inner, "Art", (iw - art) / 2f, h * 0.3f - inset, art, art, kc, small ? 1.5f : 3f);
                Board.Text(inner, "ArtLabel", "ART", (iw - art) / 2f, h * 0.3f - inset, art, art, small ? 6f : 8f * w / 46f * 0.6f, ArtInk,
                    align: TextAlignmentOptions.Center);
                string kindName = TableHud.KindNames[kind].ToUpperInvariant();
                if (small && kindName.Length > 4) kindName = kindName.Substring(0, 4);
                var label = Board.Text(inner, "Kind", kindName, 0f, ih - 8f - w * 0.15f, iw, w * 0.15f, small ? 10f : w * 0.15f, Ink, BoardFont.Title,
                    letterSpacing: 0.5f, align: TextAlignmentOptions.Bottom);
                label.enableAutoSizing = true;
                label.fontSizeMin = 6f;
                label.fontSizeMax = (small ? 10f : w * 0.15f) * Board.S;
            }

            if (card.HasMorningFront && card.frontUsed) UsedStamp(face, w, h);
        }

        /// <summary>Draws a card picture (e.g. a Day card) into root, clearing what was there.</summary>
        public static void DrawPicture(RectTransform root, Sprite art, float w, float h)
        {
            for (int i = root.childCount - 1; i >= 0; i--) Object.Destroy(root.GetChild(i).gameObject);
            ArtFace(root, art, w, h);
        }

        /// <summary>A card illustration filling the card, with rounded corners.</summary>
        private static void ArtFace(RectTransform root, Sprite art, float w, float h)
        {
            RectTransform mask = Board.Box(root, "ArtMask", 0f, 0f, w, h, Color.white, Mathf.Min(8f, w * 0.08f));
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var image = Board.Rect(mask, "Art", 0f, 0f, w, h).gameObject.AddComponent<Image>();
            image.sprite = art;
            image.preserveAspect = false;
            image.raycastTarget = false;
        }

        private static void UsedStamp(RectTransform face, float w, float h)
        {
            {
                // Board 04: veil rgba(40,40,40,.55); stamp centred at 50% / 45%, rotate(-14deg), 3 px brick border,
                // cream, Anton (17 % of the width), padding 3 8, letter-spacing 1
                Board.Box(face, "Veil", 0f, 0f, w, h, new Color(40f / 255f, 40f / 255f, 40f / 255f, 0.55f), 8f);
                float size = w * 0.17f;
                float sw = Board.Measure(face, "USED", size, BoardFont.Title, letterSpacing: 1f) + 16f + 6f, sh = size + 6f + 6f;
                RectTransform stamp = Board.Box(face, "Used", (w - sw) / 2f, h * 0.45f - sh / 2f, sw, sh, UITheme.Cream, 0f, UITheme.Brick, 3f);
                stamp.pivot = new Vector2(0.5f, 0.5f);
                stamp.anchoredPosition += new Vector2(sw / 2f * Board.S, -sh / 2f * Board.S);
                stamp.localEulerAngles = new Vector3(0f, 0f, 14f);
                Board.Text(stamp, "Label", "USED", 0f, 0f, sw, sh, size, UITheme.Brick, BoardFont.Title, letterSpacing: 1f,
                    align: TextAlignmentOptions.Center);
            }
        }

        /// <summary>The Sundown back (board 03 draw pile): navy, rust frame inset 6, stripes, a half sun in the middle.</summary>
        public static void DrawBack(RectTransform root, CardData peeked, float w, float h)
        {
            Sprite art = peeked == null ? CardArt.FaceDown() : CardArt.Back(peeked);
            if (art != null)
            {
                ArtFace(root, art, w, h);
                return;
            }
            RectTransform face = Board.Box(root, "Back", 0f, 0f, w, h, UITheme.SkyMid, 8f, Ink, 2f);
            if (peeked == null)
            {
                Board.Box(face, "Frame", 6f, 6f, w - 12f, h - 12f, Board.Hex("#22243F"), 6f, Board.Hex("#6B331E"), 2f);
                float sun = w * 0.42f;
                var half = Board.Rect(face, "Half", (w - sun) / 2f, h / 2f - sun / 4f, sun, sun / 2f);
                half.gameObject.AddComponent<RectMask2D>();
                Board.Ellipse(half, "Sun", 0f, 0f, sun, sun, UITheme.Sun);
                return;
            }
            // A peeked back shows what it really is
            Color c = CardView.ColorFor(peeked, true);
            Board.Box(face, "Frame", 6f, 6f, w - 12f, h - 12f, c, 6f);
            Board.Text(face, "Name", peeked.BackName, 8f, 0f, w - 16f, h, w * 0.14f, CardView.TextColorOn(c), bold: true, align: TextAlignmentOptions.Center)
                .textWrappingMode = TextWrappingModes.Normal;
        }
    }
}
