using System.Runtime.CompilerServices;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MasterSmith
{
    public sealed class AnvilStation : WorkstationBase
    {
        [SerializeField, Min(0.01f)] private float cursorSpeed = 1f;
        [SerializeField, Min(0f)] private float missHeatLoss = 25f;
        [SerializeField] private Slider cursorSlider;
        [SerializeField] private TMP_Text feedbackText;

        public float cursorPosition { get; private set; }
        public int combo { get; private set; }

        // A contagem acompanha a peça mesmo se ela voltar à fornalha ou mudar de bigorna.
        // A referência fraca permite recolher os dados quando a peça é descartada.
        private sealed class HammerProgress
        {
            public int hits;
            public int attempts;
            public float points;
        }

        private static readonly ConditionalWeakTable<ForgeableItem, HammerProgress> progressByItem = new();
        private const string ColdMessage = "A peça esfriou. Volte à fornalha para reaquecê-la.";
        private float cursorPhase;
        private bool warnedCold;

        private static bool IsHeated(ForgeableItem item) =>
            item != null && item.metalData != null && item.recipeData != null &&
            item.currentStage == ForgeStage.Heated && item.currentTemp < item.metalData.burnTemp;

        private static bool IsCold(ForgeableItem item) =>
            item.currentTemp < item.metalData.minIdealTemp * 0.5f;

        public override bool CanPlaceItem(ForgeableItem item) =>
            base.CanPlaceItem(item) && IsHeated(item) && !IsCold(item);

        public override bool PlaceItem(ForgeableItem item)
        {
            if (CurrentItem == null && IsHeated(item) && IsCold(item))
            {
                ShowFeedback(ColdMessage);
                return false;
            }
            if (!base.PlaceItem(item)) return false;
            ResetCursor();
            return true;
        }

        public override ForgeableItem TakeItem()
        {
            ResetCursor();
            return base.TakeItem();
        }

        private void ResetCursor()
        {
            combo = 0;
            warnedCold = false;
            cursorPhase = 0f;
            SetCursor(0f);
            ShowFeedback(string.Empty);
        }

        private void SetCursor(float position)
        {
            cursorPosition = position;
            if (cursorSlider != null) cursorSlider.normalizedValue = position;
        }

        private void ShowFeedback(string message)
        {
            if (feedbackText != null) feedbackText.text = message;
            else if (message == ColdMessage) Debug.Log(message, this);
        }

        private bool CanHammer()
        {
            if (!IsHeated(CurrentItem)) return false;
            if (!IsCold(CurrentItem))
            {
                warnedCold = false;
                return true;
            }
            if (!warnedCold) ShowFeedback(ColdMessage);
            warnedCold = true;
            combo = 0;
            return false;
        }

        private void Update()
        {
            if (!CanHammer()) return;
            cursorPhase = Mathf.Repeat(cursorPhase + Time.deltaTime * cursorSpeed, 2f);
            SetCursor(Mathf.PingPong(cursorPhase, 1f));
        }

        public override void Interact(PlayerInteraction player)
        {
            if (!CanHammer()) return;
            ForgeableItem item = CurrentItem;
            var progress = progressByItem.GetValue(item, _ => new HammerProgress());
            progress.attempts++;

            // Compara pelas bordas normalizadas para incluir exatamente 0,42/0,58 e 0,30/0,70.
            if (cursorPosition >= 0.42f && cursorPosition <= 0.58f)
            {
                combo++;
                progress.hits++;
                progress.points += 0.90f + 0.025f * Mathf.Min(combo, 4);
                ShowFeedback($"Perfect ×{combo}");
            }
            else if (cursorPosition >= 0.30f && cursorPosition <= 0.70f)
            {
                combo = 0;
                progress.hits++;
                progress.points += 0.70f;
                ShowFeedback("Good");
            }
            else
            {
                combo = 0;
                item.currentTemp = Mathf.Max(25f, item.currentTemp - missHeatLoss);
                ShowFeedback("Miss");
            }

            // Miss vale zero na média, mas não avança a contagem de acertos da receita.
            item.hammeringAccuracy = progress.points / progress.attempts;
            if (progress.hits < item.recipeData.requiredHammerHits) return;
            item.AdvanceStage(ForgeStage.Forged);
            progressByItem.Remove(item);
        }
    }
}
