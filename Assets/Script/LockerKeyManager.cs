using UnityEngine;

public class LockerKeyManager : MonoBehaviour
{
    public static LockerKeyManager Instance;

    [Header("Status")]
    public bool hasKey = false; // Apakah pemain sudah mengambil kunci?

    [Header("Locker References")]
    public LockerInteraction[] allLockers; // Daftar semua loker di hall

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
}