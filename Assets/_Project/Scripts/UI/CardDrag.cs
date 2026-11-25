using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TDTS.Data;
using TDTS.Managers;
using static TDTS.UI.SundownArt;

namespace TDTS.UI
{
    /// <summary>
    /// Design feedback (Nov 25): play by dragging cards instead of pressing buttons.
    /// Day: drag a Supply onto an opponent to trade (pick their card next); drag a Morning card onto an
    /// opponent to play it on them (Swap Deck needs one), or anywhere on the table for the others.
    /// Night: drag a card onto an opponent to Swap; drag a peeked Night card onto an opponent to play it
    /// (Flashlight can also go on the table to light your own hand). Opponents you can drop on glow.
    /// </summary>
    public class CardDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public static bool Dragging { get; private set; }
        public static CardData DraggedCard { get; private set; }

        private int index;
        private RectTransform ghost;
        private Canvas canvas;

        public static void Attach(GameObject slot, int handIndex)
        {
            var drag = slot.GetComponent<CardDrag>() ?? slot.AddComponent<CardDrag>();
            drag.index = handIndex;
        }

        private static IGameView View => GameView.Current;

        private CardData Card()
        {
            var hand = View?.LocalPlayer?.hand;
            return hand != null && index < hand.Count ? hand[index] : null;
        }

        public void OnBeginDrag(PointerEventData e)
        {
            CardData card = Card();
            if (card == null || View == null || !View.IsLocalTurn || View.HasPendingTrade || View.ActionsLeft <= 0) { e.pointerDrag = null; return; }
            canvas = GetComponentInParent<Canvas>().rootCanvas;
            Dragging = true;
            DraggedCard = card;

            ghost = Board.Rect(canvas.transform, "DragGhost", 0f, 0f, 104f, 146f);
            ghost.anchorMin = ghost.anchorMax = new Vector2(0.5f, 0.5f);
            ghost.pivot = new Vector2(0.5f, 0.5f);
            ghost.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            CardFace.Draw(ghost, card, 104f, 146f, true);
            ghost.localEulerAngles = new Vector3(0f, 0f, -6f);
            transform.GetComponent<CanvasGroup>();
            SetSlotFaded(true);
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (ghost == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform, e.position, null, out Vector2 local);
            ghost.anchoredPosition = local;
            foreach (PlayerZoneController zone in FindObjectsByType<PlayerZoneController>(FindObjectsSortMode.None))
                zone.Glow(CanDropOn(zone.Player));
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (ghost != null) Destroy(ghost.gameObject);
            ghost = null;
            Dragging = false;
            SetSlotFaded(false);
            foreach (PlayerZoneController zone in FindObjectsByType<PlayerZoneController>(FindObjectsSortMode.None)) zone.Glow(false);

            CardData card = Card();
            if (card == null) return;
            PlayerData target = ZoneUnder(e);
            bool onTable = target == null && e.position.y > Screen.height * 0.28f; // dropped on the table, not back on the hand
            Drop(card, target, onTable);
            DraggedCard = null;
        }

        private void SetSlotFaded(bool faded)
        {
            var group = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
            group.alpha = faded ? 0.35f : 1f;
        }

        private static PlayerData ZoneUnder(PointerEventData e)
        {
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(e, hits);
            foreach (RaycastResult hit in hits)
            {
                var zone = hit.gameObject.GetComponentInParent<PlayerZoneController>();
                if (zone != null && zone.Player != null) return zone.Player;
            }
            return null;
        }

        /// <summary>Can the card being dragged go on this opponent?</summary>
        public static bool CanDropOn(PlayerData target)
        {
            CardData card = DraggedCard;
            if (card == null || target == null || View == null) return false;
            if (View.CurrentState == GameState.DayPhase)
            {
                if (card.HasMorningFront && !card.frontUsed) return View.CurrentDayRule != DayRule.TradingOnly;
                return View.HandCount(target) > 0; // trade
            }
            if (View.CurrentState == GameState.NightPhase)
            {
                if (card.HasNightBack && card.peeked) return true;
                return !View.StoleOrSwappedThisTurn && View.HandCount(target) > 0; // swap
            }
            return false;
        }

        private void Drop(CardData card, PlayerData target, bool onTable)
        {
            IGameView v = View;
            if (v == null || (target == null && !onTable)) return;
            bool day = v.CurrentState == GameState.DayPhase, night = v.CurrentState == GameState.NightPhase;

            if (day && card.HasMorningFront && !card.frontUsed)
            {
                // Swap Deck needs a player; the others work dropped anywhere
                if (card.morningAction == MorningActionType.SwapDeck && target == null) return;
                TableInput.Pick(v, index, target);
                v.PlaySelectedForLocalPlayer();
                return;
            }
            if (day && target != null)
            {
                // Trade: pick which of their cards you want next
                TableInput.Current?.OpenTradePicker(index, target);
                return;
            }
            if (night && card.HasNightBack && card.peeked)
            {
                // Flashlight can light your own hand when dropped on the table; Skips need a player
                if (target == null && card.nightAction != NightActionType.Flashlight) return;
                TableInput.Pick(v, index, target); // no target: the Flashlight lights your own hand
                v.PlaySelectedForLocalPlayer();
                return;
            }
            if (night && target != null)
            {
                // Swap: the same view as stealing opens; pick the card of theirs you take
                if (TableInput.Current != null) TableInput.Current.OpenFocus(target, null, index);
                else { TableInput.Pick(v, index, target); v.SwapSelectedForLocalPlayer(); }
            }
        }
    }
}
