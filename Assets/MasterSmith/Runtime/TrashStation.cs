namespace MasterSmith
{
    public sealed class TrashStation : WorkstationBase
    {
        public override bool CanPlaceItem(ForgeableItem item) => item != null;

        public override bool PlaceItem(ForgeableItem item)
        {
            if (!CanPlaceItem(item)) return false;

            // Retira a peça da interação imediatamente. Destroy conclui ao fim do frame.
            item.gameObject.SetActive(false);
            Destroy(item.gameObject);
            return true;
        }
    }
}
