using UnityEngine;

namespace MasterSmith
{
    /// <summary>O cliente está atrás do balcão, mesmo quando a profundidade do móvel varia.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class SmithyShopCustomerDepth : MonoBehaviour
    {
        private SpriteRenderer customer;
        private SpriteRenderer counter;
        private int groundOrder;
        public void Configure(SpriteRenderer customerRenderer, SpriteRenderer counterRenderer)
        { customer = customerRenderer; counter = counterRenderer; groundOrder = customerRenderer.sortingOrder; }

        private void LateUpdate()
        {
            if (customer != null && counter != null)
                customer.sortingOrder = Mathf.Min(groundOrder, counter.sortingOrder - 1);
        }
    }
}
