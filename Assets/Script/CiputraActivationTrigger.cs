using UnityEngine;

public class CiputraActivationTrigger : MonoBehaviour
{
    [Header("Cameras")]
    [SerializeField] private Camera cameraAraya;
    [SerializeField] private Camera cameraCiputra;

    [Header("Target GameObject")]
    [SerializeField] private GameObject ciputraObject;

    [Header("UI Prompt (Opsional)")]
    [SerializeField] private GameObject interactPromptUI; // UI misal tulisan "Press F"

    private bool isPlayerInRange = false;
    private bool isActivated = false;

    void Start()
    {
        // 1. Kondisi Awal: Fullscreen Araya, Ciputra & Kameranya Mati
        cameraAraya.rect = new Rect(0f, 0f, 1f, 1f); 
        
        if (cameraCiputra != null) cameraCiputra.gameObject.SetActive(false);
        if (ciputraObject != null) ciputraObject.SetActive(false);
        if (interactPromptUI != null) interactPromptUI.SetActive(false);
    }

    void Update()
    {
        // 2. Deteksi pencetan tombol F pas Araya ada di dekat objek interaksi
        if (isPlayerInRange && !isActivated && Input.GetKeyDown(KeyCode.F))
        {
            ActivateCiputraSplitScreen();
        }
    }

    private void ActivateCiputraSplitScreen()
    {
        isActivated = true;

        // Munculkan Objek Ciputra & Kameranya
        ciputraObject.SetActive(true);
        cameraCiputra.gameObject.SetActive(true);

        // Ubah Layar jadi Split-Screen (Atas-Bawah / Landscape)
        cameraAraya.rect = new Rect(0f, 0.5f, 1f, 0.5f);   // Layar Atas (Araya)
        cameraCiputra.rect = new Rect(0f, 0f, 1f, 0.5f);    // Layar Bawah (Ciputra)

        // Sembunyikan UI prompt interaksi kalau udah dipencet
        if (interactPromptUI != null) interactPromptUI.SetActive(false);
    }

    // Deteksi Araya mendekat ke area interaksi
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") && !isActivated)
        {
            isPlayerInRange = true;
            if (interactPromptUI != null) interactPromptUI.SetActive(true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = false;
            if (interactPromptUI != null) interactPromptUI.SetActive(false);
        }
    }
}