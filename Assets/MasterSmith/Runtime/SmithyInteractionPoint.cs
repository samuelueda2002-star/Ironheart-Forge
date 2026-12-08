using UnityEngine;

namespace MasterSmith
{
    public enum SmithyRoomAction { EnterShop, ReturnToWorkshop, ServeOrders }

    /// <summary>Zona modular de passagem ou atendimento; não bloqueia a física do jogador.</summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class SmithyInteractionPoint : MonoBehaviour
    {
        [SerializeField] private SmithyRoomAction action;
        [SerializeField] private string caption;
        public SmithyRoomAction Action => action;
        public string Caption => caption;

        public void Configure(SmithyRoomAction newAction, string newCaption, Vector2 size)
        {
            action = newAction;
            caption = newCaption;
            BoxCollider2D trigger = GetComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = size;
        }
    }
}
