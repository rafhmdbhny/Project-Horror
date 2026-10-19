using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

public class SleepManager : MonoBehaviour
{
    [Header("Video Players")]
    [SerializeField] private VideoPlayer arayaVideoPlayer;
    [SerializeField] private VideoPlayer ciputraVideoPlayer;
    [SerializeField] private GameObject videoPanelUI;

    [Header("Video Tidur Araya (Urutkan: Day 1, 2, 3)")]
    [SerializeField] private VideoClip[] arayaSleepVideos;

    [Header("Video Tidur Ciputra (Urutkan: Day 2, 3)")]
    [SerializeField] private VideoClip[] ciputraSleepVideos;

    private Canvas videoCanvas;
    private Image videoBackground;
    private RawImage arayaVideoImage;
    private RawImage ciputraVideoImage;
    private RenderTexture arayaRenderTexture;
    private RenderTexture ciputraRenderTexture;
    private bool isPlaying;
    private bool isCiputraPlaying;
    private bool arayaVideoFinished;
    private bool ciputraVideoFinished;
    private bool isCaughtVideoPlaying;
    private Action caughtVideoFinishedCallback;

    public bool IsPlaying => isPlaying;
    public GameObject VideoPanelUI => videoPanelUI;

    private void Start()
    {
        if (videoPanelUI == null)
        {
            Debug.LogError("SleepManager: Video Panel UI belum di-assign.", this);
            return;
        }

        videoCanvas = videoPanelUI.GetComponent<Canvas>();
        if (videoCanvas == null)
        {
            Debug.LogError("SleepManager: Video Panel UI harus memiliki komponen Canvas.", videoPanelUI);
            return;
        }

        arayaVideoImage = videoPanelUI.GetComponentInChildren<RawImage>(true);
        if (arayaVideoImage == null)
        {
            Debug.LogError("SleepManager: RawImage untuk video Araya tidak ditemukan di dalam Video Panel UI.", videoPanelUI);
            return;
        }

        Transform videoContainer = arayaVideoImage.transform.parent;
        videoBackground = CreateVideoBackground(videoContainer);
        ciputraVideoImage = CreateCiputraVideoImage(videoContainer);
        arayaRenderTexture = CreateRenderTexture("Araya Sleep Video");
        ciputraRenderTexture = CreateRenderTexture("Ciputra Sleep Video");

        RectTransform panelRect = videoPanelUI.GetComponent<RectTransform>();
        panelRect.SetParent(null, false);
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = Vector2.zero;
        panelRect.localPosition = Vector3.zero;
        panelRect.localScale = Vector3.one;

        CanvasScaler scaler = videoPanelUI.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        videoCanvas.overrideSorting = true;
        videoCanvas.sortingOrder = 1000;
        arayaVideoImage.raycastTarget = false;
        arayaVideoImage.texture = arayaRenderTexture;
        ciputraVideoImage.texture = ciputraRenderTexture;
        videoBackground.transform.SetAsFirstSibling();
        arayaVideoImage.transform.SetAsLastSibling();
        ciputraVideoImage.transform.SetAsLastSibling();
        ciputraVideoImage.gameObject.SetActive(false);
        videoCanvas.enabled = false;

        ConfigureVideoPlayer(arayaVideoPlayer, arayaRenderTexture);
        ConfigureVideoPlayer(ciputraVideoPlayer, ciputraRenderTexture);
    }

    public void SetVideoPanelActive(bool active)
    {
        if (videoCanvas != null)
        {
            videoCanvas.enabled = active;
        }
        else if (videoPanelUI != null)
        {
            videoPanelUI.SetActive(active);
        }
    }

