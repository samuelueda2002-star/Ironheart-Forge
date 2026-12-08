using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MasterSmith
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class OrdersHUD : MonoBehaviour
    {
        [SerializeField] private TMP_FontAsset font;

        private const int MaxCards = 4;
        private const float Gap = 6f;
        private const float CardHeight = 66f;
        private readonly Card[] cards = new Card[MaxCards];
        private RectTransform panel;

        private sealed class Card
        {
            public RectTransform root;
            public Image weapon;
            public Image ingot;
            public TMP_Text title;
            public TMP_Text metal;
            public RectTransform remaining;
            public OrderManager.Order order;
        }

        private void Awake()
        {
            panel = (RectTransform)transform;
            for (int i = 0; i < cards.Length; i++)
                cards[i] = CreateCard(i);
            LayoutCards();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (cards[MaxCards - 1] != null) LayoutCards();
        }

        private void LayoutCards()
        {
            float width = panel.rect.width;
            int columns = Mathf.Clamp(Mathf.FloorToInt((width + Gap) / (152f + Gap)), 1, MaxCards);
            float cardWidth = Mathf.Clamp((width - (columns - 1) * Gap) / columns, 1f, 220f);
            for (int i = 0; i < cards.Length; i++)
            {
                RectTransform card = cards[i].root;
                card.sizeDelta = new Vector2(cardWidth, CardHeight);
                card.anchoredPosition = new Vector2((i % columns) * (cardWidth + Gap),
                                                    -(i / columns) * (CardHeight + Gap));
            }
        }

        private void LateUpdate()
        {
            var manager = OrderManager.Instance;
            var orders = manager != null ? manager.activeOrders : null;
            int count = orders != null ? orders.Count : 0;
            for (int i = 0; i < cards.Length; i++)
            {
                Card card = cards[i];
                var order = i < count ? orders[i] : null;
                if (card.order != order)
                {
                    // O pedido identifica o cartão mesmo quando duas receitas são iguais.
                    card.order = order;
                    card.root.gameObject.SetActive(order != null);
                    if (order != null) Bind(card, order);
                }
                if (order == null || order.isTutorialOrder) continue;
                float duration = order.recipe.timeLimitSeconds;
                float fraction = duration > 0f ? Mathf.Clamp01(order.remainingTime / duration) : 0f;
                card.remaining.anchorMax = new Vector2(fraction, 1f);
            }
        }

        private void OnDisable()
        {
            foreach (Card card in cards)
            {
                if (card == null) continue;
                card.order = null;
                card.root.gameObject.SetActive(false);
            }
        }

        private static void Bind(Card card, OrderManager.Order order)
        {
            var recipe = order.recipe;
            var metal = recipe.requiredMetal;
            card.title.text = recipe.weaponName;
            string metalName = metal != null ? metal.metalName : string.Empty;
            card.metal.text = order.isTutorialOrder ? metalName + " · Sem prazo" : metalName;
            card.remaining.parent.gameObject.SetActive(!order.isTutorialOrder);
            card.weapon.sprite = recipe.finalWeaponSprite;
            card.weapon.enabled = card.weapon.sprite != null;
            card.ingot.sprite = metal != null ? metal.rawBarSprite : null;
            card.ingot.enabled = card.ingot.sprite != null;
        }

        private Card CreateCard(int index)
        {
            var card = new Card();
            var root = new GameObject("Pedido " + (index + 1), typeof(RectTransform));
            root.SetActive(false);
            card.root = (RectTransform)root.transform;
            card.root.SetParent(panel, false);
            card.root.anchorMin = card.root.anchorMax = card.root.pivot = new Vector2(0f, 1f);
            ImageOn(card.root, new Color32(47, 36, 38, 246));

            card.weapon = ImageOn(Region("Arma", card.root, 0f, 0f, 5f, 9f, 51f, 58f), Color.white);
            card.weapon.preserveAspect = true;
            card.title = Label(Region("Nome", card.root, 0f, 1f, 53f, 32f, -6f, 60f), 17f, FontStyles.Bold);
            card.ingot = ImageOn(Region("Lingote", card.root, 0f, 0f, 53f, 12f, 71f, 30f), Color.white);
            card.ingot.preserveAspect = true;
            card.metal = Label(Region("Metal", card.root, 0f, 1f, 74f, 10f, -6f, 31f), 14f, FontStyles.Normal);
            var track = Region("Prazo", card.root, 0f, 1f, 8f, 4f, -8f, 9f);
            ImageOn(track, new Color32(97, 74, 64, 255));
            card.remaining = Region("Restante", track, 0f, 1f, 0f, 0f, 0f, 0f);
            card.remaining.anchorMax = Vector2.one;
            ImageOn(card.remaining, new Color32(237, 180, 92, 255));
            return card;
        }

        // As margens horizontais podem acompanhar a largura disponível no Canvas.
        private static RectTransform Region(string name, RectTransform parent, float fromX, float toX,
                                            float left, float bottom, float right, float top)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(fromX, 0f);
            rect.anchorMax = new Vector2(toX, 0f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(right, top);
            return rect;
        }

        private static Image ImageOn(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private TMP_Text Label(RectTransform rect, float size, FontStyles style)
        {
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) label.font = font;
            label.fontSize = size;
            label.fontStyle = style;
            label.enableAutoSizing = true;
            label.fontSizeMin = 11f;
            label.fontSizeMax = size;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.color = new Color32(255, 237, 202, 255);
            label.raycastTarget = false;
            return label;
        }
    }
}
