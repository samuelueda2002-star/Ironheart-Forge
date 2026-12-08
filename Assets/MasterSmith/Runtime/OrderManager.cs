using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace MasterSmith
{
    [DisallowMultipleComponent]
    public sealed class OrderManager : MonoBehaviour
    {
        public sealed class Order
        {
            public RecipeDataSO recipe { get; }
            public bool isTutorialOrder => double.IsPositiveInfinity(expiresAt);
            public float remainingTime => Mathf.Max(0f, (float)(expiresAt - Time.timeAsDouble));
            private readonly double expiresAt;

            internal Order(RecipeDataSO recipe, bool tutorial = false)
            {
                this.recipe = recipe;
                expiresAt = tutorial ? double.PositiveInfinity : Time.timeAsDouble + recipe.timeLimitSeconds;
            }
        }

        private const int MaxOrders = 4;
        [SerializeField] private List<RecipeDataSO> availableRecipes = new();
        [SerializeField, Min(0.1f), Tooltip("Segundos de jogo entre ofertas de novos pedidos.")]
        private float orderInterval = 15f;

        [Tooltip("Envia a receita, a precisão final de 0 a 1 e a nota de F a S.")]
        public UnityEvent<RecipeDataSO, float, string> OnOrderCompleted = new();
        [Tooltip("Envia os totais acumulados de ouro e XP, nessa ordem.")]
        public UnityEvent<int, int> OnScoreUpdated = new();

        public static OrderManager Instance { get; private set; }
        public IReadOnlyList<Order> activeOrders => orders;
        public int TotalGold { get; private set; }
        public int TotalXp { get; private set; }

        private readonly List<Order> orders = new(MaxOrders);
        private double nextOrderTime;
        private Order tutorialOrder;
        private ForgeableItem tutorialDeliveryItem;

        private void OnEnable()
        {
            if (Instance != null && Instance != this)
            {
                enabled = false;
                return;
            }

            Instance = this;
            // Num objeto raiz dedicado, os pedidos acompanham a troca de oficina para loja.
            if (transform.parent == null) DontDestroyOnLoad(gameObject);
        }

        private void OnDisable()
        {
            if (Instance == this) Instance = null;
        }

        public bool BeginTutorialOrder(RecipeDataSO recipe)
        {
            if (!isActiveAndEnabled || recipe == null || recipe.requiredMetal == null) return false;
            if (tutorialOrder != null) return tutorialOrder.recipe == recipe;

            // O aprendiz tem todo o tempo de que precisa para forjar a primeira espada.
            orders.Clear();
            tutorialOrder = new Order(recipe, tutorial: true);
            orders.Add(tutorialOrder);
            return true;
        }

        public void SetTutorialDeliveryItem(ForgeableItem item)
        {
            if (tutorialOrder != null) tutorialDeliveryItem = item;
        }

        public void EndTutorialOrder()
        {
            if (tutorialOrder == null) return;
            orders.Remove(tutorialOrder);
            tutorialOrder = null;
            tutorialDeliveryItem = null;
            OfferOrder();
        }

        private void Update()
        {
            if (tutorialOrder != null) return;
            if (Time.timeAsDouble >= nextOrderTime) OfferOrder();
            else RemoveExpiredOrders();
        }

        private void OfferOrder()
        {
            nextOrderTime = Time.timeAsDouble + Mathf.Max(0.1f, orderInterval);
            TryGenerateOrder();
        }

        public bool TryGenerateOrder()
        {
            if (!isActiveAndEnabled || tutorialOrder != null) return false;
            RemoveExpiredOrders();
            if (orders.Count >= MaxOrders) return false;

            // Entradas vazias no Inspector não interrompem a geração das outras receitas.
            var recipes = availableRecipes.FindAll(r => r != null && r.timeLimitSeconds > 0f);
            if (recipes.Count == 0) return false;
            orders.Add(new Order(recipes[Random.Range(0, recipes.Count)]));
            return true;
        }

        private void RemoveExpiredOrders()
        {
            orders.RemoveAll(order => order.remainingTime <= 0f);
        }

        internal bool HasOrderFor(RecipeDataSO recipe) => FindOrderIndex(recipe) >= 0;

        private int FindOrderIndex(RecipeDataSO recipe)
        {
            // A entrega pode chegar pelo Input System antes do Update deste frame.
            RemoveExpiredOrders();
            for (int i = 0; i < orders.Count; i++)
                if (orders[i].recipe == recipe) return i;
            return -1;
        }

        private int FindDeliverableOrder(ForgeableItem item)
        {
            if (!isActiveAndEnabled || item == null || !item.isActiveAndEnabled ||
                item.currentStage != ForgeStage.Assembled || item.recipeData == null) return -1;
            if (tutorialOrder != null && (tutorialDeliveryItem != item ||
                item.metalData != tutorialOrder.recipe.requiredMetal)) return -1;
            return FindOrderIndex(item.recipeData);
        }

        public bool CanDeliverItem(ForgeableItem item) => FindDeliverableOrder(item) >= 0;

        public bool TryDeliver(ForgeableItem item)
        {
            int index = FindDeliverableOrder(item);
            if (index < 0) return false;
            RecipeDataSO recipe = item.recipeData;
            item.EvaluateFinalItem(out float finalScore, out string rank);
            float multiplier = rank switch
            {
                "S" => 1.5f,
                "A" => 1.25f,
                "B" => 1f,
                "C" => 0.75f,
                "D" => 0.5f,
                _   => 0.25f
            };

            // Consome somente o pedido mais antigo da receita. A UI já recebe o estado atualizado.
            orders.RemoveAt(index);
            TotalGold += Mathf.RoundToInt(recipe.baseGoldReward * multiplier);
            TotalXp += Mathf.RoundToInt(recipe.baseXpReward * multiplier);
            item.gameObject.SetActive(false);
            Destroy(item.gameObject);
            OnOrderCompleted.Invoke(recipe, finalScore, rank);
            OnScoreUpdated.Invoke(TotalGold, TotalXp);
            return true;
        }
    }
}