    public bool TryPlaySleepVideos(int day)
    {
        if (isPlaying)
        {
            Debug.LogWarning("SleepManager: Video tidur sedang diputar.", this);
            return false;
        }

        if (videoCanvas == null || arayaVideoImage == null || ciputraVideoImage == null)
        {
            Debug.LogError("SleepManager: Setup UI video tidur belum siap.", this);
            return false;
        }

        int arayaIndex = day - 1;
        if (arayaSleepVideos == null || arayaIndex < 0 || arayaIndex >= arayaSleepVideos.Length ||
            arayaSleepVideos[arayaIndex] == null)
        {
            Debug.LogError($"SleepManager: Video Araya untuk Day {day} belum di-assign.", this);
            return false;
        }

        isCiputraPlaying = day >= 2;
        int ciputraIndex = day - 2;
        if (isCiputraPlaying &&
            (ciputraSleepVideos == null || ciputraIndex < 0 || ciputraIndex >= ciputraSleepVideos.Length ||
             ciputraSleepVideos[ciputraIndex] == null))
        {
            Debug.LogError($"SleepManager: Video Ciputra untuk Day {day} belum di-assign.", this);
            return false;
        }

        if (arayaVideoPlayer == null || !arayaVideoPlayer.isActiveAndEnabled)
        {
            Debug.LogError("SleepManager: VideoPlayer Araya belum di-assign atau tidak aktif.", this);
            return false;
        }

        if (isCiputraPlaying && (ciputraVideoPlayer == null || !ciputraVideoPlayer.isActiveAndEnabled))
        {
            Debug.LogError("SleepManager: VideoPlayer Ciputra belum di-assign atau tidak aktif.", this);
            return false;
        }

        arayaVideoFinished = false;
        ciputraVideoFinished = !isCiputraPlaying;
        int arayaWidth = isCiputraPlaying ? Mathf.CeilToInt(Screen.width * 0.5f) : Screen.width;
        ResizeRenderTexture(arayaRenderTexture, arayaWidth, Screen.height);
        SetImageViewport(arayaVideoImage.rectTransform, 0f, isCiputraPlaying ? 0.5f : 1f);
        arayaVideoImage.gameObject.SetActive(true);

        if (isCiputraPlaying)
        {
            ResizeRenderTexture(ciputraRenderTexture, Mathf.CeilToInt(Screen.width * 0.5f), Screen.height);
            SetImageViewport(ciputraVideoImage.rectTransform, 0.5f, 1f);
            ciputraVideoImage.gameObject.SetActive(true);
        }
        else
        {
            ciputraVideoPlayer.Stop();
            ciputraVideoPlayer.clip = null;
            ciputraVideoImage.gameObject.SetActive(false);
        }

        isPlaying = true;
        videoCanvas.enabled = true;
        GameplayHud.SetCutscenePlaying(true);
        SubscribeToVideoEvents();
        WebGLVideoUtility.Play(arayaVideoPlayer, arayaSleepVideos[arayaIndex], this);
        if (isCiputraPlaying)
        {
            WebGLVideoUtility.Play(ciputraVideoPlayer, ciputraSleepVideos[ciputraIndex], this);
        }

        return true;
    }

    public bool TryPlayCaughtVideo(VideoClip clip, Action onFinished)
    {
        if (isPlaying)
        {
            Debug.LogWarning("SleepManager: Tidak dapat memulai video tertangkap karena video lain sedang diputar.", this);
            return false;
        }

        if (clip == null || videoCanvas == null || arayaVideoPlayer == null || arayaVideoImage == null)
        {
            Debug.LogError("SleepManager: Video tertangkap atau referensi pemutar/UI belum siap.", this);
            return false;
        }

        UnsubscribeFromVideoEvents();
        arayaVideoPlayer.Stop();
        if (ciputraVideoPlayer != null)
        {
            ciputraVideoPlayer.Stop();
        }

        isPlaying = true;
        isCiputraPlaying = false;
        isCaughtVideoPlaying = true;
        caughtVideoFinishedCallback = onFinished;
        arayaVideoFinished = false;
        ciputraVideoFinished = true;
        GameplayHud.SetCutscenePlaying(true);

        ResizeRenderTexture(arayaRenderTexture, Screen.width, Screen.height);
        SetImageViewport(arayaVideoImage.rectTransform, 0f, 1f);
        arayaVideoImage.gameObject.SetActive(true);
        if (ciputraVideoImage != null)
        {
            ciputraVideoImage.gameObject.SetActive(false);
        }

        videoCanvas.enabled = true;
        SubscribeToVideoEvents();

        WebGLVideoUtility.Play(arayaVideoPlayer, clip, this, () =>
        {
            OnArayaVideoFinished(arayaVideoPlayer);
        });

        return true;
    }

    public void HideVideoPanel()
    {
        UnsubscribeFromVideoEvents();

        if (arayaVideoPlayer != null)
        {
            arayaVideoPlayer.Stop();
        }

        if (ciputraVideoPlayer != null)
        {
            ciputraVideoPlayer.Stop();
        }

        isPlaying = false;
        isCaughtVideoPlaying = false;
        caughtVideoFinishedCallback = null;
        GameplayHud.SetCutscenePlaying(false);

        if (videoCanvas != null)
        {
            videoCanvas.enabled = false;
        }
    }

    private static void ConfigureVideoPlayer(VideoPlayer player, RenderTexture target)
    {
        if (player == null) return;

        player.playOnAwake = false;
        player.renderMode = VideoRenderMode.RenderTexture;
        player.aspectRatio = VideoAspectRatio.FitInside;
        player.waitForFirstFrame = true;
        player.targetTexture = target;
    }

