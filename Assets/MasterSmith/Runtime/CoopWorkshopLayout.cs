using UnityEngine;
using UnityEngine.InputSystem;

namespace MasterSmith
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerInputManager))]
    public sealed class CoopWorkshopLayout : MonoBehaviour
    {
        private const int PlayerCount = 2;

        [SerializeField, Tooltip("Pontos de entrada do primeiro e do segundo jogador, por ordem.")]
        private Transform[] spawnPoints = new Transform[PlayerCount];

        [SerializeField] private Camera workshopCamera;
        [SerializeField] private Renderer room;
        private float lastAspect;

        private void FrameRoom()
        {
            if (workshopCamera == null || room == null) return;
            float aspect = workshopCamera.aspect;
            if (aspect <= 0f || Mathf.Approximately(aspect, lastAspect)) return;
            lastAspect = aspect;
            // Reserva espaço vertical para os pedidos e mantém as laterais visíveis em telas estreitas.
            Bounds bounds = room.bounds;
            workshopCamera.orthographicSize = Mathf.Max(bounds.extents.y * 1.10f,
                bounds.extents.x * 1.04f / aspect);
        }

        // O PlayerInputManager envia esta mensagem quando um dispositivo entra no jogo.
        public void OnPlayerJoined(PlayerInput player)
        {
            int index = player.playerIndex;
            if (index < 0 || index >= PlayerCount) return;

            if (index < spawnPoints.Length && spawnPoints[index] != null)
            {
                Vector3 position = spawnPoints[index].position;
                player.transform.position = position;
                if (player.TryGetComponent<Rigidbody2D>(out var body)) body.position = position;
            }
        }

        public static int OrderAt(float footY) => IsometricDepthSorter.OrderAt(footY);

        private void LateUpdate() => FrameRoom();
    }
}
