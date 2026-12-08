using UnityEngine;
using UnityEngine.Rendering;

namespace MasterSmith
{
    [DisallowMultipleComponent]
    public sealed class IsometricDepthSorter : MonoBehaviour
    {
        [SerializeField, Tooltip("Marca uma estação fixa para ordenar uma única vez no Start.")]
        private bool staticStation;

        private SortingGroup group;
        private SpriteRenderer sprite;
        private int localOrder;
        private bool nested;

        public static int OrderAt(float footY) =>
            Mathf.Clamp(Mathf.RoundToInt(-footY * 100f), short.MinValue, short.MaxValue);

        private void Awake()
        {
            // Um grupo mantém corpo, aro, texto e peça juntos ao passar atrás de outra estação.
            group = GetComponent<SortingGroup>();
            if (group == null) sprite = GetComponentInChildren<SpriteRenderer>();
            if (group == null && sprite == null)
            {
                Debug.LogWarning("A ordenação precisa de um SpriteRenderer ou SortingGroup.", this);
                enabled = false;
                return;
            }
            localOrder = group != null ? group.sortingOrder : sprite.sortingOrder;
        }

        private void Start()
        {
            CheckParent();
            ApplyOrder();
        }

        private void OnTransformParentChanged()
        {
            if (!staticStation) CheckParent();
        }

        private void CheckParent()
        {
            // No HoldPoint ou no slot de uma bancada, a peça usa sua ordem interna original.
            Transform parent = transform.parent;
            nested = parent != null && (group == null || !group.sortAtRoot) &&
                     parent.GetComponentInParent<SortingGroup>() != null;
        }

        private void LateUpdate()
        {
            if (!staticStation) ApplyOrder();
        }

        private void ApplyOrder()
        {
            int order = nested ? localOrder : OrderAt(transform.position.y);
            if (group != null)
            {
                if (group.sortingOrder != order) group.sortingOrder = order;
            }
            else if (sprite.sortingOrder != order) sprite.sortingOrder = order;
        }
    }
}
