using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MasterSmith
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerInput))]
    public sealed class PlayerVisualIdentifier : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer groundRing;
        [SerializeField] private TextMeshPro playerTag;
        [SerializeField] private Color playerOneColor = new Color32(91, 190, 255, 255);
        [SerializeField] private Color playerTwoColor = new Color32(255, 159, 66, 255);

        private PlayerInput playerInput;

        private void Start()
        {
            playerInput = GetComponent<PlayerInput>();
            ApplyIdentity();
        }

        private void OnEnable()
        {
            // Na primeira entrada o Start aplica a identidade. Ao reutilizar o prefab,
            // o PlayerInput já atribuiu o índice desta entrada no seu OnEnable.
            if (playerInput != null) ApplyIdentity();
        }

        private void ApplyIdentity()
        {
            int index = playerInput.playerIndex;
            if (index < 0) return;
            Color color = index % 2 == 0 ? playerOneColor : playerTwoColor;
            if (groundRing != null) groundRing.color = color;
            if (playerTag != null)
            {
                playerTag.color = color;
                playerTag.SetText("P{0}", index + 1);
            }
        }
    }
}
