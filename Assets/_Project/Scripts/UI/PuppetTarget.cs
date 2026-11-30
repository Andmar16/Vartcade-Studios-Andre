using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TDTS.UI
{
    /// <summary>
    /// Design feedback (Nov 26): the characters themselves are targets, not just their cards. Clicking a
    /// seated puppet opens that player's close-up, and a card dropped on it goes to that player (CardDrag
    /// looks for this). It glows white on hover and while a card you're dragging can land on it.
    /// </summary>
    public class PuppetTarget : MonoBehaviour, IPointerClickHandler
    {
        public PlayerZoneController Zone { get; private set; }

        public static void Attach(Puppet puppet, PlayerZoneController zone)
        {
            if (puppet == null) return;
            var target = puppet.gameObject.Ensure<PuppetTarget>();
            target.Zone = zone;
            Image hit = puppet.gameObject.Ensure<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            hit.raycastTarget = true;
            HoverGlow.Add(puppet.gameObject, spread: 0.15f);
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (CardDrag.Dragging || Zone == null) return;
            Zone.Open();
        }
    }
}
