using UnityEngine;

public class BedInteraction : MonoBehaviour
{
    [Header("Target Pemain")]
    [Tooltip("Isi dengan 'Player' untuk Kasur Araya, atau 'Ciputra' untuk Kasur Ciputra")]
    public string targetTag = "Player";

    [Header("UI Prompt")]
    public GameObject promptUI; // UI tombol F

    [HideInInspector] public bool isOccupied = false; // Status apakah kasur sedang ditiduri

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag(targetTag))
        {
            isOccupied = true;
            if (promptUI != null) promptUI.SetActive(true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag(targetTag))
        {
            isOccupied = false;
            if (promptUI != null) promptUI.SetActive(false);
        }
    }
}