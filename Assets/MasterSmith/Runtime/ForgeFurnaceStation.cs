using UnityEngine;

namespace MasterSmith
{
    public sealed class ForgeFurnaceStation : WorkstationBase
    {
        [SerializeField, Min(0f), Tooltip("Aumento de temperatura em °C por acionamento do fole.")]
        private float heatPerPump = 120f;

        public override bool CanPlaceItem(ForgeableItem item)
        {
            return base.CanPlaceItem(item) && CanHeat(item);
        }

        private static bool CanHeat(ForgeableItem item)
        {
            return item != null && item.metalData != null &&
                   (item.currentStage == ForgeStage.Raw || item.currentStage == ForgeStage.Heated);
        }

        public override void Interact(PlayerInteraction player)
        {
            ForgeableItem item = CurrentItem;
            if (!CanHeat(item)) return;

            item.currentTemp += heatPerPump;
            if (item.currentTemp >= item.metalData.burnTemp)
            {
                // A própria peça aplica a queima antes de outra interação no mesmo frame.
                item.AdvanceStage(item.currentStage);
                return;
            }
            RateHeating(item);
        }

        private void LateUpdate()
        {
            // Uma barra que ultrapassou a faixa pode entrar nela ao esfriar.
            // Depois disso, só uma nova bombeada ideal altera a precisão.
            if (CanHeat(CurrentItem) && CurrentItem.currentStage == ForgeStage.Raw)
                RateHeating(CurrentItem);
        }

        private static void RateHeating(ForgeableItem item)
        {
            MetalDataSO metal = item.metalData;
            if (item.currentTemp < metal.minIdealTemp || item.currentTemp > metal.maxIdealTemp)
                return;

            float halfRange = (metal.maxIdealTemp - metal.minIdealTemp) * 0.5f;
            float center = metal.minIdealTemp + halfRange;
            // Precisão máxima no centro, zero nas bordas. Uma faixa pontual vale 100%.
            item.heatingAccuracy = halfRange > 0f
                ? 1f - Mathf.Abs(item.currentTemp - center) / halfRange
                : 1f;
            item.AdvanceStage(ForgeStage.Heated);
        }
    }
}
