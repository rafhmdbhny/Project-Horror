using UnityEngine;

public class DayManager : MonoBehaviour
{
    public static DayManager Instance { get; private set; }

    [Header("Day Info")]
    public int currentDay = 1;
    public bool isNight = false;
    public bool canSleep = false;

    [Header("Split Screen by Day")]
    [SerializeField] private Camera cameraAraya;
    [SerializeField] private Camera cameraCiputra;
    [SerializeField] private GameObject ciputraObject;

    [Header("Note Ciputra Reference")]
    [SerializeField] private CiputraInteraction noteCiputra;

    [Header("References")]
    public MathQuizManager mathQuizManager;
    
    [Tooltip("Tarik ke-3 Notebook dari Hierarchy ke slot ini")]
    public QuizTrigger[] allNotebookTriggers; 

    [Header("Sleep Cutscene Videos")]
    [SerializeField] private SleepManager sleepManager;

    [Header("Night Phase Settings")]
    public GameObject globalLight; // Lampu utama (dimatikan saat malam)
    public GameObject nightEvents; // Objek/pencahayaan malam (jika ada)

    [Header("Day 3 Night Enemy Spawn")]
    public EnemyAI enemy;           // Reference ke GameObject Musuh
    public Transform bedSpawnPoint; // Reference ke titik spawn di dekat kasur

    [Header("Exit Path Barrier")]
    public GameObject exitBarrier;  // Objek penghalang gaib lorong keluar

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("Only one DayManager can be active at a time.", this);
            enabled = false;
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        canSleep = false;
        isNight = false;
        UpdateDayState();

        // Kunci/tutup lorong keluar sejak awal permainan
        if (exitBarrier != null)
        {
            exitBarrier.SetActive(true);
        }
    }

    public void NextDay()
    {
        if (!canSleep)
        {
            Debug.Log("Pergantian hari diabaikan karena pemain belum bisa tidur atau hari ini sudah diproses.");
            return;
        }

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
        UpdateDayState();
        Debug.Log($"--- SELAMAT DATANG DI DAY {currentDay} ---");

        ResetNotebooksAndQuiz();
    }

    public bool PlaySleepCutscene()
    {
        if (!canSleep)
        {
            Debug.Log("Cutscene tidur diabaikan karena pemain belum bisa tidur.");
            return false;
        }

        if (sleepManager == null)
        {
            Debug.LogError("SleepManager belum di-assign di DayManager.", this);
            return false;
        }

        return sleepManager.TryPlaySleepVideos(currentDay);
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

    public void UpdateDayState()
    {
        if (noteCiputra != null)
        {
            noteCiputra.SetDay2Available(currentDay >= 2);
        }

        if (cameraAraya == null || cameraCiputra == null || ciputraObject == null)
        {
            Debug.LogWarning("Assign Camera Araya, Camera Ciputra, dan objek Ciputra di DayManager.", this);
            return;
        }

        if (currentDay == 1)
        {
            cameraAraya.rect = new Rect(0f, 0f, 1f, 1f);
            cameraCiputra.gameObject.SetActive(false);
            ciputraObject.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public bool GetCanSleep() => canSleep;
    public void SetCanSleep(bool value) => canSleep = value;
}