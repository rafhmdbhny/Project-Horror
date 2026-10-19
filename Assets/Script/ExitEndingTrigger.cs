using UnityEngine;
using UnityEngine.Video;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ExitEndingTrigger : MonoBehaviour
{
    private const string CreditVideoFileName = "EndingCredits.mp4";
    private const string LegendaryCatRipVideoFileName = "LegendaryCatRip.mp4";

    [Header("UI & Barrier References")]
    public GameObject exitBarrier;      // Tembok/penghalang fisik
    public GameObject videoPanelUI;     // Panel Canvas UI Video

    [Header("Video Settings")]
    public VideoPlayer videoPlayer;     // Komponen VideoPlayer
    public VideoClip creditCutscene;    // Video Credit Scene / Ending
    [SerializeField] private VideoClip legendaryCatRipCutscene;

    [Header("Scene Settings")]
    public string mainMenuSceneName = "MainMenu";

    private bool isPlaying = false;
    private RawImage videoDisplay;
    private RectTransform videoDisplayRect;
    private int lastScreenWidth;
    private int lastScreenHeight;

    private void Awake()
    {
        if (videoPlayer != null)
        {
            videoPlayer.playOnAwake = false;
            videoPlayer.Stop();
        }
    }

    private void Start()
    {
        ConfigureVideoDisplay();
        if (videoPanelUI != null) videoPanelUI.SetActive(false);
    }

    private void Update()
    {
        if (isPlaying && (Screen.width != lastScreenWidth || Screen.height != lastScreenHeight))
        {
            FitVideoToScreen();
        }
    }

    public bool TryPlayEnding()
    {
        if (isPlaying)
        {
            return false;
        }

        if (LockerKeyManager.Instance == null || !LockerKeyManager.Instance.hasKey)
        {
            Debug.Log("Ending tidak dapat dimulai karena kunci belum dimiliki pemain.", this);
            return false;
        }

        if (videoPlayer == null ||
            (Application.platform != RuntimePlatform.WebGLPlayer &&
             (creditCutscene == null || legendaryCatRipCutscene == null)))
        {
            Debug.LogError("Ending membutuhkan VideoPlayer, video credits, dan video RIP Legendary Cat.", this);
            return false;
        }

        if (!CharacterHealthSystem.TryBeginEnding())
        {
            return false;
        }

        GameplayHud gameplayHud = FindFirstObjectByType<GameplayHud>();
        if (gameplayHud != null)
        {
            gameplayHud.HideForEnding();
        }

        isPlaying = true;

        // 1. Matikan tembok barrier fisik jika masih aktif
        if (exitBarrier != null)
        {
            exitBarrier.SetActive(false);
        }

        videoPlayer.loopPointReached -= OnCreditVideoEnd;
        videoPlayer.loopPointReached -= OnLegendaryCatRipVideoEnd;
        videoPlayer.loopPointReached += OnCreditVideoEnd;
        if (videoPanelUI != null) videoPanelUI.SetActive(true);
        FitVideoToScreen();
        PlayVideo(creditCutscene, CreditVideoFileName);

        return true;
    }

    private void ConfigureVideoDisplay()
    {
        if (videoPanelUI == null)
        {
            return;
        }

        RectTransform panelRect = videoPanelUI.GetComponent<RectTransform>();
        if (panelRect != null)
        {
            panelRect.SetParent(null, false);
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = Vector2.zero;
            panelRect.localPosition = Vector3.zero;
            panelRect.localScale = Vector3.one;
        }

        Canvas videoCanvas = videoPanelUI.GetComponent<Canvas>();
        if (videoCanvas == null)
        {
            videoCanvas = videoPanelUI.AddComponent<Canvas>();
        }
        videoCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        videoCanvas.overrideSorting = true;
        videoCanvas.sortingOrder = 1000;

        Image background = videoPanelUI.GetComponent<Image>();
        if (background == null)
        {
            background = videoPanelUI.AddComponent<Image>();
        }
        background.color = Color.black;
        background.raycastTarget = false;

        CanvasScaler scaler = videoPanelUI.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        videoDisplay = videoPanelUI.GetComponentInChildren<RawImage>(true);
        if (videoDisplay != null)
        {
            videoDisplayRect = videoDisplay.rectTransform;
            videoDisplay.raycastTarget = false;
        }
    }

    private void FitVideoToScreen()
    {
        lastScreenWidth = Screen.width;
        lastScreenHeight = Screen.height;
        if (videoDisplayRect == null || lastScreenWidth <= 0 || lastScreenHeight <= 0)
        {
            return;
        }

        CanvasScaler scaler = videoPanelUI.GetComponent<CanvasScaler>();
        float scaleFactor = scaler != null ? scaler.scaleFactor : 1f;
        float screenAspect = (float)lastScreenWidth / lastScreenHeight;
        float videoWidth = screenAspect > 16f / 9f
            ? lastScreenHeight * 16f / 9f
            : lastScreenWidth;
        float videoHeight = screenAspect > 16f / 9f
            ? lastScreenHeight
            : lastScreenWidth * 9f / 16f;

        videoDisplayRect.anchorMin = new Vector2(0.5f, 0.5f);
        videoDisplayRect.anchorMax = new Vector2(0.5f, 0.5f);
        videoDisplayRect.pivot = new Vector2(0.5f, 0.5f);
        videoDisplayRect.anchoredPosition = Vector2.zero;
        videoDisplayRect.sizeDelta = new Vector2(videoWidth / scaleFactor, videoHeight / scaleFactor);
        lastScreenWidth = Screen.width;
        lastScreenHeight = Screen.height;
    }

    private void PlayVideo(VideoClip clip, string webFileName)
    {
        videoPlayer.Stop();
        videoPlayer.source = Application.platform == RuntimePlatform.WebGLPlayer
            ? VideoSource.Url
            : VideoSource.VideoClip;

        if (Application.platform == RuntimePlatform.WebGLPlayer)
        {
            videoPlayer.clip = null;
            videoPlayer.url = $"{Application.streamingAssetsPath.TrimEnd('/', '\\')}/{webFileName}";
        }
        else
        {
            videoPlayer.url = string.Empty;
            videoPlayer.clip = clip;
        }

        videoPlayer.aspectRatio = VideoAspectRatio.FitInside;
        videoPlayer.prepareCompleted -= OnVideoPrepared;
        videoPlayer.prepareCompleted += OnVideoPrepared;
        videoPlayer.errorReceived -= OnVideoError;
        videoPlayer.errorReceived += OnVideoError;
        videoPlayer.Prepare();
    }

    private void OnVideoPrepared(VideoPlayer vp)
    {
        vp.prepareCompleted -= OnVideoPrepared;
        if (isPlaying)
        {
            vp.Play();
        }
    }

    private void OnVideoError(VideoPlayer vp, string message)
    {
        Debug.LogError($"Video ending gagal diputar: {message}", this);
        isPlaying = false;

        if (vp != null)
        {
            vp.loopPointReached -= OnCreditVideoEnd;
            vp.loopPointReached -= OnLegendaryCatRipVideoEnd;
            vp.prepareCompleted -= OnVideoPrepared;
            vp.errorReceived -= OnVideoError;
            vp.Stop();
        }

        if (videoPanelUI != null)
        {
            videoPanelUI.SetActive(false);
        }

        LoadMainMenu();
    }

    private void OnCreditVideoEnd(VideoPlayer vp)
    {
        if (vp == null)
        {
            Debug.LogError("Video credits selesai tanpa VideoPlayer yang valid.", this);
            LoadMainMenu();
            return;
        }

        vp.loopPointReached -= OnCreditVideoEnd;
        vp.Stop();
        vp.loopPointReached += OnLegendaryCatRipVideoEnd;
        PlayVideo(legendaryCatRipCutscene, LegendaryCatRipVideoFileName);
    }

    private void OnLegendaryCatRipVideoEnd(VideoPlayer vp)
    {
        if (vp != null)
        {
            vp.loopPointReached -= OnLegendaryCatRipVideoEnd;
            vp.Stop();
            vp.clip = null;
            vp.url = string.Empty;
        }

        if (videoPanelUI != null) videoPanelUI.SetActive(false);
        LoadMainMenu();
    }

    private void LoadMainMenu()
    {
        Debug.Log("--- CREDIT SCENE SELESAI, KEMBALI KE MAIN MENU ---");
        SceneManager.LoadScene(mainMenuSceneName);
    }

    private void OnDestroy()
    {
        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached -= OnCreditVideoEnd;
            videoPlayer.loopPointReached -= OnLegendaryCatRipVideoEnd;
            videoPlayer.prepareCompleted -= OnVideoPrepared;
            videoPlayer.errorReceived -= OnVideoError;
        }
    }
}