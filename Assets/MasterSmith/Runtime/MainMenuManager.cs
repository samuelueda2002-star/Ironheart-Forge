using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

namespace MasterSmith
{
    [Serializable]
    public sealed class MainMenuSaveData
    {
        public int version = 1;
        public string sceneName = "Workshop";
        public string updatedUtc;
        public int orderIndex;
        public int reputation;
    }

    public sealed class MainMenuManager : MonoBehaviour
    {
        private const string MasterVolumeKey = "MasterSmith.MasterVolume";
        private const string MusicVolumeKey = "MasterSmith.MusicVolume";
        private const string SfxVolumeKey = "MasterSmith.SfxVolume";
        private const string FullscreenKey = "MasterSmith.Fullscreen";
        private const string ResolutionKey = "MasterSmith.Resolution";

        [Header("Scene Loading")]
        [SerializeField] private string workshopSceneName = MainMenuController.GameplaySceneName;
        [SerializeField, Min(0.1f)] private float fadeDuration = 0.55f;
        [SerializeField, Min(0f)] private float minimumLoadingTime = 0.35f;
        [SerializeField] private CanvasGroup fadeCanvasGroup;

        [Header("Save System")]
        [SerializeField] private string saveFileName = "master_smith_save.json";

        [Header("Menu Buttons")]
        [SerializeField] private UnityEngine.UI.Button playButton;
        [SerializeField] private UnityEngine.UI.Button continueButton;
        [SerializeField] private UnityEngine.UI.Button optionsButton;
        [SerializeField] private UnityEngine.UI.Button creditsButton;
        [SerializeField] private UnityEngine.UI.Button quitButton;

        [Header("Pop-ups")]
        [SerializeField] private GameObject optionsPanel;
        [SerializeField] private GameObject creditsPanel;
        [SerializeField] private UnityEngine.UI.Button applyOptionsButton;
        [SerializeField] private UnityEngine.UI.Button closeOptionsButton;
        [SerializeField] private UnityEngine.UI.Button closeCreditsButton;

        [Header("Options Controls")]
        [SerializeField] private UnityEngine.UI.Slider masterVolumeSlider;
        [SerializeField] private UnityEngine.UI.Slider musicVolumeSlider;
        [SerializeField] private UnityEngine.UI.Slider sfxVolumeSlider;
        [SerializeField] private TMP_Dropdown resolutionDropdown;
        [SerializeField] private UnityEngine.UI.Toggle fullscreenToggle;

        [Header("Audio")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip sfxHover;
        [SerializeField, FormerlySerializedAs("sfxClickHammer")] private AudioClip sfxHammerGood;
        [SerializeField] private AudioClip sfxGoldCoins;

        private readonly List<Resolution> availableResolutions = new List<Resolution>();
        private float musicBaseVolume = 0.32f;
        private bool isLoading;
        private ForgeCursorController cursorController;

        public static MainMenuSaveData PendingSaveData { get; private set; }

        public string SavePath
        {
            get { return Path.Combine(Application.persistentDataPath, saveFileName); }
        }

        private void Awake()
        {
            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
                sfxSource.loop = false;
            }

            if (sfxHover == null)
            {
                sfxHover = CreateMetallicClip("sfx_hover", 0.075f, 940f, 0.14f);
            }

            if (sfxHammerGood == null)
            {
                sfxHammerGood = CreateHammerGoodClip();
            }

            if (sfxGoldCoins == null)
            {
                sfxGoldCoins = CreateGoldCoinsClip();
            }
        }

