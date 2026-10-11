using UnityEngine;

public class CiputraInteraction : MonoBehaviour
{
    [Header("Camera References")]
    [SerializeField] private Camera cameraAraya;
    [SerializeField] private Camera cameraCiputra;

    [Header("Ciputra References")]
    [SerializeField] private GameObject ciputraObject;

    [Header("UI Prompt (Tombol F)")]
    [SerializeField] private GameObject promptF; // UI gambar/teks tombol F di atas note

    public bool isDay2 { get; private set; }

    private bool isPlayerInRange = false;
    private bool isActivated = false;

    void Start()
    {
        // 1. Awal Game: Fullscreen Araya, Ciputra & Kamera Ciputra Mati
        if (cameraAraya != null) cameraAraya.rect = new Rect(0f, 0f, 1f, 1f);
        if (cameraCiputra != null) cameraCiputra.gameObject.SetActive(false);
        if (ciputraObject != null) ciputraObject.SetActive(false);
        if (promptF != null) promptF.SetActive(false);
    }

    void Update()
    {
        // 2. Pas Araya di dekat Note & pencet F
        if (isDay2 && isPlayerInRange && !isActivated && Input.GetKeyDown(KeyCode.F))
        {
            ActivateSplitScreenAndCiputra();
        }
    }

    public void SetDay2Available(bool available)
    {
        isDay2 = available;
        UpdatePrompt();
    }

    private void ActivateSplitScreenAndCiputra()
    {
        isActivated = true;

        // Munculkan Objek Ciputra & Kameranya
        if (ciputraObject != null) ciputraObject.SetActive(true);
        if (cameraCiputra != null) cameraCiputra.gameObject.SetActive(true);

        // Ubah layar jadi split-screen kiri-kanan.
        if (cameraAraya != null) cameraAraya.rect = new Rect(0f, 0f, 0.5f, 1f);     // Kiri
        if (cameraCiputra != null) cameraCiputra.rect = new Rect(0.5f, 0f, 0.5f, 1f); // Kanan

        // Sembunyikan icon tombol F setelah interaksi
        if (promptF != null) promptF.SetActive(false);

        if (DayManager.Instance != null)
        {
            DayManager.Instance.OnCiputraInteracted();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = true;
            UpdatePrompt();
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = false;
            UpdatePrompt();
        }
    }

    private void UpdatePrompt()
    {
        if (promptF != null)
        {
            promptF.SetActive(isDay2 && isPlayerInRange && !isActivated);
        }
    }
}