    private static RenderTexture CreateRenderTexture(string textureName)
    {
        var texture = new RenderTexture(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height), 0)
        {
            name = textureName
        };
        texture.Create();
        return texture;
    }

    private static void ResizeRenderTexture(RenderTexture texture, int width, int height)
    {
        width = Mathf.Max(1, width);
        height = Mathf.Max(1, height);
        if (texture.width == width && texture.height == height && texture.IsCreated())
        {
            return;
        }

        if (texture.IsCreated())
        {
            texture.Release();
        }

        texture.width = width;
        texture.height = height;
        texture.Create();
    }

    private static void SetImageViewport(RectTransform rectTransform, float minX, float maxX)
    {
        rectTransform.anchorMin = new Vector2(minX, 0f);
        rectTransform.anchorMax = new Vector2(maxX, 1f);
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
        rectTransform.anchoredPosition = Vector2.zero;
    }

    private static RawImage CreateCiputraVideoImage(Transform parent)
    {
        var imageObject = new GameObject("Ciputra Video", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        imageObject.transform.SetParent(parent, false);
        var image = imageObject.GetComponent<RawImage>();
        image.raycastTarget = false;
        return image;
    }

    private static Image CreateVideoBackground(Transform parent)
    {
        var backgroundObject = new GameObject("Sleep Video Background", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        backgroundObject.transform.SetParent(parent, false);

        var background = backgroundObject.GetComponent<Image>();
        background.color = Color.black;
        background.raycastTarget = false;
        SetImageViewport(background.rectTransform, 0f, 1f);
        return background;
    }

    private void SubscribeToVideoEvents()
    {
        arayaVideoPlayer.loopPointReached -= OnArayaVideoFinished;
        arayaVideoPlayer.loopPointReached += OnArayaVideoFinished;
        arayaVideoPlayer.errorReceived -= OnVideoError;
        arayaVideoPlayer.errorReceived += OnVideoError;

        if (isCiputraPlaying)
        {
            ciputraVideoPlayer.loopPointReached -= OnCiputraVideoFinished;
            ciputraVideoPlayer.loopPointReached += OnCiputraVideoFinished;
            ciputraVideoPlayer.errorReceived -= OnVideoError;
            ciputraVideoPlayer.errorReceived += OnVideoError;
        }
    }

    private void UnsubscribeFromVideoEvents()
    {
        if (arayaVideoPlayer != null)
        {
            arayaVideoPlayer.loopPointReached -= OnArayaVideoFinished;
            arayaVideoPlayer.errorReceived -= OnVideoError;
        }

        if (ciputraVideoPlayer != null)
        {
            ciputraVideoPlayer.loopPointReached -= OnCiputraVideoFinished;
            ciputraVideoPlayer.errorReceived -= OnVideoError;
        }
    }

    private void OnArayaVideoFinished(VideoPlayer source)
    {
        if (isCaughtVideoPlaying)
        {
            isCaughtVideoPlaying = false;
            isPlaying = false;
            GameplayHud.SetCutscenePlaying(false);
            UnsubscribeFromVideoEvents();
            if (videoCanvas != null) videoCanvas.enabled = false;
            source.Pause();

            Action onFinished = caughtVideoFinishedCallback;
            caughtVideoFinishedCallback = null;
            onFinished?.Invoke();
            return;
        }

        arayaVideoFinished = true;
        CompleteSleepIfVideosFinished();
    }

    private void OnCiputraVideoFinished(VideoPlayer source)
    {
        ciputraVideoFinished = true;
        CompleteSleepIfVideosFinished();
    }

    private void CompleteSleepIfVideosFinished()
    {
        if (!arayaVideoFinished || !ciputraVideoFinished) return;

        UnsubscribeFromVideoEvents();
        arayaVideoPlayer.Stop();
        if (isCiputraPlaying)
        {
            ciputraVideoPlayer.Stop();
        }

        isPlaying = false;
        GameplayHud.SetCutscenePlaying(false);
        if (videoCanvas != null) videoCanvas.enabled = false;

        if (DayManager.Instance == null)
        {
            Debug.LogError("SleepManager: DayManager tidak ditemukan setelah video tidur selesai.", this);
            return;
        }

        DayManager.Instance.NextDay();
    }

    private void OnVideoError(VideoPlayer source, string message)
    {
        Debug.LogError($"SleepManager: Video gagal diputar pada {source.name}: {message}", source);
        bool wasCaughtVideo = isCaughtVideoPlaying;
        isCaughtVideoPlaying = false;
        isPlaying = false;
        GameplayHud.SetCutscenePlaying(false);
        Action onCaughtVideoError = caughtVideoFinishedCallback;
        caughtVideoFinishedCallback = null;
        UnsubscribeFromVideoEvents();
        arayaVideoPlayer.Stop();
        if (ciputraVideoPlayer != null)
        {
            ciputraVideoPlayer.Stop();
        }

        if (videoCanvas != null) videoCanvas.enabled = false;

        if (wasCaughtVideo)
        {
            onCaughtVideoError?.Invoke();
        }
    }

    private void OnDestroy()
    {
        GameplayHud.SetCutscenePlaying(false);
        UnsubscribeFromVideoEvents();

        if (arayaRenderTexture != null) arayaRenderTexture.Release();
        if (ciputraRenderTexture != null) ciputraRenderTexture.Release();
        if (ciputraVideoImage != null) Destroy(ciputraVideoImage.gameObject);
    }
}