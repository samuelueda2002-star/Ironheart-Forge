using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace MasterSmith
{
    /// <summary>
    /// Define um objeto que deve partilhar a mesma regra de profundidade do jogador.
    /// Use o ponto de contacto com o chão como "anchor" para obter a ordenação correta.
    /// </summary>
    [Serializable]
    public sealed class IsometricDepthReference
    {
        [Tooltip("Transform usado como ponto de contacto do objeto com o chão.")]
        public Transform anchor;

        [Tooltip("Sprite único do objeto. Ignorado quando existe um Sorting Group.")]
        public SpriteRenderer spriteRenderer;

        [Tooltip("Use para objetos compostos por vários sprites.")]
        public SortingGroup sortingGroup;

        [Tooltip("Ajuste fino aplicado depois do cálculo pela posição Y.")]
        public int orderOffset;
    }

    /// <summary>
    /// Controlador 2D para movimento isométrico, animação direcional e ordenação por profundidade.
    /// Requer Rigidbody2D e Collider2D no mesmo GameObject.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
    [DisallowMultipleComponent]
    public sealed class IsometricPlayerController : MonoBehaviour
    {
        private enum FacingDirection
        {
            NorthWest,
            NorthEast,
            SouthWest,
            SouthEast
        }

        [Header("Movimento")]
        [SerializeField, Min(0f)] private float movementSpeed = 3.5f;

        [Tooltip("Escala vertical típica de uma grelha isométrica 2:1. Use 1 para uma rotação geométrica de 45 graus sem achatamento.")]
        [SerializeField, Range(0.1f, 1f)] private float isometricVerticalScale = 0.5f;

        [Tooltip("Arraste aqui Player/Move do Input Actions. Se ficar vazio, WASD e setas continuam a funcionar.")]
        [SerializeField] private InputActionReference moveAction;

        [Header("Animação")]
        [SerializeField] private Animator animator;
        [SerializeField] private bool playNamedWalkStatesDirectly = true;
        [SerializeField, Min(0f)] private float animationTransitionDuration = 0.06f;
        [SerializeField] private string walkNorthWestState = "Walk_NW";
        [SerializeField] private string walkNorthEastState = "Walk_NE";
        [SerializeField] private string walkSouthWestState = "Walk_SW";
        [SerializeField] private string walkSouthEastState = "Walk_SE";
        [SerializeField] private string idleNorthWestState = "Idle_NW";
        [SerializeField] private string idleNorthEastState = "Idle_NE";
        [SerializeField] private string idleSouthWestState = "Idle_SW";
        [SerializeField] private string idleSouthEastState = "Idle_SE";

        [Tooltip("Parâmetros opcionais. Só são escritos se existirem no Animator Controller.")]
        [SerializeField] private string isMovingParameter = "IsMoving";
        [SerializeField] private string directionXParameter = "DirectionX";
        [SerializeField] private string directionYParameter = "DirectionY";

        [Header("Profundidade isométrica")]
        [SerializeField] private SpriteRenderer playerSpriteRenderer;
        [SerializeField] private SortingGroup playerSortingGroup;
        [SerializeField] private int sortingBaseOrder;
        [SerializeField, Min(1f)] private float sortingUnitsPerWorldUnit = 100f;
        [SerializeField] private int playerOrderOffset;

        [Tooltip("Adicione aqui a bigorna, bancada, forno e baú para todos usarem a mesma regra de profundidade.")]
        [SerializeField] private IsometricDepthReference[] depthReferences = Array.Empty<IsometricDepthReference>();

        private Rigidbody2D body;
        private Vector2 movementInput;
        private Vector2 isometricMovement;
        private FacingDirection facing = FacingDirection.SouthEast;
        private FacingDirection lastAnimatedFacing = FacingDirection.SouthEast;
        private bool movementLocked;
        private bool enabledMoveActionHere;
        private int isMovingHash;
        private int directionXHash;
        private int directionYHash;
        private int walkNorthWestHash;
        private int walkNorthEastHash;
        private int walkSouthWestHash;
        private int walkSouthEastHash;
        private int idleNorthWestHash;
        private int idleNorthEastHash;
        private int idleSouthWestHash;
        private int idleSouthEastHash;

        public bool IsMovementLocked => movementLocked;
        public Vector2 MovementDirection => isometricMovement;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (playerSpriteRenderer == null)
            {
                playerSpriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            CacheAnimatorHashes();
        }

        private void OnEnable()
        {
            if (moveAction != null && moveAction.action != null && !moveAction.action.enabled)
            {
                moveAction.action.Enable();
                enabledMoveActionHere = true;
            }
        }

        private void OnDisable()
        {
            if (enabledMoveActionHere && moveAction != null && moveAction.action != null)
            {
                moveAction.action.Disable();
            }

            enabledMoveActionHere = false;
            movementInput = Vector2.zero;
            isometricMovement = Vector2.zero;
        }

        private void Update()
        {
            if (movementLocked)
            {
                movementInput = Vector2.zero;
                isometricMovement = Vector2.zero;
                return;
            }

            movementInput = ReadMovementInput();
            isometricMovement = ConvertToIsometric(movementInput);

            bool isMoving = isometricMovement.sqrMagnitude > 0.0001f;
            if (isMoving)
            {
                facing = ResolveFacingDirection(movementInput);
            }

            UpdateAnimator(isMoving);
        }

        private void FixedUpdate()
        {
            if (movementLocked || isometricMovement.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            Vector2 targetPosition = body.position + isometricMovement * movementSpeed * Time.fixedDeltaTime;
            body.MovePosition(targetPosition);
        }

        private void LateUpdate()
        {
            UpdateDepthSorting();
        }

        /// <summary>
        /// Chamado pelo sistema de interação para impedir ou libertar o movimento.
        /// </summary>
        public void SetMovementLocked(bool locked)
        {
            movementLocked = locked;

            if (locked)
            {
                movementInput = Vector2.zero;
                isometricMovement = Vector2.zero;
                body.linearVelocity = Vector2.zero;
                UpdateAnimator(false);
            }
        }

        private Vector2 ReadMovementInput()
        {
            if (moveAction != null && moveAction.action != null)
            {
                return Vector2.ClampMagnitude(moveAction.action.ReadValue<Vector2>(), 1f);
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return Vector2.zero;
            }

            float horizontal = 0f;
            float vertical = 0f;

            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
            {
                horizontal -= 1f;
            }
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
            {
                horizontal += 1f;
            }
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
            {
                vertical -= 1f;
            }
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
            {
                vertical += 1f;
            }

            return Vector2.ClampMagnitude(new Vector2(horizontal, vertical), 1f);
        }

        private Vector2 ConvertToIsometric(Vector2 input)
        {
            if (input.sqrMagnitude <= 0.0001f)
            {
                return Vector2.zero;
            }

            // Base isométrica: direita sobe para NE; cima sobe para NW.
            Vector2 converted = new Vector2(
                input.x - input.y,
                (input.x + input.y) * isometricVerticalScale);

            return converted.normalized;
        }

        private static FacingDirection ResolveFacingDirection(Vector2 input)
        {
            // Em diagonais exatas, o eixo vertical tem prioridade para manter a direção estável.
            if (Mathf.Abs(input.y) >= Mathf.Abs(input.x))
            {
                return input.y >= 0f ? FacingDirection.NorthWest : FacingDirection.SouthEast;
            }

            return input.x >= 0f ? FacingDirection.NorthEast : FacingDirection.SouthWest;
        }

        private void UpdateAnimator(bool isMoving)
        {
            if (animator == null)
            {
                return;
            }

            SetAnimatorBoolIfPresent(isMovingHash, isMoving);
            SetAnimatorFloatIfPresent(directionXHash, isometricMovement.x);
            SetAnimatorFloatIfPresent(directionYHash, isometricMovement.y);

            if (!playNamedWalkStatesDirectly)
            {
                return;
            }

            int stateHash = isMoving ? GetWalkStateHash(facing) : GetIdleStateHash(facing);
            if (stateHash != 0 && animator.HasState(0, stateHash) && !IsCurrentState(stateHash))
            {
                animator.CrossFadeInFixedTime(stateHash, animationTransitionDuration, 0);
                lastAnimatedFacing = facing;
            }
        }

        private bool IsCurrentState(int stateHash)
        {
            if (animator == null)
            {
                return false;
            }

            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            return state.fullPathHash == stateHash || state.shortNameHash == stateHash;
        }

        private int GetWalkStateHash(FacingDirection direction)
        {
            switch (direction)
            {
                case FacingDirection.NorthWest:
                    return walkNorthWestHash;
                case FacingDirection.NorthEast:
                    return walkNorthEastHash;
                case FacingDirection.SouthWest:
                    return walkSouthWestHash;
                default:
                    return walkSouthEastHash;
            }
        }

        private int GetIdleStateHash(FacingDirection direction)
        {
            switch (direction)
            {
                case FacingDirection.NorthWest:
                    return idleNorthWestHash;
                case FacingDirection.NorthEast:
                    return idleNorthEastHash;
                case FacingDirection.SouthWest:
                    return idleSouthWestHash;
                default:
                    return idleSouthEastHash;
            }
        }

        private void UpdateDepthSorting()
        {
            int playerOrder = CalculateSortingOrder(transform.position.y, playerOrderOffset);
            ApplySortingOrder(playerSortingGroup, playerSpriteRenderer, playerOrder);

            if (depthReferences == null)
            {
                return;
            }

            for (int i = 0; i < depthReferences.Length; i++)
            {
                IsometricDepthReference reference = depthReferences[i];
                if (reference == null || reference.anchor == null)
                {
                    continue;
                }

                int order = CalculateSortingOrder(reference.anchor.position.y, reference.orderOffset);
                ApplySortingOrder(reference.sortingGroup, reference.spriteRenderer, order);
            }
        }

        private int CalculateSortingOrder(float worldY, int offset)
        {
            // Quanto mais baixo no ecrã (Y menor), maior a prioridade de desenho.
            int order = sortingBaseOrder - Mathf.RoundToInt(worldY * sortingUnitsPerWorldUnit) + offset;
            return Mathf.Clamp(order, short.MinValue, short.MaxValue);
        }

        private static void ApplySortingOrder(SortingGroup group, SpriteRenderer sprite, int order)
        {
            if (group != null)
            {
                group.sortingOrder = order;
            }
            else if (sprite != null)
            {
                sprite.sortingOrder = order;
            }
        }

        private void CacheAnimatorHashes()
        {
            isMovingHash = Animator.StringToHash(isMovingParameter);
            directionXHash = Animator.StringToHash(directionXParameter);
            directionYHash = Animator.StringToHash(directionYParameter);

            string layerName = animator != null && animator.layerCount > 0 ? animator.GetLayerName(0) : "Base Layer";
            walkNorthWestHash = Animator.StringToHash(layerName + "." + walkNorthWestState);
            walkNorthEastHash = Animator.StringToHash(layerName + "." + walkNorthEastState);
            walkSouthWestHash = Animator.StringToHash(layerName + "." + walkSouthWestState);
            walkSouthEastHash = Animator.StringToHash(layerName + "." + walkSouthEastState);
            idleNorthWestHash = Animator.StringToHash(layerName + "." + idleNorthWestState);
            idleNorthEastHash = Animator.StringToHash(layerName + "." + idleNorthEastState);
            idleSouthWestHash = Animator.StringToHash(layerName + "." + idleSouthWestState);
            idleSouthEastHash = Animator.StringToHash(layerName + "." + idleSouthEastState);
        }

        private bool HasAnimatorParameter(int hash, AnimatorControllerParameterType type)
        {
            if (animator == null)
            {
                return false;
            }

            AnimatorControllerParameter[] parameters = animator.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].nameHash == hash && parameters[i].type == type)
                {
                    return true;
                }
            }

            return false;
        }

        private void SetAnimatorBoolIfPresent(int hash, bool value)
        {
            if (HasAnimatorParameter(hash, AnimatorControllerParameterType.Bool))
            {
                animator.SetBool(hash, value);
            }
        }

        private void SetAnimatorFloatIfPresent(int hash, float value)
        {
            if (HasAnimatorParameter(hash, AnimatorControllerParameterType.Float))
            {
                animator.SetFloat(hash, value);
            }
        }
    }
}
