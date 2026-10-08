using UnityEngine;
using UnityEngine.InputSystem;

public class BedManager : MonoBehaviour
{
    [Header("Kasur References")]
    [SerializeField] private BedInteraction arayaBed;   // Referensi ke NoteSleep
    [SerializeField] private BedInteraction ciputraBed; // Referensi ke NoteSleep 2

    [Header("References Lain")]
    [SerializeField] private DayManager dayManager;
    [SerializeField] private GameObject ciputraObject;

    void Update()
    {
        if (arayaBed == null || dayManager == null)
        {
            return;
        }

        bool pressedF = Keyboard.current != null
            ? Keyboard.current.fKey.wasPressedThisFrame
            : Input.GetKeyDown(KeyCode.F);

        if (!pressedF)
        {
            return;
        }

        bool isCiputraActive = ciputraObject != null && ciputraObject.activeSelf;

        if (isCiputraActive)
        {
            // === DAY 2+ (MODE CO-OP) ===
            // Araya & Ciputra dua-duanya harus ada di kasurnya masing-masing
            if (ciputraBed != null && arayaBed.isOccupied && ciputraBed.isOccupied)
            {
                TriggerSleep();
            }
        }
        else
        {
            // === DAY 1 (MODE SOLO) ===
            // Cukup Araya di kasurnya
            if (arayaBed.isOccupied)
            {
                TriggerSleep();
            }
        }
    }

    private void TriggerSleep()
    {
        if (!dayManager.GetCanSleep())
        {
            Debug.Log("Belum bisa tidur! Kamu harus menyelesaikan kuis di 3 notebook dulu.", this);
            return;
        }

        // Sembunyikan prompt F di kedua kasur
        if (arayaBed != null && arayaBed.promptUI != null) arayaBed.promptUI.SetActive(false);
        if (ciputraBed != null && ciputraBed.promptUI != null) ciputraBed.promptUI.SetActive(false);

        if (dayManager.sleepTrigger == null)
        {
            Debug.LogError("Sleep Trigger belum di-assign di DayManager; hari tidak bisa dilanjutkan.", this);
            return;
        }

        dayManager.sleepTrigger.PlayVideoCutscene();
    }
}