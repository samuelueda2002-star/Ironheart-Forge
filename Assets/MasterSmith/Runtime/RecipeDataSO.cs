using UnityEngine;

namespace MasterSmith
{
    [CreateAssetMenu(fileName = "NovaReceita", menuName = "IronHeart Forge/Receita")]
    public sealed class RecipeDataSO : ScriptableObject
    {
        [Header("Identificação")]
        public string weaponName = "Espada Simples";
        public MetalDataSO requiredMetal;
        public Sprite finalWeaponSprite;

        [Header("Forja")]
        [Min(1)] public int requiredHammerHits = 10;
        [Tooltip("Tempo ideal no tanque, em segundos."), Min(0f)]
        public float idealQuenchTime = 3f;
        [Tooltip("Margem em segundos antes e depois do tempo ideal."), Min(0f)]
        public float quenchTolerance = 0.4f;

        [Header("Pedido")]
        [Min(1f)] public float timeLimitSeconds = 120f;
        [Min(0)] public int baseGoldReward = 50;
        [Min(0)] public int baseXpReward = 10;
    }
}
