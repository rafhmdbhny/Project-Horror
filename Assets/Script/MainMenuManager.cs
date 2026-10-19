using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Video;

public class MainMenuManager : MonoBehaviour
{
    private const string AnnouncementVideoFileName = "Annoucement.mp4";

    [Header("Main Menu UI")]
    [SerializeField] private Canvas menuCanvas;
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private VideoPlayer announcementVideoPlayer;

    private const string VolumePreferenceKey = "MasterVolume";
    private const float DefaultVolume = 0.5f;
    private GameObject optionsPanel;
    private Slider volumeSlider;
    private TMP_Text volumeValueText;
    private Sprite uiSprite;
    private Canvas announcementCanvas;
    private RenderTexture announcementRenderTexture;
    private bool isStartingGame;
    private bool hasLoadedGameplay;

    private void Awake()
    {
        AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumePreferenceKey, DefaultVolume));
        StartMenuVideos();

        if (menuCanvas == null || menuPanel == null)
        {
            Debug.LogError("MainMenuManager: Assign Canvas dan Menu Panel di Inspector.", this);
            return;
        }

        StyleExistingMenuText();
        CreateOptionsPanel();
    }

    private void StartMenuVideos()
    {
        foreach (VideoPlayer player in FindObjectsByType<VideoPlayer>(FindObjectsSortMode.None))
        {
            if (player.clip == null)
            {
                continue;
            }
            VideoClip clip = player.clip;
            WebGLVideoUtility.Play(player, clip, this);
        }
    }

    public void PlayGame()
    {
        if (isStartingGame)
        {
            return;
        }

        if (announcementVideoPlayer == null)
        {
            Debug.LogError("MainMenuManager: VideoPlayer untuk Annoucement belum di-assign.", this);
            return;
        }

        isStartingGame = true;
        if (menuPanel != null)
        {
            menuPanel.SetActive(false);
        }

        announcementVideoPlayer.Stop();
        announcementRenderTexture = new RenderTexture(
            Mathf.Max(Screen.width, 1), Mathf.Max(Screen.height, 1), 0, RenderTextureFormat.ARGB32)
        {
            name = "Announcement Video"
        };
        announcementRenderTexture.Create();

        GameObject canvasObject = new GameObject("Announcement Video Canvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        announcementCanvas = canvasObject.GetComponent<Canvas>();
        announcementCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        announcementCanvas.overrideSorting = true;
        announcementCanvas.sortingOrder = 1000;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject displayObject = new GameObject("Announcement Video Display",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        displayObject.transform.SetParent(canvasObject.transform, false);
        RectTransform displayRect = displayObject.GetComponent<RectTransform>();
        displayRect.anchorMin = Vector2.zero;
        displayRect.anchorMax = Vector2.one;
        displayRect.offsetMin = Vector2.zero;
        displayRect.offsetMax = Vector2.zero;

        RawImage display = displayObject.GetComponent<RawImage>();
        display.texture = announcementRenderTexture;
        display.raycastTarget = false;

        announcementVideoPlayer.source = VideoSource.Url;
        announcementVideoPlayer.clip = null;
        announcementVideoPlayer.url =
            $"{Application.streamingAssetsPath.TrimEnd('/', '\\')}/{AnnouncementVideoFileName}";
        announcementVideoPlayer.playOnAwake = false;
        announcementVideoPlayer.isLooping = false;
        announcementVideoPlayer.renderMode = VideoRenderMode.RenderTexture;
        announcementVideoPlayer.targetTexture = announcementRenderTexture;
        announcementVideoPlayer.aspectRatio = VideoAspectRatio.FitInside;
        announcementVideoPlayer.waitForFirstFrame = true;
        announcementVideoPlayer.prepareCompleted -= OnAnnouncementPrepared;
        announcementVideoPlayer.loopPointReached -= OnAnnouncementFinished;
        announcementVideoPlayer.errorReceived -= OnAnnouncementError;
        announcementVideoPlayer.prepareCompleted += OnAnnouncementPrepared;
        announcementVideoPlayer.loopPointReached += OnAnnouncementFinished;
        announcementVideoPlayer.errorReceived += OnAnnouncementError;
        announcementVideoPlayer.Prepare();
    }

    private void OnAnnouncementPrepared(VideoPlayer player)
    {
        player.prepareCompleted -= OnAnnouncementPrepared;
        if (isStartingGame)
        {
            player.Play();
        }
    }

    private void OnAnnouncementFinished(VideoPlayer player)
    {
        player.loopPointReached -= OnAnnouncementFinished;
        LoadGameplay();
    }

    private void OnAnnouncementError(VideoPlayer player, string message)
    {
        Debug.LogError($"MainMenuManager: Announcement gagal diputar dari '{player.url}': {message}", this);
        player.errorReceived -= OnAnnouncementError;
        LoadGameplay();
    }

    private void LoadGameplay()
    {
        if (hasLoadedGameplay)
        {
            return;
        }

        hasLoadedGameplay = true;
        if (announcementVideoPlayer != null)
        {
            announcementVideoPlayer.prepareCompleted -= OnAnnouncementPrepared;
            announcementVideoPlayer.loopPointReached -= OnAnnouncementFinished;
            announcementVideoPlayer.errorReceived -= OnAnnouncementError;
            announcementVideoPlayer.Stop();
            announcementVideoPlayer.targetTexture = null;
        }

        if (announcementRenderTexture != null)
        {
            announcementRenderTexture.Release();
            Destroy(announcementRenderTexture);
            announcementRenderTexture = null;
        }

        if (announcementCanvas != null)
        {
            Destroy(announcementCanvas.gameObject);
            announcementCanvas = null;
        }

        SceneManager.LoadScene("Gameplay");
    }

    private void OnDestroy()
    {
        if (announcementVideoPlayer != null)
        {
            announcementVideoPlayer.prepareCompleted -= OnAnnouncementPrepared;
            announcementVideoPlayer.loopPointReached -= OnAnnouncementFinished;
            announcementVideoPlayer.errorReceived -= OnAnnouncementError;
        }

        if (announcementRenderTexture != null)
        {
            announcementRenderTexture.Release();
            Destroy(announcementRenderTexture);
        }
    }

    public void OpenOptions()
    {
        if (optionsPanel == null)
        {
            Debug.LogError("MainMenuManager: Panel Options belum berhasil dibuat.", this);
            return;
        }

        menuPanel.SetActive(false);
        optionsPanel.SetActive(true);
        volumeSlider.SetValueWithoutNotify(AudioListener.volume);
        UpdateVolumeLabel(AudioListener.volume);
    }

    public void CloseOptions()
    {
        if (optionsPanel != null) optionsPanel.SetActive(false);
        if (menuPanel != null) menuPanel.SetActive(true);
    }

    public void QuitGame()
    {
        Debug.Log("Game Keluar!");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void CreateOptionsPanel()
    {
        optionsPanel = CreateRectObject("Options Panel", menuCanvas.transform, Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero, Vector2.zero);
        optionsPanel.transform.SetAsLastSibling();

        Image dimmer = optionsPanel.AddComponent<Image>();
        dimmer.sprite = GetUiSprite();
        dimmer.color = new Color(0.015f, 0.02f, 0.035f, 0.82f);
        dimmer.raycastTarget = true;

        GameObject card = CreateRectObject("Options Card", optionsPanel.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(1000f, 760f));
        Image cardImage = card.AddComponent<Image>();
        cardImage.sprite = GetUiSprite();
        cardImage.color = new Color(0.055f, 0.07f, 0.105f, 0.98f);
        cardImage.raycastTarget = true;

        Outline outline = card.AddComponent<Outline>();
        outline.effectColor = new Color(0.54f, 0.39f, 0.29f, 0.95f);
        outline.effectDistance = new Vector2(2f, -2f);

        CreateLabel(card.transform, "Options Title", "OPTIONS",
            new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(800f, 70f),
            54, TextAlignmentOptions.Center, new Color(0.98f, 0.81f, 0.52f, 1f));
        CreateLabel(card.transform, "Options Subtitle", "ATUR SUARA DAN LIHAT KREDIT ASET",
            new Vector2(0.5f, 1f), new Vector2(0f, -139f), new Vector2(820f, 40f),
            25, TextAlignmentOptions.Center, new Color(0.79f, 0.84f, 0.9f, 1f));
        CreateAccent(card.transform, new Vector2(0.5f, 1f), new Vector2(0f, -178f),
            new Vector2(700f, 4f), new Color(0.84f, 0.57f, 0.31f, 1f));

        CreateLabel(card.transform, "Volume Label", "VOLUME SUARA",
            new Vector2(0.5f, 1f), new Vector2(-310f, -247f), new Vector2(470f, 48f),
            30, TextAlignmentOptions.Left, Color.white);
        volumeValueText = CreateLabel(card.transform, "Volume Value", "50%",
            new Vector2(0.5f, 1f), new Vector2(355f, -247f), new Vector2(120f, 48f),
            30, TextAlignmentOptions.Right, new Color(0.98f, 0.81f, 0.52f, 1f));
        CreateVolumeSlider(card.transform);

        CreateLabel(card.transform, "Credits Heading", "TERIMA KASIH KEPADA",
            new Vector2(0.5f, 0.5f), new Vector2(0f, -5f), new Vector2(800f, 50f),
            31, TextAlignmentOptions.Center, new Color(0.98f, 0.81f, 0.52f, 1f));
        CreateLabel(card.transform, "Asset Credits",
            "Komunitas kreator aset itch.io\nPembuat aset BGM yang digunakan dalam game ini",
            new Vector2(0.5f, 0.5f), new Vector2(0f, -90f), new Vector2(820f, 120f),
            28, TextAlignmentOptions.Center, new Color(0.94f, 0.95f, 0.98f, 1f));
        CreateLabel(card.transform, "Credits Note", "Terima kasih atas karya dan dukungannya!",
            new Vector2(0.5f, 0f), new Vector2(0f, 157f), new Vector2(820f, 42f),
            22, TextAlignmentOptions.Center, new Color(0.79f, 0.84f, 0.9f, 1f));

        CreateMenuButton(card.transform, "Back To Menu Button", "KEMBALI KE MENU",
            new Vector2(0.5f, 0f), new Vector2(0f, 77f), new Vector2(390f, 84f),
            CloseOptions);
        optionsPanel.SetActive(false);
    }

    private void CreateVolumeSlider(Transform parent)
    {
        GameObject sliderObject = CreateRectObject("Volume Slider", parent,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -316f), new Vector2(700f, 30f));

        GameObject background = CreateRectObject("Slider Background", sliderObject.transform,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Image backgroundImage = background.AddComponent<Image>();
        backgroundImage.sprite = GetUiSprite();
        backgroundImage.color = new Color(0.15f, 0.19f, 0.25f, 1f);

        GameObject fillArea = CreateRectObject("Fill Area", sliderObject.transform,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            new Vector2(8f, 0f), new Vector2(-16f, 0f));
        GameObject fill = CreateRectObject("Fill", fillArea.transform,
            Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
        Image fillImage = fill.AddComponent<Image>();
        fillImage.sprite = GetUiSprite();
        fillImage.color = new Color(0.87f, 0.58f, 0.31f, 1f);
        fillImage.raycastTarget = false;

        volumeSlider = sliderObject.AddComponent<Slider>();
        volumeSlider.minValue = 0f;
        volumeSlider.maxValue = 1f;
        volumeSlider.wholeNumbers = false;
        volumeSlider.direction = Slider.Direction.LeftToRight;
        volumeSlider.fillRect = fill.GetComponent<RectTransform>();
        volumeSlider.targetGraphic = backgroundImage;
        volumeSlider.value = AudioListener.volume;
        volumeSlider.onValueChanged.AddListener(SetVolume);
    }

    private void SetVolume(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat(VolumePreferenceKey, value);
        PlayerPrefs.Save();
        UpdateVolumeLabel(value);
    }

    private void UpdateVolumeLabel(float value)
    {
        if (volumeValueText != null) volumeValueText.text = $"{Mathf.RoundToInt(value * 100f)}%";
    }

    private void CreateMenuButton(Transform parent, string objectName, string label,
        Vector2 anchor, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action)
    {
        GameObject buttonObject = CreateRectObject(objectName, parent, anchor, anchor,
            new Vector2(0.5f, 0.5f), position, size);
        Image image = buttonObject.AddComponent<Image>();
        image.sprite = GetUiSprite();
        image.color = new Color(0.32f, 0.19f, 0.16f, 1f);

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.32f, 0.19f, 0.16f, 1f);
        colors.highlightedColor = new Color(0.48f, 0.29f, 0.22f, 1f);
        colors.pressedColor = new Color(0.22f, 0.13f, 0.12f, 1f);
        button.colors = colors;
        button.onClick.AddListener(action);

        CreateLabel(buttonObject.transform, "Button Label", label,
            new Vector2(0.5f, 0.5f), Vector2.zero, size,
            27, TextAlignmentOptions.Center, Color.white);
    }

    private TextMeshProUGUI CreateLabel(Transform parent, string objectName, string value,
        Vector2 anchor, Vector2 position, Vector2 size, int fontSize, TextAlignmentOptions alignment, Color color)
    {
        GameObject labelObject = CreateRectObject(objectName, parent, anchor, anchor,
            new Vector2(0.5f, 0.5f), position, size);
        TextMeshProUGUI text = labelObject.AddComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.alignment = alignment;
        text.color = color;
        text.raycastTarget = false;
        text.enableAutoSizing = true;
        text.fontSizeMin = Mathf.Max(17f, fontSize - 3f);
        text.fontSizeMax = fontSize;
        text.margin = new Vector4(10f, 4f, 10f, 4f);
        AddTextOutline(text);
        return text;
    }

    private void StyleExistingMenuText()
    {
        TMP_Text[] labels = menuPanel.GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text label in labels)
        {
            label.font = TMP_Settings.defaultFontAsset;
            label.fontStyle = FontStyles.Bold;
            label.fontSize = 82f;
            label.fontSizeMin = 38f;
            label.fontSizeMax = 82f;
            label.enableAutoSizing = true;
            label.characterSpacing = 1.5f;
            label.color = new Color(0.98f, 0.81f, 0.62f, 1f);
            label.raycastTarget = false;
            AddTextOutline(label);
        }
    }

    private static void AddTextOutline(Graphic textGraphic)
    {
        Outline outline = textGraphic.GetComponent<Outline>();
        if (outline == null) outline = textGraphic.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.035f, 0.025f, 0.025f, 0.95f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);
        outline.useGraphicAlpha = true;
    }

    private void CreateAccent(Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color)
    {
        GameObject accent = CreateRectObject("Options Accent", parent, anchor, anchor,
            new Vector2(0.5f, 0.5f), position, size);
        Image image = accent.AddComponent<Image>();
        image.sprite = GetUiSprite();
        image.color = color;
        image.raycastTarget = false;
    }

    private static GameObject CreateRectObject(string objectName, Transform parent,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
    {
        GameObject result = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer));
        result.transform.SetParent(parent, false);
        RectTransform rect = result.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return result;
    }

    private Sprite GetUiSprite()
    {
        if (uiSprite != null) return uiSprite;

        Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
        {
            name = "Main Menu Options UI Sprite",
            hideFlags = HideFlags.DontSave,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        texture.Apply();
        uiSprite = Sprite.Create(texture, new Rect(0f, 0f, 2f, 2f),
            new Vector2(0.5f, 0.5f), 100f);
        uiSprite.hideFlags = HideFlags.DontSave;
        return uiSprite;
    }
}
