using UnityEngine;
using UnityEngine.InputSystem;

namespace MasterSmith
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerInput))]
    public sealed class PlayerMovement : MonoBehaviour
    {
        [SerializeField, Min(0f), Tooltip("Velocidade em unidades de mundo por segundo.")]
        private float moveSpeed = 3.5f;

        [SerializeField, Tooltip("Sprite que olha para a direita quando Flip X está desmarcado.")]
        private SpriteRenderer spriteRenderer;

        public Vector2 facingDirection { get; private set; } = Vector2.down;
        public Vector2 MoveInput => moveInput;

        private Rigidbody2D rb;
        private PlayerInput playerInput;
        private PlayerAnimationController animationController;
        private Vector2 moveInput;

        private void Reset()
        {
            GetComponent<Rigidbody2D>().gravityScale = 0f;
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            playerInput = GetComponent<PlayerInput>();
            animationController = GetComponent<PlayerAnimationController>();
            if (spriteRenderer == null)
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        // Send Messages entrega Move apenas ao jogador que possui esta ação.
        public void OnMove(InputValue value)
        {
            if (!isActiveAndEnabled) return;

            moveInput = Vector2.ClampMagnitude(value.Get<Vector2>(), 1f);
            if (moveInput == Vector2.zero) return;

            facingDirection = moveInput.normalized;
            // Um personagem sem Animator ainda pode usar o espelhamento simples.
            if ((animationController == null || !animationController.isActiveAndEnabled) &&
                spriteRenderer != null && Mathf.Abs(moveInput.x) > 0.01f)
                spriteRenderer.flipX = moveInput.x < 0f;
        }

        private void FixedUpdate()
        {
            rb.linearVelocity = moveInput * moveSpeed;
        }

        // O primeiro jogador convida o segundo a usar as setas do mesmo teclado.
        public void OnJoinRight(InputValue value)
        {
            if (!isActiveAndEnabled || !value.isPressed || playerInput.currentControlScheme != "KeyboardLeft")
                return;

            PlayerInputManager manager = PlayerInputManager.instance;
            if (manager == null || !manager.joiningEnabled || manager.playerCount != 1)
                return;

            Keyboard keyboard = playerInput.GetDevice<Keyboard>();
            if (keyboard != null)
                manager.JoinPlayer(controlScheme: "KeyboardRight", pairWithDevice: keyboard);
        }

        private void OnDisable()
        {
            moveInput = Vector2.zero;
            if (rb != null) rb.linearVelocity = Vector2.zero;
        }
    }
}
