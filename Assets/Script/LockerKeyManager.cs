using UnityEngine;
using System;

public class LockerKeyManager : MonoBehaviour
{
    public static LockerKeyManager Instance;

    [Header("Status")]
    public bool hasKey = false; // Apakah pemain sudah mengambil kunci?

    [Header("Locker References")]
    public LockerInteraction[] allLockers; // Daftar semua loker di hall
    private LockerInteraction keyLocker;

    public LockerInteraction KeyLocker => keyLocker;
    public int KeyLockerIndex => allLockers != null ? Array.IndexOf(allLockers, keyLocker) : -1;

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
        keyLocker = null;

        if (allLockers == null || allLockers.Length == 0)
        {
            Debug.LogError("LockerKeyManager tidak memiliki daftar loker untuk menyembunyikan kunci.", this);
            return;
        }

        // Reset semua loker jadi kosong
        int availableLockers = 0;
        foreach (var locker in allLockers)
        {
            if (locker != null)
            {
                locker.SetHasKey(false);
                availableLockers++;
            }
        }

        if (availableLockers == 0)
        {
            Debug.LogError("LockerKeyManager tidak memiliki loker valid untuk menyembunyikan kunci.", this);
            return;
        }

        // Pilih 1 loker secara acak untuk diberi kunci
        int selectedLocker = UnityEngine.Random.Range(0, availableLockers);
        for (int i = 0; i < allLockers.Length; i++)
        {
            if (allLockers[i] == null)
            {
                continue;
            }

            if (selectedLocker-- == 0)
            {
                keyLocker = allLockers[i];
                keyLocker.SetHasKey(true);
                break;
            }
        }

        Debug.Log($"[LockerManager] Kunci disembunyikan di loker {KeyLockerIndex + 1} ({keyLocker.gameObject.name}).");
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