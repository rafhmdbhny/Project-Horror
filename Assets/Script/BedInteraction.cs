using UnityEngine;

public class BedInteraction : MonoBehaviour
{
    [Header("Target Pemain")]
    [Tooltip("Isi dengan 'Player' untuk Kasur Araya, atau 'Ciputra' untuk Kasur Ciputra")]
    public string targetTag = "Player";

    [Header("UI Prompt")]
    public GameObject promptUI; // UI tombol E

    [HideInInspector] public bool isOccupied = false; // Status apakah kasur sedang ditiduri

    private DayManager dayManager;

    private void Start()
    {
        dayManager = DayManager.Instance;
        UpdatePrompt();
    }

    private void Update()
    {
        UpdatePrompt();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag(targetTag))
        {
            isOccupied = true;
            UpdatePrompt();
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag(targetTag))
        {
            isOccupied = false;
            UpdatePrompt();
        }
    }

    private void UpdatePrompt()
    {
        if (promptUI == null)
        {
            return;
        }

        if (dayManager == null)
        {
            dayManager = DayManager.Instance;
        }

        bool canShowPrompt = isOccupied && dayManager != null && dayManager.GetCanSleep();
        if (promptUI.activeSelf != canShowPrompt)
        {
            promptUI.SetActive(canShowPrompt);
        }
    }
}