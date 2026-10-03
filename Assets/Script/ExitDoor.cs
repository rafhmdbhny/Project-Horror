using UnityEngine;

public class ExitDoor : MonoBehaviour
{
    [Header("References")]
    public DayManager dayManager;
    public GameObject fPromptUI; // UI Gambar Tombol F di dekat pintu

    private bool isPlayerInRange = false;

    private void Start()
    {
        if (fPromptUI != null) fPromptUI.SetActive(false);
    }

    private void Update()
    {
        // Tombol F hanya merespons jika player di dekat barrier dan sudah Day 3 Malam
        if (isPlayerInRange && Input.GetKeyDown(KeyCode.F))
        {
            TryUnlockDoor();
        }
    }

    void TryUnlockDoor()
    {
        if (dayManager == null) return;

        // Cek apakah sedang Day 3 Malam
        if (dayManager.currentDay == 3 && dayManager.isNight)
        {
            // Cek apakah pemain sudah menemukan kunci di loker
            if (LockerKeyManager.Instance != null && LockerKeyManager.Instance.hasKey)
            {
                Debug.Log("PINTU TERBUKA! Kamu berhasil membuka kunci dan kabur!");
                
                if (fPromptUI != null) fPromptUI.SetActive(false);
                
                // Hilangkan ExitBarrier agar lorong terbuka total
                gameObject.SetActive(false); 

                // Tampilkan Scene Ending / Tamat di sini
                // UnityEngine.SceneManagement.SceneManager.LoadScene("EndingScene");
            }
            else
            {
                Debug.Log("Pintu masih terkunci! Cari kunci di salah satu loker di hall utama!");
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Hanya memicu UI jika yang mendekat adalah Player & sudah Day 3 Malam
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = true;

            if (dayManager != null && dayManager.currentDay == 3 && dayManager.isNight)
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