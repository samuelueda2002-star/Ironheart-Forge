using System.Runtime.CompilerServices;

namespace MasterSmith
{
    public sealed class AssemblyStation : WorkstationBase
    {
        private const int RequiredActions = 3;

        // A peça leva o progresso consigo quando outro jogador a muda de bancada.
        private sealed class AssemblyProgress
        {
            public int actions;
        }

        private static readonly ConditionalWeakTable<ForgeableItem, AssemblyProgress> progressByItem = new();

        private static bool CanAssemble(ForgeableItem item) =>
            item != null && item.currentStage == ForgeStage.Quenched && item.recipeData != null;

        public override bool CanPlaceItem(ForgeableItem item) =>
            base.CanPlaceItem(item) && CanAssemble(item);

        public override void Interact(PlayerInteraction player)
        {
            ForgeableItem item = CurrentItem;
            if (!CanAssemble(item)) return;

            AssemblyProgress progress = progressByItem.GetValue(item, _ => new AssemblyProgress());
            progress.actions++;
            if (progress.actions < RequiredActions) return;

            // ForgeableItem aplica o finalWeaponSprite da receita ao mudar de estágio.
            item.AdvanceStage(ForgeStage.Assembled);
            progressByItem.Remove(item);
        }
    }
}