        public void ConfigureRuntime(
            UnityEngine.UI.Button play,
            UnityEngine.UI.Button continueGame,
            UnityEngine.UI.Button options,
            UnityEngine.UI.Button credits,
            UnityEngine.UI.Button quit,
            CanvasGroup fade,
            GameObject optionsPopup,
            GameObject creditsPopup,
            UnityEngine.UI.Slider masterSlider,
            UnityEngine.UI.Slider musicSlider,
            UnityEngine.UI.Slider sfxSlider,
            TMP_Dropdown resolutionSelector,
            UnityEngine.UI.Toggle fullscreenSelector,
            UnityEngine.UI.Button applyOptions,
            UnityEngine.UI.Button closeOptions,
            UnityEngine.UI.Button closeCredits,
            AudioSource backgroundMusic)
        {
            playButton = play;
            continueButton = continueGame;
            optionsButton = options;
            creditsButton = credits;
            quitButton = quit;
            fadeCanvasGroup = fade;
            optionsPanel = optionsPopup;
            creditsPanel = creditsPopup;
            masterVolumeSlider = masterSlider;
            musicVolumeSlider = musicSlider;
            sfxVolumeSlider = sfxSlider;
            resolutionDropdown = resolutionSelector;
            fullscreenToggle = fullscreenSelector;
            applyOptionsButton = applyOptions;
            closeOptionsButton = closeOptions;
            closeCreditsButton = closeCredits;
            musicSource = backgroundMusic;
            ConfigureCursor(play != null ? play.GetComponentInParent<UnityEngine.Canvas>() : null);

            if (musicSource != null)
            {
                musicBaseVolume = Mathf.Max(0.01f, musicSource.volume);
            }

            WireButtons();
            ConfigureOptions();
            RefreshContinueButton();

            if (optionsPanel != null)
            {
                optionsPanel.SetActive(false);
            }

            if (creditsPanel != null)
            {
                creditsPanel.SetActive(false);
            }

            if (fadeCanvasGroup != null)
            {
                fadeCanvasGroup.alpha = 1f;
                fadeCanvasGroup.blocksRaycasts = true;
                StartCoroutine(FadeCanvas(1f, 0f, fadeDuration, false));
            }
        }

        private void WireButtons()
        {
            BindButton(playButton, StartNewGame);
            BindButton(continueButton, ContinueGame);
            BindButton(optionsButton, OpenOptions);
            BindButton(creditsButton, OpenCredits);
            BindButton(quitButton, QuitGame);
            BindButton(applyOptionsButton, ApplyOptions);
            BindButton(closeOptionsButton, CloseOptions);
            BindButton(closeCreditsButton, CloseCredits);
        }

        private void BindButton(UnityEngine.UI.Button button, UnityEngine.Events.UnityAction callback)
        {
            if (button == null)
            {
                return;
            }

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(callback);
            PixelButtonJuice feedback = button.GetComponent<PixelButtonJuice>();
            if (feedback == null)
            {
                feedback = button.gameObject.AddComponent<PixelButtonJuice>();
            }

            feedback.Configure(this);
        }

        public void StartNewGame()
        {
            PendingSaveData = null;
            BeginSceneLoad(workshopSceneName);
        }

        public void ContinueGame()
        {
            MainMenuSaveData saveData;
            if (!TryReadValidSave(out saveData))
            {
                RefreshContinueButton();
                return;
            }

            PendingSaveData = saveData;
            BeginSceneLoad(saveData.sceneName);
        }

        private void BeginSceneLoad(string sceneName)
        {
            if (isLoading || string.IsNullOrWhiteSpace(sceneName))
            {
                return;
            }

            isLoading = true;
            SetMenuInteractable(false);
            StartCoroutine(LoadSceneWithFade(sceneName));
        }

        private IEnumerator LoadSceneWithFade(string sceneName)
        {
            if (fadeCanvasGroup != null)
            {
                yield return FadeCanvas(fadeCanvasGroup.alpha, 1f, fadeDuration, true);
            }

            if (sceneName == MainMenuController.GameplaySceneName)
            {
                MainMenuController.LoadGameplayScene();
                yield break;
            }

            float loadingStartedAt = Time.unscaledTime;
            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
            if (operation == null)
            {
                isLoading = false;
                SetMenuInteractable(true);
                yield break;
            }

            operation.allowSceneActivation = false;
            while (operation.progress < 0.9f || Time.unscaledTime - loadingStartedAt < minimumLoadingTime)
            {
                yield return null;
            }

            operation.allowSceneActivation = true;
            while (!operation.isDone)
            {
                yield return null;
            }
        }

