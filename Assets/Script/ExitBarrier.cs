using UnityEngine;

public class ExitBarrier : MonoBehaviour
{
    [Header("UI Prompt")]
    public GameObject pressEPrompt; // UI "Tekan E"

    [Header("Ending")]
    [SerializeField] private ExitEndingTrigger exitEndingTrigger;

    [Header("Solid Collider (Tembok Penghalang)")]
    public Collider2D solidCollider; // Tarik BoxCollider2D (yang non-trigger) ke sini

    private bool isPlayerInRange = false;

    private void Start()
    {
        if (pressEPrompt != null) pressEPrompt.SetActive(false);
    }

    private void Update()
    {
        // Deteksi tombol E saat pemain berada di area trigger
        if (isPlayerInRange && Input.GetKeyDown(KeyCode.E))
        {
            if (LockerKeyManager.Instance != null && LockerKeyManager.Instance.hasKey)
            {
                UnlockAndEscape();
            }
            else
            {
                Debug.Log("Barrier terkunci! Kamu butuh kunci dari loker.");
            }
        }
    }

    private void UnlockAndEscape()
    {
        if (exitEndingTrigger == null)
        {
            Debug.LogError("Exit Ending Trigger belum di-assign pada ExitBarrier.", this);
            return;
        }

        if (!exitEndingTrigger.TryPlayEnding())
        {
            return;
        }

        if (pressEPrompt != null) pressEPrompt.SetActive(false);

        // Matikan tembok penghalang fisik
        if (solidCollider != null)
        {
            solidCollider.enabled = false;
        }

        Debug.Log("--- BARRIER DIBUKA DENGAN KUNCI! ENDING DIMULAI ---");
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = true;
            if (pressEPrompt != null) pressEPrompt.SetActive(true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = false;
            if (pressEPrompt != null) pressEPrompt.SetActive(false);
        }
    }
}