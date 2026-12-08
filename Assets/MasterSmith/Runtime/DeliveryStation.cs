namespace MasterSmith
{
    public sealed class DeliveryStation : WorkstationBase
    {
        public event System.Action<ForgeableItem> ItemDelivered;

        public override bool CanPlaceItem(ForgeableItem item) =>
            OrderManager.Instance != null && OrderManager.Instance.CanDeliverItem(item);

        public override bool PlaceItem(ForgeableItem item)
        {
            // Se o pedido expirou, o retorno falso mantém a arma na mão do jogador.
            if (OrderManager.Instance == null || !OrderManager.Instance.TryDeliver(item)) return false;
            ItemDelivered?.Invoke(item);
            return true;
        }
    }
}
