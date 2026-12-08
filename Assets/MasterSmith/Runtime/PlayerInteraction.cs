using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MasterSmith
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMovement))]
    public sealed class PlayerInteraction : MonoBehaviour
    {
        [SerializeField] private Transform holdPoint;
        [SerializeField, Min(0f)] private float reach = 0.85f;
        [SerializeField, Min(0.01f)] private float searchRadius = 0.55f;
        [SerializeField] private LayerMask interactionLayers = Physics2D.AllLayers;

        public ForgeableItem heldItem { get; private set; }

        private readonly List<Collider2D> hits = new List<Collider2D>(8);
        private PlayerMovement movement;
        private WorkstationBase selectedStation;
        private ForgeableItem pickupTarget;
        private PlayerInput playerInput;
        private QuenchTankStation activeTank;
        private InputAction heldAction;
        internal PlayerInput Input => playerInput;

        private Vector2 ReachPoint => (Vector2)transform.position + movement.facingDirection * reach;

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            playerInput = GetComponent<PlayerInput>();
        }

        private void Update()
        {
            RefreshTargets();
        }

        private void OnDisable()
        {
            EndTankHold(false);
            SelectStation(null);
            pickupTarget = null;
        }

        // O PlayerInput usa Send Messages quando o esquema de controle muda.
        private void OnControlsChanged(PlayerInput input)
        {
            if (selectedStation != null) selectedStation.RefreshFocus();
        }

        private void RefreshTargets()
        {
            var filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(interactionLayers);
            Physics2D.OverlapCircle(ReachPoint, searchRadius, filter, hits);

            Vector2 origin = transform.position;
            float stationDistance = float.PositiveInfinity;
            float itemDistance = float.PositiveInfinity;
            WorkstationBase nearestStation = null;
            ForgeableItem nearestItem = null;

            foreach (Collider2D hit in hits)
            {
                float distance = (hit.ClosestPoint(origin) - origin).sqrMagnitude;
                ForgeableItem item = hit.GetComponentInParent<ForgeableItem>();
                if (item != null)
                {
                    // Uma peça na mão ou num slot nunca é alvo de coleta do chão.
                    if (heldItem == null && distance < itemDistance && item.isActiveAndEnabled &&
                        item.GetComponentInParent<PlayerInteraction>() == null &&
                        item.GetComponentInParent<WorkstationBase>() == null)
                    {
                        nearestItem = item;
                        itemDistance = distance;
                    }
                    continue;
                }

                WorkstationBase station = hit.GetComponentInParent<WorkstationBase>();
                if (station != null && station.isActiveAndEnabled && distance < stationDistance)
                {
                    nearestStation = station;
                    stationDistance = distance;
                }
            }

            SelectStation(nearestStation);
            // Com as mãos livres, uma peça solta pode estar mais perto do que o slot ocupado.
            pickupTarget = nearestStation != null && nearestStation.CurrentItem != null &&
                           stationDistance <= itemDistance ? null : nearestItem;
        }

        private void SelectStation(WorkstationBase station)
        {
            if (station == selectedStation) return;
            EndTankHold(false);
            if (selectedStation != null) selectedStation.SetSelected(this, false);
            selectedStation = station;
            if (selectedStation != null) selectedStation.SetSelected(this, true);
        }

        public void OnGrab(InputValue value)
        {
            if (!isActiveAndEnabled || !value.isPressed) return;

            // Consulta novamente porque o outro jogador pode ter movido a peça neste frame.
            RefreshTargets();
            if (heldItem == null)
            {
                if (holdPoint == null) return;
                ForgeableItem item = pickupTarget;
                if (item == null && selectedStation != null) item = selectedStation.TakeItem();
                if (item == null) return;

                item.transform.SetParent(holdPoint, true);
                item.transform.localPosition = Vector3.zero;
                heldItem = item;
            }
            else if (selectedStation != null)
            {
                if (selectedStation.PlaceItem(heldItem)) heldItem = null;
            }
            else
            {
                Vector2 dropPoint = ReachPoint;
                heldItem.transform.SetParent(null, true);
                heldItem.transform.position = new Vector3(dropPoint.x, dropPoint.y, transform.position.z);
                heldItem = null;
            }
        }

        public void OnAction(InputValue value)
        {
            OnActionHold(value.isPressed);
        }

        public void OnActionHold(bool isPressed)
        {
            if (!isActiveAndEnabled) return;
            RefreshTargets();
            if (!isPressed)
            {
                EndTankHold(true);
                return;
            }

            if (selectedStation is QuenchTankStation tank)
            {
                if (!tank.BeginHold(this)) return;
                activeTank = tank;
                // Send Messages envia o aperto de Button. A soltura vem do canceled
                // da ação privada deste jogador, inclusive no teclado compartilhado.
                heldAction = playerInput.currentActionMap?.FindAction("Action");
                if (heldAction != null) heldAction.canceled += OnActionCanceled;
            }
            else if (selectedStation != null) selectedStation.Interact(this);
        }

        private void OnActionCanceled(InputAction.CallbackContext context)
        {
            // Desativar o mapa com o botão ainda apertado cancela a imersão.
            if (!playerInput.isActiveAndEnabled || !playerInput.inputIsActive ||
                context.control.IsPressed()) EndTankHold(false);
            else OnActionHold(false);
        }

        private void EndTankHold(bool finish)
        {
            if (heldAction != null) heldAction.canceled -= OnActionCanceled;
            heldAction = null;
            if (activeTank != null) activeTank.EndHold(this, finish);
            activeTank = null;
        }
    }
}
