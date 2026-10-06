using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MasterSmith
{
    [RequireComponent(typeof(UnityEngine.UI.Button), typeof(RectTransform))]
    public sealed class PixelButtonJuice : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerDownHandler,
        IPointerUpHandler,
        ISelectHandler,
        IDeselectHandler,
        ISubmitHandler
    {
        private sealed class Spark
        {
            public RectTransform Rect;
            public UnityEngine.UI.Image Image;
            public Vector2 Velocity;
            public float Age;
            public float Lifetime;
        }

        [Header("Movement")]
        [SerializeField] private float hoverScale = 1.05f;
        [SerializeField] private float pressedOffsetY = -3f;
        [SerializeField] private float animationSpeed = 15f;
        [SerializeField] private float pulseAmount = 0.008f;
        [SerializeField] private float pulseSpeed = 5.5f;

        [Header("Sprite States")]
        [SerializeField] private string spriteSheetResourcePath = "MasterSmith/UI/ForgeButtonStates";

        [Header("Forge Palette")]
        [SerializeField] private Color darkOak = new Color32(68, 39, 27, 255);
        [SerializeField] private Color forgedIron = new Color32(49, 52, 57, 255);
        [SerializeField] private Color hotIron = new Color32(255, 105, 25, 255);
        [SerializeField] private Color steelRivet = new Color32(154, 164, 170, 255);
        [SerializeField] private Color dullRust = new Color32(91, 75, 64, 255);
        [SerializeField] private Color normalText = new Color32(244, 226, 188, 255);
        [SerializeField] private Color pressedText = new Color32(255, 215, 0, 255);
        [SerializeField, Range(0.1f, 1f)] private float disabledAlpha = 0.60f;

        [Header("Sparks")]
        [SerializeField, Range(4, 24)] private int sparkPoolSize = 12;
        [SerializeField, Range(0.03f, 0.5f)] private float sparkInterval = 0.11f;

        private readonly List<UnityEngine.UI.Image> frameImages = new List<UnityEngine.UI.Image>();
        private readonly List<UnityEngine.UI.Image> rivetImages = new List<UnityEngine.UI.Image>();
        private readonly List<Spark> sparks = new List<Spark>();
        private UnityEngine.UI.Button button;
        private UnityEngine.UI.Image baseImage;
        private CanvasGroup canvasGroup;
        private RectTransform buttonRect;
        private RectTransform sparkRoot;
        private TMPro.TextMeshProUGUI label;
        private MainMenuManager menuManager;
        private Sprite normalSprite;
        private Sprite hoverSprite;
        private Sprite pressedSprite;
        private Sprite disabledSprite;
        private Vector2 originalPosition;
        private Vector3 originalScale;
        private bool usesStateSprites;
        private bool pointerOver;
        private bool pointerDown;
        private bool selected;
        private bool cached;
        private bool built;
        private bool lastInteractable;
        private float nextSparkTime;

        public bool IsButtonInteractable
        {
            get { return button != null && button.IsInteractable(); }
        }

        private void Awake()
        {
            CacheComponents();
            BuildVisuals();
            lastInteractable = button.IsInteractable();
            ApplyStateInstantly(lastInteractable);
        }

        private void CacheComponents()
        {
            if (cached)
            {
                return;
            }

            button = GetComponent<UnityEngine.UI.Button>();
            baseImage = GetComponent<UnityEngine.UI.Image>();
            buttonRect = GetComponent<RectTransform>();
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            originalPosition = buttonRect.anchoredPosition;
            originalScale = transform.localScale;
            cached = true;
        }

        public void Configure(MainMenuManager manager)
        {
            CacheComponents();
            menuManager = manager;
            BuildVisuals();
            lastInteractable = button.IsInteractable();
            ApplyStateInstantly(lastInteractable);
        }

        private void Update()
        {
            bool interactable = button != null && button.IsInteractable();
            if (interactable != lastInteractable)
            {
                lastInteractable = interactable;
                if (!interactable)
                {
                    pointerDown = false;
                    pointerOver = false;
                    if (menuManager != null)
                    {
                        menuManager.SetCursorOverButton(this, false);
                    }
                }
            }

            float delta = Time.unscaledDeltaTime;
            bool highlighted = interactable && (pointerOver || selected);
            float pulse = highlighted && !pointerDown
                ? 1f + Mathf.Sin(Time.unscaledTime * pulseSpeed) * pulseAmount
                : 1f;
            Vector3 targetScale = originalScale;
            if (pointerDown && interactable)
            {
                targetScale = Vector3.Scale(originalScale, new Vector3(1.025f, 0.94f, 1f));
            }
            else if (highlighted)
            {
                targetScale = originalScale * hoverScale * pulse;
                targetScale.z = 1f;
            }

            transform.localScale = Vector3.Lerp(transform.localScale, targetScale, 1f - Mathf.Exp(-animationSpeed * delta));
            Vector2 targetPosition = originalPosition + (pointerDown && interactable ? new Vector2(0f, pressedOffsetY) : Vector2.zero);
            Vector2 position = Vector2.Lerp(buttonRect.anchoredPosition, targetPosition, 1f - Mathf.Exp(-animationSpeed * delta));
            buttonRect.anchoredPosition = new Vector2(Mathf.Round(position.x), Mathf.Round(position.y));

            Color targetWood = interactable ? darkOak : dullRust;
            Color targetFrame = !interactable ? dullRust : highlighted ? hotIron : forgedIron;
            Color targetLabel = pointerDown && interactable ? pressedText : normalText;
            if (baseImage != null)
            {
                if (usesStateSprites)
                {
                    Sprite targetSprite = !interactable
                        ? disabledSprite
                        : pointerDown
                            ? pressedSprite
                            : highlighted
                                ? hoverSprite
                                : normalSprite;
                    if (baseImage.sprite != targetSprite)
                    {
                        baseImage.sprite = targetSprite;
                    }

                    baseImage.color = Color.white;
                }
                else
                {
                    baseImage.color = Color.Lerp(baseImage.color, targetWood, 1f - Mathf.Exp(-animationSpeed * delta));
                }
            }

            for (int i = 0; i < frameImages.Count; i++)
            {
                frameImages[i].color = Color.Lerp(frameImages[i].color, targetFrame, 1f - Mathf.Exp(-animationSpeed * delta));
            }

            for (int i = 0; i < rivetImages.Count; i++)
            {
                Color targetRivet = !interactable ? dullRust : highlighted ? Color.Lerp(steelRivet, hotIron, 0.52f) : steelRivet;
                rivetImages[i].color = Color.Lerp(rivetImages[i].color, targetRivet, 1f - Mathf.Exp(-animationSpeed * delta));
            }

            if (label != null)
            {
                label.color = Color.Lerp(label.color, targetLabel, 1f - Mathf.Exp(-animationSpeed * delta));
            }

            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, interactable ? 1f : disabledAlpha, delta * 4f);
            if (highlighted && !pointerDown && Time.unscaledTime >= nextSparkTime)
            {
                EmitSparks(2);
                nextSparkTime = Time.unscaledTime + sparkInterval;
            }

            UpdateSparks(delta);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!button.IsInteractable())
            {
                return;
            }

            pointerOver = true;
            nextSparkTime = 0f;
            EmitSparks(4);
            if (menuManager != null)
            {
                menuManager.SetCursorOverButton(this, true);
                menuManager.PlayHoverSfx();
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            pointerOver = false;
            pointerDown = false;
            if (menuManager != null)
            {
                menuManager.SetCursorPressed(this, false);
                menuManager.SetCursorOverButton(this, false);
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!button.IsInteractable())
            {
                return;
            }

            pointerDown = true;
            EmitSparks(5);
            if (menuManager != null)
            {
                menuManager.SetCursorPressed(this, true);
                menuManager.PlayClickSfx(this);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            pointerDown = false;
            if (menuManager != null)
            {
                menuManager.SetCursorPressed(this, false);
            }
        }

        public void OnSelect(BaseEventData eventData)
        {
            selected = true;
            if (!pointerOver && button.IsInteractable() && menuManager != null)
            {
                menuManager.PlayHoverSfx();
            }
        }

        public void OnDeselect(BaseEventData eventData)
        {
            selected = false;
            pointerDown = false;
        }

        public void OnSubmit(BaseEventData eventData)
        {
            if (!button.IsInteractable())
            {
                return;
            }

            if (menuManager != null)
            {
                menuManager.PlayClickSfx(this);
            }

            StartCoroutine(KeyboardPress());
        }

        private IEnumerator KeyboardPress()
        {
            pointerDown = true;
            EmitSparks(5);
            yield return new WaitForSecondsRealtime(0.09f);
            pointerDown = false;
        }

        private void BuildVisuals()
        {
            CacheComponents();
            if (built)
            {
                return;
            }

            built = true;
            button.transition = UnityEngine.UI.Selectable.Transition.None;
            usesStateSprites = LoadStateSprites();
            if (baseImage != null)
            {
                if (usesStateSprites)
                {
                    baseImage.sprite = normalSprite;
                    baseImage.type = UnityEngine.UI.Image.Type.Sliced;
                    baseImage.preserveAspect = false;
                    baseImage.fillCenter = true;
                    baseImage.color = Color.white;
                }
                else
                {
                    baseImage.color = darkOak;
                }
            }

            label = GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
            if (label != null)
            {
                label.fontStyle |= FontStyles.Bold;
                label.outlineWidth = 0.18f;
                label.outlineColor = new Color32(18, 11, 10, 255);
                label.extraPadding = true;
                label.overflowMode = TextOverflowModes.Overflow;
            }

            if (!usesStateSprites)
            {
                GameObject decoration = CreateRect("ForgeDecoration", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                decoration.transform.SetAsFirstSibling();
                CreateWoodGrain(decoration.transform);
                CreateIronFrame(decoration.transform);
                CreateRivets(decoration.transform);
            }

            GameObject sparksObject = CreateRect("ButtonSparks", transform, Vector2.zero, Vector2.one, new Vector2(-18f, -18f), new Vector2(18f, 18f));
            sparkRoot = sparksObject.GetComponent<RectTransform>();
            int labelIndex = label != null ? label.transform.GetSiblingIndex() : transform.childCount - 1;
            sparkRoot.SetSiblingIndex(Mathf.Max(1, labelIndex));
            BuildSparkPool();
        }

        private bool LoadStateSprites()
        {
            Sprite[] sprites = Resources.LoadAll<Sprite>(spriteSheetResourcePath);
            for (int i = 0; i < sprites.Length; i++)
            {
                switch (sprites[i].name)
                {
                    case "ForgeButton_Normal":
                        normalSprite = sprites[i];
                        break;
                    case "ForgeButton_Hover":
                        hoverSprite = sprites[i];
                        break;
                    case "ForgeButton_Pressed":
                        pressedSprite = sprites[i];
                        break;
                    case "ForgeButton_Disabled":
                        disabledSprite = sprites[i];
                        break;
                }
            }

            return normalSprite != null && hoverSprite != null && pressedSprite != null && disabledSprite != null;
        }

        private void CreateWoodGrain(Transform parent)
        {
            Color grain = new Color32(118, 68, 39, 54);
            AddImage("WoodGrainTop", parent, new Vector2(0.08f, 0.67f), new Vector2(0.92f, 0.71f), Vector2.zero, Vector2.zero, grain);
            AddImage("WoodGrainMiddle", parent, new Vector2(0.15f, 0.46f), new Vector2(0.78f, 0.49f), Vector2.zero, Vector2.zero, grain);
            AddImage("WoodGrainBottom", parent, new Vector2(0.05f, 0.25f), new Vector2(0.88f, 0.28f), Vector2.zero, Vector2.zero, grain);
        }

        private void CreateIronFrame(Transform parent)
        {
            frameImages.Add(AddImage("IronTop", parent, new Vector2(0f, 0.84f), Vector2.one, Vector2.zero, Vector2.zero, forgedIron));
            frameImages.Add(AddImage("IronBottom", parent, Vector2.zero, new Vector2(1f, 0.16f), Vector2.zero, Vector2.zero, forgedIron));
            frameImages.Add(AddImage("IronLeft", parent, Vector2.zero, new Vector2(0.035f, 1f), Vector2.zero, Vector2.zero, forgedIron));
            frameImages.Add(AddImage("IronRight", parent, new Vector2(0.965f, 0f), Vector2.one, Vector2.zero, Vector2.zero, forgedIron));
        }

        private void CreateRivets(Transform parent)
        {
            rivetImages.Add(AddImage("RivetTL", parent, new Vector2(0.025f, 0.70f), new Vector2(0.075f, 0.92f), Vector2.zero, Vector2.zero, steelRivet));
            rivetImages.Add(AddImage("RivetTR", parent, new Vector2(0.925f, 0.70f), new Vector2(0.975f, 0.92f), Vector2.zero, Vector2.zero, steelRivet));
            rivetImages.Add(AddImage("RivetBL", parent, new Vector2(0.025f, 0.08f), new Vector2(0.075f, 0.30f), Vector2.zero, Vector2.zero, steelRivet));
            rivetImages.Add(AddImage("RivetBR", parent, new Vector2(0.925f, 0.08f), new Vector2(0.975f, 0.30f), Vector2.zero, Vector2.zero, steelRivet));
        }

        private void BuildSparkPool()
        {
            for (int i = 0; i < sparkPoolSize; i++)
            {
                GameObject sparkObject = CreateRect("Spark_" + i.ToString("00"), sparkRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                RectTransform rect = sparkObject.GetComponent<RectTransform>();
                rect.sizeDelta = new Vector2(5f, 5f);
                UnityEngine.UI.Image image = sparkObject.AddComponent<UnityEngine.UI.Image>();
                image.color = new Color(1f, 0.45f, 0.05f, 0f);
                image.raycastTarget = false;
                sparks.Add(new Spark { Rect = rect, Image = image, Age = 1f, Lifetime = 0f });
            }
        }

        private void EmitSparks(int amount)
        {
            if (!button.IsInteractable())
            {
                return;
            }

            for (int emitted = 0; emitted < amount; emitted++)
            {
                Spark spark = FindAvailableSpark();
                if (spark == null)
                {
                    return;
                }

                float width = Mathf.Max(160f, buttonRect.rect.width);
                float height = Mathf.Max(56f, buttonRect.rect.height);
                bool horizontalEdge = Random.value > 0.45f;
                Vector2 position;
                Vector2 outward;
                if (horizontalEdge)
                {
                    float side = Random.value > 0.5f ? 1f : -1f;
                    position = new Vector2(Random.Range(-width * 0.45f, width * 0.45f), side * height * 0.48f);
                    outward = new Vector2(Random.Range(-0.3f, 0.3f), side);
                }
                else
                {
                    float side = Random.value > 0.5f ? 1f : -1f;
                    position = new Vector2(side * width * 0.48f, Random.Range(-height * 0.35f, height * 0.35f));
                    outward = new Vector2(side, Random.Range(0.15f, 0.8f));
                }

                spark.Rect.anchoredPosition = new Vector2(Mathf.Round(position.x), Mathf.Round(position.y));
                float size = Random.Range(3f, 7f);
                spark.Rect.sizeDelta = new Vector2(size, size * Random.Range(0.55f, 1.25f));
                spark.Velocity = outward.normalized * Random.Range(50f, 105f) + Vector2.up * Random.Range(20f, 55f);
                spark.Age = 0f;
                spark.Lifetime = Random.Range(0.22f, 0.48f);
                spark.Image.color = new Color32(255, (byte)Random.Range(105, 205), 28, 255);
            }
        }

        private Spark FindAvailableSpark()
        {
            for (int i = 0; i < sparks.Count; i++)
            {
                if (sparks[i].Age >= sparks[i].Lifetime)
                {
                    return sparks[i];
                }
            }

            return null;
        }

        private void UpdateSparks(float delta)
        {
            for (int i = 0; i < sparks.Count; i++)
            {
                Spark spark = sparks[i];
                if (spark.Age >= spark.Lifetime)
                {
                    Color hidden = spark.Image.color;
                    hidden.a = 0f;
                    spark.Image.color = hidden;
                    continue;
                }

                spark.Age += delta;
                spark.Velocity += Vector2.down * 95f * delta;
                Vector2 position = spark.Rect.anchoredPosition + spark.Velocity * delta;
                spark.Rect.anchoredPosition = new Vector2(Mathf.Round(position.x), Mathf.Round(position.y));
                spark.Rect.Rotate(0f, 0f, 180f * delta);
                Color color = spark.Image.color;
                color.a = Mathf.Clamp01(1f - spark.Age / spark.Lifetime);
                spark.Image.color = color;
            }
        }

        private void ApplyStateInstantly(bool interactable)
        {
            transform.localScale = originalScale;
            buttonRect.anchoredPosition = originalPosition;
            canvasGroup.alpha = interactable ? 1f : disabledAlpha;
            if (baseImage != null)
            {
                if (usesStateSprites)
                {
                    baseImage.sprite = interactable ? normalSprite : disabledSprite;
                    baseImage.color = Color.white;
                }
                else
                {
                    baseImage.color = interactable ? darkOak : dullRust;
                }
            }

            for (int i = 0; i < frameImages.Count; i++)
            {
                frameImages[i].color = interactable ? forgedIron : dullRust;
            }
        }

        private static GameObject CreateRect(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            rect.localScale = Vector3.one;
            return gameObject;
        }

        private static UnityEngine.UI.Image AddImage(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            Color color)
        {
            GameObject gameObject = CreateRect(name, parent, anchorMin, anchorMax, offsetMin, offsetMax);
            UnityEngine.UI.Image image = gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private void OnDisable()
        {
            pointerOver = false;
            pointerDown = false;
            selected = false;
            if (buttonRect != null)
            {
                buttonRect.anchoredPosition = originalPosition;
            }

            if (menuManager != null)
            {
                menuManager.SetCursorPressed(this, false);
                menuManager.SetCursorOverButton(this, false);
            }

            transform.localScale = originalScale;
        }
    }
}
