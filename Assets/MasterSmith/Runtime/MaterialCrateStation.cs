using UnityEngine;

namespace MasterSmith
{
    public sealed class MaterialCrateStation : WorkstationBase
    {
        [SerializeField] private RecipeDataSO recipeData;
        [SerializeField] private ForgeableItem itemPrefab;
        public event System.Action<ForgeableItem> ItemDispensed;

        // A caixa fornece barras e nunca recebe peças de volta.
        public override bool CanPlaceItem(ForgeableItem item) => false;

        public override ForgeableItem TakeItem()
        {
            if (itemPrefab == null || recipeData == null || recipeData.requiredMetal == null)
                return null;

            ForgeableItem item = Instantiate(itemPrefab, transform.position, Quaternion.identity);
            item.recipeData = recipeData;
            item.metalData = recipeData.requiredMetal;
            item.currentTemp = 25f;
            item.heatingAccuracy = 0f;
            item.hammeringAccuracy = 0f;
            item.quenchingAccuracy = 0f;
            item.AdvanceStage(ForgeStage.Raw);
            ItemDispensed?.Invoke(item);
            return item;
        }
    }
}
