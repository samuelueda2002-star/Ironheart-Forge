using System.Collections.Generic;
using UnityEngine;

namespace MasterSmith
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(StationFocusFeedback))]
    public class WorkstationBase : MonoBehaviour
    {
        [SerializeField] private Transform itemSlotPoint;
        [SerializeField] private SpriteRenderer stationRenderer;
        [SerializeField] private Color highlightColor = new Color(1f, 0.85f, 0.45f);

        public ForgeableItem CurrentItem { get; private set; }

        private readonly HashSet<PlayerInteraction> observers = new HashSet<PlayerInteraction>();
        internal IReadOnlyCollection<PlayerInteraction> Observers => observers;
        internal SpriteRenderer StationRenderer => stationRenderer;
        internal Color HighlightColor => highlightColor;
        internal event System.Action FocusChanged;

        protected virtual void Awake()
        {
            if (stationRenderer == null) stationRenderer = GetComponent<SpriteRenderer>();

            // Reconhece também uma peça colocada no slot pelo Inspector.
            if (itemSlotPoint != null)
                CurrentItem = itemSlotPoint.GetComponentInChildren<ForgeableItem>();
        }

        public virtual bool CanPlaceItem(ForgeableItem item)
        {
            return item != null && itemSlotPoint != null && CurrentItem == null;
        }

        public virtual bool PlaceItem(ForgeableItem item)
        {
            if (!CanPlaceItem(item)) return false;

            item.transform.SetParent(itemSlotPoint, true);
            item.transform.localPosition = Vector3.zero;
            CurrentItem = item;
            return true;
        }

        public virtual ForgeableItem TakeItem()
        {
            ForgeableItem item = CurrentItem;
            if (item != null) item.transform.SetParent(null, true);
            CurrentItem = null;
            return item;
        }

        public virtual void Interact(PlayerInteraction player)
        {
            // Cada tipo de estação define o efeito do botão Action.
        }

        internal void SetSelected(PlayerInteraction player, bool selected)
        {
            if (selected ? observers.Add(player) : observers.Remove(player))
                RefreshFocus();
        }

        internal void RefreshFocus() => FocusChanged?.Invoke();
    }
}
