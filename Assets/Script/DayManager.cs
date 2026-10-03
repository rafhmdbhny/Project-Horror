using UnityEngine;

public class DayManager : MonoBehaviour
{
    [Header("Day Info")]
    public int currentDay = 1;
    public bool isNight = false;
    public bool canSleep = false;

    [Header("References")]
    public MathQuizManager mathQuizManager;
    
    [Tooltip("Tarik ke-3 Notebook dari Hierarchy ke slot ini")]
    public QuizTrigger[] allNotebookTriggers; 

    [Header("Night Phase Settings")]
    public GameObject globalLight; // Lampu utama (dimatikan saat malam)
    public GameObject nightEvents; // Objek/pencahayaan malam (jika ada)

    [Header("Day 3 Night Enemy Spawn")]
    public EnemyAI enemy;           // Reference ke GameObject Musuh
    public Transform bedSpawnPoint; // Reference ke titik spawn di dekat kasur

    [Header("Exit Path Barrier")]
    public GameObject exitBarrier;  // Objek penghalang gaib lorong keluar

    private void Start()
    {
        canSleep = false;
        isNight = false;

        // Kunci/tutup lorong keluar sejak awal permainan
        if (exitBarrier != null)
        {
            exitBarrier.SetActive(true);
        }
    }

    public void NextDay()
    {
        // JIKA DI DAY 3: Masuk ke fase MALAM DAY 3
        if (currentDay == 3)
        {
            if (!isNight)
            {
                EnterNight3Phase();
            }
            return;
        }

        // UNTUK DAY 1 & DAY 2: Lanjut ke hari berikutnya
        currentDay++;
        canSleep = false;
        Debug.Log($"--- SELAMAT DATANG DI DAY {currentDay} ---");

        ResetNotebooksAndQuiz();
    }

    private void EnterNight3Phase()
    {
        isNight = true;
        canSleep = false; // Matikan izin tidur
        Debug.Log("--- MEMASUKI DAY 3 (MALAM HARI) ---");

        // Ubah pencahayaan menjadi malam
        if (globalLight != null) globalLight.SetActive(false);
        if (nightEvents != null) nightEvents.SetActive(true);

        // Spawn dan aktifkan musuh
        if (enemy != null)
        {
            if (bedSpawnPoint != null)
            {
                enemy.transform.position = bedSpawnPoint.position; 
            }

            enemy.gameObject.SetActive(true);
            enemy.StartChase();
        }

        // Acak kunci ke salah satu loker
        if (LockerKeyManager.Instance != null)
        {
            LockerKeyManager.Instance.SetupRandomKey();
        }

        // Pastikan jalur keluar tetap terkunci di awal malam Day 3
        if (exitBarrier != null)
        {
            exitBarrier.SetActive(true);
        }
    }

    private void ResetNotebooksAndQuiz()
    {
        if (mathQuizManager != null)
        {
            mathQuizManager.ResetQuizForNewDay();
            mathQuizManager.SetDifficulty(currentDay);
            mathQuizManager.HideQuiz(); 
        }

        if (allNotebookTriggers != null && allNotebookTriggers.Length > 0)
        {
            foreach (QuizTrigger trigger in allNotebookTriggers)
            {
                if (trigger != null)
                {
                    trigger.ResetTrigger();
                }
            }
        }
    }

    public bool GetCanSleep() => canSleep;
    public void SetCanSleep(bool value) => canSleep = value;
}