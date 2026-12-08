using UnityEngine;

namespace MasterSmith
{
    /// <summary>
    /// Ordena um móvel comprido pelo segmento da sua base à altura X do jogador.
    /// Evita o jogador aparecer atrás da extremidade esquerda do balcão, mesmo
    /// estando fisicamente à frente dela. O controlador continua a ordenar pela posição Y.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class SmithySlopedPropDepth : MonoBehaviour
    {
        private IsometricPlayerController player;
        private Vector2 localStart;
        private Vector2 localEnd;
        public Transform Anchor { get; private set; }

        public void Configure(IsometricPlayerController owner, Vector2 start, Vector2 end)
        {
            player = owner;
            localStart = start;
            localEnd = end;
            if (Anchor == null)
            {
                Anchor = new GameObject("CounterDepthAnchor").transform;
                Anchor.SetParent(transform.parent, true);
            }
            UpdateAnchor();
        }

        private void LateUpdate() => UpdateAnchor();

        private void UpdateAnchor()
        {
            if (player == null || Anchor == null) return;
            Vector3 start = transform.TransformPoint(localStart);
            Vector3 end = transform.TransformPoint(localEnd);
            float t = Mathf.InverseLerp(start.x, end.x, player.transform.position.x);
            Anchor.position = new Vector3(transform.position.x, Mathf.Lerp(start.y, end.y, t), 0f);
        }
    }
}
