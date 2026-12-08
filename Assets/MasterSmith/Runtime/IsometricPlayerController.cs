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
    /// Controlador de movimento pelos eixos do ecrã, animação isométrica e ordenação por profundidade.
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
            SouthEast,
            North,
            East,
            South,
            West
        }

        [Header("Movimento")]
        [SerializeField, Min(0f)] private float movementSpeed = 3.5f;

        [Tooltip("Rapidez com que o personagem atinge a velocidade máxima.")]
        [SerializeField, Min(0.01f)] private float acceleration = 20f;

        [Tooltip("Rapidez com que o personagem trava depois de largar o controlo.")]
        [SerializeField, Min(0.01f)] private float deceleration = 30f;

        [Tooltip("Ignora pequenas oscilações de comandos analógicos. Não altera WASD nem as setas.")]
        [SerializeField, Range(0f, 0.5f)] private float inputDeadZone = 0.08f;

        [Tooltip("Pequena margem entre os pés e os obstáculos para evitar prender nas quinas.")]
        [SerializeField, Range(0.001f, 0.05f)] private float collisionSkin = 0.01f;

        [Tooltip("Arraste aqui Player/Move do Input Actions. Se ficar vazio, WASD e setas continuam a funcionar.")]
        [SerializeField] private InputActionReference moveAction;

        [Header("Sprites direcionais")]
        [Tooltip("Mantém o sprite de repouso orientado e fornece uma imagem alternativa se o Animator não existir.")]
        [SerializeField] private bool enforceDirectionalSprite = true;
        [SerializeField] private Sprite northWestSprite;
        [SerializeField] private Sprite northEastSprite;
        [SerializeField] private Sprite southWestSprite;
        [SerializeField] private Sprite southEastSprite;
        [SerializeField] private Sprite northSprite;
        [SerializeField] private Sprite eastSprite;
        [SerializeField] private Sprite southSprite;
        [SerializeField] private Sprite westSprite;

        [Header("Animação")]
        [SerializeField] private Animator animator;
        [SerializeField] private bool playNamedWalkStatesDirectly = true;
        [SerializeField, Min(0f)] private float animationTransitionDuration = 0.06f;
        [SerializeField, Min(0f)] private float animationMovementThreshold = 0.05f;
        [SerializeField] private string walkNorthWestState = "Walk_NW";
        [SerializeField] private string walkNorthEastState = "Walk_NE";
        [SerializeField] private string walkSouthWestState = "Walk_SW";
        [SerializeField] private string walkSouthEastState = "Walk_SE";
        [SerializeField] private string idleNorthWestState = "Idle_NW";
        [SerializeField] private string idleNorthEastState = "Idle_NE";
        [SerializeField] private string idleSouthWestState = "Idle_SW";
        [SerializeField] private string idleSouthEastState = "Idle_SE";
        [SerializeField] private string walkNorthState = "Walk_N";
        [SerializeField] private string walkEastState = "Walk_E";
        [SerializeField] private string walkSouthState = "Walk_S";
        [SerializeField] private string walkWestState = "Walk_W";
        [SerializeField] private string idleNorthState = "Idle_N";
        [SerializeField] private string idleEastState = "Idle_E";
        [SerializeField] private string idleSouthState = "Idle_S";
        [SerializeField] private string idleWestState = "Idle_W";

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
        private CapsuleCollider2D feetCollider;
        private readonly RaycastHit2D[] collisionHits = new RaycastHit2D[32];
        private readonly Vector2[] contactNormals = new Vector2[3];
        private Vector2 motorVelocity;
        private bool movementBlocked;
        private Vector2 previousMoveOrigin;
        private float previousMoveAttempt;
        private bool hasPreviousMove;
        private Vector2 movementInput;
        private Vector2 screenMovement;
        private Vector2 currentVelocity;
        private FacingDirection facing = FacingDirection.SouthEast;
        private bool movementLocked;
        private bool enabledMoveActionHere;
        private bool hasIsMovingParameter;
        private bool hasDirectionXParameter;
        private bool hasDirectionYParameter;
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
        private int walkNorthHash;
        private int walkEastHash;
        private int walkSouthHash;
        private int walkWestHash;
        private int idleNorthHash;
        private int idleEastHash;
        private int idleSouthHash;
        private int idleWestHash;

        public bool IsMovementLocked => movementLocked;
        public Vector2 MovementDirection => currentVelocity.sqrMagnitude > 0.0001f
            ? currentVelocity.normalized
            : screenMovement;

        public Vector2 CurrentVelocity => currentVelocity;

        /// <summary>Atualiza as referências de profundidade quando os objetos são montados por etapas.</summary>
        public void SetDepthReferences(IsometricDepthReference[] references)
        {
            depthReferences = references ?? Array.Empty<IsometricDepthReference>();
            ResolveDepthRenderers();
            UpdateDepthSorting();
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            feetCollider = GetComponent<CapsuleCollider2D>();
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

            ResolveCardinalSprites();
            ApplyDirectionalSprite(facing);
            ResolveDepthRenderers();
            CacheAnimatorHashes();
        }

        private void OnEnable()
        {
            // Referências adicionadas recentemente também são resolvidas após recarga em Play mode.
            body = GetComponent<Rigidbody2D>();
            feetCollider = GetComponent<CapsuleCollider2D>();
            // Também resolve as novas vistas depois de uma recarga de scripts em Play mode.
            ResolveCardinalSprites();
            CacheAnimatorHashes();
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
            screenMovement = Vector2.zero;
            currentVelocity = Vector2.zero;
            motorVelocity = Vector2.zero;
            movementBlocked = false;
            hasPreviousMove = false;

            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
            }
        }

        private void Update()
        {
            if (movementLocked)
            {
                movementInput = Vector2.zero;
                screenMovement = Vector2.zero;
                return;
            }

            movementInput = ReadMovementInput();
            movementInput = ApplyInputDeadZone(movementInput);
            // WASD e setas seguem os eixos visíveis: W sobe, S desce, A vai
            // à esquerda e D à direita. Limita as diagonais à mesma velocidade.
            screenMovement = Vector2.ClampMagnitude(movementInput, 1f);

            float animationThresholdSqr = animationMovementThreshold * animationMovementThreshold;
            bool hasMovementInput = screenMovement.sqrMagnitude > 0.0001f;
            bool isMoving = (hasMovementInput && !movementBlocked) || currentVelocity.sqrMagnitude > animationThresholdSqr;

            // Durante aceleração, travagem e inversão, a orientação acompanha a
            // velocidade física. Ao arrancar, usa os mesmos eixos do controlo.
            Vector2 animationDirection = currentVelocity.sqrMagnitude > animationThresholdSqr
                ? currentVelocity
                : screenMovement;
            if (animationDirection.sqrMagnitude > 0.0001f)
            {
                facing = ResolveFacingDirection(animationDirection, facing);
            }

            if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null)
            {
                ApplyDirectionalSprite(facing);
            }

            UpdateAnimator(isMoving, animationDirection);
        }

        private void FixedUpdate()
        {
            // Mede o avanço que a física realmente permitiu no passo anterior.
            // Assim, empurrar uma quina não mantém uma caminhada falsa no Animator.
            bool hadPreviousMove = hasPreviousMove;
            if (hadPreviousMove)
                currentVelocity = (body.position - previousMoveOrigin) / Time.fixedDeltaTime;
            Vector2 targetVelocity = movementLocked
                ? Vector2.zero
                : screenMovement * movementSpeed;

            float changeRate = targetVelocity.sqrMagnitude > 0.0001f
                ? acceleration
                : deceleration;

            motorVelocity = Vector2.MoveTowards(
                motorVelocity,
                targetVelocity,
                changeRate * Time.fixedDeltaTime);

            if (motorVelocity.sqrMagnitude <= 0.000001f)
            {
                motorVelocity = Vector2.zero;
                currentVelocity = Vector2.zero;
                movementBlocked = false;
                hasPreviousMove = false;
                body.linearVelocity = Vector2.zero;
                return;
            }

            Vector2 requestedMovement = motorVelocity * Time.fixedDeltaTime;
            Vector2 allowedMovement = ResolveCollisionMovement(requestedMovement);
            if (!hadPreviousMove) currentVelocity = allowedMovement / Time.fixedDeltaTime;
            float thresholdSqr = animationMovementThreshold * animationMovementThreshold;
            movementBlocked = allowedMovement.sqrMagnitude <= 0.000001f ||
                (hadPreviousMove && previousMoveAttempt > 0.000001f && currentVelocity.sqrMagnitude <= thresholdSqr);
            previousMoveOrigin = body.position;
            previousMoveAttempt = requestedMovement.sqrMagnitude;
            hasPreviousMove = true;
            body.MovePosition(body.position + allowedMovement);
        }

        private Vector2 ResolveCollisionMovement(Vector2 requestedMovement)
        {
            if (feetCollider == null || !feetCollider.enabled) return requestedMovement;

            ContactFilter2D filter = new ContactFilter2D();
            filter.SetLayerMask(Physics2D.GetLayerCollisionMask(gameObject.layer));
            filter.useTriggers = false;
            Vector3 scale = feetCollider.transform.lossyScale;
            Vector2 size = Vector2.Scale(feetCollider.size, new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.y)));
            Vector2 offset = feetCollider.transform.TransformVector(feetCollider.offset);
            Vector2 moved = Vector2.zero;
            Vector2 remaining = requestedMovement;

            // Varre a cápsula dos pés antes de cada avanço. Reprojeta a parte restante
            // sobre a superfície para deslizar; três passos resolvem também as quinas.
            for (int iteration = 0; iteration < 3 && remaining.sqrMagnitude > 0.00000001f; iteration++)
            {
                float distance = remaining.magnitude;
                Vector2 direction = remaining / distance;
                int count = Physics2D.CapsuleCast(body.position + offset + moved, size,
                    feetCollider.direction, body.rotation, direction, filter, collisionHits, distance + collisionSkin);
                float nearestDistance = float.PositiveInfinity;
                Vector2 normal = Vector2.zero;
                for (int i = 0; i < count; i++)
                {
                    RaycastHit2D hit = collisionHits[i];
                    if (hit.collider == null || hit.rigidbody == body ||
                        Vector2.Dot(direction, hit.normal) >= -0.0001f) continue;
                    if (hit.distance < nearestDistance)
                    {
                        nearestDistance = hit.distance;
                        normal = hit.normal;
                    }
                }
                if (float.IsPositiveInfinity(nearestDistance))
                {
                    moved += remaining;
                    break;
                }
                float advance = Mathf.Clamp(nearestDistance - collisionSkin, 0f, distance);
                Vector2 step = direction * advance;
                moved += step;
                remaining -= step;
                float intoSurface = Vector2.Dot(remaining, normal);
                if (intoSurface < 0f) remaining -= normal * intoSurface;
                contactNormals[iteration] = normal;
                // Não deixa a segunda superfície empurrar o movimento de volta para
                // a primeira. Em uma quina fechada, a parte restante deve parar.
                for (int previous = 0; previous < iteration; previous++)
                    if (Vector2.Dot(remaining, contactNormals[previous]) < -0.00001f)
                    {
                        remaining = Vector2.zero;
                        break;
                    }
            }
            return moved;
        }

        private void LateUpdate()
        {
            float animationThresholdSqr = animationMovementThreshold * animationMovementThreshold;
            bool animatorControlsWalkFrames = (!movementBlocked && screenMovement.sqrMagnitude > 0.0001f) ||
                                              currentVelocity.sqrMagnitude > animationThresholdSqr;

            if (!movementLocked && !animatorControlsWalkFrames)
            {
                // Em repouso, reforça o sprite direcional. Durante a caminhada não
                // substitui os oito frames que estão a ser reproduzidos pelo Animator.
                ApplyDirectionalSprite(facing);
            }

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
                screenMovement = Vector2.zero;
                currentVelocity = Vector2.zero;
                motorVelocity = Vector2.zero;
                movementBlocked = false;
                hasPreviousMove = false;
                body.linearVelocity = Vector2.zero;
                UpdateAnimator(false, Vector2.zero);
            }
        }

        private Vector2 ApplyInputDeadZone(Vector2 input)
        {
            float magnitude = input.magnitude;
            if (magnitude <= inputDeadZone)
            {
                return Vector2.zero;
            }

            // Reescala a zona restante para manter toda a amplitude do analógico.
            float normalizedMagnitude = Mathf.InverseLerp(inputDeadZone, 1f, magnitude);
            return input.normalized * normalizedMagnitude;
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

        private static FacingDirection ResolveFacingDirection(Vector2 worldDirection, FacingDirection previousFacing)
        {
            if (worldDirection.sqrMagnitude <= 0.0001f)
            {
                return previousFacing;
            }
            // Oito setores de 45 graus: os eixos usam vistas cardeais e as combinações
            // de teclas usam as diagonais. Uma pequena margem evita tremores na fronteira.
            float angle = Mathf.Atan2(worldDirection.y, worldDirection.x) * Mathf.Rad2Deg;
            float previousAngle = GetFacingAngle(previousFacing);
            if (Mathf.Abs(Mathf.DeltaAngle(previousAngle, angle)) <= 25.5f)
            {
                return previousFacing;
            }
            int sector = (Mathf.RoundToInt(angle / 45f) + 8) % 8;
            switch (sector)
            {
                case 0: return FacingDirection.East;
                case 1: return FacingDirection.NorthEast;
                case 2: return FacingDirection.North;
                case 3: return FacingDirection.NorthWest;
                case 4: return FacingDirection.West;
                case 5: return FacingDirection.SouthWest;
                case 6: return FacingDirection.South;
                default: return FacingDirection.SouthEast;
            }
        }

        private static float GetFacingAngle(FacingDirection direction)
        {
            switch (direction)
            {
                case FacingDirection.East: return 0f;
                case FacingDirection.NorthEast: return 45f;
                case FacingDirection.North: return 90f;
                case FacingDirection.NorthWest: return 135f;
                case FacingDirection.West: return 180f;
                case FacingDirection.SouthWest: return -135f;
                case FacingDirection.South: return -90f;
                default: return -45f;
            }
        }

        private void ResolveCardinalSprites()
        {
            // Referências do Inspector têm prioridade. O fallback mantém compatibilidade
            // com cenas anteriores, sem exigir que sejam recriadas ou interromper Play mode.
            if (northSprite == null) northSprite = LoadCardinalIdle("N");
            if (eastSprite == null) eastSprite = LoadCardinalIdle("E");
            if (southSprite == null) southSprite = LoadCardinalIdle("S");
            if (westSprite == null) westSprite = LoadCardinalIdle("W");
        }

        private static Sprite LoadCardinalIdle(string direction)
        {
            Sprite[] sprites = Resources.LoadAll<Sprite>("BlacksmithCardinal/Blacksmith_" + direction);
            foreach (Sprite sprite in sprites)
            {
                if (sprite.name == "Idle_" + direction) return sprite;
            }
            return null;
        }

        private void UpdateAnimator(bool isMoving, Vector2 movementDirection)
        {
            if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null)
            {
                return;
            }

            Vector2 normalizedDirection = movementDirection.sqrMagnitude > 0.0001f
                ? movementDirection.normalized
                : Vector2.zero;

            if (hasIsMovingParameter)
            {
                animator.SetBool(isMovingHash, isMoving);
            }

            if (hasDirectionXParameter)
            {
                animator.SetFloat(directionXHash, normalizedDirection.x);
            }

            if (hasDirectionYParameter)
            {
                animator.SetFloat(directionYHash, normalizedDirection.y);
            }

            if (!playNamedWalkStatesDirectly)
            {
                return;
            }

            int stateHash = isMoving ? GetWalkStateHash(facing) : GetIdleStateHash(facing);
            if (stateHash != 0 && animator.HasState(0, stateHash) && !IsCurrentState(stateHash))
            {
                AnimatorStateInfo currentState = animator.GetCurrentAnimatorStateInfo(0);
                bool wasWalking = currentState.fullPathHash == walkNorthWestHash ||
                                  currentState.fullPathHash == walkNorthEastHash ||
                                  currentState.fullPathHash == walkSouthWestHash ||
                                  currentState.fullPathHash == walkSouthEastHash ||
                                  currentState.fullPathHash == walkNorthHash ||
                                  currentState.fullPathHash == walkEastHash ||
                                  currentState.fullPathHash == walkSouthHash ||
                                  currentState.fullPathHash == walkWestHash;
                if (isMoving && wasWalking)
                {
                    // Mudar de direção não volta ao primeiro passo do ciclo.
                    animator.Play(stateHash, 0, Mathf.Repeat(currentState.normalizedTime, 1f));
                }
                else
                {
                    animator.CrossFadeInFixedTime(stateHash, animationTransitionDuration, 0);
                }
            }
        }

        private bool IsCurrentState(int stateHash)
        {
            if (animator == null)
            {
                return false;
            }

            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            if (animator.IsInTransition(0))
            {
                // Sem esta verificação, cada Update reinicia a mesma transição.
                AnimatorStateInfo nextState = animator.GetNextAnimatorStateInfo(0);
                return nextState.fullPathHash == stateHash || nextState.shortNameHash == stateHash;
            }

            return state.fullPathHash == stateHash || state.shortNameHash == stateHash;
        }

        private int GetWalkStateHash(FacingDirection direction)
        {
            switch (direction)
            {
                case FacingDirection.North: return walkNorthHash;
                case FacingDirection.East: return walkEastHash;
                case FacingDirection.South: return walkSouthHash;
                case FacingDirection.West: return walkWestHash;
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
                case FacingDirection.North: return idleNorthHash;
                case FacingDirection.East: return idleEastHash;
                case FacingDirection.South: return idleSouthHash;
                case FacingDirection.West: return idleWestHash;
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

        private void ApplyDirectionalSprite(FacingDirection direction)
        {
            if (!enforceDirectionalSprite || playerSpriteRenderer == null)
            {
                return;
            }

            Sprite targetSprite;
            switch (direction)
            {
                case FacingDirection.North:
                    targetSprite = northSprite;
                    break;
                case FacingDirection.East:
                    targetSprite = eastSprite;
                    break;
                case FacingDirection.South:
                    targetSprite = southSprite;
                    break;
                case FacingDirection.West:
                    targetSprite = westSprite;
                    break;
                case FacingDirection.NorthWest:
                    targetSprite = northWestSprite;
                    break;
                case FacingDirection.NorthEast:
                    targetSprite = northEastSprite;
                    break;
                case FacingDirection.SouthWest:
                    targetSprite = southWestSprite;
                    break;
                default:
                    targetSprite = southEastSprite;
                    break;
            }

            if (targetSprite != null && playerSpriteRenderer.sprite != targetSprite)
            {
                playerSpriteRenderer.sprite = targetSprite;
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

        private void ResolveDepthRenderers()
        {
            if (depthReferences == null)
            {
                return;
            }

            for (int i = 0; i < depthReferences.Length; i++)
            {
                IsometricDepthReference reference = depthReferences[i];
                if (reference == null || reference.anchor == null ||
                    reference.sortingGroup != null || reference.spriteRenderer != null)
                {
                    continue;
                }

                reference.sortingGroup = reference.anchor.GetComponent<SortingGroup>();
                if (reference.sortingGroup == null)
                {
                    reference.sortingGroup = reference.anchor.GetComponentInParent<SortingGroup>();
                }
                if (reference.sortingGroup == null)
                {
                    reference.sortingGroup = reference.anchor.GetComponentInChildren<SortingGroup>(true);
                }

                if (reference.sortingGroup == null)
                {
                    reference.spriteRenderer = reference.anchor.GetComponent<SpriteRenderer>();
                    if (reference.spriteRenderer == null)
                    {
                        reference.spriteRenderer = reference.anchor.GetComponentInParent<SpriteRenderer>();
                    }
                    if (reference.spriteRenderer == null)
                    {
                        reference.spriteRenderer = reference.anchor.GetComponentInChildren<SpriteRenderer>(true);
                    }
                }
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
            walkNorthHash = Animator.StringToHash(layerName + "." + walkNorthState);
            walkEastHash = Animator.StringToHash(layerName + "." + walkEastState);
            walkSouthHash = Animator.StringToHash(layerName + "." + walkSouthState);
            walkWestHash = Animator.StringToHash(layerName + "." + walkWestState);
            idleNorthHash = Animator.StringToHash(layerName + "." + idleNorthState);
            idleEastHash = Animator.StringToHash(layerName + "." + idleEastState);
            idleSouthHash = Animator.StringToHash(layerName + "." + idleSouthState);
            idleWestHash = Animator.StringToHash(layerName + "." + idleWestState);

            hasIsMovingParameter = HasAnimatorParameter(isMovingHash, AnimatorControllerParameterType.Bool);
            hasDirectionXParameter = HasAnimatorParameter(directionXHash, AnimatorControllerParameterType.Float);
            hasDirectionYParameter = HasAnimatorParameter(directionYHash, AnimatorControllerParameterType.Float);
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

    }
}
