using UnityEngine;
using UnityEngine.InputSystem;

public class BedTrigger : MonoBehaviour
{
    public DayManager dayManager;       // Reference ke DayManager
    public GameObject spriteTombolE;    // Object UI Icon Tombol E (child dari NoteSleep)

    private bool isPlayerInRange = false;

    void Start()
    {
        // Sembunyikan icon tombol saat game mulai
        if (spriteTombolE != null) spriteTombolE.SetActive(false);
    }

    void Update()
    {
        if (isPlayerInRange)
        {
            bool pressedE = false;

            // Cek pencetan tombol E (dukungan New Input System & Old Input)
            if (Keyboard.current != null)
            {
                pressedE = Keyboard.current.eKey.wasPressedThisFrame;
            }
            else
            {
                pressedE = Input.GetKeyDown(KeyCode.E);
            }

            if (pressedE)
            {
                if (dayManager != null)
                {
                    // Cek apakah pemain sudah boleh tidur (setelah selesaikan 3 notebook)
                    if (dayManager.GetCanSleep())
                    {
                        if (dayManager.PlaySleepCutscene() && spriteTombolE != null)
                        {
                            spriteTombolE.SetActive(false);
                        }
                    }
                    else
                    {
                        Debug.Log("Belum bisa tidur! Kamu harus menyelesaikan kuis di 3 notebook dulu.");
                    }
                }
            }
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = true;
            if (spriteTombolE != null) spriteTombolE.SetActive(true);
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = false;
            if (spriteTombolE != null) spriteTombolE.SetActive(false);
        }
    }
}