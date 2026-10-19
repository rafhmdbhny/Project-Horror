using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
using System;
using System.Collections;

public class CharacterHealthSystem : MonoBehaviour
{
    private const int ArayaStartingHealth = 1;
    private const int CiputraStartingHealth = 3;
    private const float DamageCooldown = 0.75f;

    [Header("Character References")]
    [SerializeField] private GameObject arayaCharacter;
    [SerializeField] private GameObject ciputraCharacter;
    [SerializeField] private SleepManager sleepManager;

    [Header("Health UI Setup")]
    [SerializeField] private Canvas healthCanvas;

    [Header("UI Sprite Assets (Optional / Auto-Fallback)")]
    [SerializeField] private Sprite arayaAvatarSprite;
    [SerializeField] private Sprite ciputraAvatarSprite;
    [SerializeField] private Sprite heartSprite;

    [Header("Caught Sequence & UI")]
    [SerializeField] private VideoClip caughtVideo;
    [SerializeField] private VideoClip dayOneRetryIntroVideo;
    [SerializeField] private GameObject gameOverCanvasObject;
    [SerializeField] private GameObject mainGameplayHUD; 

    [SerializeField] private string gameplaySceneName = "Gameplay";
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private static CharacterHealthSystem instance;
    private static bool playDayOneIntroAfterReload;

    private GameObject ciputraHealthGroup;
    private GameObject[] arayaHearts;
    private GameObject[] ciputraHearts;

