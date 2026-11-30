using TDTS.Networking;
using UnityEngine;

namespace TDTS.UI
{
    /// <summary>
    /// Which of the six characters (C1-C6, Resources/Puppets) a player looks like. You pick yours in the
    /// lobby's mirror; it's saved on this device and shared with your table, so everyone sees the same puppet.
    /// Players who haven't picked (and bots) get the character their seat number gives them.
    /// What they wear from the shop (Wardrobe.Look) travels the same way: WearFor.
    /// </summary>
    public static class PlayerLook
    {
        public const int Count = 6;
        private const string Pref = "TDTS.Look";

        /// <summary>Your character on this device: 0-5, or -1 if you haven't picked one.</summary>
        public static int Saved
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(Pref, -1), -1, Count - 1);
            set { PlayerPrefs.SetInt(Pref, Mathf.Clamp(value, -1, Count - 1)); PlayerPrefs.Save(); }
        }

        /// <summary>
        /// The look for the player with this name in the current game: their pick if they're at your online
        /// table, your own pick when playing offline, otherwise -1 (use the seat's character).
        /// </summary>
        public static int For(string playerName)
        {
            SessionManager sessions = SessionManager.Instance;
            if (sessions != null && sessions.InSession)
            {
                foreach (SessionManager.SeatInfo seat in sessions.GetSeats())
                    if (seat.name == playerName) return seat.look;
                return -1;
            }
            string mine = SessionManager.SavedPlayerName;
            bool isMe = playerName == "You" || (!string.IsNullOrWhiteSpace(mine) && playerName == mine.Trim());
            return isMe ? Saved : -1;
        }

        /// <summary>
        /// What the player with this name wears: their shop look if they're at your online table, yours when
        /// playing offline, otherwise null (bots and strangers wear the default top).
        /// </summary>
        public static Wardrobe.Look WearFor(string playerName)
        {
            SessionManager sessions = SessionManager.Instance;
            if (sessions != null && sessions.InSession)
            {
                foreach (SessionManager.SeatInfo seat in sessions.GetSeats())
                    if (seat.name == playerName) return Wardrobe.Look.Parse(seat.wear);
                return null;
            }
            string mine = SessionManager.SavedPlayerName;
            bool isMe = playerName == "You" || (!string.IsNullOrWhiteSpace(mine) && playerName == mine.Trim());
            return isMe ? Wardrobe.Current : null;
        }
    }
}
