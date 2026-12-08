using UnityEngine;

namespace MasterSmith
{
    public enum ForgeStage
    {
        Raw,
        Heated,
        Forged,
        Quenched,
        Assembled,
        Burned
    }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
    public sealed class ForgeableItem : MonoBehaviour
    {
        private const float AmbientTemperature = 25f;

        [Header("Dados da peça")]
        public MetalDataSO metalData;
        public RecipeDataSO recipeData;

        [Tooltip("Temperatura atual em °C.")]
        public float currentTemp = AmbientTemperature;
        public ForgeStage currentStage { get; private set; } = ForgeStage.Raw;
        public bool IsLocked => currentStage == ForgeStage.Burned;
        public event System.Action<ForgeableItem, ForgeStage> StageChanged;
        public event System.Action<ForgeableItem> ItemDestroyed;

        [Header("Precisão por etapa")]
        [SerializeField, Range(0f, 1f)] private float _heatingAccuracy;
        [SerializeField, Range(0f, 1f)] private float _hammeringAccuracy;
        [SerializeField, Range(0f, 1f)] private float _quenchingAccuracy;

        public float heatingAccuracy
        {
            get => _heatingAccuracy;
            set => _heatingAccuracy = Mathf.Clamp01(value);
        }

        public float hammeringAccuracy
        {
            get => _hammeringAccuracy;
            set => _hammeringAccuracy = Mathf.Clamp01(value);
        }

        public float quenchingAccuracy
        {
            get => _quenchingAccuracy;
            set => _quenchingAccuracy = Mathf.Clamp01(value);
        }

        private SpriteRenderer itemRenderer;
        private bool AtBurnTemperature => metalData != null && currentTemp >= metalData.burnTemp;

        private void Reset()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
        }

        private void Awake()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
            AdvanceStage(currentStage);
        }

        private void Update()
        {
            if (metalData == null) return;

            // Verifica a queima antes de descontar o resfriamento deste frame.
            if (!IsLocked && AtBurnTemperature)
                AdvanceStage(ForgeStage.Burned);

            if (currentTemp > AmbientTemperature)
            {
                float heatLoss = Mathf.Max(0f, metalData.coolingRate) * Time.deltaTime;
                currentTemp = Mathf.Max(AmbientTemperature, currentTemp - heatLoss);
            }
        }

        public void AdvanceStage(ForgeStage nextStage)
        {
            if (IsLocked) return;

            // Uma estação pode chamar este método antes do Update da peça.
            ForgeStage previous = currentStage;
            currentStage = AtBurnTemperature ? ForgeStage.Burned : nextStage;
            if (itemRenderer == null) itemRenderer = GetComponent<SpriteRenderer>();

            itemRenderer.sprite = currentStage switch
            {
                ForgeStage.Raw       => metalData != null ? metalData.rawBarSprite : null,
                ForgeStage.Heated    => metalData != null ? metalData.heatedBarSprite : null,
                ForgeStage.Forged    => metalData != null ? metalData.forgedBladeSprite : null,
                ForgeStage.Quenched  => metalData != null ? metalData.quenchedBladeSprite : null,
                ForgeStage.Assembled => recipeData != null ? recipeData.finalWeaponSprite : null,
                ForgeStage.Burned    => metalData != null ? metalData.burnedScrapSprite : null,
                _ => null
            };
            if (previous != currentStage) StageChanged?.Invoke(this, currentStage);
        }

        private void OnDestroy() => ItemDestroyed?.Invoke(this);

        public void EvaluateFinalItem(out float finalScore, out string rank)
        {
            finalScore = (heatingAccuracy * 0.25f) + (hammeringAccuracy * 0.50f) + (quenchingAccuracy * 0.25f);
            rank = finalScore switch
            {
                >= 0.95f => "S",
                >= 0.85f => "A",
                >= 0.70f => "B",
                >= 0.55f => "C",
                >= 0.40f => "D",
                _ => "F"
            };
        }
    }
}
