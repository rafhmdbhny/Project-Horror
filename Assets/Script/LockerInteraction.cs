using System.Collections;
using UnityEngine;

public class LockerInteraction : MonoBehaviour
{
    [Header("UI Reference")]
    public GameObject fPromptUI; // UI Gambar Tombol F

    [Header("References")]
    public DayManager dayManager;
    public CanvasGroup fadePanelCanvasGroup; // SAMA SEPERTI BED: Masukkan FadePanel di sini

    [Header("Search Settings")]
    public float searchDuration = 1.0f; // Durasi menggeledah saat layar gelap (detik)

    private bool containsKey = false;
    private bool isPlayerInRange = false;
    private bool isSearched = false;
    private bool isSearching = false;

    private void Start()
    {
        if (fPromptUI != null) fPromptUI.SetActive(false);
    }

    public void SetHasKey(bool value)
    {
        containsKey = value;
        isSearched = false;
    }

    private void Update()
    {
        // Tombol F bisa ditekan jika pemain di dekat loker dan tidak sedang menggeledah
        if (isPlayerInRange && !isSearching && Input.GetKeyDown(KeyCode.F))
        {
            if (dayManager != null && dayManager.currentDay == 3 && dayManager.isNight)
            {
                // Jika FadePanel diisi di Inspector, jalankan efek layar gelap
                if (fadePanelCanvasGroup != null)
                {
                    StartCoroutine(SearchLockerWithFade());
                }
                else
                {
                    // Jika FadePanel kosong, periksa secara langsung
                    CheckLocker();
                }
            }
        }
    }

    private IEnumerator SearchLockerWithFade()
    {
        isSearching = true;
        if (fPromptUI != null) fPromptUI.SetActive(false);

        // 1. Fade Layar Menjadi Gelap
        float timer = 0f;
        while (timer < 0.3f)
        {
            timer += Time.deltaTime;
            fadePanelCanvasGroup.alpha = Mathf.Lerp(0f, 1f, timer / 0.3f);
            yield return null;
        }
        fadePanelCanvasGroup.alpha = 1f;

        // 2. Proses Menggeledah di Dalam Kegelapan
        yield return new WaitForSeconds(searchDuration);
        CheckLocker();

        // 3. Fade Layar Kembali Terang
        timer = 0f;
        while (timer < 0.3f)
        {
            timer += Time.deltaTime;
            fadePanelCanvasGroup.alpha = Mathf.Lerp(1f, 0f, timer / 0.3f);
            yield return null;
        }
        fadePanelCanvasGroup.alpha = 0f;

        isSearching = false;

        // Tampilkan kembali prompt F jika belum dapet kunci
        if (isPlayerInRange && !LockerKeyManager.Instance.hasKey && fPromptUI != null)
        {
            fPromptUI.SetActive(true);
        }
    }

    void CheckLocker()
    {
        if (isSearched)
        {
            Debug.Log("Loker ini sudah diperiksa (KOSONG).");
            return;
        }

        if (LockerKeyManager.Instance.hasKey)
        {
            Debug.Log("Kamu sudah memegang kunci pintu keluar!");
            return;
        }

        isSearched = true;

        if (containsKey)
        {
            LockerKeyManager.Instance.hasKey = true;
            LockerKeyManager.Instance.NotifyKeyCollected();
            Debug.Log("DAPAT KUNCI! Kamu menemukan Kunci Pintu Keluar di loker ini!");
            if (fPromptUI != null) fPromptUI.SetActive(false);
        }
        else
        {
            Debug.Log("Loker ini kosong... cari di loker lain!");
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = true;
            if (dayManager != null && dayManager.currentDay == 3 && dayManager.isNight && !LockerKeyManager.Instance.hasKey && !isSearching)
            {
                if (fPromptUI != null) fPromptUI.SetActive(true);
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = false;
            if (fPromptUI != null) fPromptUI.SetActive(false);
        }
    }
}