        private IEnumerator FadeCanvas(float from, float to, float duration, bool blockRaycasts)
        {
            fadeCanvasGroup.blocksRaycasts = blockRaycasts;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                fadeCanvasGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            fadeCanvasGroup.alpha = to;
            fadeCanvasGroup.blocksRaycasts = blockRaycasts && to > 0.01f;
        }

        public void RefreshContinueButton()
        {
            if (continueButton != null)
            {
                MainMenuSaveData ignored;
                continueButton.interactable = TryReadValidSave(out ignored);
            }
        }

        public bool TryReadValidSave(out MainMenuSaveData saveData)
        {
            saveData = null;
            try
            {
                if (!File.Exists(SavePath))
                {
                    return false;
                }

                string json = File.ReadAllText(SavePath);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return false;
                }

                MainMenuSaveData parsed = JsonUtility.FromJson<MainMenuSaveData>(json);
                if (parsed == null || parsed.version != 1 || string.IsNullOrWhiteSpace(parsed.sceneName))
                {
                    return false;
                }

                if (!Application.CanStreamedLevelBeLoaded(parsed.sceneName))
                {
                    return false;
                }

                saveData = parsed;
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Save do menu inválido: " + exception.Message);
                return false;
            }
        }

        public void PlayHoverSfx()
        {
            if (sfxSource != null && sfxHover != null)
            {
                sfxSource.PlayOneShot(sfxHover);
            }
        }

        public void PlayClickSfx()
        {
            PlayOneShot(sfxHammerGood);
        }

        public void PlayClickSfx(PixelButtonJuice source)
        {
            AudioClip clip = UsesGoldCoinSound(source) ? sfxGoldCoins : sfxHammerGood;
            PlayOneShot(clip);
        }

        public void SetCursorOverButton(PixelButtonJuice source, bool isOver)
        {
            if (cursorController == null)
            {
                return;
            }

            if (isOver)
            {
                cursorController.EnterButton(source);
            }
            else
            {
                cursorController.ExitButton(source);
            }
        }

        public void SetCursorPressed(PixelButtonJuice source, bool isPressed)
        {
            if (cursorController != null)
            {
                cursorController.SetPressed(source, isPressed);
            }
        }

        private void ConfigureCursor(UnityEngine.Canvas canvas)
        {
            if (canvas == null)
            {
                return;
            }

            cursorController = canvas.GetComponent<ForgeCursorController>();
            if (cursorController == null)
            {
                cursorController = canvas.gameObject.AddComponent<ForgeCursorController>();
            }

            cursorController.Configure(canvas);
        }

        private void PlayOneShot(AudioClip clip)
        {
            if (sfxSource != null && clip != null)
            {
                sfxSource.PlayOneShot(clip);
            }
        }

        private static bool UsesGoldCoinSound(PixelButtonJuice source)
        {
            if (source == null)
            {
                return false;
            }

            string identity = source.gameObject.name;
            TMPro.TextMeshProUGUI text = source.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
            if (text != null)
            {
                identity += " " + text.text;
            }

            identity = identity.ToLowerInvariant();
            return identity.Contains("shop") || identity.Contains("loja") || identity.Contains("coin") || identity.Contains("ouro");
        }

        public void OpenOptions()
        {
            if (optionsPanel != null)
            {
                optionsPanel.SetActive(true);
            }
        }

        public void CloseOptions()
        {
            if (optionsPanel != null)
            {
                optionsPanel.SetActive(false);
            }
        }

        public void OpenCredits()
        {
            if (creditsPanel != null)
            {
                creditsPanel.SetActive(true);
            }
        }

        public void CloseCredits()
        {
            if (creditsPanel != null)
            {
                creditsPanel.SetActive(false);
            }
        }

