using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class BedInteraction : MonoBehaviour
{
    [Header("UI Reference")]
    public GameObject fPromptUI; // Assign GameObject UI tombol F (yang dipasangi UIKeyAnimator)

    [Header("Script & Object References")]
    public DayManager dayManager;
    public CanvasGroup fadePanelCanvasGroup; // Masukkan CanvasGroup dari FadePanel

    private bool isPlayerInRange = false;

    private void Start()
    {
        if (fPromptUI != null)
        {
            fPromptUI.SetActive(false);
        }
    }

    private void Update()
    {
        if (isPlayerInRange)
        {
            // Mendeteksi tombol F (New Input System & Legacy Input Fallback)
            bool pressedF = false;

            if (Keyboard.current != null)
            {
                pressedF = Keyboard.current.fKey.wasPressedThisFrame;
            }
            else
            {
                pressedF = Input.GetKeyDown(KeyCode.F);
            }

            if (pressedF)
            {
                TryToSleep();
            }
        }
    }

    private void TryToSleep()
    {
        // The cutscene trigger owns the sleep interaction when one is configured.
        if (DayManager.Instance != null && DayManager.Instance.sleepTrigger != null)
        {
            return;
        }

        // Menggunakan GetCanSleep() untuk menghindari error protection level (CS0122)
        if (dayManager != null && dayManager.GetCanSleep())
        {
            StartCoroutine(SleepRoutine());
        }
        else
        {
            Debug.Log("Belum bisa tidur! Kamu harus menyelesaikan kuis/tugas hari ini dulu.");
        }
    }

    private IEnumerator SleepRoutine()
    {
        if (fPromptUI != null) fPromptUI.SetActive(false);

        // 1. Fade Out ke Hitam
        if (fadePanelCanvasGroup != null)
        {
            float timer = 0f;
            while (timer < 1f)
            {
                timer += Time.deltaTime;
                fadePanelCanvasGroup.alpha = Mathf.Lerp(0f, 1f, timer);
                yield return null;
            }
        }

        yield return new WaitForSeconds(0.5f); // Jeda layar hitam sebentar

        // 2. Ganti Hari
        if (dayManager != null)
        {
            dayManager.NextDay();
        }

        // 3. Fade In kembali terang
        if (fadePanelCanvasGroup != null)
        {
            float timer = 0f;
            while (timer < 1f)
            {
                timer += Time.deltaTime;
                fadePanelCanvasGroup.alpha = Mathf.Lerp(1f, 0f, timer);
                yield return null;
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            isPlayerInRange = true;

            if (fPromptUI != null)
            {
                fPromptUI.SetActive(true);
            }
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            isPlayerInRange = false;

            if (fPromptUI != null)
            {
                fPromptUI.SetActive(false);
            }
        }
    }
}