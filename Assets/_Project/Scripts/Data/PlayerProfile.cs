using System;
using System.Collections.Generic;
using UnityEngine;

namespace TDTS.Data
{
    /// <summary>
    /// Your record on this device: games, wins, streaks and recent results. Saved in PlayerPrefs as
    /// JSON, so it survives restarts but stays on this computer. Each device records only its own
    /// player, at Sundown, so it works the same offline and online.
    /// </summary>
    [Serializable]
    public class PlayerProfile
    {
        public const int HistoryLength = 10;
        private const string BaseKey = "profile.v1";
        // Each signed-in name keeps its own record on this device; a guest uses the plain key
        private static string Key => string.IsNullOrEmpty(Account) ? BaseKey : BaseKey + "." + Account.ToLowerInvariant();

        /// <summary>Which character from the cast (1-6) you play as: the mirror and your portrait show it.</summary>
        public int character = 1;

        public int gamesPlayed;
        public int wins;            // made it into the bunker
        public int keyWins;         // got in by holding the Bunker Key
        public int onlineGames;
        public int currentStreak;   // wins in a row, right now
        public int longestStreak;
        public int bestSupply;      // most real Supply you went into Sundown with
        public string firstPlayed = "";
        public string lastPlayed = "";
        public List<bool> recent = new List<bool>(); // newest last; true = made it inside

        public int Losses => gamesPlayed - wins;
        public float WinRate => gamesPlayed == 0 ? 0f : (float)wins / gamesPlayed;

        private static PlayerProfile cached;

        /// <summary>This device's profile, loaded once and kept in memory.</summary>
        public static PlayerProfile Current
        {
            get
            {
                if (cached != null) return cached;
                string json = PlayerPrefs.GetString(Key, "");
                try
                {
                    cached = string.IsNullOrEmpty(json) ? new PlayerProfile() : JsonUtility.FromJson<PlayerProfile>(json);
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[Profile] Couldn't read the saved profile, starting fresh: {e.Message}");
                    cached = new PlayerProfile();
                }
                cached.recent ??= new List<bool>();
                return cached;
            }
        }

        /// <summary>The result of one finished game. Returns true if it set a new longest streak.</summary>
        public bool Record(bool madeItInside, bool heldKey, int realSupply, bool online)
        {
            gamesPlayed++;
            if (online) onlineGames++;
            if (realSupply > bestSupply) bestSupply = realSupply;

            bool newBest = false;
            if (madeItInside)
            {
                wins++;
                if (heldKey) keyWins++;
                currentStreak++;
                if (currentStreak > longestStreak)
                {
                    longestStreak = currentStreak;
                    newBest = true;
                }
            }
            else
            {
                currentStreak = 0;
            }

            recent.Add(madeItInside);
            if (recent.Count > HistoryLength) recent.RemoveRange(0, recent.Count - HistoryLength);

            string today = DateTime.Now.ToString("d MMM yyyy");
            if (string.IsNullOrEmpty(firstPlayed)) firstPlayed = today;
            lastPlayed = today;

            Save();
            return newBest;
        }

        // ---------- Sign in / sign out (local accounts on this device; no online login yet) ----------

        private const string AccountKey = "account.current", AccountsKey = "account.list";

        /// <summary>The signed-in name, or empty for a guest.</summary>
        public static string Account => PlayerPrefs.GetString(AccountKey, "");

        public static bool SignedIn => !string.IsNullOrEmpty(Account);

        /// <summary>Names that have signed in on this device, most recent first.</summary>
        public static List<string> Accounts()
        {
            var list = new List<string>();
            foreach (string n in PlayerPrefs.GetString(AccountsKey, "").Split('|'))
                if (!string.IsNullOrWhiteSpace(n) && !list.Contains(n)) list.Add(n);
            return list;
        }

        private static void SaveAccounts(List<string> list)
        {
            PlayerPrefs.SetString(AccountsKey, string.Join("|", list));
        }

        /// <summary>Signs in as name (made if new); your record and look switch to theirs.</summary>
        public static void SignIn(string name)
        {
            name = (name ?? "").Replace("|", "").Trim();
            if (name.Length == 0) return;
            var list = Accounts();
            list.RemoveAll(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
            list.Insert(0, name);
            SaveAccounts(list);
            PlayerPrefs.SetString(AccountKey, name);
            PlayerPrefs.Save();
            cached = null;
        }

        /// <summary>Back to a guest; the signed-in record stays saved for next time.</summary>
        public static void SignOut()
        {
            PlayerPrefs.SetString(AccountKey, "");
            PlayerPrefs.Save();
            cached = null;
        }

        /// <summary>Renames the signed-in account (its record moves with it). Returns false if the name is taken or empty.</summary>
        public static bool Rename(string newName)
        {
            newName = (newName ?? "").Replace("|", "").Trim();
            if (newName.Length == 0 || !SignedIn) return false;
            var list = Accounts();
            if (list.Exists(n => string.Equals(n, newName, StringComparison.OrdinalIgnoreCase) && !string.Equals(n, Account, StringComparison.OrdinalIgnoreCase)))
                return false;
            string json = JsonUtility.ToJson(Current);
            PlayerPrefs.DeleteKey(Key);
            list.RemoveAll(n => string.Equals(n, Account, StringComparison.OrdinalIgnoreCase));
            list.Insert(0, newName);
            SaveAccounts(list);
            PlayerPrefs.SetString(AccountKey, newName);
            PlayerPrefs.SetString(Key, json);
            PlayerPrefs.Save();
            cached = null;
            return true;
        }

        /// <summary>Saves a change to the look (character).</summary>
        public void SaveLook() => Save();

        /// <summary>Wipes the record on this device.</summary>
        public static void Reset()
        {
            cached = new PlayerProfile();
            cached.Save();
        }

        private void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }
    }
}
