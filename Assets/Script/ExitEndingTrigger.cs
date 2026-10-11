using UnityEngine;
using UnityEngine.Video;
using UnityEngine.SceneManagement;

public class ExitEndingTrigger : MonoBehaviour
{
    [Header("UI & Barrier References")]
    public GameObject exitBarrier;      // Tembok/penghalang fisik
    public GameObject videoPanelUI;     // Panel Canvas UI Video

    [Header("Video Settings")]
    public VideoPlayer videoPlayer;     // Komponen VideoPlayer
    public VideoClip creditCutscene;    // Video Credit Scene / Ending

    [Header("Scene Settings")]
    public string mainMenuSceneName = "MainMenu";

    private bool isPlaying = false;

    private void Start()
    {
        if (videoPanelUI != null) videoPanelUI.SetActive(false);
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

        if (!CharacterHealthSystem.TryBeginEnding())
        {
            return false;
        }

        isPlaying = true;

        // 1. Matikan tembok barrier fisik jika masih aktif
        if (exitBarrier != null)
        {
            exitBarrier.SetActive(false);
        }

        // 2. Putar Video Credit Scene
        if (videoPlayer != null && creditCutscene != null)
        {
            videoPlayer.loopPointReached -= OnCreditVideoEnd;
            videoPlayer.loopPointReached += OnCreditVideoEnd;

            videoPlayer.clip = creditCutscene;
            if (videoPanelUI != null) videoPanelUI.SetActive(true);
            videoPlayer.Play();
        }
        else
        {
            // If no credit video is assigned, return to the main menu immediately.
            LoadMainMenu();
        }

        return true;
    }

    private void OnCreditVideoEnd(VideoPlayer vp)
    {
        if (vp != null)
        {
            vp.loopPointReached -= OnCreditVideoEnd;
            vp.Stop();
            vp.clip = null;
        }

        if (videoPanelUI != null) videoPanelUI.SetActive(false);

        // Return to the main menu after the credits finish.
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
        }
    }
}