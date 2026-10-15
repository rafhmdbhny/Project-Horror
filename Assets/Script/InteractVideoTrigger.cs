using UnityEngine;
using UnityEngine.Video;
using UnityEngine.Serialization;

public class InteractVideoTrigger : MonoBehaviour
{
    [Header("UI & Video Settings")]
    public GameObject videoPanelUI; 
    public VideoPlayer videoPlayer; 

    [Header("UI Prompt (Opsional)")]
    [FormerlySerializedAs("pressFPrompt")]
    [SerializeField] private GameObject pressEPrompt;

    private bool isPlayerInRange = false;
    private bool isPlaying = false;
    private bool isProcessing = false; // Kunci pengaman agar tidak bisa dipanggil 2x

    private void Start()
    {
        if (videoPanelUI != null) videoPanelUI.SetActive(false);
        if (pressEPrompt != null) pressEPrompt.SetActive(false);
    }

    private void Update()
    {
        // Pemicu hanya aktif jika pemain menekan E, di area kasur, tidak sedang main video, dan canSleep == true
        if (isPlayerInRange && !isPlaying && !isProcessing && Input.GetKeyDown(KeyCode.E))
        {
            if (DayManager.Instance != null && DayManager.Instance.canSleep)
            {
                DayManager.Instance.PlaySleepCutscene();
            }
            else
            {
                Debug.Log("Belum bisa tidur! Selesaikan kuis buku catatan dulu.");
            }
        }
    }

    public void PlayVideoCutscene()
    {
        if (DayManager.Instance == null)
        {
            Debug.LogError("DayManager tidak ditemukan. Cutscene tidur tidak dapat diputar.", this);
            return;
        }

        DayManager.Instance.PlaySleepCutscene();
    }

    public bool TryPlayVideoCutscene(VideoClip clip)
    {
        if (isPlaying || isProcessing) return false;

        if (clip == null)
        {
            Debug.LogError("VideoClip tidur untuk hari ini belum diisi di DayManager.", this);
            return false;
        }

        if (videoPlayer == null)
        {
            Debug.LogError("VideoPlayer belum di-assign pada InteractVideoTrigger. Cutscene tidur tidak dapat diputar.", this);
            return false;
        }

        isPlaying = true;
        isProcessing = true;
        GameplayHud.SetCutscenePlaying(true);

        if (pressEPrompt != null) pressEPrompt.SetActive(false);

        // WAJIB: Unsubscribe dulu listener lama agar tidak pernah menumpuk
        videoPlayer.loopPointReached -= OnVideoEnd;
        videoPlayer.loopPointReached += OnVideoEnd;
        videoPlayer.errorReceived -= OnVideoError;
        videoPlayer.errorReceived += OnVideoError;

        if (videoPanelUI != null) videoPanelUI.SetActive(true);
        WebGLVideoUtility.Play(videoPlayer, clip, this);
        return true;
    }

    private void OnVideoEnd(VideoPlayer vp)
    {
        // 1. LANGSUNG lepas listener agar event TIDAK BISA terpicu lagi
        if (vp != null)
        {
            vp.loopPointReached -= OnVideoEnd;
            vp.errorReceived -= OnVideoError;
            vp.Stop();
            vp.clip = null; // Kosongkan kaset video
        }

        // 2. Matikan UI Video
        if (videoPanelUI != null)
        {
            videoPanelUI.SetActive(false);
        }

        // 3. Reset status bermain
        isPlaying = false;
        GameplayHud.SetCutscenePlaying(false);

        // 4. Panggil NextDay HANYA SATU KALI
        if (DayManager.Instance != null)
        {
            DayManager.Instance.NextDay();
        }

        // 5. Buka kembali kunci pengaman setelah ganti hari selesai
        isProcessing = false;

        if (isPlayerInRange && pressEPrompt != null)
        {
            pressEPrompt.SetActive(DayManager.Instance != null && DayManager.Instance.canSleep);
        }
    }

    private void OnVideoError(VideoPlayer vp, string message)
    {
        Debug.LogError($"Cutscene tidur gagal diputar: {message}", this);
        if (vp != null)
        {
            vp.loopPointReached -= OnVideoEnd;
            vp.errorReceived -= OnVideoError;
            vp.Stop();
        }

        if (videoPanelUI != null)
        {
            videoPanelUI.SetActive(false);
        }

        isPlaying = false;
        isProcessing = false;
        GameplayHud.SetCutscenePlaying(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = true;
            bool allowedToSleep = DayManager.Instance != null && DayManager.Instance.canSleep;
            if (pressEPrompt != null && !isPlaying && allowedToSleep)
            {
                pressEPrompt.SetActive(true);
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = false;
            if (pressEPrompt != null)
            {
                pressEPrompt.SetActive(false);
            }
        }
    }

    private void OnDestroy()
    {
        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached -= OnVideoEnd;
            videoPlayer.errorReceived -= OnVideoError;
        }
    }
}