    private EnemyAI[] enemies;
    private float nextArayaDamageTime;
    private float nextCiputraDamageTime;
    private int arayaHealth = ArayaStartingHealth;
    private int ciputraHealth = CiputraStartingHealth;
    private bool isDefeated;
    private bool isEndingStarted;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
    }

    private void Start()
    {
        EnsureCanvasExists();
        enemies = FindObjectsByType<EnemyAI>(FindObjectsSortMode.None);
        
        if (gameOverCanvasObject != null) gameOverCanvasObject.SetActive(false);

        // Reset nyawa awal
        arayaHealth = ArayaStartingHealth;
        ciputraHealth = CiputraStartingHealth;

        // Bikin UI otomatis
        BuildHealthUiFromCode();
        UpdateHealthHud();
        RefreshHealthHudVisibility();

        if (playDayOneIntroAfterReload)
        {
            playDayOneIntroAfterReload = false;
            StartCoroutine(PlayDayOneRetryIntro());
        }
    }

    private void Update()
    {
        RefreshHealthHudVisibility();
    }

    // CARI ATAU BUAT CANVAS OTOMATIS (FAIL-SAFE)
    private void EnsureCanvasExists()
    {
        if (healthCanvas != null) return;

        // 1. Cari Canvas yang ada di scene (meskipun tersembunyi/disabled)
        Canvas[] allCanvases = Resources.FindObjectsOfTypeAll<Canvas>();
        foreach (Canvas c in allCanvases)
        {
            if (c.gameObject.name == "Gameplay HUD Canvas")
            {
                healthCanvas = c;
                mainGameplayHUD = c.gameObject;
                c.gameObject.SetActive(true);
                return;
            }
        }

        // 2. Jika tidak ada sama sekali, BIKIN CANVAS BARU OTOMATIS!
        GameObject newCanvasObj = new GameObject("Auto_Health_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        healthCanvas = newCanvasObj.GetComponent<Canvas>();
        healthCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        healthCanvas.sortingOrder = 999; // Paling depan
        CanvasScaler scaler = newCanvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
    }

    private void BuildHealthUiFromCode()
    {
        if (healthCanvas == null) return;

        // Bersihkan UI lama
        Transform oldAraya = healthCanvas.transform.Find("ARAYA HEALTH");
        if (oldAraya != null) Destroy(oldAraya.gameObject);

        Transform oldCiputra = healthCanvas.transform.Find("CIPUTRA HEALTH");
        if (oldCiputra != null) Destroy(oldCiputra.gameObject);

        // --- 1. ARAYA HEALTH (POJOK KIRI ATAS) ---
        GameObject arayaGroup = new GameObject("ARAYA HEALTH", typeof(RectTransform));
        arayaGroup.transform.SetParent(healthCanvas.transform, false);
        RectTransform rectAraya = arayaGroup.GetComponent<RectTransform>();
        rectAraya.anchorMin = new Vector2(0, 1);
        rectAraya.anchorMax = new Vector2(0, 1);
        rectAraya.pivot = new Vector2(0, 1);
        rectAraya.anchoredPosition = new Vector2(30, -30);

        // Avatar Araya
        if (arayaAvatarSprite != null)
        {
            GameObject arayaAvatar = new GameObject("Avatar", typeof(RectTransform), typeof(Image));
            arayaAvatar.transform.SetParent(arayaGroup.transform, false);
            arayaAvatar.GetComponent<Image>().sprite = arayaAvatarSprite;
            RectTransform r = arayaAvatar.GetComponent<RectTransform>();
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = Vector2.zero;
            r.sizeDelta = new Vector2(50, 50);
        }

        // Hati Araya
        arayaHearts = new GameObject[ArayaStartingHealth];
        for (int i = 0; i < ArayaStartingHealth; i++)
        {
            GameObject heart = new GameObject("Hati_Araya_" + i, typeof(RectTransform), typeof(Image));
            heart.transform.SetParent(arayaGroup.transform, false);
            if (heartSprite != null) heart.GetComponent<Image>().sprite = heartSprite;
            else heart.GetComponent<Image>().color = Color.red; // Warna merah jika sprite kosong

            RectTransform r = heart.GetComponent<RectTransform>();
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2((arayaAvatarSprite != null ? 60 : 0) + (i * 45), 0);
            r.sizeDelta = new Vector2(40, 40);
            arayaHearts[i] = heart;
        }

        // --- 2. CIPUTRA HEALTH (POJOK KANAN ATAS) ---
        ciputraHealthGroup = new GameObject("CIPUTRA HEALTH", typeof(RectTransform));
        ciputraHealthGroup.transform.SetParent(healthCanvas.transform, false);
        RectTransform rectCiputra = ciputraHealthGroup.GetComponent<RectTransform>();
        rectCiputra.anchorMin = new Vector2(1, 1);
        rectCiputra.anchorMax = new Vector2(1, 1);
        rectCiputra.pivot = new Vector2(1, 1);
        rectCiputra.anchoredPosition = new Vector2(-30, -30);

        // Avatar Ciputra
        if (ciputraAvatarSprite != null)
        {
            GameObject ciputraAvatar = new GameObject("Avatar", typeof(RectTransform), typeof(Image));
            ciputraAvatar.transform.SetParent(ciputraHealthGroup.transform, false);
            ciputraAvatar.GetComponent<Image>().sprite = ciputraAvatarSprite;
            RectTransform r = ciputraAvatar.GetComponent<RectTransform>();
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(1, 1);
            r.anchoredPosition = Vector2.zero;
            r.sizeDelta = new Vector2(50, 50);
        }

        // Hati Ciputra
        ciputraHearts = new GameObject[CiputraStartingHealth];
        for (int i = 0; i < CiputraStartingHealth; i++)
        {
            GameObject heart = new GameObject("Hati_Ciputra_" + i, typeof(RectTransform), typeof(Image));
            heart.transform.SetParent(ciputraHealthGroup.transform, false);
            if (heartSprite != null) heart.GetComponent<Image>().sprite = heartSprite;
            else heart.GetComponent<Image>().color = Color.red;

            RectTransform r = heart.GetComponent<RectTransform>();
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(1, 1);
            r.anchoredPosition = new Vector2(-((ciputraAvatarSprite != null ? 60 : 0) + (i * 45)), 0);
            r.sizeDelta = new Vector2(40, 40);
            ciputraHearts[i] = heart;
        }
    }

    private void RefreshHealthHudVisibility()
    {
        if (healthCanvas != null) healthCanvas.enabled = true;
        if (ciputraHealthGroup != null) ciputraHealthGroup.SetActive(true);
    }

    private void UpdateHealthHud()
    {
        // Sembunyikan gambar hati sesuai sisa nyawa
        if (arayaHearts != null)
        {
            for (int i = 0; i < arayaHearts.Length; i++)
            {
                if (arayaHearts[i] != null) arayaHearts[i].SetActive(i < arayaHealth);
            }
        }

        if (ciputraHearts != null)
        {
            for (int i = 0; i < ciputraHearts.Length; i++)
            {
                if (ciputraHearts[i] != null) ciputraHearts[i].SetActive(i < ciputraHealth);
            }
        }
    }

    // TAMPAR / DAMAGE SYSTEM
    public static bool TryDamage(GameObject character)
    {
        if (instance == null || character == null) return false;
        return instance.ApplyDamage(character);
    }

    private bool ApplyDamage(GameObject character)
    {
        if (isDefeated || isEndingStarted) return false;

        // Cek apakah yang kena hit itu Araya atau Ciputra
        bool hitAraya = (arayaCharacter != null && (character == arayaCharacter || character.transform.IsChildOf(arayaCharacter.transform))) 
                        || HasTagInParents(character.transform, "Player");

        bool hitCiputra = (ciputraCharacter != null && (character == ciputraCharacter || character.transform.IsChildOf(ciputraCharacter.transform))) 
                          || HasTagInParents(character.transform, "Ciputra");

        if (!hitAraya && !hitCiputra) return false;

        if (hitAraya)
        {
            if (Time.time < nextArayaDamageTime || arayaHealth <= 0) return false;
            nextArayaDamageTime = Time.time + DamageCooldown;
            arayaHealth = Mathf.Max(0, arayaHealth - 1);
            Debug.Log("<color=red>Araya Kena Hit! Sisa Nyawa: " + arayaHealth + "</color>");
        }
        else if (hitCiputra)
        {
            if (Time.time < nextCiputraDamageTime || ciputraHealth <= 0) return false;
            nextCiputraDamageTime = Time.time + DamageCooldown;
            ciputraHealth = Mathf.Max(0, ciputraHealth - 1);
            Debug.Log("<color=red>Ciputra Kena Hit! Sisa Nyawa: " + ciputraHealth + "</color>");
        }

        // Update tampilan hati di UI
        UpdateHealthHud();

        // Jika salah satu nyawanya habis -> Kalah / Caught
        if (arayaHealth <= 0 || ciputraHealth <= 0)
        {
            BeginDefeatSequence();
        }

        return true;
    }

    private void BeginDefeatSequence()
    {
        if (isDefeated) return;

        isDefeated = true;
        UpdateHealthHud();

        if (healthCanvas != null) healthCanvas.enabled = false;
        if (mainGameplayHUD != null) mainGameplayHUD.SetActive(false);

        if (enemies != null)
        {
            foreach (EnemyAI enemy in enemies)
            {
                if (enemy != null) enemy.StopChase();
            }
        }

        GameplayHud.SetCutscenePlaying(true);
        PlayCaughtCutscene();
    }

    private void PlayCaughtCutscene()
    {
        bool started = false;

        if (sleepManager != null && caughtVideo != null)
        {
            started = sleepManager.TryPlayCaughtVideo(caughtVideo, ShowGameOverUI);
        }

        if (started)
        {
            float timeoutDuration = caughtVideo.length > 0 ? (float)caughtVideo.length + 1.5f : 6f;
            StartCoroutine(SafetyGameOverTimeout(timeoutDuration));
        }
        else
        {
            ShowGameOverUI();
        }
    }

    private IEnumerator SafetyGameOverTimeout(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (sleepManager != null) sleepManager.HideVideoPanel();
        ShowGameOverUI();
    }

    public void ShowGameOverUI()
    {
        StopAllCoroutines();

        if (sleepManager != null) sleepManager.HideVideoPanel();

        Time.timeScale = 0f;

        if (mainGameplayHUD != null) mainGameplayHUD.SetActive(false);

        if (gameOverCanvasObject != null)
        {
            gameOverCanvasObject.SetActive(true);

            Canvas parentCanvas = gameOverCanvasObject.GetComponentInParent<Canvas>(true);
            if (parentCanvas != null) parentCanvas.enabled = true;

            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }
    }

    public void OnClick_RetryDay1()
    {
        Time.timeScale = 1f;
        playDayOneIntroAfterReload = true;
        SceneManager.LoadScene(string.IsNullOrEmpty(gameplaySceneName) ? "Gameplay" : gameplaySceneName);
    }

    public void OnClick_MainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(string.IsNullOrEmpty(mainMenuSceneName) ? "MainMenu" : mainMenuSceneName);
    }

    private IEnumerator PlayDayOneRetryIntro()
    {
        if (dayOneRetryIntroVideo == null || sleepManager == null)
        {
            GameplayHud.SetCutscenePlaying(false);
            yield break;
        }

        bool isVideoDone = false;

        bool started = sleepManager.TryPlayCaughtVideo(dayOneRetryIntroVideo, () =>
        {
            isVideoDone = true;
        });

        if (started)
        {
            float timeout = dayOneRetryIntroVideo.length > 0 ? (float)dayOneRetryIntroVideo.length + 1.5f : 5f;
            float elapsed = 0f;

            while (!isVideoDone && elapsed < timeout)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            sleepManager.HideVideoPanel();
        }

        GameplayHud.SetCutscenePlaying(false);
    }

    private bool HasTagInParents(Transform tr, string tag)
    {
        while (tr != null)
        {
            if (tr.CompareTag(tag)) return true;
            tr = tr.parent;
        }
        return false;
    }

    public static void RefreshCutsceneVisibility()
    {
        if (instance != null) instance.RefreshHealthHudVisibility();
    }

    public static bool TryBeginEnding()
    {
        if (instance == null) return false;

        instance.isEndingStarted = true;
        if (instance.healthCanvas != null) instance.healthCanvas.enabled = false;
        if (instance.ciputraHealthGroup != null) instance.ciputraHealthGroup.SetActive(false);
        if (instance.mainGameplayHUD != null) instance.mainGameplayHUD.SetActive(false);

        if (instance.enemies != null)
        {
            foreach (EnemyAI enemy in instance.enemies)
            {
                if (enemy != null) enemy.StopChase();
            }
        }
        return true;
    }
}