using UnityEngine;

namespace MasterSmith
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerMovement), typeof(PlayerInteraction))]
    public sealed class PlayerAnimationController : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private ParticleSystem footDust;
        [SerializeField, Min(0f), Tooltip("Balanço máximo em unidades locais, apenas nos estados com a tag StaticSprite.")]
        private float bobAmplitude = 0.035f;

        private const float DirectionDeadZone = 0.01f;
        private const float WalkThreshold = 0.05f;
        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly int MoveX = Animator.StringToHash("MoveX");
        private static readonly int MoveY = Animator.StringToHash("MoveY");
        private static readonly int IsCarrying = Animator.StringToHash("IsCarrying");
        private static readonly int StaticSprite = Animator.StringToHash("StaticSprite");

        private PlayerMovement movement;
        private PlayerInteraction interaction;
        private Rigidbody2D body;
        private Transform visual;
        private Vector3 restPosition;
        private Vector2 lastDirection = Vector2.down;
        private float bobPhase;
        private bool walking;
        private bool bobbing;

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            interaction = GetComponent<PlayerInteraction>();
            body = GetComponent<Rigidbody2D>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (spriteRenderer == null && animator != null)
                spriteRenderer = animator.GetComponent<SpriteRenderer>();

            // Só o filho gráfico oscila. O corpo físico, o aro e o item têm âncoras próprias.
            if (spriteRenderer != null && spriteRenderer.transform != transform)
            {
                visual = spriteRenderer.transform;
                restPosition = visual.localPosition;
            }
        }

        private void Update()
        {
            Vector2 input = movement.MoveInput;
            if (input.sqrMagnitude > DirectionDeadZone * DirectionDeadZone)
            {
                lastDirection = input.normalized;
                if (spriteRenderer != null && Mathf.Abs(input.x) > DirectionDeadZone)
                    spriteRenderer.flipX = input.x < 0f;
            }

            // A física mede o deslocamento. A mira e o espelhamento seguem a intenção do jogador.
            float speed = body.linearVelocity.magnitude;
            walking = speed >= WalkThreshold;
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetFloat(Speed, speed);
                animator.SetFloat(MoveX, lastDirection.x);
                animator.SetFloat(MoveY, lastDirection.y);
                animator.SetBool(IsCarrying, interaction.heldItem != null);
            }

            if (footDust != null)
            {
                var emission = footDust.emission;
                if (emission.enabled != walking) emission.enabled = walking;
                if (walking && !footDust.isPlaying) footDust.Play(false);
            }
        }

        private void LateUpdate()
        {
            if (visual == null) return;
            // O Animator já escolheu o estado deste quadro. Clipes desenhados têm balanço próprio.
            if (animator == null || !animator.isActiveAndEnabled || !animator.isInitialized ||
                animator.GetCurrentAnimatorStateInfo(0).tagHash != StaticSprite)
            {
                ResetBob();
                return;
            }

            bobbing = true;
            bobPhase = Mathf.Repeat(bobPhase + Time.deltaTime * (walking ? 3f : 0.9f), 1f);
            float rise = 0.5f - 0.5f * Mathf.Cos(bobPhase * (2f * Mathf.PI));
            visual.localPosition = restPosition + Vector3.up * (bobAmplitude * rise);
        }

        private void ResetBob()
        {
            if (!bobbing) return;
            if (visual != null) visual.localPosition = restPosition;
            bobPhase = 0f;
            bobbing = false;
        }

        private void OnDisable()
        {
            ResetBob();
            if (footDust == null) return;
            var emission = footDust.emission;
            emission.enabled = false;
            footDust.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
