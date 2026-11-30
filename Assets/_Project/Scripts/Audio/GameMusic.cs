using TDTS.Managers;
using UnityEngine;

namespace TDTS.Audio
{
    /// <summary>
    /// Picks the music at the table from the game's state, twice a second:
    /// Day = "Scavenge", Night = "Vigil", Sundown (results) = "Sundown". The last three Days, and Days whose
    /// Rondo result is a disaster, play "Last Days" instead of "Scavenge". Added to the Game scene by BoardController.
    /// </summary>
    public class GameMusic : MonoBehaviour
    {
        private float nextCheck;

        private void Update()
        {
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 0.5f;

            IGameView view = GameView.Current;
            if (view == null) return;
            Music.Play(Pick(view));
        }

        public static MusicTrack Pick(IGameView view)
        {
            switch (view.CurrentState)
            {
                case GameState.NightPhase: return MusicTrack.Night;
                case GameState.Sundown: return MusicTrack.Sundown;
                default:
                    bool lastDays = view.SundownDay - view.CurrentDay < 3;
                    return lastDays || IsDisaster(view.TodaysRondo) ? MusicTrack.Pressure : MusicTrack.Day;
            }
        }

        private static bool IsDisaster(RondoResult? rondo)
        {
            if (!rondo.HasValue) return false;
            switch (rondo.Value)
            {
                case RondoResult.PeacefulDay:
                case RondoResult.TradingOnly:
                    return false;
                default:
                    return true; // Purge, Hunger, Tornado, Doomsday Clock, Blackout, Outbreak
            }
        }
    }
}
