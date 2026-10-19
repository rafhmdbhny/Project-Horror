using UnityEngine;
using UnityEngine.InputSystem;

public class CiputraInteraction : MonoBehaviour
{
    [Header("Camera References")]
    [SerializeField] private Camera cameraAraya;
    [SerializeField] private Camera cameraCiputra;

    [Header("Ciputra References")]
    [SerializeField] private GameObject ciputraObject;
    private CiputraMovement ciputraMovement;

    [Header("UI Prompt (Tombol F)")]
    [SerializeField] private GameObject promptF; // UI gambar/teks tombol F di atas note

    public bool isDay2 { get; private set; }
    public bool HasActivated => isActivated;
    public bool IsDay2Available => isDay2;

    private bool isPlayerInRange = false;
    private bool isActivated = false;

    void Start()
    {
        if (ciputraObject != null)
        {
            ciputraMovement = ciputraObject.GetComponent<CiputraMovement>();
            if (ciputraMovement == null)
            {
                Debug.LogError("CiputraInteraction: komponen CiputraMovement tidak ditemukan pada objek Ciputra.", ciputraObject);
            }
            else
            {
                ciputraMovement.SetCanMove(false);
            }
        }

        isDay2 = DayManager.Instance != null && DayManager.Instance.currentDay >= 2;
        UpdatePrompt();
    }

    void Update()
    {
        // 2. Pas Araya di dekat Note & pencet F
        if (isDay2 && isPlayerInRange && !isActivated &&
            Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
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

        if (ciputraMovement == null && ciputraObject != null)
        {
            ciputraMovement = ciputraObject.GetComponent<CiputraMovement>();
        }

        if (ciputraMovement == null)
        {
            Debug.LogError("CiputraInteraction: tidak dapat membuka gerakan karena CiputraMovement belum tersedia.", this);
            isActivated = false;
            return;
        }

        // Munculkan Objek Ciputra & Kameranya
        if (ciputraObject != null) ciputraObject.SetActive(true);
        if (cameraCiputra != null) cameraCiputra.gameObject.SetActive(true);
        ciputraMovement.SetCanMove(true);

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