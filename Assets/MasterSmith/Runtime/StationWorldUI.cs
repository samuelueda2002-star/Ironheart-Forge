using UnityEngine;
using UnityEngine.UI;

namespace MasterSmith
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Canvas))]
    public sealed class StationWorldUI : MonoBehaviour
    {
        [SerializeField, Tooltip("Opcional. Por padrão, usa a estação ancestral do Canvas.")]
        private WorkstationBase station;
        [Header("Bigorna — indicador existente (opcional)")]
        [SerializeField] private Slider anvilSlider;
        [SerializeField] private Image anvilIdealZone;

        private static readonly Color32 Frame = new(40, 29, 32, 255);
        private static readonly Color32 Track = new(97, 75, 70, 255);
        private static readonly Color32 Ideal = new(114, 224, 135, 255);
        private static readonly Color32 Danger = new(233, 62, 50, 255);
        private static readonly Color32 Ember = new(255, 181, 67, 255);

        private Canvas worldCanvas;
        private Image heatFrame;
        private Image heatFill;
        private RectTransform heatIdealZone;
        private Image quenchFill;
        private Sprite gaugeSprite;
        private Texture2D ringTexture;

        private void Awake()
        {
            worldCanvas = GetComponent<Canvas>();
            worldCanvas.renderMode = RenderMode.WorldSpace;
            if (station == null) station = GetComponentInParent<WorkstationBase>();
            switch (station)
            {
                case ForgeFurnaceStation _: BuildFurnace(); break;
                case AnvilStation _: BuildAnvil(); break;
                case QuenchTankStation _: BuildTank(); break;
            }
            Refresh();
        }

        // LateUpdate também vê o golpe ou a soltura que aconteceu neste quadro.
        private void LateUpdate() => Refresh();

        private void Refresh()
        {
            ForgeableItem item = station != null && station.isActiveAndEnabled ? station.CurrentItem : null;
            worldCanvas.enabled = item != null;
            if (item == null) return;

            switch (station)
            {
                case ForgeFurnaceStation _:
                    MetalDataSO metal = item.metalData;
                    if (metal == null || metal.burnTemp <= 0f)
                    {
                        worldCanvas.enabled = false;
                        return;
                    }
                    float heat = Mathf.Clamp01(item.currentTemp / metal.burnTemp);
                    heatFill.fillAmount = heat;
                    heatFill.color = metal.hotGlowColor;
                    heatIdealZone.anchorMin = new Vector2(Mathf.Clamp01(metal.minIdealTemp / metal.burnTemp), 0f);
                    heatIdealZone.anchorMax = new Vector2(Mathf.Clamp01(metal.maxIdealTemp / metal.burnTemp), 0.32f);
                    heatFrame.color = heat < 0.9f ? (Color)Frame
                        : (((int)(Time.timeAsDouble * 2) & 1) == 0 ? (Color)Danger : Ember);
                    break;

                case AnvilStation anvil:
                    anvilSlider.normalizedValue = anvil.cursorPosition;
                    break;

                case QuenchTankStation tank:
                    if (item.recipeData == null)
                    {
                        worldCanvas.enabled = false;
                        return;
                    }
                    float idealTime = item.recipeData.idealQuenchTime;
                    quenchFill.fillAmount = idealTime > 0f ? Mathf.Clamp01(tank.submergedTimer / idealTime)
                        : (tank.submergedTimer > 0f ? 1f : 0f);
                    break;

                default:
                    worldCanvas.enabled = false;
                    break;
            }
        }

        private void BuildFurnace()
        {
            heatFrame = MakeImage("Moldura", transform, new Vector2(224, 24), Frame);
            var track = MakeImage("Trilho", heatFrame.transform, new Vector2(216, 16), Track);
            heatFill = MakeImage("Temperatura", track.transform, new Vector2(216, 16), Ember);
            // Image usa o sprite para gerar a geometria recortada do preenchimento.
            gaugeSprite = MakeSprite(Texture2D.whiteTexture);
            heatFill.sprite = gaugeSprite;
            heatFill.type = Image.Type.Filled;
            heatFill.fillMethod = Image.FillMethod.Horizontal;
            heatFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            heatIdealZone = MakeImage("Faixa ideal", track.transform, Vector2.zero, Ideal).rectTransform;
            // Faz as bordas da faixa coincidirem exatamente com as temperaturas normalizadas.
            heatIdealZone.offsetMin = heatIdealZone.offsetMax = Vector2.zero;
        }

        private void BuildAnvil()
        {
            if (anvilSlider == null)
            {
                var frame = MakeImage("Moldura", transform, new Vector2(224, 20), Frame);
                var rail = MakeImage("Trilho", frame.transform, new Vector2(216, 12), Track);
                anvilIdealZone = MakeImage("Perfect", rail.transform, new Vector2(216 * 0.16f, 12), Ideal);
                var pointer = MakeImage("Ponteiro", rail.transform, new Vector2(6, 24), Color.white);
                anvilSlider = frame.gameObject.AddComponent<Slider>();
                anvilSlider.transition = Selectable.Transition.None;
                anvilSlider.interactable = false;
                anvilSlider.handleRect = pointer.rectTransform;
                anvilSlider.targetGraphic = pointer;
            }
            anvilSlider.minValue = 0f;
            anvilSlider.maxValue = 1f;
            anvilSlider.wholeNumbers = false;
            if (anvilIdealZone != null) anvilIdealZone.color = Ideal;
        }

        private void BuildTank()
        {
            // Um sprite em anel mantém o centro transparente em todos os ângulos da têmpera.
            const int size = 64;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - size / 2f;
                float dy = y + 0.5f - size / 2f;
                float r2 = dx * dx + dy * dy;
                if (r2 <= 31f * 31f && r2 >= 21f * 21f) pixels[y * size + x] = Color.white;
            }
            ringTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            ringTexture.filterMode = FilterMode.Point;
            ringTexture.wrapMode = TextureWrapMode.Clamp;
            ringTexture.SetPixels32(pixels);
            ringTexture.Apply(false, true);
            gaugeSprite = MakeSprite(ringTexture);
            var track = MakeImage("Anel", transform, new Vector2(52, 52), Frame);
            track.sprite = gaugeSprite;
            quenchFill = MakeImage("Imersão", track.transform, new Vector2(52, 52), new Color32(103, 222, 231, 255));
            quenchFill.sprite = gaugeSprite;
            quenchFill.type = Image.Type.Filled;
            quenchFill.fillMethod = Image.FillMethod.Radial360;
            quenchFill.fillOrigin = (int)Image.Origin360.Top;
            quenchFill.fillClockwise = true;
        }

        private static Sprite MakeSprite(Texture2D texture) => Sprite.Create(texture,
            new Rect(0, 0, texture.width, texture.height), Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect);

        private static Image MakeImage(string title, Transform parent, Vector2 size, Color color)
        {
            var image = new GameObject(title, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.rectTransform.sizeDelta = size;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private void OnDisable()
        {
            if (worldCanvas != null) worldCanvas.enabled = false;
        }

        private void OnDestroy()
        {
            if (gaugeSprite != null) Destroy(gaugeSprite);
            if (ringTexture != null) Destroy(ringTexture);
        }
    }
}