        private void ConfigureOptions()
        {
            float master = PlayerPrefs.GetFloat(MasterVolumeKey, 1f);
            float music = PlayerPrefs.GetFloat(MusicVolumeKey, 0.8f);
            float sfx = PlayerPrefs.GetFloat(SfxVolumeKey, 0.9f);

            if (masterVolumeSlider != null)
            {
                masterVolumeSlider.SetValueWithoutNotify(master);
                masterVolumeSlider.onValueChanged.AddListener(SetMasterVolumePreview);
            }

            if (musicVolumeSlider != null)
            {
                musicVolumeSlider.SetValueWithoutNotify(music);
                musicVolumeSlider.onValueChanged.AddListener(SetMusicVolumePreview);
            }

            if (sfxVolumeSlider != null)
            {
                sfxVolumeSlider.SetValueWithoutNotify(sfx);
                sfxVolumeSlider.onValueChanged.AddListener(SetSfxVolumePreview);
            }

            PopulateResolutionDropdown();
            if (fullscreenToggle != null)
            {
                fullscreenToggle.SetIsOnWithoutNotify(PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1);
            }

            SetMasterVolumePreview(master);
            SetMusicVolumePreview(music);
            SetSfxVolumePreview(sfx);
        }

        private void PopulateResolutionDropdown()
        {
            if (resolutionDropdown == null)
            {
                return;
            }

            availableResolutions.Clear();
            List<string> labels = new List<string>();
            Resolution[] systemResolutions = Screen.resolutions;
            for (int i = 0; i < systemResolutions.Length; i++)
            {
                Resolution candidate = systemResolutions[i];
                string label = candidate.width + " × " + candidate.height;
                if (labels.Contains(label))
                {
                    continue;
                }

                availableResolutions.Add(candidate);
                labels.Add(label);
            }

            if (availableResolutions.Count == 0)
            {
                Resolution fallback = new Resolution();
                fallback.width = Screen.width;
                fallback.height = Screen.height;
                availableResolutions.Add(fallback);
                labels.Add(Screen.width + " × " + Screen.height);
            }

            resolutionDropdown.ClearOptions();
            resolutionDropdown.AddOptions(labels);
            int selected = Mathf.Clamp(PlayerPrefs.GetInt(ResolutionKey, FindCurrentResolutionIndex()), 0, availableResolutions.Count - 1);
            resolutionDropdown.SetValueWithoutNotify(selected);
            resolutionDropdown.RefreshShownValue();
        }

        private int FindCurrentResolutionIndex()
        {
            for (int i = 0; i < availableResolutions.Count; i++)
            {
                if (availableResolutions[i].width == Screen.width && availableResolutions[i].height == Screen.height)
                {
                    return i;
                }
            }

            return Mathf.Max(0, availableResolutions.Count - 1);
        }

