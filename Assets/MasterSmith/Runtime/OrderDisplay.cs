using System.Text;
using TMPro;
using UnityEngine;

namespace MasterSmith
{
    [DisallowMultipleComponent]
    public sealed class OrderDisplay : MonoBehaviour
    {
        [SerializeField] private TMP_Text ordersText;
        [SerializeField] private TMP_Text completionText;
        [SerializeField] private TMP_Text scoreText;

        private readonly StringBuilder lines = new StringBuilder(160);
        private OrderManager displayedManager;
        private double nextRefreshTime;

        private void Awake()
        {
            if (completionText != null) completionText.text = "Nenhuma entrega";
        }

        private void OnEnable()
        {
            SyncManager();
        }

        private void Start()
        {
            // Ao reabrir a cena, apenas a interface do gerenciador persistente fica visível.
            var owner = GetComponentInParent<OrderManager>();
            if (owner != null && owner != OrderManager.Instance && OrderManager.Instance != null &&
                !owner.isActiveAndEnabled && owner.gameObject != gameObject)
                gameObject.SetActive(false);
        }

        private void Update()
        {
            if (displayedManager != OrderManager.Instance) SyncManager();
            else if (Time.timeAsDouble >= nextRefreshTime) RefreshOrders();
        }

        private void SyncManager()
        {
            displayedManager = OrderManager.Instance;
            ShowScore(displayedManager != null ? displayedManager.TotalGold : 0,
                      displayedManager != null ? displayedManager.TotalXp : 0);
            RefreshOrders();
        }

        private void RefreshOrders()
        {
            // A lista também muda quando surgem novos pedidos ou o prazo termina.
            nextRefreshTime = Time.timeAsDouble + 0.25;
            if (ordersText == null) return;
            var orders = displayedManager != null ? displayedManager.activeOrders : null;
            lines.Clear();
            if (orders == null || orders.Count == 0) lines.Append("Nenhum pedido ativo");
            else
            {
                for (int i = 0; i < orders.Count; i++)
                {
                    if (i > 0) lines.Append('\n');
                    lines.Append(i + 1).Append(". ").Append(orders[i].recipe.weaponName).Append("  ·  ");
                    if (orders[i].isTutorialOrder)
                    {
                        lines.Append("Sem prazo");
                        continue;
                    }
                    int seconds = Mathf.CeilToInt(orders[i].remainingTime);
                    lines.Append((seconds / 60).ToString("00")).Append(':').Append((seconds % 60).ToString("00"));
                }
            }
            ordersText.SetText(lines);
        }

        public void ShowCompleted(RecipeDataSO recipe, float precision, string rank)
        {
            if (completionText != null && recipe != null)
                completionText.text = $"{recipe.weaponName} · {rank} · {Mathf.RoundToInt(precision * 100f)}%";
            RefreshOrders();
        }

        public void ShowScore(int gold, int xp)
        {
            if (scoreText != null) scoreText.text = $"Ouro {gold}   ·   XP {xp}";
        }
    }
}
