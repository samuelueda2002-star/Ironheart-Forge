using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace MasterSmith
{
    public enum SmithyInteractionType
    {
        Furnace,
        Anvil,
        QuenchTub,
        Chest
    }

    /// <summary>
    /// Liga um Collider2D trigger a uma interação da oficina.
    /// A lista é opcional: se estiver vazia, o sistema reconhece automaticamente
    /// FurnaceTrigger, AnvilTrigger, QuenchTubTrigger e ChestTrigger pelo nome.
    /// </summary>
    [Serializable]
    public sealed class SmithyInteractionZoneBinding
    {
        public Collider2D trigger;
        public SmithyInteractionType interactionType;

        [Tooltip("Ponto sobre o qual o aviso flutuante será posicionado. Usa o transform do trigger se ficar vazio.")]
        public Transform promptAnchor;

        [Tooltip("Trigger opcional do Animator, por exemplo Heat, Hammer, Quench ou OpenChest.")]
        public string animatorTrigger;

        [Tooltip("Tempo durante o qual o movimento fica bloqueado. Use 0 para terminar apenas por Animation Event.")]
        [Min(0f)] public float movementLockDuration = 1f;
    }

    /// <summary>
    /// Deteta zonas da oficina, apresenta o aviso de interação e dispara eventos de gameplay.
    /// Deve ficar no mesmo GameObject do jogador e de um Collider2D/Rigidbody2D.
    /// </summary>
    [RequireComponent(typeof(IsometricPlayerController))]
    [DisallowMultipleComponent]
    public sealed class SmithyInteractionSystem : MonoBehaviour
    {
        private const string DefaultPromptText = "Pressione [E] para Interagir";

        [Header("Entrada")]
        [Tooltip("Arraste aqui Player/Interact do Input Actions. Se ficar vazio, a tecla E continua a funcionar.")]
        [SerializeField] private InputActionReference interactAction;

        [Header("Referências do jogador")]
        [SerializeField] private IsometricPlayerController playerController;
        [SerializeField] private Animator playerAnimator;

        [Header("Zonas")]
        [SerializeField] private List<SmithyInteractionZoneBinding> zones = new List<SmithyInteractionZoneBinding>();
        [SerializeField, Min(0f)] private float defaultMovementLockDuration = 1f;

        [Header("Aviso flutuante")]
        [SerializeField] private Canvas promptCanvas;
        [SerializeField] private RectTransform promptRoot;
        [SerializeField] private TMP_Text promptLabel;
        [SerializeField] private Vector3 promptWorldOffset = new Vector3(0f, 1.25f, 0f);
        [SerializeField] private Camera worldCamera;

        [Header("Triggers de animação por defeito")]
        [SerializeField] private string furnaceAnimatorTrigger = "Heat";
        [SerializeField] private string anvilAnimatorTrigger = "Hammer";
        [SerializeField] private string quenchAnimatorTrigger = "Quench";
        [SerializeField] private string chestAnimatorTrigger = "OpenChest";

        [Header("Eventos de gameplay")]
        [SerializeField] private UnityEvent onHeatRequested = new UnityEvent();
        [SerializeField] private UnityEvent onHammeringMinigameRequested = new UnityEvent();
        [SerializeField] private UnityEvent onQuenchRequested = new UnityEvent();
        [SerializeField] private UnityEvent onChestInventoryRequested = new UnityEvent();

        private readonly List<Collider2D> nearbyTriggers = new List<Collider2D>();
        private ResolvedZone activeZone;
        private bool hasActiveZone;
        private bool isInteracting;
        private bool enabledInteractActionHere;
        private Coroutine unlockRoutine;

        public bool IsInteracting => isInteracting;

        public event Action<SmithyInteractionType> InteractionStarted;
        public event Action<SmithyInteractionType> InteractionFinished;

        private struct ResolvedZone
        {
            public Collider2D Trigger;
            public SmithyInteractionType Type;
            public Transform PromptAnchor;
            public string AnimatorTrigger;
            public float LockDuration;
        }

        private void Awake()
        {
            if (playerController == null)
            {
                playerController = GetComponent<IsometricPlayerController>();
            }

            if (playerAnimator == null)
            {
                playerAnimator = GetComponentInChildren<Animator>();
            }

            if (worldCamera == null)
            {
                worldCamera = Camera.main;
            }

            if (promptLabel != null)
            {
                promptLabel.text = DefaultPromptText;
            }

            SetPromptVisible(false);
        }

        private void OnEnable()
        {
            if (interactAction != null && interactAction.action != null && !interactAction.action.enabled)
            {
                interactAction.action.Enable();
                enabledInteractActionHere = true;
            }
        }

        private void OnDisable()
        {
            if (enabledInteractActionHere && interactAction != null && interactAction.action != null)
            {
                interactAction.action.Disable();
            }

            enabledInteractActionHere = false;
            nearbyTriggers.Clear();
            hasActiveZone = false;
            SetPromptVisible(false);
            ForceFinishInteraction();
        }

        private void Update()
        {
            RemoveInvalidTriggers();
            SelectNearestZone();

            if (!isInteracting && hasActiveZone && WasInteractPressedThisFrame())
            {
                BeginInteraction(activeZone);
            }
        }

        private void LateUpdate()
        {
            if (!isInteracting && hasActiveZone)
            {
                UpdatePromptPosition(activeZone.PromptAnchor.position + promptWorldOffset);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other != null && TryResolveZone(other, out _) && !nearbyTriggers.Contains(other))
            {
                nearbyTriggers.Add(other);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            nearbyTriggers.Remove(other);

            if (hasActiveZone && activeZone.Trigger == other)
            {
                hasActiveZone = false;
                SetPromptVisible(false);
            }
        }

        /// <summary>
        /// Ligue este método como Animation Event no último frame da animação.
        /// É especialmente útil quando Movement Lock Duration está a zero.
        /// </summary>
        public void EndInteraction()
        {
            if (!isInteracting)
            {
                return;
            }

            if (unlockRoutine != null)
            {
                StopCoroutine(unlockRoutine);
                unlockRoutine = null;
            }

            CompleteInteraction();
        }

        private void BeginInteraction(ResolvedZone zone)
        {
            isInteracting = true;
            activeZone = zone;
            SetPromptVisible(false);
            playerController.SetMovementLocked(true);

            if (HasAnimatorTrigger(zone.AnimatorTrigger))
            {
                playerAnimator.ResetTrigger(zone.AnimatorTrigger);
                playerAnimator.SetTrigger(zone.AnimatorTrigger);
            }

            InvokeGameplayEvent(zone.Type);
            InteractionStarted?.Invoke(zone.Type);

            if (zone.LockDuration > 0f)
            {
                unlockRoutine = StartCoroutine(UnlockAfterDelay(zone.LockDuration));
            }
        }

        private IEnumerator UnlockAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            unlockRoutine = null;
            CompleteInteraction();
        }

        private void CompleteInteraction()
        {
            SmithyInteractionType completedType = activeZone.Type;
            isInteracting = false;
            playerController.SetMovementLocked(false);
            InteractionFinished?.Invoke(completedType);
            SelectNearestZone();
        }

        private void ForceFinishInteraction()
        {
            if (unlockRoutine != null)
            {
                StopCoroutine(unlockRoutine);
                unlockRoutine = null;
            }

            if (isInteracting && playerController != null)
            {
                playerController.SetMovementLocked(false);
            }

            isInteracting = false;
        }

        private bool WasInteractPressedThisFrame()
        {
            if (interactAction != null && interactAction.action != null)
            {
                return interactAction.action.WasPressedThisFrame();
            }

            return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
        }

        private void SelectNearestZone()
        {
            if (isInteracting)
            {
                return;
            }

            float nearestDistance = float.PositiveInfinity;
            bool found = false;
            ResolvedZone nearest = default;

            for (int i = 0; i < nearbyTriggers.Count; i++)
            {
                Collider2D trigger = nearbyTriggers[i];
                if (!TryResolveZone(trigger, out ResolvedZone candidate))
                {
                    continue;
                }

                float distance = ((Vector2)candidate.PromptAnchor.position - (Vector2)transform.position).sqrMagnitude;
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = candidate;
                    found = true;
                }
            }

            activeZone = nearest;
            hasActiveZone = found;
            SetPromptVisible(found);
        }

        private bool TryResolveZone(Collider2D trigger, out ResolvedZone resolved)
        {
            if (trigger == null)
            {
                resolved = default;
                return false;
            }

            for (int i = 0; i < zones.Count; i++)
            {
                SmithyInteractionZoneBinding binding = zones[i];
                if (binding == null || binding.trigger != trigger)
                {
                    continue;
                }

                resolved = new ResolvedZone
                {
                    Trigger = trigger,
                    Type = binding.interactionType,
                    PromptAnchor = binding.promptAnchor != null ? binding.promptAnchor : trigger.transform,
                    AnimatorTrigger = string.IsNullOrWhiteSpace(binding.animatorTrigger)
                        ? GetDefaultAnimatorTrigger(binding.interactionType)
                        : binding.animatorTrigger,
                    LockDuration = binding.movementLockDuration
                };
                return true;
            }

            if (!TryResolveTypeFromName(trigger.gameObject.name, out SmithyInteractionType type))
            {
                resolved = default;
                return false;
            }

            resolved = new ResolvedZone
            {
                Trigger = trigger,
                Type = type,
                PromptAnchor = trigger.transform,
                AnimatorTrigger = GetDefaultAnimatorTrigger(type),
                LockDuration = defaultMovementLockDuration
            };
            return true;
        }

        private static bool TryResolveTypeFromName(string objectName, out SmithyInteractionType type)
        {
            if (string.Equals(objectName, "FurnaceTrigger", StringComparison.OrdinalIgnoreCase))
            {
                type = SmithyInteractionType.Furnace;
                return true;
            }
            if (string.Equals(objectName, "AnvilTrigger", StringComparison.OrdinalIgnoreCase))
            {
                type = SmithyInteractionType.Anvil;
                return true;
            }
            if (string.Equals(objectName, "QuenchTubTrigger", StringComparison.OrdinalIgnoreCase))
            {
                type = SmithyInteractionType.QuenchTub;
                return true;
            }
            if (string.Equals(objectName, "ChestTrigger", StringComparison.OrdinalIgnoreCase))
            {
                type = SmithyInteractionType.Chest;
                return true;
            }

            type = default;
            return false;
        }

        private string GetDefaultAnimatorTrigger(SmithyInteractionType type)
        {
            switch (type)
            {
                case SmithyInteractionType.Furnace:
                    return furnaceAnimatorTrigger;
                case SmithyInteractionType.Anvil:
                    return anvilAnimatorTrigger;
                case SmithyInteractionType.QuenchTub:
                    return quenchAnimatorTrigger;
                default:
                    return chestAnimatorTrigger;
            }
        }

        private void InvokeGameplayEvent(SmithyInteractionType type)
        {
            switch (type)
            {
                case SmithyInteractionType.Furnace:
                    onHeatRequested.Invoke();
                    break;
                case SmithyInteractionType.Anvil:
                    onHammeringMinigameRequested.Invoke();
                    break;
                case SmithyInteractionType.QuenchTub:
                    onQuenchRequested.Invoke();
                    break;
                case SmithyInteractionType.Chest:
                    onChestInventoryRequested.Invoke();
                    break;
            }
        }

        private bool HasAnimatorTrigger(string parameterName)
        {
            if (playerAnimator == null || string.IsNullOrWhiteSpace(parameterName))
            {
                return false;
            }

            int parameterHash = Animator.StringToHash(parameterName);
            AnimatorControllerParameter[] parameters = playerAnimator.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].nameHash == parameterHash &&
                    parameters[i].type == AnimatorControllerParameterType.Trigger)
                {
                    return true;
                }
            }

            return false;
        }

        private void UpdatePromptPosition(Vector3 worldPosition)
        {
            if (promptRoot == null)
            {
                return;
            }

            if (promptCanvas == null || promptCanvas.renderMode == RenderMode.WorldSpace)
            {
                promptRoot.position = worldPosition;
                return;
            }

            Camera sceneCamera = worldCamera != null ? worldCamera : Camera.main;
            Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(sceneCamera, worldPosition);
            RectTransform canvasRect = promptCanvas.transform as RectTransform;
            Camera uiCamera = promptCanvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null
                : promptCanvas.worldCamera;

            if (canvasRect != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    canvasRect,
                    screenPoint,
                    uiCamera,
                    out Vector2 localPoint))
            {
                promptRoot.anchoredPosition = localPoint;
            }
        }

        private void SetPromptVisible(bool visible)
        {
            if (promptRoot != null && promptRoot.gameObject.activeSelf != visible)
            {
                promptRoot.gameObject.SetActive(visible);
            }
        }

        private void RemoveInvalidTriggers()
        {
            for (int i = nearbyTriggers.Count - 1; i >= 0; i--)
            {
                if (nearbyTriggers[i] == null || !nearbyTriggers[i].enabled || !nearbyTriggers[i].gameObject.activeInHierarchy)
                {
                    nearbyTriggers.RemoveAt(i);
                }
            }
        }
    }
}
