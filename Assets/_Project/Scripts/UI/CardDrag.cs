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
        private Vector2 ghostTarget, ghostPos;
        private float ghostTilt, ghostLift;

        public static void Attach(GameObject slot, int handIndex)
        {
            var drag = slot.Ensure<CardDrag>();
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
            SetSlotFaded(true);
            OnDrag(e);
            ghostPos = ghostTarget;
            ghost.anchoredPosition = ghostPos;
            ghostLift = Motion.Off ? 1f : 0.85f; // picked up: it grows into your hand
        }

        public void OnDrag(PointerEventData e)
        {
            if (ghost == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform, e.position, null, out Vector2 local);
            ghostTarget = local;
            foreach (PlayerZoneController zone in FindObjectsByType<PlayerZoneController>(FindObjectsSortMode.None))
                zone.Glow(CanDropOn(zone.Player));
        }

        /// <summary>The dragged card trails the pointer a little and swings with how fast you move it.</summary>
        private void Update()
        {
            if (ghost == null) return;
            float dt = Time.unscaledDeltaTime;
            Vector2 before = ghostPos;
            ghostPos = Motion.Off ? ghostTarget : Vector2.Lerp(ghostPos, ghostTarget, 1f - Mathf.Exp(-22f * dt));
            ghost.anchoredPosition = ghostPos;
            float speed = dt > 0f ? (ghostPos.x - before.x) / dt : 0f;
            ghostTilt = Mathf.Lerp(ghostTilt, Mathf.Clamp(-speed * 0.012f, -24f, 24f), 1f - Mathf.Exp(-10f * dt));
            ghost.localEulerAngles = new Vector3(0f, 0f, -6f + (Motion.Off ? 0f : ghostTilt));
            ghostLift = Mathf.Lerp(ghostLift, 1.08f, 1f - Mathf.Exp(-14f * dt));
            ghost.localScale = Vector3.one * ghostLift;
        }

        public void OnEndDrag(PointerEventData e)
        {
            RectTransform dropped = ghost;
            ghost = null;
            Dragging = false;
            foreach (PlayerZoneController zone in FindObjectsByType<PlayerZoneController>(FindObjectsSortMode.None)) zone.Glow(false);

            CardData card = Card();
            PlayerData target = ZoneUnder(e);
            bool onTable = target == null && e.position.y > Screen.height * 0.28f; // dropped on the table, not back on the hand
            bool used = card != null && Drop(card, target, onTable);
            DraggedCard = null;

            if (!used && card != null && (target != null || onTable)) TableInput.Current?.Refused(null); // shake (and, after 5, say why)
            if (dropped == null) { SetSlotFaded(false); return; }
            if (used || Motion.Off)
            {
                // The hand animates the card to where it went
                Destroy(dropped.gameObject);
                SetSlotFaded(false);
                return;
            }
            // Nowhere to go: it floats back into your hand
            Vector3 from = dropped.position, to = ((RectTransform)transform).TransformPoint(((RectTransform)transform).rect.center);
            Vector3 startScale = dropped.localScale, startRot = dropped.localEulerAngles;
            Motion.Run(0.25f, t =>
            {
                float k = Motion.OutCubic(t);
                dropped.position = Vector3.Lerp(from, to, k);
                dropped.localScale = Vector3.Lerp(startScale, Vector3.one * 0.95f, k);
                dropped.localEulerAngles = new Vector3(0f, 0f, Mathf.LerpAngle(startRot.z, transform.localEulerAngles.z, k));
            }, dropped, 0f, () =>
            {
                if (dropped != null) Destroy(dropped.gameObject);
                if (this != null) SetSlotFaded(false);
            });
        }

        private void SetSlotFaded(bool faded)
        {
            var group = gameObject.Ensure<CanvasGroup>();
            group.alpha = faded ? 0.35f : 1f;
        }

        private static PlayerData ZoneUnder(PointerEventData e)
        {
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(e, hits);
            foreach (RaycastResult hit in hits)
            {
                var zone = hit.gameObject.GetComponentInParent<PlayerZoneController>();
                if (zone == null) zone = hit.gameObject.GetComponentInParent<PuppetTarget>()?.Zone; // dropped on the character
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

        /// <summary>Acts on the drop; false when the card had nowhere to go (it floats back).</summary>
        private bool Drop(CardData card, PlayerData target, bool onTable)
        {
            IGameView v = View;
            if (v == null || (target == null && !onTable)) return false;
            bool day = v.CurrentState == GameState.DayPhase, night = v.CurrentState == GameState.NightPhase;

            if (day && card.HasMorningFront && !card.frontUsed)
            {
                // Swap Deck needs a player; the others work dropped anywhere
                if (card.morningAction == MorningActionType.SwapDeck && target == null) return false;
                TableInput.Pick(v, index, target);
                v.PlaySelectedForLocalPlayer();
                return true;
            }
            if (day && target != null)
            {
                // Trade: pick which of their cards you want next
                TableInput.Current?.OpenTradePicker(index, target);
                return true;
            }
            if (night && card.HasNightBack && card.peeked)
            {
                // Flashlight can light your own hand when dropped on the table; Skips need a player
                if (target == null && card.nightAction != NightActionType.Flashlight) return false;
                TableInput.Pick(v, index, target); // no target: the Flashlight lights your own hand
                v.PlaySelectedForLocalPlayer();
                return true;
            }
            if (night && target != null)
            {
                // Swap: the same view as stealing opens; pick the card of theirs you take
                if (TableInput.Current != null) TableInput.Current.OpenFocus(target, null, index);
                else { TableInput.Pick(v, index, target); v.SwapSelectedForLocalPlayer(); }
                return true;
            }
            return false;
        }
    }
}
