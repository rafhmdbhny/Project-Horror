using UnityEngine;

public class LockerKeyManager : MonoBehaviour
{
    public static LockerKeyManager Instance;

    [Header("Status")]
    public bool hasKey = false; // Apakah pemain sudah mengambil kunci?

    [Header("Locker References")]
    public LockerInteraction[] allLockers; // Daftar semua loker di hall

    [Header("Pickup Animation")]
    [SerializeField] private Sprite keySprite;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    // Dipanggil saat Day 3 Malam dimulai
    public void SetupRandomKey()
    {
        hasKey = false;

        if (allLockers == null || allLockers.Length == 0) return;

        // Reset semua loker jadi kosong
        foreach (var locker in allLockers)
        {
            if (locker != null) locker.SetHasKey(false);
        }

        // Pilih 1 loker secara acak untuk diberi kunci
        int randomIndex = Random.Range(0, allLockers.Length);
        allLockers[randomIndex].SetHasKey(true);

        Debug.Log($"[LockerManager] Kunci disembunyikan di Loker index ke-{randomIndex} ({allLockers[randomIndex].gameObject.name})");
    }

    public void NotifyKeyCollected()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject == null)
        {
            Debug.LogError("Kunci berhasil didapat, tetapi GameObject dengan tag Player tidak ditemukan.", this);
            return;
        }

        PlayerMovement playerMovement = playerObject.GetComponent<PlayerMovement>();
        if (playerMovement == null)
        {
            Debug.LogError("Kunci berhasil didapat, tetapi Player tidak memiliki komponen PlayerMovement.", playerObject);
            return;
        }

        if (keySprite == null)
        {
            Debug.LogError("Sprite kunci untuk animasi pickup belum di-assign pada LockerKeyManager.", this);
            return;
        }

        playerMovement.PlayKeyPickupAnimation(keySprite);
    }
}