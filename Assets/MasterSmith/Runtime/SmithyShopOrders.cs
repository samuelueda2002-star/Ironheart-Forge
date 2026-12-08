using System.Collections.Generic;
using UnityEngine;

namespace MasterSmith
{
    /// <summary>Pedido de atendimento; não simula uma entrega sem uma peça realmente produzida.</summary>
    public sealed class SmithyCustomerOrder
    {
        public string Customer { get; }
        public string Item { get; }
        public int Quantity { get; }
        public bool Accepted { get; internal set; }
        public SmithyCustomerOrder(string customer, string item, int quantity)
        { Customer = customer; Item = item; Quantity = quantity; }
    }

    /// <summary>Pedidos demonstrativos mantidos ao trocar de sala, durante a sessão de jogo.</summary>
    public static class SmithyShopOrders
    {
        private static readonly List<SmithyCustomerOrder> orders = new List<SmithyCustomerOrder>();
        private static bool initialized;
        public static IReadOnlyList<SmithyCustomerOrder> Orders
        {
            get { EnsureSession(); return orders; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            initialized = false;
            EnsureSession();
        }

        // Também funciona quando o Editor atualiza os scripts sem reiniciar o domínio.
        private static void EnsureSession()
        {
            if (initialized) return;
            orders.Clear();
            orders.Add(new SmithyCustomerOrder("Tomás, viajante", "Espada curta", 1));
            orders.Add(new SmithyCustomerOrder("Rui, lenhador", "Machado", 1));
            orders.Add(new SmithyCustomerOrder("Miguel, tratador", "Ferradura", 4));
            initialized = true;
        }

        public static bool Accept(int index)
        {
            EnsureSession();
            if (index < 0 || index >= orders.Count || orders[index].Accepted) return false;
            orders[index].Accepted = true;
            return true;
        }
    }
}
