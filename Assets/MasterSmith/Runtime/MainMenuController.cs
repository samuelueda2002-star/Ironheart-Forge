using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace MasterSmith
{
    internal static class MasterSmithTheme
    {
        public static readonly Color Background = new Color32(24, 16, 18, 255);
        public static readonly Color Panel = new Color32(49, 32, 29, 245);
        public static readonly Color PanelLight = new Color32(70, 44, 35, 255);
        public static readonly Color Ember = new Color32(218, 91, 45, 255);
        public static readonly Color Gold = new Color32(235, 180, 72, 255);
        public static readonly Color Cream = new Color32(244, 226, 188, 255);
        public static readonly Color Muted = new Color32(185, 157, 124, 255);
        public static readonly Color Danger = new Color32(190, 55, 45, 255);
        public static readonly Color Success = new Color32(84, 170, 105, 255);
    }

    internal static class MasterSmithUI
    {
        public static UnityEngine.Canvas CreateCanvas(string name)
        {
            GameObject canvasObject = new GameObject(name, typeof(RectTransform));
            UnityEngine.Canvas canvas = canvasObject.AddComponent<UnityEngine.Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;

            UnityEngine.UI.CanvasScaler scaler = canvasObject.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() != null)
            {
                return;
            }

            new GameObject(
                "EventSystem",
                typeof(UnityEngine.EventSystems.EventSystem),
                typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
        }

        public static GameObject CreatePanel(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            Color color)
        {
            GameObject gameObject = CreateObject(name, parent);
            SetRect(gameObject.GetComponent<RectTransform>(), anchorMin, anchorMax, offsetMin, offsetMax);
            UnityEngine.UI.Image image = gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = color;
            image.raycastTarget = false;
            return gameObject;
        }

        public static UnityEngine.UI.RawImage CreateRawImage(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            Texture texture,
            UnityEngine.UI.AspectRatioFitter.AspectMode aspectMode)
        {
            GameObject gameObject = CreateObject(name, parent);
            SetRect(gameObject.GetComponent<RectTransform>(), anchorMin, anchorMax, offsetMin, offsetMax);
            UnityEngine.UI.RawImage image = gameObject.AddComponent<UnityEngine.UI.RawImage>();
            image.texture = texture;
            image.color = Color.white;
            image.raycastTarget = false;

            UnityEngine.UI.AspectRatioFitter fitter = gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            fitter.aspectMode = aspectMode;
            fitter.aspectRatio = texture != null ? texture.width / (float)texture.height : 16f / 9f;

            return image;
        }

        public static TMPro.TextMeshProUGUI CreateText(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            string value,
            float fontSize,
            Color color,
            TMPro.TextAlignmentOptions alignment = TMPro.TextAlignmentOptions.Left)
        {
            GameObject gameObject = CreateObject(name, parent);
            SetRect(gameObject.GetComponent<RectTransform>(), anchorMin, anchorMax, offsetMin, offsetMax);
            TMPro.TextMeshProUGUI text = gameObject.AddComponent<TMPro.TextMeshProUGUI>();
            text.text = value;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.enableWordWrapping = true;
            text.overflowMode = TMPro.TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
            text.margin = new Vector4(8f, 4f, 8f, 4f);
            if (TMPro.TMP_Settings.defaultFontAsset != null)
            {
                text.font = TMPro.TMP_Settings.defaultFontAsset;
            }

            return text;
        }

        public static UnityEngine.UI.Button CreateButton(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            string label,
            Color color,
            out TMPro.TextMeshProUGUI labelText)
        {
            GameObject gameObject = CreateObject(name, parent);
            SetRect(gameObject.GetComponent<RectTransform>(), anchorMin, anchorMax, offsetMin, offsetMax);
            UnityEngine.UI.Image image = gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = color;
            image.raycastTarget = true;

            UnityEngine.UI.Button button = gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            UnityEngine.UI.ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.08f, 1.02f, 1f);
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.35f, 0.35f, 0.35f, 0.8f);
            colors.colorMultiplier = 1f;
            button.colors = colors;

            labelText = CreateText(
                "Label",
                gameObject.transform,
                Vector2.zero,
                Vector2.one,
                new Vector2(12f, 6f),
                new Vector2(-12f, -6f),
                label,
                28f,
                MasterSmithTheme.Cream,
                TMPro.TextAlignmentOptions.Center);
            labelText.fontStyle = TMPro.FontStyles.Bold;
            return button;
        }

        public static UnityEngine.UI.Slider CreateGauge(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            out UnityEngine.UI.Image fill,
            out RectTransform targetBand,
            out RectTransform marker)
        {
            GameObject root = CreateObject(name, parent);
            SetRect(root.GetComponent<RectTransform>(), anchorMin, anchorMax, offsetMin, offsetMax);

            GameObject background = CreatePanel(
                "Background", root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color32(26, 20, 21, 255));
            background.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            GameObject fillArea = CreateObject("Fill Area", root.transform);
            SetRect(fillArea.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(6f, 6f), new Vector2(-6f, -6f));
            GameObject fillObject = CreatePanel(
                "Fill", fillArea.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                MasterSmithTheme.Ember);
            fill = fillObject.GetComponent<UnityEngine.UI.Image>();

            GameObject target = CreatePanel(
                "Target Band", root.transform, new Vector2(0.68f, 0f), new Vector2(0.78f, 1f),
                new Vector2(0f, 3f), new Vector2(0f, -3f), new Color32(235, 180, 72, 95));
            targetBand = target.GetComponent<RectTransform>();

            GameObject markerObject = CreatePanel(
                "Timing Marker", root.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f),
                new Vector2(-5f, -5f), new Vector2(5f, 5f), MasterSmithTheme.Cream);
            marker = markerObject.GetComponent<RectTransform>();
            markerObject.SetActive(false);

            UnityEngine.UI.Slider slider = root.AddComponent<UnityEngine.UI.Slider>();
            slider.fillRect = fillObject.GetComponent<RectTransform>();
            slider.targetGraphic = background.GetComponent<UnityEngine.UI.Image>();
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.interactable = false;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            return slider;
        }

        public static GameObject CreateObject(string name, Transform parent)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);
            return gameObject;
        }

        public static void SetRect(
            RectTransform rect,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = (anchorMin + anchorMax) * 0.5f;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            rect.localScale = Vector3.one;
        }
    }

    internal static class MasterSmithAudio
    {
        public static void EnsureMusic()
        {
            GameObject musicObject = GameObject.Find("MasterSmithMusic");
            if (musicObject == null)
            {
                musicObject = new GameObject("MasterSmithMusic");
            }

            Object.DontDestroyOnLoad(musicObject);
            EnsureSingleAudioListener(musicObject);
            // A música do menu persiste quando a câmera da oficina entra na cena.
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;

            AudioSource source = musicObject.GetComponent<AudioSource>();
            if (source != null)
            {
                return;
            }

            AudioClip clip = Resources.Load<AudioClip>("MasterSmith/Audio/Hearthside_Title_Theme");
            if (clip == null)
            {
                clip = Resources.Load<AudioClip>("MasterSmith/Audio/Morning_at_the_Anvil");
            }
            if (clip == null)
            {
                return;
            }

            source = musicObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = false;
            source.volume = 0.32f;
            source.Play();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            var host = GameObject.Find("MasterSmithMusic");
            if (host != null) EnsureSingleAudioListener(host);
        }

        /// <summary>
        /// Mantem um unico AudioListener persistente entre todas as cenas.
        /// Listeners encontrados em cameras ou objetos antigos sao desativados
        /// imediatamente e removidos no fim do frame.
        /// </summary>
        private static void EnsureSingleAudioListener(GameObject host)
        {
            AudioListener primaryListener = host.GetComponent<AudioListener>();
            if (primaryListener == null)
            {
                primaryListener = host.AddComponent<AudioListener>();
            }

            primaryListener.enabled = true;

            AudioListener[] listeners = Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include);

            foreach (AudioListener listener in listeners)
            {
                if (listener == null || listener == primaryListener)
                {
                    continue;
                }

                listener.enabled = false;
                Object.Destroy(listener);
            }
        }
    }

    public sealed class ForgeHoldInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool IsHeld { get; private set; }

        public void OnPointerDown(PointerEventData eventData)
        {
            IsHeld = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            IsHeld = false;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            IsHeld = false;
        }

        public void ResetState()
        {
            IsHeld = false;
        }
    }

    public sealed class MainMenuController : MonoBehaviour
    {
        internal const string GameplaySceneName = "GameplayScene";
        private const string GameTitle = "IronHeart Forge";
        private MainMenuManager menuManager;

        internal static void LoadGameplayScene()
        {
            SceneManager.LoadScene(GameplaySceneName, LoadSceneMode.Single);
        }

        private void Awake()
        {
            MasterSmithAudio.EnsureMusic();
            BuildInterface();
        }

        private void BuildInterface()
        {
            MasterSmithUI.EnsureEventSystem();
            UnityEngine.Canvas canvas = MasterSmithUI.CreateCanvas("MainMenuCanvas");

            Texture2D titleTexture = Resources.Load<Texture2D>("MasterSmith/Art/MenuBackground");
            if (titleTexture == null)
            {
                titleTexture = Resources.Load<Texture2D>("MasterSmith/Art/TitleScreen");
            }

            Texture2D logoTexture = Resources.Load<Texture2D>("MasterSmith/Art/IronheartForgeLogo");

            CreateCroppedBackground("TitleBackground", canvas.transform, titleTexture, Vector2.zero, Vector2.one);

            MasterSmithUI.CreatePanel(
                "BackgroundShade", canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color32(10, 10, 20, 58));

            GameObject emberRootObject = new GameObject("EmberParticleSystem", typeof(RectTransform));
            emberRootObject.transform.SetParent(canvas.transform, false);
            RectTransform emberRoot = emberRootObject.GetComponent<RectTransform>();
            MasterSmithUI.SetRect(emberRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            if (logoTexture != null)
            {
                GameObject logoContainer = MasterSmithUI.CreateObject("IronheartForgeLogoContainer", canvas.transform);
                MasterSmithUI.SetRect(
                    logoContainer.GetComponent<RectTransform>(),
                    new Vector2(0.01f, 0.585f),
                    new Vector2(0.425f, 0.965f),
                    Vector2.zero,
                    Vector2.zero);
                MasterSmithUI.CreateRawImage(
                    "IronheartForgeLogo",
                    logoContainer.transform,
                    Vector2.zero,
                    Vector2.one,
                    Vector2.zero,
                    Vector2.zero,
                    logoTexture,
                    UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent);
            }
            else
            {
                TMPro.TextMeshProUGUI fallbackTitle = MasterSmithUI.CreateText(
                    "IronheartForgeFallbackTitle",
                    canvas.transform,
                    new Vector2(0.02f, 0.64f),
                    new Vector2(0.415f, 0.91f),
                    Vector2.zero,
                    Vector2.zero,
                    GameTitle,
                    54f,
                    MasterSmithTheme.Gold,
                    TMPro.TextAlignmentOptions.Center);
                fallbackTitle.fontStyle = TMPro.FontStyles.Bold;
            }

            UnityEngine.UI.Button playButton = CreateMenuButton(canvas.transform, "PlayButton", "Start", 0.52f, MasterSmithTheme.Ember);
            UnityEngine.UI.Button continueButton = CreateMenuButton(canvas.transform, "ContinueButton", "CONTINUAR", 0.43f, new Color32(86, 57, 44, 255));
            UnityEngine.UI.Button optionsButton = CreateMenuButton(canvas.transform, "OptionsButton", "OPÇÕES", 0.34f, new Color32(86, 57, 44, 255));
            UnityEngine.UI.Button creditsButton = CreateMenuButton(canvas.transform, "CreditsButton", "CRÉDITOS", 0.25f, new Color32(86, 57, 44, 255));
            UnityEngine.UI.Button quitButton = CreateMenuButton(canvas.transform, "QuitButton", "SAIR", 0.16f, new Color32(62, 43, 40, 255));

            MasterSmithUI.CreateText(
                "Version", canvas.transform, new Vector2(0.025f, 0.025f), new Vector2(0.3f, 0.075f),
                Vector2.zero, Vector2.zero,
                GameTitle + "  •  v0.1.0",
                16f, MasterSmithTheme.Muted, TMPro.TextAlignmentOptions.Left);

            UnityEngine.UI.Slider masterSlider;
            UnityEngine.UI.Slider musicSlider;
            UnityEngine.UI.Slider sfxSlider;
            TMPro.TMP_Dropdown resolutionDropdown;
            UnityEngine.UI.Toggle fullscreenToggle;
            UnityEngine.UI.Button applyOptionsButton;
            UnityEngine.UI.Button closeOptionsButton;
            GameObject optionsPanel = BuildOptionsPanel(
                canvas.transform,
                out masterSlider,
                out musicSlider,
                out sfxSlider,
                out resolutionDropdown,
                out fullscreenToggle,
                out applyOptionsButton,
                out closeOptionsButton);

            UnityEngine.UI.Button closeCreditsButton;
            GameObject creditsPanel = BuildCreditsPanel(canvas.transform, out closeCreditsButton);

            GameObject fadeObject = MasterSmithUI.CreatePanel(
                "SceneFade", canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                Color.black);
            UnityEngine.UI.Image fadeImage = fadeObject.GetComponent<UnityEngine.UI.Image>();
            fadeImage.raycastTarget = true;
            CanvasGroup fadeGroup = fadeObject.AddComponent<CanvasGroup>();
            fadeGroup.alpha = 1f;
            fadeGroup.blocksRaycasts = true;

            menuManager = GetComponent<MainMenuManager>();
            if (menuManager == null)
            {
                menuManager = gameObject.AddComponent<MainMenuManager>();
            }

            GameObject musicObject = GameObject.Find("MasterSmithMusic");
            AudioSource musicSource = musicObject != null ? musicObject.GetComponent<AudioSource>() : null;
            menuManager.ConfigureRuntime(
                playButton,
                continueButton,
                optionsButton,
                creditsButton,
                quitButton,
                fadeGroup,
                optionsPanel,
                creditsPanel,
                masterSlider,
                musicSlider,
                sfxSlider,
                resolutionDropdown,
                fullscreenToggle,
                applyOptionsButton,
                closeOptionsButton,
                closeCreditsButton,
                musicSource);

            MainMenuJuice juice = GetComponent<MainMenuJuice>();
            if (juice == null)
            {
                juice = gameObject.AddComponent<MainMenuJuice>();
            }

            juice.ConfigureRuntime(emberRoot);
        }

        private static UnityEngine.UI.Button CreateMenuButton(Transform parent, string name, string label, float centerY, Color color)
        {
            TMPro.TextMeshProUGUI buttonLabel;
            UnityEngine.UI.Button button = MasterSmithUI.CreateButton(
                name,
                parent,
                new Vector2(0.075f, centerY - 0.035f),
                new Vector2(0.36f, centerY + 0.035f),
                Vector2.zero,
                Vector2.zero,
                label,
                color,
                out buttonLabel);
            buttonLabel.fontSize = 27f;
            return button;
        }

        private static UnityEngine.UI.RawImage CreateCroppedBackground(
            string name,
            Transform parent,
            Texture2D texture,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            GameObject imageObject = new GameObject(name, typeof(RectTransform));
            imageObject.transform.SetParent(parent, false);
            MasterSmithUI.SetRect(imageObject.GetComponent<RectTransform>(), anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            UnityEngine.UI.RawImage image = imageObject.AddComponent<UnityEngine.UI.RawImage>();
            image.texture = texture;
            image.color = Color.white;
            image.raycastTarget = false;
            image.uvRect = GetCoverUvRect(texture);
            return image;
        }

        private static Rect GetCoverUvRect(Texture2D texture)
        {
            if (texture == null)
            {
                return new Rect(0f, 0f, 1f, 1f);
            }

            const float targetAspect = 16f / 9f;
            float textureAspect = texture.width / (float)texture.height;
            if (textureAspect < targetAspect)
            {
                float visibleHeight = textureAspect / targetAspect;
                return new Rect(0f, (1f - visibleHeight) * 0.5f, 1f, visibleHeight);
            }

            float visibleWidth = targetAspect / textureAspect;
            return new Rect((1f - visibleWidth) * 0.5f, 0f, visibleWidth, 1f);
        }

        private static GameObject BuildOptionsPanel(
            Transform parent,
            out UnityEngine.UI.Slider masterSlider,
            out UnityEngine.UI.Slider musicSlider,
            out UnityEngine.UI.Slider sfxSlider,
            out TMPro.TMP_Dropdown resolutionDropdown,
            out UnityEngine.UI.Toggle fullscreenToggle,
            out UnityEngine.UI.Button applyButton,
            out UnityEngine.UI.Button closeButton)
        {
            GameObject panel = MasterSmithUI.CreatePanel(
                "OptionsPanel", parent, new Vector2(0.27f, 0.10f), new Vector2(0.73f, 0.90f),
                Vector2.zero, Vector2.zero, new Color32(38, 25, 23, 250));
            MasterSmithUI.CreateText(
                "OptionsTitle", panel.transform, new Vector2(0.08f, 0.87f), new Vector2(0.92f, 0.97f),
                Vector2.zero, Vector2.zero, "OPÇÕES DA OFICINA", 34f, MasterSmithTheme.Gold,
                TMPro.TextAlignmentOptions.Center);

            masterSlider = CreateLabeledSlider(panel.transform, "MasterVolume", "ÁUDIO PRINCIPAL", 0.73f);
            musicSlider = CreateLabeledSlider(panel.transform, "MusicVolume", "MÚSICA DE FUNDO", 0.59f);
            sfxSlider = CreateLabeledSlider(panel.transform, "SfxVolume", "EFEITOS SONOROS", 0.45f);

            MasterSmithUI.CreateText(
                "ResolutionLabel", panel.transform, new Vector2(0.10f, 0.31f), new Vector2(0.42f, 0.37f),
                Vector2.zero, Vector2.zero, "RESOLUÇÃO", 19f, MasterSmithTheme.Cream,
                TMPro.TextAlignmentOptions.MidlineLeft);
            resolutionDropdown = CreateResolutionDropdown(panel.transform);
            fullscreenToggle = CreateFullscreenToggle(panel.transform);

            TMPro.TextMeshProUGUI applyLabel;
            applyButton = MasterSmithUI.CreateButton(
                "ApplyOptionsButton", panel.transform, new Vector2(0.52f, 0.07f), new Vector2(0.90f, 0.16f),
                Vector2.zero, Vector2.zero, "APLICAR", MasterSmithTheme.Ember, out applyLabel);
            TMPro.TextMeshProUGUI closeLabel;
            closeButton = MasterSmithUI.CreateButton(
                "CloseOptionsButton", panel.transform, new Vector2(0.10f, 0.07f), new Vector2(0.48f, 0.16f),
                Vector2.zero, Vector2.zero, "VOLTAR", new Color32(76, 50, 42, 255), out closeLabel);
            panel.SetActive(false);
            return panel;
        }

        private static GameObject BuildCreditsPanel(Transform parent, out UnityEngine.UI.Button closeButton)
        {
            GameObject panel = MasterSmithUI.CreatePanel(
                "CreditsPanel", parent, new Vector2(0.30f, 0.20f), new Vector2(0.70f, 0.80f),
                Vector2.zero, Vector2.zero, new Color32(38, 25, 23, 250));
            MasterSmithUI.CreateText(
                "CreditsTitle", panel.transform, new Vector2(0.08f, 0.78f), new Vector2(0.92f, 0.93f),
                Vector2.zero, Vector2.zero, "CRÉDITOS", 38f, MasterSmithTheme.Gold,
                TMPro.TextAlignmentOptions.Center);
            MasterSmithUI.CreateText(
                "CreditsBody", panel.transform, new Vector2(0.10f, 0.28f), new Vector2(0.90f, 0.76f),
                Vector2.zero, Vector2.zero,
                "IRONHEART FORGE\n\nDesign e desenvolvimento indie\nArte e direção: oficina medieval em pixel art\nMúsica: Hearthside Title Theme\n\nObrigado por jogar.",
                22f, MasterSmithTheme.Cream, TMPro.TextAlignmentOptions.Center);
            TMPro.TextMeshProUGUI closeLabel;
            closeButton = MasterSmithUI.CreateButton(
                "CloseCreditsButton", panel.transform, new Vector2(0.28f, 0.09f), new Vector2(0.72f, 0.20f),
                Vector2.zero, Vector2.zero, "VOLTAR", new Color32(76, 50, 42, 255), out closeLabel);
            panel.SetActive(false);
            return panel;
        }

        private static UnityEngine.UI.Slider CreateLabeledSlider(Transform parent, string name, string label, float y)
        {
            MasterSmithUI.CreateText(
                name + "Label", parent, new Vector2(0.10f, y + 0.055f), new Vector2(0.90f, y + 0.115f),
                Vector2.zero, Vector2.zero, label, 19f, MasterSmithTheme.Cream,
                TMPro.TextAlignmentOptions.MidlineLeft);

            GameObject root = MasterSmithUI.CreatePanel(
                name + "Slider", parent, new Vector2(0.10f, y), new Vector2(0.90f, y + 0.045f),
                Vector2.zero, Vector2.zero, new Color32(24, 16, 18, 255));
            UnityEngine.UI.Slider slider = root.AddComponent<UnityEngine.UI.Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;

            GameObject fill = MasterSmithUI.CreatePanel(
                "Fill", root.transform, new Vector2(0.01f, 0.18f), new Vector2(0.99f, 0.82f),
                Vector2.zero, Vector2.zero, MasterSmithTheme.Ember);
            GameObject handle = MasterSmithUI.CreatePanel(
                "Handle", root.transform, new Vector2(0.48f, 0.02f), new Vector2(0.52f, 0.98f),
                Vector2.zero, Vector2.zero, MasterSmithTheme.Gold);
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.targetGraphic = handle.GetComponent<UnityEngine.UI.Image>();
            return slider;
        }

        private static TMPro.TMP_Dropdown CreateResolutionDropdown(Transform parent)
        {
            GameObject root = MasterSmithUI.CreatePanel(
                "ResolutionDropdown", parent, new Vector2(0.45f, 0.30f), new Vector2(0.90f, 0.38f),
                Vector2.zero, Vector2.zero, new Color32(70, 44, 35, 255));
            TMPro.TMP_Dropdown dropdown = root.AddComponent<TMPro.TMP_Dropdown>();
            TMPro.TextMeshProUGUI caption = MasterSmithUI.CreateText(
                "Label", root.transform, new Vector2(0.06f, 0.08f), new Vector2(0.84f, 0.92f),
                Vector2.zero, Vector2.zero, "1920 × 1080", 18f, MasterSmithTheme.Cream,
                TMPro.TextAlignmentOptions.MidlineLeft);
            MasterSmithUI.CreateText(
                "Arrow", root.transform, new Vector2(0.84f, 0.08f), new Vector2(0.96f, 0.92f),
                Vector2.zero, Vector2.zero, "▼", 18f, MasterSmithTheme.Gold,
                TMPro.TextAlignmentOptions.Center);

            GameObject template = MasterSmithUI.CreatePanel(
                "Template", root.transform, new Vector2(0f, -3.1f), new Vector2(1f, 0f),
                Vector2.zero, Vector2.zero, new Color32(45, 30, 28, 255));
            UnityEngine.UI.ScrollRect scrollRect = template.AddComponent<UnityEngine.UI.ScrollRect>();
            GameObject viewport = MasterSmithUI.CreatePanel(
                "Viewport", template.transform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color32(45, 30, 28, 255));
            viewport.AddComponent<UnityEngine.UI.Mask>().showMaskGraphic = false;
            GameObject content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(viewport.transform, false);
            RectTransform contentRect = content.GetComponent<RectTransform>();
            MasterSmithUI.SetRect(contentRect, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -180f), Vector2.zero);

            GameObject item = new GameObject("Item", typeof(RectTransform));
            item.transform.SetParent(content.transform, false);
            RectTransform itemRect = item.GetComponent<RectTransform>();
            MasterSmithUI.SetRect(itemRect, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -42f), Vector2.zero);
            UnityEngine.UI.Toggle itemToggle = item.AddComponent<UnityEngine.UI.Toggle>();
            UnityEngine.UI.Image itemBackground = item.AddComponent<UnityEngine.UI.Image>();
            itemBackground.color = new Color32(70, 44, 35, 255);
            TMPro.TextMeshProUGUI itemLabel = MasterSmithUI.CreateText(
                "Item Label", item.transform, new Vector2(0.06f, 0f), new Vector2(0.96f, 1f),
                Vector2.zero, Vector2.zero, "Resolução", 17f, MasterSmithTheme.Cream,
                TMPro.TextAlignmentOptions.MidlineLeft);
            itemToggle.targetGraphic = itemBackground;

            scrollRect.viewport = viewport.GetComponent<RectTransform>();
            scrollRect.content = contentRect;
            scrollRect.horizontal = false;
            dropdown.targetGraphic = root.GetComponent<UnityEngine.UI.Image>();
            dropdown.template = template.GetComponent<RectTransform>();
            dropdown.captionText = caption;
            dropdown.itemText = itemLabel;
            template.SetActive(false);
            return dropdown;
        }

        private static UnityEngine.UI.Toggle CreateFullscreenToggle(Transform parent)
        {
            GameObject root = new GameObject("FullscreenToggle", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            MasterSmithUI.SetRect(
                root.GetComponent<RectTransform>(), new Vector2(0.10f, 0.21f), new Vector2(0.90f, 0.28f),
                Vector2.zero, Vector2.zero);
            UnityEngine.UI.Toggle toggle = root.AddComponent<UnityEngine.UI.Toggle>();
            GameObject background = MasterSmithUI.CreatePanel(
                "Background", root.transform, new Vector2(0f, 0.12f), new Vector2(0.08f, 0.88f),
                Vector2.zero, Vector2.zero, new Color32(70, 44, 35, 255));
            GameObject checkmark = MasterSmithUI.CreatePanel(
                "Checkmark", background.transform, new Vector2(0.18f, 0.18f), new Vector2(0.82f, 0.82f),
                Vector2.zero, Vector2.zero, MasterSmithTheme.Ember);
            MasterSmithUI.CreateText(
                "Label", root.transform, new Vector2(0.11f, 0f), Vector2.one,
                Vector2.zero, Vector2.zero, "ECRÃ INTEIRO", 19f, MasterSmithTheme.Cream,
                TMPro.TextAlignmentOptions.MidlineLeft);
            toggle.targetGraphic = background.GetComponent<UnityEngine.UI.Image>();
            toggle.graphic = checkmark.GetComponent<UnityEngine.UI.Image>();
            return toggle;
        }
    }

    public class ForgeGameControllerBase : MonoBehaviour
    {
        private enum ForgeStage
        {
            BogIron,
            Order,
            Heating,
            Hammering,
            Reheating,
            Quenching,
            Results
        }

        private enum BogIronQtePhase
        {
            Purification,
            Compression,
            Quenching,
            Complete,
            Failed
        }

        private const float RoomTemperature = 20f;
        private const float OptimalTemperature = 850f;
        private const float TemperatureTolerance = 50f;
        private const float BurnTemperature = 1100f;
        private const int BogIronFinalStep = 11;
        private const int BogIronPurificationHits = 3;
        private const int BogIronCompressionHits = 4;
        private const float BogIronIdealQuenchDuration = 2.5f;
        private const float BogIronCrackDuration = 4.5f;
        private const float OptimalQuenchDuration = 3f;
        private const float CrackDuration = 5.5f;

        private static readonly string[] WeaponNames =
        {
            "Espada Larga de Ferro",
            "Adaga de Bronze",
            "Machado de Batalha de Aço"
        };

        private static readonly string[] MaterialNames =
        {
            "ferro",
            "bronze",
            "aço"
        };

        private static readonly string[] WeaponResourcePaths =
        {
            "MasterSmith/Art/Sword",
            "MasterSmith/Art/Dagger",
            "MasterSmith/Art/Axe"
        };

        private static readonly string[] BogIronStepNames =
        {
            "Minério bruto",
            "Minério consolidado",
            "Primeiros golpes",
            "Bloom rudimentar",
            "Bloom mais limpo",
            "Laterais modeladas",
            "Topo alisado",
            "Metal refinado",
            "Polimento — etapa 1",
            "Polimento — etapa 2",
            "Polimento final",
            "Lingote de ferro"
        };

        private static readonly Rect[] BogIronFrames =
        {
            new Rect(0.0361f, 0.4961f, 0.1431f, 0.2670f),
            new Rect(0.1951f, 0.4961f, 0.1417f, 0.2670f),
            new Rect(0.3472f, 0.4961f, 0.1361f, 0.2670f),
            new Rect(0.4972f, 0.4961f, 0.1375f, 0.2670f),
            new Rect(0.6465f, 0.4961f, 0.1375f, 0.2670f),
            new Rect(0.7993f, 0.4961f, 0.1431f, 0.2670f),
            new Rect(0.0361f, 0.0677f, 0.1431f, 0.2813f),
            new Rect(0.1958f, 0.0677f, 0.1410f, 0.2813f),
            new Rect(0.3472f, 0.0677f, 0.1375f, 0.2813f),
            new Rect(0.4972f, 0.0677f, 0.1382f, 0.2813f),
            new Rect(0.6458f, 0.0677f, 0.1382f, 0.2813f),
            new Rect(0.7993f, 0.0677f, 0.1431f, 0.2813f)
        };

        private ForgeStage stage;
        private float temperature;
        private float heatAccuracy;
        private float hammerAccuracy;
        private float quenchAccuracy;
        private float quenchTime;
        private float hammerTiming;
        private float hammerTotal;
        private int hammerHits;
        private int perfectHits;
        private int bogIronStep;
        private BogIronQtePhase bogIronQtePhase;
        private float bogIronTiming;
        private float bogIronTimingDirection;
        private float bogIronTargetCenter;
        private float bogIronTargetWidth;
        private int bogIronPhaseHits;
        private int bogIronAttempts;
        private int bogIronCombo;
        private float bogIronAccuracyTotal;
        private float bogIronQuenchTime;
        private float bogIronQuality;
        private Coroutine bogIronImpactRoutine;
        private bool ruined;
        private string ruinReason;
        private int recipeIndex = -1;
        private bool advancingFromHammering;
        private ForgingCoreStateMachine forgingCore;

        private TMPro.TextMeshProUGUI headerText;
        private TMPro.TextMeshProUGUI stageTitle;
        private TMPro.TextMeshProUGUI instructionText;
        private TMPro.TextMeshProUGUI valueText;
        private TMPro.TextMeshProUGUI feedbackText;
        private TMPro.TextMeshProUGUI objectiveText;
        private TMPro.TextMeshProUGUI rulesText;
        private TMPro.TextMeshProUGUI primaryLabel;
        private TMPro.TextMeshProUGUI secondaryLabel;
        private TMPro.TextMeshProUGUI actionLabel;
        private UnityEngine.UI.Image metalImage;
        private UnityEngine.UI.RawImage weaponPreview;
        private GameObject weaponPreviewViewport;
        private UnityEngine.UI.RawImage bogIronPreview;
        private GameObject bogIronPreviewViewport;
        private GameObject anvilPanel;
        private UnityEngine.UI.Image gaugeFill;
        private UnityEngine.UI.Slider gauge;
        private RectTransform targetBand;
        private RectTransform timingMarker;
        private UnityEngine.UI.Button primaryButton;
        private UnityEngine.UI.Button secondaryButton;
        private UnityEngine.UI.Button actionButton;
        private ForgeHoldInput holdInput;

        protected virtual void Awake()
        {
            MasterSmithAudio.EnsureMusic();
            BuildInterface();
            ResetRun();
        }

        private void Update()
        {
            float delta = Time.unscaledDeltaTime;
            switch (stage)
            {
                case ForgeStage.BogIron:
                    UpdateBogIronQte(delta);
                    break;
                case ForgeStage.Heating:
                    UpdateHeating(delta);
                    break;
                case ForgeStage.Hammering:
                    UpdateHammering(delta);
                    break;
                case ForgeStage.Reheating:
                    UpdateReheating(delta);
                    break;
                case ForgeStage.Quenching:
                    UpdateQuenching(delta);
                    break;
            }
        }

        private void BuildInterface()
        {
            MasterSmithUI.EnsureEventSystem();
            UnityEngine.Canvas canvas = MasterSmithUI.CreateCanvas("ForgeGameCanvas");
            Texture2D forgeTexture = Resources.Load<Texture2D>("MasterSmith/Art/Minigame");
            MasterSmithUI.CreateRawImage(
                "ForgeBackground", canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                forgeTexture, UnityEngine.UI.AspectRatioFitter.AspectMode.EnvelopeParent);
            MasterSmithUI.CreatePanel(
                "BackgroundShade", canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color32(12, 8, 10, 218));

            GameObject header = MasterSmithUI.CreatePanel(
                "Header", canvas.transform, new Vector2(0f, 0.9f), Vector2.one,
                Vector2.zero, Vector2.zero, new Color32(34, 22, 22, 250));
            headerText = MasterSmithUI.CreateText(
                "HeaderText", header.transform, new Vector2(0.025f, 0f), new Vector2(0.975f, 1f),
                Vector2.zero, Vector2.zero, "", 24f, MasterSmithTheme.Cream,
                TMPro.TextAlignmentOptions.MidlineLeft);
            headerText.fontStyle = TMPro.FontStyles.Bold;

            GameObject workPanel = MasterSmithUI.CreatePanel(
                "WorkPanel", canvas.transform, new Vector2(0.035f, 0.12f), new Vector2(0.72f, 0.875f),
                Vector2.zero, Vector2.zero, new Color32(49, 32, 29, 246));
            stageTitle = MasterSmithUI.CreateText(
                "StageTitle", workPanel.transform, new Vector2(0.05f, 0.84f), new Vector2(0.95f, 0.96f),
                Vector2.zero, Vector2.zero, "", 42f, MasterSmithTheme.Gold,
                TMPro.TextAlignmentOptions.Center);
            stageTitle.fontStyle = TMPro.FontStyles.Bold;
            instructionText = MasterSmithUI.CreateText(
                "Instruction", workPanel.transform, new Vector2(0.08f, 0.72f), new Vector2(0.92f, 0.84f),
                Vector2.zero, Vector2.zero, "", 23f, MasterSmithTheme.Cream,
                TMPro.TextAlignmentOptions.Center);

            anvilPanel = MasterSmithUI.CreatePanel(
                "Anvil", workPanel.transform, new Vector2(0.31f, 0.37f), new Vector2(0.69f, 0.59f),
                Vector2.zero, Vector2.zero, new Color32(37, 40, 45, 255));
            GameObject metal = MasterSmithUI.CreatePanel(
                "Metal", anvilPanel.transform, new Vector2(0.12f, 0.36f), new Vector2(0.88f, 0.64f),
                Vector2.zero, Vector2.zero, new Color32(80, 86, 92, 255));
            metalImage = metal.GetComponent<UnityEngine.UI.Image>();

            weaponPreviewViewport = MasterSmithUI.CreateObject("WeaponPreviewViewport", workPanel.transform);
            MasterSmithUI.SetRect(
                weaponPreviewViewport.GetComponent<RectTransform>(),
                new Vector2(0.18f, 0.39f), new Vector2(0.82f, 0.7f), Vector2.zero, Vector2.zero);
            weaponPreview = MasterSmithUI.CreateRawImage(
                "WeaponPreview", weaponPreviewViewport.transform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, null, UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent);
            weaponPreviewViewport.SetActive(false);

            bogIronPreviewViewport = MasterSmithUI.CreateObject("BogIronPreviewViewport", workPanel.transform);
            MasterSmithUI.SetRect(
                bogIronPreviewViewport.GetComponent<RectTransform>(),
                new Vector2(0.35f, 0.4f), new Vector2(0.65f, 0.7f), Vector2.zero, Vector2.zero);
            Texture2D bogIronTexture = Resources.Load<Texture2D>("MasterSmith/Art/BogIronTransition");
            bogIronPreview = MasterSmithUI.CreateRawImage(
                "BogIronPreview", bogIronPreviewViewport.transform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, bogIronTexture, UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent);
            bogIronPreview.GetComponent<UnityEngine.UI.AspectRatioFitter>().aspectRatio = 1f;
            bogIronPreviewViewport.SetActive(false);

            gauge = MasterSmithUI.CreateGauge(
                "ForgeGauge", workPanel.transform, new Vector2(0.11f, 0.27f), new Vector2(0.89f, 0.34f),
                Vector2.zero, Vector2.zero, out gaugeFill, out targetBand, out timingMarker);
            valueText = MasterSmithUI.CreateText(
                "Value", workPanel.transform, new Vector2(0.1f, 0.34f), new Vector2(0.9f, 0.4f),
                Vector2.zero, Vector2.zero, "", 22f, MasterSmithTheme.Cream,
                TMPro.TextAlignmentOptions.Center);
            feedbackText = MasterSmithUI.CreateText(
                "Feedback", workPanel.transform, new Vector2(0.1f, 0.61f), new Vector2(0.9f, 0.7f),
                Vector2.zero, Vector2.zero, "", 24f, MasterSmithTheme.Gold,
                TMPro.TextAlignmentOptions.Center);

            actionButton = MasterSmithUI.CreateButton(
                "ActionButton", workPanel.transform, new Vector2(0.11f, 0.08f), new Vector2(0.43f, 0.2f),
                Vector2.zero, Vector2.zero, "AÇÃO", MasterSmithTheme.Ember, out actionLabel);
            holdInput = actionButton.gameObject.AddComponent<ForgeHoldInput>();
            primaryButton = MasterSmithUI.CreateButton(
                "PrimaryButton", workPanel.transform, new Vector2(0.46f, 0.08f), new Vector2(0.89f, 0.2f),
                Vector2.zero, Vector2.zero, "CONTINUAR", MasterSmithTheme.PanelLight, out primaryLabel);

            GameObject guidePanel = MasterSmithUI.CreatePanel(
                "GuidePanel", canvas.transform, new Vector2(0.745f, 0.12f), new Vector2(0.97f, 0.875f),
                Vector2.zero, Vector2.zero, new Color32(70, 44, 35, 247));
            TMPro.TextMeshProUGUI objectiveHeader = MasterSmithUI.CreateText(
                "ObjectiveHeader", guidePanel.transform, new Vector2(0.08f, 0.82f), new Vector2(0.92f, 0.94f),
                Vector2.zero, Vector2.zero, "OBJETIVO", 25f, MasterSmithTheme.Gold,
                TMPro.TextAlignmentOptions.Left);
            objectiveHeader.fontStyle = TMPro.FontStyles.Bold;
            objectiveText = MasterSmithUI.CreateText(
                "ObjectiveText", guidePanel.transform, new Vector2(0.08f, 0.59f), new Vector2(0.92f, 0.82f),
                Vector2.zero, Vector2.zero, "", 21f, MasterSmithTheme.Cream,
                TMPro.TextAlignmentOptions.TopLeft);
            TMPro.TextMeshProUGUI rulesHeader = MasterSmithUI.CreateText(
                "RulesHeader", guidePanel.transform, new Vector2(0.08f, 0.46f), new Vector2(0.92f, 0.57f),
                Vector2.zero, Vector2.zero, "REGRAS E CONFLITOS", 23f, MasterSmithTheme.Gold,
                TMPro.TextAlignmentOptions.Left);
            rulesHeader.fontStyle = TMPro.FontStyles.Bold;
            rulesText = MasterSmithUI.CreateText(
                "RulesText", guidePanel.transform, new Vector2(0.08f, 0.14f), new Vector2(0.92f, 0.46f),
                Vector2.zero, Vector2.zero, "", 19f, MasterSmithTheme.Cream,
                TMPro.TextAlignmentOptions.TopLeft);

            secondaryButton = MasterSmithUI.CreateButton(
                "SecondaryButton", guidePanel.transform, new Vector2(0.08f, 0.035f), new Vector2(0.92f, 0.12f),
                Vector2.zero, Vector2.zero, "MENU", new Color32(82, 57, 48, 255), out secondaryLabel);
            secondaryButton.onClick.AddListener(ReturnToMenu);
        }

        private void ResetRun()
        {
            forgingCore = new ForgingCoreStateMachine();
            recipeIndex = (recipeIndex + 1) % WeaponNames.Length;
            temperature = RoomTemperature;
            heatAccuracy = 0f;
            hammerAccuracy = 0f;
            quenchAccuracy = 0f;
            quenchTime = 0f;
            hammerTiming = 0f;
            hammerTotal = 0f;
            hammerHits = 0;
            perfectHits = 0;
            bogIronStep = 0;
            bogIronQuality = 0f;
            advancingFromHammering = false;
            ruined = false;
            ruinReason = string.Empty;
            metalImage.color = new Color32(80, 86, 92, 255);
            metalImage.rectTransform.anchorMin = new Vector2(0.12f, 0.36f);
            metalImage.rectTransform.anchorMax = new Vector2(0.88f, 0.64f);
            metalImage.rectTransform.offsetMin = Vector2.zero;
            metalImage.rectTransform.offsetMax = Vector2.zero;
            weaponPreview.texture = Resources.Load<Texture2D>(WeaponResourcePaths[recipeIndex]);
            if (weaponPreview.texture != null)
            {
                UnityEngine.UI.AspectRatioFitter fitter = weaponPreview.GetComponent<UnityEngine.UI.AspectRatioFitter>();
                fitter.aspectRatio = weaponPreview.texture.width / (float)weaponPreview.texture.height;
            }
            SetStage(ForgeStage.BogIron);
        }

        private void SetStage(ForgeStage nextStage)
        {
            stage = nextStage;
            holdInput.ResetState();
            actionButton.onClick.RemoveAllListeners();
            primaryButton.onClick.RemoveAllListeners();
            secondaryButton.gameObject.SetActive(nextStage == ForgeStage.Results);
            timingMarker.gameObject.SetActive(false);
            feedbackText.color = MasterSmithTheme.Gold;
            feedbackText.text = string.Empty;

            switch (stage)
            {
                case ForgeStage.BogIron:
                    ShowBogIron();
                    break;
                case ForgeStage.Order:
                    ShowOrder();
                    break;
                case ForgeStage.Heating:
                    ShowHeating();
                    break;
                case ForgeStage.Hammering:
                    ShowHammering();
                    break;
                case ForgeStage.Reheating:
                    ShowReheating();
                    break;
                case ForgeStage.Quenching:
                    ShowQuenching();
                    break;
                case ForgeStage.Results:
                    ShowResults();
                    break;
            }

            UpdateHeader();
        }

        private void ShowBogIron()
        {
            SetWorkVisual(false, true, false);
            stageTitle.text = "QTE — FERRO DE PÂNTANO";
            objectiveText.text = "Purifique, comprima e resfrie o minério para produzir um lingote de ferro de alta qualidade.";
            rulesText.text = "• Toque quando o marcador cruzar a faixa dourada.\n• Acertos no centro aumentam o combo e a qualidade.\n• Na água, segure até a faixa segura.\n• Resfriar demais trinca o lingote.";
            StartBogIronQte();
        }

        private void ShowOrder()
        {
            SetWorkVisual(true, false, false);
            stageTitle.text = "NOVO PEDIDO";
            instructionText.text = string.Format("Uma nova encomenda chegou: {0}.", CurrentWeaponName);
            valueText.text = string.Format("Lingote {0:0}%  •  Recompensa base: 100 ouro  •  50 XP", bogIronQuality * 100f);
            objectiveText.text = "Aceite o pedido e complete todas as etapas da forja para entregar uma arma avaliada.";
            rulesText.text = string.Format("• Material: {0}\n• Faixa ideal: 800–900 °C\n• Refino necessário: 100%\n• Têmpera ideal: 3,0 s\n• A peça pode queimar ou rachar.", CurrentMaterialName);
            ConfigureGauge(0f, 1f, 0f, 0.68f, 0.78f, MasterSmithTheme.Ember, false);
            SetActionButton(false, "");
            SetPrimaryButton(true, "ACEITAR PEDIDO", () => SetStage(ForgeStage.Heating));
        }

        private void ShowHeating()
        {
            forgingCore.BeginReheating();
            SetWorkVisual(false, false, true);
            stageTitle.text = "AQUECIMENTO";
            instructionText.text = "Segure o fole e leve o ferro à faixa dourada antes de usar a bigorna.";
            objectiveText.text = "Atingir de 800 a 900 °C. Quanto mais perto de 850 °C, maior a precisão térmica.";
            rulesText.text = "• Segure o botão para soprar o fole.\n• A qualidade do combustível afeta o ganho de calor.\n• Abaixo de 650 °C, golpes podem rachar o metal.\n• Calor excessivo reduz a integridade.";
            ConfigureGauge(RoomTemperature, BurnTemperature, temperature, 800f / BurnTemperature, 900f / BurnTemperature, MasterSmithTheme.Ember, false);
            SetActionButton(true, "SEGURAR FOLE");
            SetPrimaryButton(true, "LEVAR À BIGORNA", FinishHeating);
        }

        private void ShowHammering()
        {
            SetWorkVisual(false, false, true);
            stageTitle.text = "MARTELO — REFINAMENTO";
            instructionText.text = "Golpeie quando o marcador estiver no centro da faixa dourada.";
            objectiveText.text = "Complete 100% do refinamento. O metal esfria continuamente e precisa ser reaquecido.";
            rulesText.text = "• Centro da faixa: golpe Perfeito.\n• Cada golpe remove calor.\n• Metal frio não ganha progresso e pode rachar.\n• Integridade zero destrói a peça.";
            ConfigureGauge(0f, 1f, 0f, 0.43f, 0.57f, MasterSmithTheme.Ember, true);
            SetActionButton(true, "GOLPEAR");
            actionButton.onClick.AddListener(RegisterHammerStrike);
            SetPrimaryButton(false, "", null);
        }

        private void ShowReheating()
        {
            SetWorkVisual(false, false, true);
            stageTitle.text = "REAQUECIMENTO";
            instructionText.text = "O metal esfriou. Segure o fole até recuperar uma temperatura segura.";
            objectiveText.text = "Retorne à bigorna acima de 650 °C. A faixa dourada ainda produz os melhores golpes.";
            rulesText.text = "• O progresso de forja é preservado.\n• Segure para aumentar a intensidade do fole.\n• Retornar cedo demais é bloqueado.\n• Permanecer quente demais queima o ferro.";
            ConfigureGauge(RoomTemperature, BurnTemperature, forgingCore.CurrentTemp, 800f / BurnTemperature, 900f / BurnTemperature, MasterSmithTheme.Ember, false);
            SetActionButton(true, "SEGURAR FOLE");
            SetPrimaryButton(true, "VOLTAR À BIGORNA", FinishReheating);
        }

        private void ShowQuenching()
        {
            SetWorkVisual(false, false, true);
            stageTitle.text = "TÊMPERA";
            instructionText.text = "Segure para mergulhar a lâmina. Finalize perto de 3,0 segundos.";
            objectiveText.text = "Resfriar a lâmina rapidamente sem deixá-la mole e sem provocar microfissuras.";
            rulesText.text = "• Pouco tempo deixa o metal macio.\n• 3,0 s é o ponto ideal.\n• Tempo excessivo deixa a peça quebradiça.\n• Aos 5,5 s a lâmina racha.";
            ConfigureGauge(0f, CrackDuration, quenchTime, 2.7f / CrackDuration, 3.3f / CrackDuration, new Color32(72, 145, 190, 255), false);
            SetActionButton(true, "MERGULHAR NA ÁGUA");
            SetPrimaryButton(true, "FINALIZAR TÊMPERA", FinishQuenching);
        }

        private void ShowResults()
        {
            SetWorkVisual(true, false, false);
            float score = ruined ? 0f : heatAccuracy * 0.25f + hammerAccuracy * 0.50f + quenchAccuracy * 0.25f;
            string grade = GradeFor(score);
            int gold = ruined ? 0 : Mathf.RoundToInt(100f * Mathf.Lerp(0.45f, 1.4f, score));
            int xp = ruined ? 5 : Mathf.RoundToInt(50f * Mathf.Lerp(0.6f, 1.25f, score));

            stageTitle.text = ruined ? "PEÇA PERDIDA" : "AVALIAÇÃO FINAL";
            instructionText.text = ruined ? ruinReason : string.Format("{0} está pronta para entrega.", CurrentWeaponName);
            valueText.text = ruined
                ? "NOTA F  •  0 ouro  •  5 XP"
                : string.Format("NOTA {0}  •  {1} ouro  •  {2} XP", grade, gold, xp);
            feedbackText.text = ruined
                ? "A forja falhou, mas a próxima tentativa começa sem penalidade."
                : string.Format("Calor {0:0}%  •  Martelo {1:0}%  •  Têmpera {2:0}%", heatAccuracy * 100f, hammerAccuracy * 100f, quenchAccuracy * 100f);
            feedbackText.color = ruined ? MasterSmithTheme.Danger : MasterSmithTheme.Success;
            objectiveText.text = "Entregar peças melhores aumenta satisfação, reputação e recompensas da oficina.";
            rulesText.text = "Pontuação final:\nCalor × 25%\nMartelo × 50%\nTêmpera × 25%\n\nNotas: S, A, B, C ou F.";
            ConfigureGauge(0f, 1f, score, 0.8f, 0.92f, ruined ? MasterSmithTheme.Danger : MasterSmithTheme.Success, false);
            SetActionButton(false, "");
            SetPrimaryButton(true, "FORJAR NOVAMENTE", ResetRun);
            secondaryButton.gameObject.SetActive(true);
            secondaryLabel.text = "VOLTAR AO MENU";
        }

        private void StartBogIronQte()
        {
            holdInput.ResetState();
            actionButton.onClick.RemoveAllListeners();
            primaryButton.onClick.RemoveAllListeners();
            bogIronQtePhase = BogIronQtePhase.Purification;
            bogIronStep = 0;
            bogIronTiming = 0f;
            bogIronTimingDirection = 1f;
            bogIronPhaseHits = 0;
            bogIronAttempts = 0;
            bogIronCombo = 0;
            bogIronAccuracyTotal = 0f;
            bogIronQuenchTime = 0f;
            bogIronQuality = 0f;
            feedbackText.text = "Prepare o primeiro golpe.";
            feedbackText.color = MasterSmithTheme.Gold;
            BeginBogIronTimingPhase(BogIronQtePhase.Purification);
        }

        private void BeginBogIronTimingPhase(BogIronQtePhase phase)
        {
            bogIronQtePhase = phase;
            bogIronPhaseHits = 0;
            bogIronTiming = 0f;
            bogIronTimingDirection = 1f;
            bogIronTargetWidth = phase == BogIronQtePhase.Purification ? 0.20f : 0.15f;
            RandomizeBogIronTarget();
            ConfigureGauge(
                0f,
                1f,
                bogIronTiming,
                bogIronTargetCenter - bogIronTargetWidth * 0.5f,
                bogIronTargetCenter + bogIronTargetWidth * 0.5f,
                phase == BogIronQtePhase.Purification ? new Color32(172, 92, 58, 255) : MasterSmithTheme.Ember,
                true);
            SetPrimaryButton(false, "", null);
            SetActionButton(true, phase == BogIronQtePhase.Purification ? "REMOVER IMPUREZA" : "MARTELEAR");
            actionButton.onClick.RemoveAllListeners();
            actionButton.onClick.AddListener(RegisterBogIronQteInput);
            UpdateBogIronVisual();
        }

        private void UpdateBogIronQte(float delta)
        {
            if (bogIronQtePhase == BogIronQtePhase.Purification || bogIronQtePhase == BogIronQtePhase.Compression)
            {
                float speed = bogIronQtePhase == BogIronQtePhase.Purification ? 0.82f : 1.12f;
                bogIronTiming += bogIronTimingDirection * speed * delta;
                if (bogIronTiming >= 1f)
                {
                    bogIronTiming = 1f;
                    bogIronTimingDirection = -1f;
                }
                else if (bogIronTiming <= 0f)
                {
                    bogIronTiming = 0f;
                    bogIronTimingDirection = 1f;
                }

                gauge.value = bogIronTiming;
                timingMarker.anchorMin = new Vector2(bogIronTiming, 0f);
                timingMarker.anchorMax = new Vector2(bogIronTiming, 1f);
                return;
            }

            if (bogIronQtePhase != BogIronQtePhase.Quenching)
            {
                return;
            }

            if (holdInput.IsHeld)
            {
                bogIronQuenchTime += delta;
            }

            gauge.value = bogIronQuenchTime;
            valueText.text = string.Format("Resfriamento: {0:0.00} s  •  Alvo: 2,2–2,8 s", bogIronQuenchTime);

            if (Mathf.Abs(bogIronQuenchTime - BogIronIdealQuenchDuration) <= 0.3f)
            {
                feedbackText.text = "PONTO SEGURO — finalize agora!";
                feedbackText.color = MasterSmithTheme.Success;
            }
            else if (bogIronQuenchTime > 3.7f)
            {
                feedbackText.text = "PERIGO — retire o lingote da água";
                feedbackText.color = MasterSmithTheme.Danger;
            }
            else
            {
                feedbackText.text = holdInput.IsHeld ? "A água chia enquanto o lingote esfria..." : "Segure para resfriar o lingote.";
                feedbackText.color = MasterSmithTheme.Gold;
            }

            if (bogIronQuenchTime >= BogIronCrackDuration)
            {
                FailBogIronQte();
            }
        }

        private void RegisterBogIronQteInput()
        {
            if (stage != ForgeStage.BogIron ||
                (bogIronQtePhase != BogIronQtePhase.Purification && bogIronQtePhase != BogIronQtePhase.Compression))
            {
                return;
            }

            float halfWidth = bogIronTargetWidth * 0.5f;
            float distance = Mathf.Abs(bogIronTiming - bogIronTargetCenter);
            float accuracy = Mathf.Clamp01(1f - distance / Mathf.Max(0.001f, halfWidth));
            bool hit = distance <= halfWidth;
            bool perfect = distance <= halfWidth * 0.35f;
            bogIronAttempts++;

            if (!hit)
            {
                bogIronCombo = 0;
                feedbackText.text = "ERRO — espere a faixa dourada";
                feedbackText.color = MasterSmithTheme.Danger;
                RandomizeBogIronTarget();
                return;
            }

            bogIronPhaseHits++;
            bogIronCombo++;
            bogIronAccuracyTotal += perfect ? 1f : Mathf.Lerp(0.55f, 0.9f, accuracy);
            feedbackText.text = perfect ? "PERFEITO!" : "BOM ACERTO";
            feedbackText.color = perfect ? MasterSmithTheme.Success : MasterSmithTheme.Gold;
            PlayBogIronImpact(perfect);

            if (bogIronQtePhase == BogIronQtePhase.Purification)
            {
                bogIronStep = Mathf.Clamp(bogIronPhaseHits, 0, 3);
                if (bogIronPhaseHits >= BogIronPurificationHits)
                {
                    feedbackText.text = "IMPUREZAS REMOVIDAS — comprima o bloom";
                    BeginBogIronTimingPhase(BogIronQtePhase.Compression);
                    return;
                }
            }
            else
            {
                bogIronStep = Mathf.Clamp(3 + Mathf.CeilToInt(bogIronPhaseHits * 7f / BogIronCompressionHits), 3, 10);
                if (bogIronPhaseHits >= BogIronCompressionHits)
                {
                    BeginBogIronQuenching();
                    return;
                }
            }

            RandomizeBogIronTarget();
            UpdateBogIronVisual();
        }

        private void RandomizeBogIronTarget()
        {
            float margin = bogIronTargetWidth * 0.65f;
            bogIronTargetCenter = UnityEngine.Random.Range(margin, 1f - margin);
            targetBand.anchorMin = new Vector2(bogIronTargetCenter - bogIronTargetWidth * 0.5f, 0f);
            targetBand.anchorMax = new Vector2(bogIronTargetCenter + bogIronTargetWidth * 0.5f, 1f);
        }

        private void BeginBogIronQuenching()
        {
            bogIronQtePhase = BogIronQtePhase.Quenching;
            bogIronStep = 10;
            bogIronQuenchTime = 0f;
            holdInput.ResetState();
            actionButton.onClick.RemoveAllListeners();
            ConfigureGauge(0f, BogIronCrackDuration, 0f, 2.2f / BogIronCrackDuration, 2.8f / BogIronCrackDuration, new Color32(72, 145, 190, 255), false);
            SetActionButton(true, "SEGURAR NA ÁGUA");
            SetPrimaryButton(true, "FINALIZAR RESFRIAMENTO", FinishBogIronQuenching);
            feedbackText.text = "Bloom moldado — resfrie até a faixa azul.";
            feedbackText.color = MasterSmithTheme.Gold;
            UpdateBogIronVisual();
        }

        private void FinishBogIronQuenching()
        {
            if (bogIronQtePhase != BogIronQtePhase.Quenching)
            {
                return;
            }

            if (bogIronQuenchTime < 1.5f)
            {
                feedbackText.text = "AINDA QUENTE — continue resfriando";
                feedbackText.color = MasterSmithTheme.Danger;
                return;
            }

            float timingQuality = Mathf.Clamp01(bogIronAccuracyTotal / Mathf.Max(BogIronPurificationHits + BogIronCompressionHits, bogIronAttempts));
            float coolingQuality = Mathf.Clamp01(1f - Mathf.Abs(bogIronQuenchTime - BogIronIdealQuenchDuration) / 2f);
            bogIronQuality = timingQuality * 0.75f + coolingQuality * 0.25f;
            bogIronQtePhase = BogIronQtePhase.Complete;
            bogIronStep = BogIronFinalStep;
            forgingCore.AdvanceSmelting(1f);
            holdInput.ResetState();
            SetActionButton(false, "");
            SetPrimaryButton(true, "LEVAR À OFICINA", () => SetStage(ForgeStage.Order));
            feedbackText.text = bogIronQuality >= 0.85f ? "LINGOTE EXCELENTE!" : bogIronQuality >= 0.60f ? "LINGOTE PRONTO" : "LINGOTE IRREGULAR, MAS UTILIZÁVEL";
            feedbackText.color = bogIronQuality >= 0.60f ? MasterSmithTheme.Success : MasterSmithTheme.Gold;
            UpdateBogIronVisual();
        }

        private void FailBogIronQte()
        {
            bogIronQtePhase = BogIronQtePhase.Failed;
            holdInput.ResetState();
            SetActionButton(false, "");
            SetPrimaryButton(true, "REFAZER LINGOTE", StartBogIronQte);
            instructionText.text = "O lingote permaneceu tempo demais na água e trincou.";
            valueText.text = "QTE interrompido  •  tente novamente sem penalidade";
            feedbackText.text = "LINGOTE TRINCADO";
            feedbackText.color = MasterSmithTheme.Danger;
        }

        private void UpdateBogIronVisual()
        {
            int frame = Mathf.Clamp(bogIronStep, 0, BogIronFrames.Length - 1);
            bogIronPreview.uvRect = BogIronFrames[frame];

            if (bogIronQtePhase == BogIronQtePhase.Purification)
            {
                instructionText.text = "PURIFICAÇÃO — acerte quando o marcador cruzar a faixa dourada.";
                valueText.text = string.Format("Impurezas removidas: {0}/{1}  •  Combo ×{2}  •  {3}", bogIronPhaseHits, BogIronPurificationHits, bogIronCombo, BogIronStepNames[frame]);
            }
            else if (bogIronQtePhase == BogIronQtePhase.Compression)
            {
                instructionText.text = "COMPRESSÃO — molde o bloom com golpes precisos e mais rápidos.";
                valueText.text = string.Format("Golpes de moldagem: {0}/{1}  •  Combo ×{2}  •  {3}", bogIronPhaseHits, BogIronCompressionHits, bogIronCombo, BogIronStepNames[frame]);
            }
            else if (bogIronQtePhase == BogIronQtePhase.Quenching)
            {
                instructionText.text = "RESFRIAMENTO — segure na água e finalize dentro da faixa segura.";
                valueText.text = string.Format("Resfriamento: {0:0.00} s  •  {1}", bogIronQuenchTime, BogIronStepNames[frame]);
            }
            else if (bogIronQtePhase == BogIronQtePhase.Complete)
            {
                instructionText.text = "Lingote concluído — pronto para receber a primeira encomenda.";
                valueText.text = string.Format("Qualidade do lingote: {0:0}%  •  {1}", bogIronQuality * 100f, BogIronStepNames[frame]);
                gauge.value = gauge.maxValue;
            }
        }

        private void PlayBogIronImpact(bool perfect)
        {
            if (bogIronImpactRoutine != null)
            {
                StopCoroutine(bogIronImpactRoutine);
            }

            bogIronImpactRoutine = StartCoroutine(BogIronImpactPulse(perfect));
        }

        private IEnumerator BogIronImpactPulse(bool perfect)
        {
            Transform preview = bogIronPreviewViewport.transform;
            preview.localScale = perfect ? new Vector3(1.08f, 0.90f, 1f) : new Vector3(1.04f, 0.95f, 1f);
            yield return new WaitForSecondsRealtime(0.07f);
            float elapsed = 0f;
            Vector3 start = preview.localScale;
            while (elapsed < 0.14f)
            {
                elapsed += Time.unscaledDeltaTime;
                preview.localScale = Vector3.Lerp(start, Vector3.one, Mathf.Clamp01(elapsed / 0.14f));
                yield return null;
            }

            preview.localScale = Vector3.one;
            bogIronImpactRoutine = null;
        }

        private void UpdateHeating(float delta)
        {
            UpdateFurnaceHeating(delta, false);
        }

        private void UpdateReheating(float delta)
        {
            UpdateFurnaceHeating(delta, true);
        }

        private void UpdateFurnaceHeating(float delta, bool returningToAnvil)
        {
            forgingCore.TickReheating(delta, holdInput.IsHeld ? 1f : 0f, 1f);
            temperature = forgingCore.CurrentTemp;
            gauge.value = temperature;
            float normalizedHeat = Mathf.InverseLerp(RoomTemperature, BurnTemperature, temperature);
            metalImage.color = Color.Lerp(new Color32(76, 82, 88, 255), new Color32(255, 218, 118, 255), normalizedHeat);
            valueText.text = string.Format("{0:0} °C  •  Integridade {1:0}%", temperature, forgingCore.IronIntegrity);

            if (temperature >= 800f && temperature <= 900f)
            {
                feedbackText.text = returningToAnvil ? "FAIXA IDEAL — volte à bigorna" : "FAIXA IDEAL — leve à bigorna";
                feedbackText.color = MasterSmithTheme.Success;
            }
            else if (temperature >= 1050f)
            {
                feedbackText.text = "PERIGO — o ferro está queimando";
                feedbackText.color = MasterSmithTheme.Danger;
            }
            else
            {
                feedbackText.text = holdInput.IsHeld ? "O fole intensifica o fogo..." : "O combustível aquece lentamente.";
                feedbackText.color = MasterSmithTheme.Gold;
            }

            if (forgingCore.HasFailed)
            {
                FailRun("O ferro permaneceu quente demais, oxidou e perdeu toda a integridade.");
            }
        }

        private void FinishHeating()
        {
            if (!forgingCore.TryReturnToHammering())
            {
                feedbackText.text = "FRIO DEMAIS — aqueça acima de 650 °C";
                feedbackText.color = MasterSmithTheme.Danger;
                return;
            }

            heatAccuracy = Mathf.Clamp01(1f - Mathf.Abs(temperature - OptimalTemperature) / 500f);
            if (temperature < OptimalTemperature - TemperatureTolerance)
            {
                heatAccuracy *= 0.72f;
            }

            SetStage(ForgeStage.Hammering);
        }

        private void FinishReheating()
        {
            if (!forgingCore.TryReturnToHammering())
            {
                feedbackText.text = "FRIO DEMAIS — continue usando o fole";
                feedbackText.color = MasterSmithTheme.Danger;
                return;
            }

            SetStage(ForgeStage.Hammering);
        }

        private void UpdateHammering(float delta)
        {
            forgingCore.TickHammering(delta);
            temperature = forgingCore.CurrentTemp;

            if (forgingCore.State == ForgingCoreState.Reheating)
            {
                SetStage(ForgeStage.Reheating);
                return;
            }

            hammerTiming = Mathf.PingPong(Time.unscaledTime * 0.82f, 1f);
            gauge.value = hammerTiming;
            timingMarker.anchorMin = new Vector2(hammerTiming, 0f);
            timingMarker.anchorMax = new Vector2(hammerTiming, 1f);
            actionButton.interactable = forgingCore.State == ForgingCoreState.Hammering;
            float normalizedHeat = Mathf.InverseLerp(RoomTemperature, BurnTemperature, temperature);
            metalImage.color = Color.Lerp(new Color32(76, 82, 88, 255), new Color32(255, 218, 118, 255), normalizedHeat);
            valueText.text = string.Format(
                "Refino {0:0}%  •  Metal {1:0} °C  •  Integridade {2:0}%",
                forgingCore.ForgingProgress * 100f,
                temperature,
                forgingCore.IronIntegrity);

            if (temperature <= forgingCore.MinWorkableTemp + 80f)
            {
                feedbackText.text = "ESFRIANDO — prepare-se para reaquecer";
                feedbackText.color = MasterSmithTheme.Danger;
            }
        }

        private void RegisterHammerStrike()
        {
            if (stage != ForgeStage.Hammering || forgingCore.State != ForgingCoreState.Hammering || advancingFromHammering)
            {
                return;
            }

            float accuracy = Mathf.Clamp01(1f - Mathf.Abs(hammerTiming - 0.5f) * 2f);
            ForgingStrikeOutcome outcome = forgingCore.Strike(accuracy, 1f, 1f);
            if (outcome.Result == ForgingStrikeResult.Unavailable)
            {
                return;
            }

            hammerTotal += accuracy;
            hammerHits++;
            temperature = forgingCore.CurrentTemp;

            if (outcome.Result == ForgingStrikeResult.Perfect)
            {
                perfectHits++;
                feedbackText.text = "PERFEITO! +1 refinamento";
                feedbackText.color = MasterSmithTheme.Success;
            }
            else if (outcome.Result == ForgingStrikeResult.Good)
            {
                feedbackText.text = "BOM GOLPE";
                feedbackText.color = MasterSmithTheme.Gold;
            }
            else if (outcome.Result == ForgingStrikeResult.Weak)
            {
                feedbackText.text = "GOLPE FRACO — integridade reduzida";
                feedbackText.color = MasterSmithTheme.Danger;
            }
            else if (outcome.Result == ForgingStrikeResult.ColdStrike)
            {
                feedbackText.text = "METAL FRIO — rachadura formada";
                feedbackText.color = MasterSmithTheme.Danger;
            }

            float compression = Mathf.Lerp(0.76f, 0.48f, forgingCore.ForgingProgress);
            RectTransform metalRect = metalImage.rectTransform;
            Vector2 anchorMin = metalRect.anchorMin;
            Vector2 anchorMax = metalRect.anchorMax;
            anchorMin.y = 0.5f - compression * 0.14f;
            anchorMax.y = 0.5f + compression * 0.14f;
            metalRect.anchorMin = anchorMin;
            metalRect.anchorMax = anchorMax;

            if (forgingCore.HasFailed)
            {
                FailRun("O metal perdeu toda a integridade e rachou sobre a bigorna.");
            }
            else if (forgingCore.IsForgingComplete)
            {
                hammerAccuracy = Mathf.Clamp01(hammerTotal / Mathf.Max(1, hammerHits));
                advancingFromHammering = true;
                StartCoroutine(AdvanceAfterStrike());
            }
        }

        private IEnumerator AdvanceAfterStrike()
        {
            actionButton.interactable = false;
            yield return new WaitForSecondsRealtime(0.7f);
            actionButton.interactable = true;
            temperature = forgingCore.CurrentTemp;
            SetStage(ForgeStage.Quenching);
        }

        private void UpdateQuenching(float delta)
        {
            if (holdInput.IsHeld)
            {
                quenchTime += delta;
                temperature = Mathf.Lerp(temperature, RoomTemperature, delta * 1.25f);
            }

            gauge.value = quenchTime;
            valueText.text = string.Format("Submersão: {0:0.00} s  •  Metal: {1:0} °C", quenchTime, temperature);
            metalImage.color = Color.Lerp(new Color32(76, 82, 88, 255), metalImage.color, Mathf.Clamp01(temperature / OptimalTemperature));

            float distance = Mathf.Abs(quenchTime - OptimalQuenchDuration);
            if (distance <= 0.3f)
            {
                feedbackText.text = "PONTO IDEAL — finalize agora";
                feedbackText.color = MasterSmithTheme.Success;
            }
            else if (quenchTime > 4.3f)
            {
                feedbackText.text = "PERIGO — risco de microfissuras";
                feedbackText.color = MasterSmithTheme.Danger;
            }
            else
            {
                feedbackText.text = holdInput.IsHeld ? "A água chia e a lâmina esfria..." : "Segure para continuar a têmpera.";
                feedbackText.color = MasterSmithTheme.Gold;
            }

            if (quenchTime >= CrackDuration)
            {
                FailRun("A lâmina permaneceu submersa por tempo demais e rachou.");
            }
        }

        private void FinishQuenching()
        {
            quenchAccuracy = Mathf.Clamp01(1f - Mathf.Abs(quenchTime - OptimalQuenchDuration) / OptimalQuenchDuration);
            if (quenchTime < 0.7f)
            {
                quenchAccuracy *= 0.35f;
            }

            SetStage(ForgeStage.Results);
        }

        private void FailRun(string reason)
        {
            ruined = true;
            ruinReason = reason;
            SetStage(ForgeStage.Results);
        }

        private void ConfigureGauge(float min, float max, float value, float targetMin, float targetMax, Color fillColor, bool showMarker)
        {
            gauge.minValue = min;
            gauge.maxValue = max;
            gauge.value = value;
            gaugeFill.color = fillColor;
            targetBand.anchorMin = new Vector2(targetMin, 0f);
            targetBand.anchorMax = new Vector2(targetMax, 1f);
            targetBand.offsetMin = new Vector2(0f, 3f);
            targetBand.offsetMax = new Vector2(0f, -3f);
            timingMarker.gameObject.SetActive(showMarker);
        }

        private void SetActionButton(bool visible, string label)
        {
            actionButton.gameObject.SetActive(visible);
            actionLabel.text = label;
            actionButton.interactable = true;
        }

        private void SetPrimaryButton(bool visible, string label, UnityEngine.Events.UnityAction callback)
        {
            primaryButton.gameObject.SetActive(visible);
            primaryLabel.text = label;
            primaryButton.interactable = true;
            if (callback != null)
            {
                primaryButton.onClick.AddListener(callback);
            }
        }

        private string CurrentWeaponName
        {
            get { return WeaponNames[Mathf.Clamp(recipeIndex, 0, WeaponNames.Length - 1)]; }
        }

        private string CurrentMaterialName
        {
            get { return MaterialNames[Mathf.Clamp(recipeIndex, 0, MaterialNames.Length - 1)]; }
        }

        private void SetWorkVisual(bool showWeapon, bool showBogIron, bool showAnvil)
        {
            weaponPreviewViewport.SetActive(showWeapon);
            bogIronPreviewViewport.SetActive(showBogIron);
            anvilPanel.SetActive(showAnvil);
        }

        private void UpdateHeader()
        {
            string phaseName = stage switch
            {
                ForgeStage.BogIron => "REFINO DO MINÉRIO",
                ForgeStage.Order => "PEDIDO",
                ForgeStage.Heating => "AQUECIMENTO",
                ForgeStage.Hammering => "MARTELO",
                ForgeStage.Reheating => "REAQUECIMENTO",
                ForgeStage.Quenching => "TÊMPERA",
                _ => "AVALIAÇÃO"
            };
            headerText.text = stage == ForgeStage.BogIron
                ? "IRONHEART FORGE     Matéria-prima: ferro de pântano     Fase: REFINO DO MINÉRIO"
                : string.Format("IRONHEART FORGE     Pedido: {0}     Fase: {1}", CurrentWeaponName, phaseName);
        }

        private static string GradeFor(float score)
        {
            if (score >= 0.92f) return "S";
            if (score >= 0.80f) return "A";
            if (score >= 0.65f) return "B";
            if (score >= 0.45f) return "C";
            return "F";
        }

        private void ReturnToMenu()
        {
            SceneManager.LoadScene("MainMenu");
        }
    }
}
