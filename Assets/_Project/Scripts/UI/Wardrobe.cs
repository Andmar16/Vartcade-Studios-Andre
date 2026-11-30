using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TDTS.UI
{
    /// <summary>
    /// The Dress Up shop (Tindahan): what's for sale, what you own, what you wear, and your CANS.
    ///
    /// CANS are the shop currency: after each game you bank 1 can per real Supply card you held at Sundown,
    /// plus 10 if you got a bunker seat. Everything is saved on this device (PlayerPrefs).
    ///
    /// Art lives in Resources/Dress (made by Docs/assets/environment/v3/src/dress2.py + export_dress.py):
    ///   Outfits/{outfit}_{c1..c6}_torso / _arm   replaces the puppet's torso and arm (same size)
    ///   Acc/{acc}_{c1..c6}                       head pieces: the head sprite padded 35 px left, right and top;
    ///                                            neck pieces: the torso sprite's size
    ///   Thumbs/{item}, Frames/frame_{id}, Mats/mat_{id}, can
    ///
    /// What you wear travels as one short string, "outfit;acc+acc;frame;mat", so it can go to your online table
    /// as a player property (SessionManager "wear").
    /// </summary>
    public static class Wardrobe
    {
        public enum Kind { Outfit, Accessory, Frame, Mat }
        public enum Tier { Free, Normal, Rare, Holiday }

        /// <summary>Accessories in the same slot replace each other (one hat, one pair of glasses, ...).</summary>
        public enum Slot { None, Eyes, Head, Face, Ears, Neck }

        public class Item
        {
            public readonly string id, name;
            public readonly Kind kind;
            public readonly Tier tier;
            public readonly int price;
            public readonly Slot slot;

            public Item(string id, string name, Kind kind, Tier tier, int price, Slot slot = Slot.None)
            {
                this.id = id; this.name = name; this.kind = kind; this.tier = tier; this.price = price; this.slot = slot;
            }

            public bool IsHeadPiece => kind == Kind.Accessory && slot != Slot.Neck;
        }

        public const int CansPerSupply = 1;
        public const int CansForSeat = 10;
        public const string DefaultOutfit = "default";
        public const string DefaultFrame = "vanity";
        public const string DefaultMat = "banig";

        // Prices are a first pass (Nov 30); a Normal jacket is about two or three games.
        public static readonly Item[] Items =
        {
            new Item("default", "Bunker Top", Kind.Outfit, Tier.Free, 0),
            new Item("silong_tee", "Silong Shelters Tee", Kind.Outfit, Tier.Free, 0),
            new Item("jacket_01", "Bunker Jacket 01", Kind.Outfit, Tier.Normal, 30),
            new Item("jacket_rust", "Bunker Jacket, Rust", Kind.Outfit, Tier.Normal, 30),
            new Item("field", "Field Jacket", Kind.Outfit, Tier.Rare, 45),
            new Item("raincoat", "Typhoon Raincoat", Kind.Outfit, Tier.Rare, 50),
            new Item("turtleneck", "Cream Turtleneck", Kind.Outfit, Tier.Normal, 15),
            new Item("polo", "Navy Polo", Kind.Outfit, Tier.Normal, 20),
            new Item("sampaguita", "Sampaguita Blouse", Kind.Outfit, Tier.Normal, 25),
            new Item("polka", "Polka Dot Top", Kind.Outfit, Tier.Normal, 20),
            new Item("hoodie", "Grey Hoodie", Kind.Outfit, Tier.Normal, 20),

            new Item("bandage_cheek", "Cheek Bandage", Kind.Accessory, Tier.Free, 0, Slot.Face),
            new Item("headband", "Headband", Kind.Accessory, Tier.Free, 0, Slot.Head),
            new Item("bandage_head", "Head Bandage", Kind.Accessory, Tier.Normal, 8, Slot.Head),
            new Item("glasses_round", "Round Glasses", Kind.Accessory, Tier.Normal, 12, Slot.Eyes),
            new Item("glasses_half", "Half-frame Glasses", Kind.Accessory, Tier.Normal, 12, Slot.Eyes),
            new Item("shades", "Shades", Kind.Accessory, Tier.Normal, 15, Slot.Eyes),
            new Item("shades_heart", "Heart Shades", Kind.Accessory, Tier.Rare, 30, Slot.Eyes),
            new Item("cap", "Silong Cap", Kind.Accessory, Tier.Normal, 15, Slot.Head),
            new Item("beanie", "Beanie", Kind.Accessory, Tier.Normal, 12, Slot.Head),
            new Item("cat_ears", "Cat-ear Headband", Kind.Accessory, Tier.Holiday, 40, Slot.Head),
            new Item("earring_drop", "Drop Earrings", Kind.Accessory, Tier.Normal, 10, Slot.Ears),
            new Item("necklace_cross", "Cross Necklace", Kind.Accessory, Tier.Normal, 10, Slot.Neck),
            new Item("choker", "Choker", Kind.Accessory, Tier.Normal, 10, Slot.Neck),
            new Item("scarf", "Bandana Scarf", Kind.Accessory, Tier.Rare, 25, Slot.Neck),

            new Item("vanity", "Vanity Mirror", Kind.Frame, Tier.Free, 0),
            new Item("tin", "Tin Frame", Kind.Frame, Tier.Normal, 15),
            new Item("bamboo", "Bamboo Frame", Kind.Frame, Tier.Normal, 20),
            new Item("capiz", "Capiz Shell Frame", Kind.Frame, Tier.Rare, 35),
            new Item("gold", "Gilded Frame", Kind.Frame, Tier.Rare, 45),
            new Item("parol", "Parol Frame", Kind.Frame, Tier.Holiday, 50),

            new Item("banig", "Banig Mat", Kind.Mat, Tier.Free, 0),
            new Item("newspaper", "Old Newspaper", Kind.Mat, Tier.Free, 0),
            new Item("oilcloth", "Oilcloth", Kind.Mat, Tier.Normal, 15),
            new Item("floral", "Floral Cloth", Kind.Mat, Tier.Normal, 20),
            new Item("map", "Evacuation Map", Kind.Mat, Tier.Rare, 35),
            new Item("fiesta", "Fiesta Cloth", Kind.Mat, Tier.Holiday, 40),
        };

        public static Item Find(string id) => Items.FirstOrDefault(i => i.id == id);
        public static IEnumerable<Item> OfKind(Kind kind) => Items.Where(i => i.kind == kind);

        /// <summary>Holiday items only sell in December (the parol and fiesta season) and around Halloween.</summary>
        public static bool OnSale(Item item)
        {
            if (item.tier != Tier.Holiday) return true;
            int month = DateTime.Now.Month;
            return month == 12 || month == 1 || month == 10 || month == 11;
        }

        // ---------- Saved state ----------

        private const string CansPref = "TDTS.Cans", OwnedPref = "TDTS.Owned", WearPref = "TDTS.Wear";

        public static event Action Changed;

        public static int Cans
        {
            get => Mathf.Max(0, PlayerPrefs.GetInt(CansPref, 0));
            private set { PlayerPrefs.SetInt(CansPref, Mathf.Max(0, value)); PlayerPrefs.Save(); Changed?.Invoke(); }
        }

        private static HashSet<string> owned;

        private static HashSet<string> Owned
        {
            get
            {
                if (owned != null) return owned;
                owned = new HashSet<string>(PlayerPrefs.GetString(OwnedPref, "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                return owned;
            }
        }

        public static bool Owns(Item item) => item != null && (item.price == 0 && item.tier == Tier.Free || Owned.Contains(item.id));

        /// <summary>Spends cans on an item. False if you can't afford it, already own it, or it's out of season.</summary>
        public static bool Buy(Item item)
        {
            if (item == null || Owns(item) || !OnSale(item) || Cans < item.price) return false;
            Owned.Add(item.id);
            PlayerPrefs.SetString(OwnedPref, string.Join(",", Owned));
            Cans -= item.price; // saves and raises Changed
            return true;
        }

        /// <summary>Cans earned for one game: 1 per real Supply held at Sundown, +10 for a seat.</summary>
        public static int CansFor(int realSupply, bool seated) => realSupply * CansPerSupply + (seated ? CansForSeat : 0);

        public static void Earn(int cans)
        {
            if (cans > 0) Cans += cans;
        }

        // ---------- What you wear ----------

        /// <summary>An outfit, up to one accessory per slot, a mirror frame and a table mat.</summary>
        public class Look
        {
            public string outfit = DefaultOutfit;
            public readonly List<string> accessories = new List<string>();
            public string frame = DefaultFrame;
            public string mat = DefaultMat;

            public Look Copy()
            {
                var copy = new Look { outfit = outfit, frame = frame, mat = mat };
                copy.accessories.AddRange(accessories);
                return copy;
            }

            public bool Wears(Item item) => item != null && (item.kind switch
            {
                Kind.Outfit => outfit == item.id,
                Kind.Accessory => accessories.Contains(item.id),
                Kind.Frame => frame == item.id,
                Kind.Mat => mat == item.id,
                _ => false
            });

            /// <summary>Puts an item on (an accessory toggles; it replaces anything in its slot).</summary>
            public void Toggle(Item item)
            {
                if (item == null) return;
                switch (item.kind)
                {
                    case Kind.Outfit: outfit = item.id; break;
                    case Kind.Frame: frame = item.id; break;
                    case Kind.Mat: mat = item.id; break;
                    case Kind.Accessory:
                        if (accessories.Remove(item.id)) break;
                        accessories.RemoveAll(a => Find(a)?.slot == item.slot);
                        accessories.Add(item.id);
                        break;
                }
            }

            public override string ToString() => $"{outfit};{string.Join("+", accessories)};{frame};{mat}";

            /// <summary>Reads "outfit;acc+acc;frame;mat"; unknown ids are dropped, so old or odd strings are safe.</summary>
            public static Look Parse(string text)
            {
                var look = new Look();
                if (string.IsNullOrEmpty(text)) return look;
                string[] parts = text.Split(';');
                if (parts.Length > 0 && Find(parts[0])?.kind == Kind.Outfit) look.outfit = parts[0];
                if (parts.Length > 1)
                    foreach (string a in parts[1].Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries))
                        if (Find(a)?.kind == Kind.Accessory && !look.accessories.Contains(a)) look.accessories.Add(a);
                if (parts.Length > 2 && Find(parts[2])?.kind == Kind.Frame) look.frame = parts[2];
                if (parts.Length > 3 && Find(parts[3])?.kind == Kind.Mat) look.mat = parts[3];
                return look;
            }
        }

        /// <summary>What you wear on this device. Saving checks you still own everything in it.</summary>
        public static Look Current
        {
            get => Look.Parse(PlayerPrefs.GetString(WearPref, ""));
            set
            {
                Look clean = value.Copy();
                if (!Owns(Find(clean.outfit))) clean.outfit = DefaultOutfit;
                clean.accessories.RemoveAll(a => !Owns(Find(a)));
                if (!Owns(Find(clean.frame))) clean.frame = DefaultFrame;
                if (!Owns(Find(clean.mat))) clean.mat = DefaultMat;
                PlayerPrefs.SetString(WearPref, clean.ToString());
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        // ---------- Art ----------

        public static Sprite Thumb(Item item) => item == null ? null : item.kind switch
        {
            Kind.Frame => ArtKit.Get("Dress/Frames/frame_" + item.id),
            Kind.Mat => ArtKit.Get("Dress/Mats/mat_" + item.id),
            _ => ArtKit.Get("Dress/Thumbs/" + item.id)
        };

        public static Sprite FrameSprite(string id) => id == DefaultFrame ? ArtKit.Get("UI3/mirror_frame") : ArtKit.Get("Dress/Frames/frame_" + id) ?? ArtKit.Get("UI3/mirror_frame");
        public static Sprite MatSprite(string id) => ArtKit.Get("Dress/Mats/mat_" + id);
        public static Sprite CanIcon => ArtKit.Get("Dress/can");

        /// <summary>Rich-text "30 [can]" for labels; the can is drawn as a small sprite next to the number elsewhere.</summary>
        public static string CansText(int n) => n == 0 ? "FREE" : $"{n} CANS";

        public static Color TierColor(Tier tier) => tier switch
        {
            Tier.Normal => new Color32(0x4E, 0x7A, 0x3A, 255),
            Tier.Rare => new Color32(0x2F, 0x5F, 0x8A, 255),
            Tier.Holiday => new Color32(0xB8, 0x32, 0x2A, 255),
            _ => new Color32(0x6F, 0x6A, 0x60, 255)
        };
    }
}
