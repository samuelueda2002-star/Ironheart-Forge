using System.Collections.Generic;
using UnityEngine;

namespace MasterSmith
{
    public sealed class MainMenuJuice : MonoBehaviour
    {
        private sealed class Ember
        {
            public RectTransform Rect;
            public UnityEngine.UI.Image Image;
            public Vector2 Velocity;
            public float Age;
            public float Lifetime;
            public float Drift;
            public float Phase;
        }

        [Header("Embers")]
        [SerializeField] private RectTransform emberRoot;
        [SerializeField, Range(8, 64)] private int emberCount = 30;

        private readonly List<Ember> embers = new List<Ember>();

        public void ConfigureRuntime(RectTransform particleRoot)
        {
            emberRoot = particleRoot;
            BuildEmberPool();
        }

        private void Update()
        {
            UpdateEmbers(Time.unscaledDeltaTime);
        }

        private void BuildEmberPool()
        {
            if (emberRoot == null || embers.Count > 0)
            {
                return;
            }

            for (int i = 0; i < emberCount; i++)
            {
                GameObject emberObject = new GameObject("Ember_" + i.ToString("00"), typeof(RectTransform));
                emberObject.transform.SetParent(emberRoot, false);
                RectTransform rect = emberObject.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0f, 0f);
                rect.anchorMax = new Vector2(0f, 0f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                UnityEngine.UI.Image image = emberObject.AddComponent<UnityEngine.UI.Image>();
                image.raycastTarget = false;

                Ember ember = new Ember { Rect = rect, Image = image };
                embers.Add(ember);
                RespawnEmber(ember, true);
            }
        }

        private void UpdateEmbers(float delta)
        {
            if (emberRoot == null || embers.Count == 0)
            {
                return;
            }

            for (int i = 0; i < embers.Count; i++)
            {
                Ember ember = embers[i];
                ember.Age += delta;
                if (ember.Age >= ember.Lifetime)
                {
                    RespawnEmber(ember, false);
                    continue;
                }

                float normalized = ember.Age / ember.Lifetime;
                Vector2 position = ember.Rect.anchoredPosition;
                position += ember.Velocity * delta;
                position.x += Mathf.Sin(ember.Phase + Time.unscaledTime * 2.4f) * ember.Drift * delta;
                ember.Rect.anchoredPosition = new Vector2(Mathf.Round(position.x), Mathf.Round(position.y));
                ember.Rect.Rotate(0f, 0f, 32f * delta);
                float alpha = Mathf.Sin(normalized * Mathf.PI) * 0.86f;
                Color color = Color.Lerp(new Color32(255, 86, 24, 255), new Color32(255, 214, 86, 255), 1f - normalized);
                color.a = alpha;
                ember.Image.color = color;
            }
        }

        private void RespawnEmber(Ember ember, bool scatterInitial)
        {
            Rect bounds = emberRoot.rect;
            float width = Mathf.Max(960f, bounds.width);
            float height = Mathf.Max(540f, bounds.height);
            float size = Random.Range(3f, 8f);
            ember.Rect.sizeDelta = new Vector2(size, size * Random.Range(0.65f, 1.4f));
            ember.Rect.anchoredPosition = new Vector2(
                Random.Range(width * 0.56f, width * 0.94f),
                scatterInitial ? Random.Range(height * 0.03f, height * 0.62f) : Random.Range(height * 0.03f, height * 0.19f));
            ember.Velocity = new Vector2(Random.Range(-9f, 8f), Random.Range(24f, 68f));
            ember.Lifetime = Random.Range(2.2f, 5.2f);
            ember.Age = scatterInitial ? Random.Range(0f, ember.Lifetime * 0.9f) : 0f;
            ember.Drift = Random.Range(3f, 14f);
            ember.Phase = Random.Range(0f, Mathf.PI * 2f);
        }
    }
}
