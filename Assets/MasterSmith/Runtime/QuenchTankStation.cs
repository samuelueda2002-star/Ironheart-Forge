using UnityEngine;

namespace MasterSmith
{
    public sealed class QuenchTankStation : WorkstationBase
    {
        private PlayerInteraction operatorPlayer;
        private double startedAt;

        // Tempo de jogo: pausar congela a imersão. Soltar entre dois Updates mantém a precisão.
        public float submergedTimer => operatorPlayer == null ? 0f : (float)(Time.timeAsDouble - startedAt);

        public override bool CanPlaceItem(ForgeableItem item) =>
            base.CanPlaceItem(item) && item.currentStage == ForgeStage.Forged && item.recipeData != null;

        internal bool BeginHold(PlayerInteraction player)
        {
            if (!isActiveAndEnabled || player == null || operatorPlayer != null || CurrentItem == null ||
                CurrentItem.currentStage != ForgeStage.Forged || CurrentItem.recipeData == null) return false;

            operatorPlayer = player;
            startedAt = Time.timeAsDouble;
            return true;
        }

        internal void EndHold(PlayerInteraction player, bool finish)
        {
            if (operatorPlayer != player) return;
            float elapsed = submergedTimer;
            operatorPlayer = null;
            if (!finish || CurrentItem == null || CurrentItem.currentStage != ForgeStage.Forged) return;

            RecipeDataSO recipe = CurrentItem.recipeData;
            float error = Mathf.Abs(elapsed - recipe.idealQuenchTime);
            // O tempo ideal vale 1. A tolerância define o desvio que já vale zero.
            CurrentItem.quenchingAccuracy = recipe.quenchTolerance > 0f
                ? Mathf.Clamp01(1f - error / recipe.quenchTolerance)
                : (Mathf.Approximately(elapsed, recipe.idealQuenchTime) ? 1f : 0f);
            CurrentItem.AdvanceStage(ForgeStage.Quenched);
        }

        public override ForgeableItem TakeItem() =>
            operatorPlayer == null ? base.TakeItem() : null;

        private void OnDisable()
        {
            operatorPlayer = null;
        }
    }
}
