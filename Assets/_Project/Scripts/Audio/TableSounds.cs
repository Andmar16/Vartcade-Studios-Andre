using TDTS.Data;
using TDTS.Managers;
using UnityEngine;

namespace TDTS.Audio
{
    /// <summary>
    /// The table's sounds, from game events (added to the Game scene by BoardController):
    /// the room bed (day / night), the dial ratchet and a low gong when Night falls, birds when Day comes,
    /// a paper slide when you draw, a card slap when you play, a flick when you peek, a soft chime on your turn.
    /// Wheel ticks, calendar tears and the lamp creak live with their animations (RondoDial, PhaseCalendar, TableRoom).
    /// </summary>
    public class TableSounds : MonoBehaviour
    {
        private IGameView view;
        private int handCount = -1;
        private int chimedTurn = -1;

        private void Start()
        {
            view = GameView.Current;
            if (view == null) return;
            view.OnStateChanged += HandleState;
            view.OnHandsChanged += HandleHands;
            view.OnLocalPeek += HandlePeek;
            view.OnTurnChanged += HandleTurn;
            Sfx.Ambience(view.CurrentState == GameState.NightPhase ? Sfx.Bed.RoomNight : Sfx.Bed.RoomDay);
            handCount = view.LocalPlayer?.hand.Count ?? -1;
        }

        private void OnDestroy()
        {
            if (view == null) return;
            view.OnStateChanged -= HandleState;
            view.OnHandsChanged -= HandleHands;
            view.OnLocalPeek -= HandlePeek;
            view.OnTurnChanged -= HandleTurn;
        }

        private void HandleState(GameState from, GameState to)
        {
            if (to == GameState.NightPhase && from != GameState.NightPhase)
            {
                Sfx.Play("dial_turn", 0.8f);
                Sfx.Play("night_gong", 0.45f, 0.01f);
                Sfx.Ambience(Sfx.Bed.RoomNight);
            }
            else if (to == GameState.DayPhase && from == GameState.NightPhase)
            {
                Sfx.Play("dial_turn", 0.8f);
                Sfx.Play("morning_birds", 0.6f);
                Sfx.Ambience(Sfx.Bed.RoomDay);
            }
        }

        private void HandleHands()
        {
            PlayerData me = view.LocalPlayer;
            if (me == null) return;
            int count = me.hand.Count;
            if (handCount >= 0 && count > handCount) Sfx.Play("card_draw", 0.8f);
            else if (handCount >= 0 && count < handCount) Sfx.Play("card_play", 0.8f);
            handCount = count;
        }

        private void HandlePeek(int index) => Sfx.Play("card_flip", 0.8f);

        private void HandleTurn()
        {
            if (!view.IsLocalTurn || view.TurnNumber == chimedTurn || view.CurrentState == GameState.Sundown) return;
            chimedTurn = view.TurnNumber;
            Sfx.Play("turn_chime", 0.5f, 0.01f);
        }
    }
}
