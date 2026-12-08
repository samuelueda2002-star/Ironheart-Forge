using UnityEngine;

namespace MasterSmith
{
    [CreateAssetMenu(fileName = "NovoMetal", menuName = "IronHeart Forge/Metal")]
    public sealed class MetalDataSO : ScriptableObject
    {
        [Header("Identificação")]
        public string metalName = "Ferro";
        public Color hotGlowColor = new Color(1f, 0.45f, 0.1f);

        [Header("Temperaturas (°C)")]
        public float minIdealTemp = 800f;
        public float maxIdealTemp = 900f;
        public float burnTemp = 1100f;

        [Tooltip("Perda de temperatura em °C por segundo."), Min(0f)]
        public float coolingRate = 15f;

        [Header("Sprites por estágio")]
        public Sprite rawBarSprite;
        public Sprite heatedBarSprite;
        public Sprite forgedBladeSprite;
        public Sprite quenchedBladeSprite;
        public Sprite burnedScrapSprite;

        private void OnValidate()
        {
            // A faixa ideal termina antes de o metal começar a queimar.
            maxIdealTemp = Mathf.Max(minIdealTemp, maxIdealTemp);
            if (burnTemp <= maxIdealTemp)
                burnTemp = maxIdealTemp + 1f;
        }
    }
}