        public void ApplyOptions()
        {
            float master = masterVolumeSlider != null ? masterVolumeSlider.value : 1f;
            float music = musicVolumeSlider != null ? musicVolumeSlider.value : 0.8f;
            float sfx = sfxVolumeSlider != null ? sfxVolumeSlider.value : 0.9f;
            bool fullscreen = fullscreenToggle != null && fullscreenToggle.isOn;
            int resolutionIndex = resolutionDropdown != null ? resolutionDropdown.value : FindCurrentResolutionIndex();
            resolutionIndex = Mathf.Clamp(resolutionIndex, 0, availableResolutions.Count - 1);

            PlayerPrefs.SetFloat(MasterVolumeKey, master);
            PlayerPrefs.SetFloat(MusicVolumeKey, music);
            PlayerPrefs.SetFloat(SfxVolumeKey, sfx);
            PlayerPrefs.SetInt(FullscreenKey, fullscreen ? 1 : 0);
            PlayerPrefs.SetInt(ResolutionKey, resolutionIndex);
            PlayerPrefs.Save();

            SetMasterVolumePreview(master);
            SetMusicVolumePreview(music);
            SetSfxVolumePreview(sfx);

            Resolution selected = availableResolutions[resolutionIndex];
            Screen.SetResolution(
                selected.width,
                selected.height,
                fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
            CloseOptions();
        }

        private void SetMasterVolumePreview(float value)
        {
            AudioListener.volume = Mathf.Clamp01(value);
        }

        private void SetMusicVolumePreview(float value)
        {
            if (musicSource != null)
            {
                musicSource.volume = musicBaseVolume * Mathf.Clamp01(value);
            }
        }

        private void SetSfxVolumePreview(float value)
        {
            if (sfxSource != null)
            {
                sfxSource.volume = Mathf.Clamp01(value);
            }
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void SetMenuInteractable(bool interactable)
        {
            UnityEngine.UI.Button[] buttons = { playButton, continueButton, optionsButton, creditsButton, quitButton };
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] != null)
                {
                    buttons[i].interactable = interactable;
                }
            }
        }

        private static AudioClip CreateMetallicClip(string clipName, float duration, float frequency, float amplitude)
        {
            const int sampleRate = 44100;
            int sampleCount = Mathf.CeilToInt(duration * sampleRate);
            float[] samples = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float time = i / (float)sampleRate;
                float envelope = Mathf.Exp(-time * 32f);
                float fundamental = Mathf.Sin(2f * Mathf.PI * frequency * time);
                float overtone = Mathf.Sin(2f * Mathf.PI * frequency * 2.71f * time) * 0.38f;
                samples[i] = (fundamental + overtone) * envelope * amplitude;
            }

            AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateHammerGoodClip()
        {
            const int sampleRate = 44100;
            const float duration = 0.28f;
            int sampleCount = Mathf.CeilToInt(duration * sampleRate);
            float[] samples = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float time = i / (float)sampleRate;
                float impact = Mathf.Exp(-time * 22f);
                float resonance = Mathf.Exp(-time * 8.5f);
                float body = Mathf.Sin(2f * Mathf.PI * 176f * time) * impact;
                float ring = Mathf.Sin(2f * Mathf.PI * 527f * time) * resonance * 0.34f;
                float overtone = Mathf.Sin(2f * Mathf.PI * 913f * time) * resonance * 0.15f;
                float transient = i < 90 ? (1f - i / 90f) * Mathf.Sin(i * 2.31f) * 0.32f : 0f;
                samples[i] = Mathf.Clamp((body + ring + overtone + transient) * 0.34f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("sfx_hammer_good", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateGoldCoinsClip()
        {
            const int sampleRate = 44100;
            const float duration = 0.32f;
            int sampleCount = Mathf.CeilToInt(duration * sampleRate);
            float[] samples = new float[sampleCount];
            float[] strikeTimes = { 0f, 0.065f, 0.13f };
            float[] frequencies = { 1320f, 1640f, 1180f };
            for (int i = 0; i < sampleCount; i++)
            {
                float time = i / (float)sampleRate;
                float value = 0f;
                for (int strike = 0; strike < strikeTimes.Length; strike++)
                {
                    float localTime = time - strikeTimes[strike];
                    if (localTime < 0f)
                    {
                        continue;
                    }

                    float envelope = Mathf.Exp(-localTime * 18f);
                    value += Mathf.Sin(2f * Mathf.PI * frequencies[strike] * localTime) * envelope * 0.20f;
                    value += Mathf.Sin(2f * Mathf.PI * frequencies[strike] * 1.52f * localTime) * envelope * 0.08f;
                }

                samples[i] = Mathf.Clamp(value, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("sfx_gold_coins", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }

    public sealed class MenuButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, ISelectHandler
    {
        private MainMenuManager manager;
        private float lastHoverTime = -1f;

        public void Configure(MainMenuManager owner)
        {
            manager = owner;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            PlayHover();
        }

        public void OnSelect(BaseEventData eventData)
        {
            PlayHover();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (manager != null)
            {
                manager.PlayClickSfx();
            }
        }

        private void PlayHover()
        {
            if (manager == null || Time.unscaledTime - lastHoverTime < 0.08f)
            {
                return;
            }

            lastHoverTime = Time.unscaledTime;
            manager.PlayHoverSfx();
        }
    }
}
