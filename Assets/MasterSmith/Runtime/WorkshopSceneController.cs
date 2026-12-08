using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MasterSmith
{
    /// <summary>
    /// Monta a cena inicial da oficina usando o mesmo padrao de UI runtime
    /// do menu principal e mantem o fluxo MainMenu -> Workshop -> ForgeGame.
    /// </summary>
    public sealed class WorkshopSceneController : MonoBehaviour
    {
        private const string WorkshopTextureResource = "MasterSmith/Art/Workshop";
        private const string MainMenuScene = "MainMenu";
        private const string ForgeGameScene = "ForgeGame";

        [SerializeField, Min(0f)] private float fadeDuration = 0.45f;

        private CanvasGroup fadeCanvasGroup;
        private TMPro.TextMeshProUGUI statusLabel;
        private GameObject inventoryPanel;
        private Coroutine statusRoutine;
        private bool isLoading;

        private void Awake()
        {
            EnsureCamera();
            MasterSmithUI.EnsureEventSystem();
            BuildWorkshopView();
            MasterSmithAudio.EnsureMusic();
        }

        private void BuildWorkshopView()
        {
            UnityEngine.Canvas canvas = MasterSmithUI.CreateCanvas("WorkshopCanvas");
            BuildWorldBackground();

            UnityEngine.UI.Button menuButton = MasterSmithUI.CreateButton(
                "MainMenuButton",
                canvas.transform,
                new Vector2(0.025f, 0.035f),
                new Vector2(0.20f, 0.105f),
                Vector2.zero,
                Vector2.zero,
                "MENU PRINCIPAL",
                MasterSmithTheme.PanelLight,
                out TMPro.TextMeshProUGUI menuLabel);
            menuLabel.fontSize = 23f;
            menuButton.onClick.AddListener(() => BeginSceneLoad(MainMenuScene));

            UnityEngine.UI.Button forgeButton = MasterSmithUI.CreateButton(
                "ForgeButton",
                canvas.transform,
                new Vector2(0.77f, 0.035f),
                new Vector2(0.975f, 0.105f),
                Vector2.zero,
                Vector2.zero,
                "COMEÇAR A FORJAR",
                MasterSmithTheme.Ember,
                out TMPro.TextMeshProUGUI forgeLabel);
            forgeLabel.fontSize = 23f;
            forgeButton.onClick.AddListener(() => BeginSceneLoad(ForgeGameScene));

            BuildGameplayPanels(canvas.transform);

            GameObject fadeObject = MasterSmithUI.CreatePanel(
                "SceneFade",
                canvas.transform,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                Color.black);
            fadeObject.transform.SetAsLastSibling();
            fadeCanvasGroup = fadeObject.AddComponent<CanvasGroup>();
            fadeCanvasGroup.alpha = 1f;
            fadeCanvasGroup.blocksRaycasts = true;
            StartCoroutine(FadeCanvas(1f, 0f, false));
        }

        private static void BuildWorldBackground()
        {
            Sprite backgroundSprite = SmithyModularWorkshop.LoadRoomSprite();
            bool modular = backgroundSprite != null;
            if (!modular)
            {
                // Mantém a ilustração anterior como recuperação, sem sobrescrever o asset.
                Texture2D workshopTexture = Resources.Load<Texture2D>(WorkshopTextureResource);
                if (workshopTexture == null)
                {
                    Debug.LogError("[Ironheart Forge] Nao foi possivel carregar Resources/" + WorkshopTextureResource);
                    return;
                }
                workshopTexture.filterMode = FilterMode.Point;
                backgroundSprite = Sprite.Create(workshopTexture,
                    new Rect(0f, 0f, workshopTexture.width, workshopTexture.height),
                    new Vector2(0.5f, 0.5f), 100f);
            }

            GameObject backgroundObject = new GameObject("WorkshopBackground");
            SpriteRenderer renderer = backgroundObject.AddComponent<SpriteRenderer>();
            renderer.sprite = backgroundSprite;
            renderer.sortingOrder = short.MinValue;

            Camera camera = Camera.main;
            if (camera == null || !camera.orthographic)
            {
                return;
            }

            float visibleHeight = camera.orthographicSize * 2f;
            float visibleWidth = visibleHeight * camera.aspect;
            float scale = modular ? Mathf.Min(visibleWidth / backgroundSprite.bounds.size.x,
                visibleHeight / backgroundSprite.bounds.size.y) * .94f :
                Mathf.Max(visibleWidth / backgroundSprite.bounds.size.x, visibleHeight / backgroundSprite.bounds.size.y);
            backgroundObject.transform.localScale = Vector3.one * scale;
            if (modular) backgroundObject.AddComponent<SmithyModularWorkshop>();
            else backgroundObject.AddComponent<SmithyWorkshopCollisionMap>();
        }

        private void BuildGameplayPanels(Transform canvasTransform)
        {
            statusLabel = MasterSmithUI.CreateText(
                "WorkshopStatus",
                canvasTransform,
                new Vector2(0.27f, 0.88f),
                new Vector2(0.73f, 0.96f),
                Vector2.zero,
                Vector2.zero,
                string.Empty,
                26f,
                MasterSmithTheme.Cream,
                TMPro.TextAlignmentOptions.Center);
            statusLabel.fontStyle = TMPro.FontStyles.Bold;
            statusLabel.gameObject.SetActive(false);

            inventoryPanel = MasterSmithUI.CreatePanel(
                "ChestInventoryPanel",
                canvasTransform,
                new Vector2(0.32f, 0.24f),
                new Vector2(0.68f, 0.76f),
                Vector2.zero,
                Vector2.zero,
                new Color32(38, 25, 23, 248));

            MasterSmithUI.CreateText(
                "InventoryTitle",
                inventoryPanel.transform,
                new Vector2(0.08f, 0.78f),
                new Vector2(0.92f, 0.94f),
                Vector2.zero,
                Vector2.zero,
                "BAÚ DA OFICINA",
                32f,
                MasterSmithTheme.Gold,
                TMPro.TextAlignmentOptions.Center).fontStyle = TMPro.FontStyles.Bold;

            MasterSmithUI.CreateText(
                "InventoryItems",
                inventoryPanel.transform,
                new Vector2(0.12f, 0.28f),
                new Vector2(0.88f, 0.76f),
                Vector2.zero,
                Vector2.zero,
                "LINGOTES\n• Ferro bruto  x12\n• Aço temperado  x4\n\nARMAS\n• Espada curta\n• Machado de ferreiro",
                24f,
                MasterSmithTheme.Cream);

            UnityEngine.UI.Button closeButton = MasterSmithUI.CreateButton(
                "CloseInventoryButton",
                inventoryPanel.transform,
                new Vector2(0.28f, 0.08f),
                new Vector2(0.72f, 0.20f),
                Vector2.zero,
                Vector2.zero,
                "FECHAR",
                MasterSmithTheme.PanelLight,
                out TMPro.TextMeshProUGUI closeLabel);
            closeLabel.fontSize = 22f;
            closeButton.onClick.AddListener(CloseInventory);
            inventoryPanel.SetActive(false);
        }

        public void HeatAtFurnace()
        {
            ShowStatus("O metal está a aquecer no forno.");
        }

        public void OpenHammeringMinigame()
        {
            if (!isLoading)
            {
                ShowStatus("A preparar a bigorna...");
                StartCoroutine(OpenForgeAfterDelay(0.8f));
            }
        }

        public void QuenchMetal()
        {
            ShowStatus("A peça foi arrefecida no tanque.");
        }

        public void OpenChestInventory()
        {
            if (inventoryPanel != null)
            {
                inventoryPanel.SetActive(true);
                inventoryPanel.transform.SetAsLastSibling();
            }
        }

        public void CloseInventory()
        {
            if (inventoryPanel != null)
            {
                inventoryPanel.SetActive(false);
            }
        }

        private IEnumerator OpenForgeAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            BeginSceneLoad(ForgeGameScene);
        }

        private void ShowStatus(string message)
        {
            if (statusRoutine != null)
            {
                StopCoroutine(statusRoutine);
            }

            statusRoutine = StartCoroutine(ShowStatusRoutine(message));
        }

        private IEnumerator ShowStatusRoutine(string message)
        {
            statusLabel.text = message;
            statusLabel.gameObject.SetActive(true);
            yield return new WaitForSeconds(2.2f);
            statusLabel.gameObject.SetActive(false);
            statusRoutine = null;
        }

        private void BeginSceneLoad(string sceneName)
        {
            if (isLoading)
            {
                return;
            }

            isLoading = true;
            StartCoroutine(LoadSceneWithFade(sceneName));
        }

        private IEnumerator LoadSceneWithFade(string sceneName)
        {
            yield return FadeCanvas(fadeCanvasGroup.alpha, 1f, true);
            SceneManager.LoadScene(sceneName);
        }

        private IEnumerator FadeCanvas(float from, float to, bool blockRaycasts)
        {
            fadeCanvasGroup.blocksRaycasts = blockRaycasts;
            float elapsed = 0f;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                fadeCanvasGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / fadeDuration));
                yield return null;
            }

            fadeCanvasGroup.alpha = to;
            fadeCanvasGroup.blocksRaycasts = blockRaycasts && to > 0.01f;
        }

        private static void EnsureCamera()
        {
            if (Camera.main != null)
            {
                return;
            }

            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            camera.allowDynamicResolution = false;
            camera.transform.position = new Vector3(0f, 0f, -10f);
        }
    }
}
