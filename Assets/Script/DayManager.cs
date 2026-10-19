using UnityEngine;

public class DayManager : MonoBehaviour
{
    public static DayManager Instance { get; private set; }

    [Header("Day Info")]
    public int currentDay = 1;
    public bool isNight = false;
    public bool canSleep = false;
    private bool hasTalkedToLegendaryCat;
    private Transform introSafeRoom;

    [Header("Split Screen by Day")]
    [SerializeField] private Camera cameraAraya;
    [SerializeField] private Camera cameraCiputra;
    [SerializeField] private GameObject ciputraObject;

    [Header("Quest Destinations")]
    [SerializeField] private Transform exitObjectiveTarget;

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

    [Header("Day 2 Room Entry Barriers")]
    [SerializeField] private Vector2 room2GateOffsetFromNotebook = new Vector2(4f, 0f);
    [SerializeField] private Vector2 room3GateOffsetFromNotebook = new Vector2(-4f, 0f);
    [SerializeField] private Vector2 roomGateSize = new Vector2(0.6f, 5f);

    [Header("Day 2 Teacher Patrol")]
    [SerializeField] private Vector2 teacherPatrolStartPosition = Vector2.zero;

    private BoxCollider2D room2EntryBarrier;
    private BoxCollider2D room3EntryBarrier;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("Only one DayManager can be active at a time.", this);
            enabled = false;
            return;
        }

        Instance = this;
        GameObject safeRoomObject = GameObject.Find("Light Safe Room");
        if (safeRoomObject == null)
        {
            Debug.LogError("DayManager: GameObject 'Light Safe Room' tidak ditemukan; batas safe room untuk intro tidak tersedia.", this);
        }
        else
        {
            introSafeRoom = safeRoomObject.transform;
        }

        CreateRoomEntryBarriers();
        UpdateDayState();
    }

    private void Start()
    {
        canSleep = false;
        isNight = false;
        hasTalkedToLegendaryCat = false;
        UpdateDayState();
        if (enemy != null)
        {
            enemy.StopChase();
            if (ciputraObject != null) enemy.SetCiputraTarget(ciputraObject.transform);
        }
        UpdateRoomEntryBarriers();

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
        if (enemy != null) enemy.StopChase();
        currentDay++;
        canSleep = false;
        hasTalkedToLegendaryCat = false;
        UpdateDayState();
        Debug.Log($"--- SELAMAT DATANG DI DAY {currentDay} ---");

        ResetNotebooksAndQuiz();
        UpdateRoomEntryBarriers();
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
        hasTalkedToLegendaryCat = false;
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

        UpdateRoomEntryBarriers();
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

        bool ciputraActivated = currentDay >= 2 &&
            noteCiputra != null && noteCiputra.HasActivated;

        cameraAraya.rect = ciputraActivated
            ? new Rect(0f, 0f, 0.5f, 1f)
            : new Rect(0f, 0f, 1f, 1f);
        cameraCiputra.rect = new Rect(0.5f, 0f, 0.5f, 1f);
        ciputraObject.SetActive(ciputraActivated);
        cameraCiputra.gameObject.SetActive(ciputraActivated);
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
    public CiputraInteraction NoteCiputra => noteCiputra;
    public Camera CameraAraya => cameraAraya;
    public Camera CameraCiputra => cameraCiputra;

    public bool CanStartMissions => hasTalkedToLegendaryCat;
    public bool IsFinalNight => currentDay == 3 && isNight;
    public bool AreDailyMissionsComplete
    {
        get
        {
            if (!CanStartMissions || allNotebookTriggers == null || allNotebookTriggers.Length == 0)
            {
                return false;
            }

            if (currentDay >= 2 && (noteCiputra == null || !noteCiputra.HasActivated))
            {
                return false;
            }

            foreach (QuizTrigger trigger in allNotebookTriggers)
            {
                if (trigger == null || trigger.gameObject.activeSelf)
                {
                    return false;
                }
            }

            return true;
        }
    }
    public bool CanLeaveIntroRoom => hasTalkedToLegendaryCat || IsFinalNight;
    public bool IntroRoomLockActive => currentDay <= 3 && !CanLeaveIntroRoom;
    public Transform ExitObjectiveTarget => exitObjectiveTarget;
    public Transform BedroomObjectiveTarget => bedSpawnPoint;

    public void MarkLegendaryCatTalkedTo()
    {
        if (!hasTalkedToLegendaryCat)
        {
            hasTalkedToLegendaryCat = true;
            Debug.Log("Legendary Cat sudah diajak bicara. Misi terbuka dan Araya bisa keluar dari safe room.", this);
        }
    }

    public void OnCiputraInteracted()
    {
        if (currentDay != 2 || isNight)
        {
            return;
        }

        if (enemy == null)
        {
            Debug.LogError("DayManager tidak memiliki referensi Enemy untuk memulai patroli Day 2.", this);
            return;
        }

        if (ciputraObject == null)
        {
            Debug.LogError("DayManager tidak memiliki referensi GameObject Ciputra untuk AI guru.", this);
            return;
        }

        enemy.SetCiputraTarget(ciputraObject.transform);
        enemy.gameObject.SetActive(true);
        enemy.StartPatrol(teacherPatrolStartPosition);
        Debug.Log($"Guru muncul dan mulai patroli Day 2 di {teacherPatrolStartPosition}.", enemy);
    }

    public bool CanStartNotebook(QuizTrigger trigger)
    {
        if (!CanStartMissions) return false;
        if (currentDay != 2 || allNotebookTriggers == null) return true;

        int triggerIndex = System.Array.IndexOf(allNotebookTriggers, trigger);
        if (triggerIndex < 0)
        {
            Debug.LogWarning("Notebook ini belum terdaftar di allNotebookTriggers.", trigger);
            return false;
        }

        for (int i = 0; i < triggerIndex; i++)
        {
            if (allNotebookTriggers[i] != null && allNotebookTriggers[i].gameObject.activeInHierarchy)
            {
                return false;
            }
        }

        return true;
    }

    public void RefreshRoomEntryBarriers()
    {
        UpdateRoomEntryBarriers();
    }

    private void CreateRoomEntryBarriers()
    {
        if (allNotebookTriggers == null || allNotebookTriggers.Length < 3 ||
            allNotebookTriggers[1] == null || allNotebookTriggers[2] == null)
        {
            Debug.LogError("DayManager membutuhkan tiga referensi notebook untuk membuat penghalang Ruang 2 dan 3.", this);
            return;
        }

        room2EntryBarrier = CreateRoomEntryBarrier("Room2EntryGate",
            allNotebookTriggers[1].transform.position + (Vector3)room2GateOffsetFromNotebook);
        room3EntryBarrier = CreateRoomEntryBarrier("Room3EntryGate",
            allNotebookTriggers[2].transform.position + (Vector3)room3GateOffsetFromNotebook);
    }

    private BoxCollider2D CreateRoomEntryBarrier(string barrierName, Vector3 position)
    {
        GameObject barrier = new GameObject(barrierName);
        barrier.transform.position = position;
        BoxCollider2D collider = barrier.AddComponent<BoxCollider2D>();
        collider.size = roomGateSize;
        return collider;
    }

    private void UpdateRoomEntryBarriers()
    {
        bool room1Incomplete = currentDay == 2 &&
            allNotebookTriggers != null &&
            allNotebookTriggers.Length > 0 &&
            allNotebookTriggers[0] != null &&
            allNotebookTriggers[0].gameObject.activeInHierarchy;

        if (room2EntryBarrier != null) room2EntryBarrier.enabled = room1Incomplete;
        if (room3EntryBarrier != null) room3EntryBarrier.enabled = room1Incomplete;
    }

    public bool TryGetIntroSafeRoomBounds(out Bounds bounds)
    {
        bounds = default;
        if (introSafeRoom == null)
        {
            return false;
        }

        Vector3 scale = introSafeRoom.lossyScale;
        bounds = new Bounds(introSafeRoom.position,
            new Vector3(Mathf.Abs(scale.x) * 2f, Mathf.Abs(scale.y) * 2f, 0f));
        return true;
    }
}