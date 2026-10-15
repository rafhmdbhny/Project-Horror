using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
using System;

[ExecuteAlways]
public class CharacterHealthSystem : MonoBehaviour
{
    private const int ArayaStartingHealth = 1;
    private const int CiputraStartingHealth = 3;
    private const int HeartPixelSize = 24;
    private const float HealthPanelWidth = 280f;
    private const float HealthPanelHeight = 88f;
    private const float DamageCooldown = 0.75f;

    [Header("Character References")]
    [SerializeField] private GameObject arayaCharacter;
    [SerializeField] private GameObject ciputraCharacter;
    [SerializeField] private SleepManager sleepManager;
    [SerializeField] private Sprite arayaPortrait;
    [SerializeField] private Sprite ciputraPortrait;

    [Header("Caught Sequence")]
    [SerializeField] private VideoClip caughtVideo;
    [SerializeField] private VideoClip dayOneRetryIntroVideo;
    [SerializeField] private string gameplaySceneName = "Gameplay";
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private static CharacterHealthSystem instance;
    private static bool playDayOneIntroAfterReload;

    private Image[] arayaHearts;
    private Image[] ciputraHearts;
    private GameObject ciputraHealthGroup;
    private GameObject gameOverCanvasObject;
    private GameObject confirmationPopup;
    private Text confirmationMessage;
    private Action pendingConfirmation;
    private Canvas healthCanvas;
    private EnemyAI[] enemies;
    private float nextArayaDamageTime;
    private float nextCiputraDamageTime;
    private int arayaHealth = ArayaStartingHealth;
    private int ciputraHealth = CiputraStartingHealth;
    private bool isDefeated;
    private bool isEndingStarted;
    private Sprite heartSprite;
    private Sprite healthPanelSprite;
    private bool editorPreviewCreated;

    private void Awake()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        if (instance != null && instance != this)
        {
            Debug.LogError("Only one CharacterHealthSystem can be active at a time.", this);
            enabled = false;
            return;
        }

        instance = this;
    }

    private void OnEnable()
    {
        if (!Application.isPlaying)
        {
            CreateEditorPreview();
        }
    }

    private void Start()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        DestroyEditorPreview();

        if (arayaCharacter == null || ciputraCharacter == null || sleepManager == null)
        {
            Debug.LogError("CharacterHealthSystem: Assign Araya, Ciputra, dan SleepManager di Inspector.", this);
            enabled = false;
            return;
        }

        if (caughtVideo == null)
        {
            Debug.LogError("CharacterHealthSystem: Video caught belum di-assign.", this);
            enabled = false;
            return;
        }

        heartSprite = CreateHeartSprite();
        enemies = FindObjectsByType<EnemyAI>(FindObjectsSortMode.None);
        CreateHealthHud();
        CreateGameOverHud();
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
        if (!Application.isPlaying)
        {
            if (!editorPreviewCreated)
            {
                CreateEditorPreview();
            }

            return;
        }

        RefreshHealthHudVisibility();
    }

    public static void RefreshCutsceneVisibility()
    {
        if (instance != null)
        {
            instance.RefreshHealthHudVisibility();
        }
    }

    private void RefreshHealthHudVisibility()
    {
        bool hudVisible = !isEndingStarted && !isDefeated &&
            !GameplayHud.IsCutscenePlaying && (sleepManager == null || !sleepManager.IsPlaying);

        if (healthCanvas != null)
        {
            healthCanvas.enabled = hudVisible;
        }

        if (ciputraHealthGroup != null && ciputraCharacter != null)
        {
            bool ciputraHudVisible = hudVisible && DayManager.Instance != null &&
                DayManager.Instance.currentDay >= 2 && ciputraCharacter.activeInHierarchy;
            if (ciputraHealthGroup.activeSelf != ciputraHudVisible)
            {
                ciputraHealthGroup.SetActive(ciputraHudVisible);
            }
        }
    }

    public static bool TryDamage(GameObject character)
    {
        if (instance == null || character == null)
        {
            return false;
        }

        return instance.ApplyDamage(character);
    }

    public static bool TryBeginEnding()
    {
        if (instance == null)
        {
            Debug.LogError("Ending tidak dapat dimulai karena CharacterHealthSystem belum aktif.");
            return false;
        }

        instance.isEndingStarted = true;
        if (instance.healthCanvas != null)
        {
            instance.healthCanvas.enabled = false;
        }

        if (instance.ciputraHealthGroup != null)
        {
            instance.ciputraHealthGroup.SetActive(false);
        }

        foreach (EnemyAI enemy in instance.enemies)
        {
            if (enemy != null)
            {
                enemy.StopChase();
            }
        }

        return true;
    }

    private bool ApplyDamage(GameObject character)
    {
        if (isDefeated || isEndingStarted)
        {
            return false;
        }

        bool hitAraya = HasTagInParents(character.transform, "Player");
        bool hitCiputra = HasTagInParents(character.transform, "Ciputra");
        if (!hitAraya && !hitCiputra)
        {
            return false;
        }

        if (hitAraya)
        {
            if (Time.time < nextArayaDamageTime || arayaHealth <= 0)
            {
                return false;
            }

            nextArayaDamageTime = Time.time + DamageCooldown;
            arayaHealth = Mathf.Max(0, arayaHealth - 1);
        }
        else
        {
            if (Time.time < nextCiputraDamageTime || ciputraHealth <= 0)
            {
                return false;
            }

            nextCiputraDamageTime = Time.time + DamageCooldown;
            ciputraHealth = Mathf.Max(0, ciputraHealth - 1);
        }

        UpdateHealthHud();
        if (arayaHealth == 0 || ciputraHealth == 0)
        {
            BeginDefeatSequence();
        }

        return true;
    }

    private void BeginDefeatSequence()
    {
        if (isDefeated)
        {
            return;
        }

        isDefeated = true;
        UpdateHealthHud();
        healthCanvas.enabled = false;

        foreach (EnemyAI enemy in enemies)
        {
            if (enemy != null)
            {
                enemy.StopChase();
            }
        }

        if (!sleepManager.TryPlayCaughtVideo(caughtVideo, ShowGameOverOptions))
        {
            ShowGameOverOptions();
        }
    }

    private void OnDisable()
    {
        DestroyEditorPreview();
    }

    private void CreateEditorPreview()
    {
        if (Application.isPlaying || editorPreviewCreated || arayaCharacter == null || ciputraCharacter == null)
        {
            return;
        }

        heartSprite = CreateHeartSprite();
        CreateHealthHud(true);
        editorPreviewCreated = true;
    }

    private void DestroyEditorPreview()
    {
        if (!editorPreviewCreated)
        {
            return;
        }

        if (healthCanvas != null)
        {
            DestroyGeneratedObject(healthCanvas.gameObject);
        }

        healthCanvas = null;
        arayaHearts = null;
        ciputraHearts = null;
        ciputraHealthGroup = null;
        editorPreviewCreated = false;
        DestroyHealthPanelSprite();
        DestroyHeartSprite();
    }

    private void CreateHealthHud(bool editorPreview = false)
    {
        var canvasObject = new GameObject("Character Health Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        if (editorPreview)
        {
            canvasObject.hideFlags = HideFlags.DontSaveInEditor;
        }

        healthPanelSprite = CreateUiSprite();
        healthCanvas = canvasObject.GetComponent<Canvas>();
        healthCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        healthCanvas.sortingOrder = 19;

        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        arayaHearts = CreateHealthGroup(canvasObject.transform, "UI_Health_Araya", ArayaStartingHealth,
            "ARAYA", arayaCharacter, arayaPortrait, false, !editorPreview);
        ciputraHearts = CreateHealthGroup(canvasObject.transform, "UI_Health_Ciputra", CiputraStartingHealth,
            "CIPUTRA", ciputraCharacter, ciputraPortrait, true, !editorPreview);
        ciputraHealthGroup = ciputraHearts[0].transform.parent.gameObject;
    }

    private Image[] CreateHealthGroup(Transform parent, string groupName, int heartCount, string characterName,
        GameObject character, Sprite portraitOverride, bool alignRight, bool logMissingPortrait)
    {
        var group = new GameObject(groupName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        group.transform.SetParent(parent, false);
        var rect = group.GetComponent<RectTransform>();
        float horizontalAnchor = alignRight ? 1f : 0f;
        rect.anchorMin = new Vector2(horizontalAnchor, 1f);
        rect.anchorMax = new Vector2(horizontalAnchor, 1f);
        rect.pivot = new Vector2(horizontalAnchor, 1f);
        rect.anchoredPosition = new Vector2(alignRight ? -20f : 20f, -20f);
        rect.sizeDelta = new Vector2(HealthPanelWidth, HealthPanelHeight);

        Image background = group.GetComponent<Image>();
        background.sprite = healthPanelSprite;
        background.type = Image.Type.Sliced;
        background.color = new Color(0.1f, 0.08f, 0.11f, 0.96f);
        background.raycastTarget = false;

        Outline outline = group.GetComponent<Outline>();
        outline.effectColor = alignRight
            ? new Color(1f, 0.62f, 0.24f, 0.95f)
            : new Color(0.3f, 0.78f, 1f, 0.95f);
        outline.effectDistance = new Vector2(1.5f, 1.5f);

        var portraitObject = new GameObject("Character Portrait", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        portraitObject.transform.SetParent(group.transform, false);
        RectTransform portraitRect = portraitObject.GetComponent<RectTransform>();
        portraitRect.anchorMin = new Vector2(horizontalAnchor, 1f);
        portraitRect.anchorMax = new Vector2(horizontalAnchor, 1f);
        portraitRect.pivot = new Vector2(horizontalAnchor, 1f);
        portraitRect.anchoredPosition = new Vector2(alignRight ? -12f : 12f, -12f);
        portraitRect.sizeDelta = new Vector2(64f, 64f);

        SpriteRenderer characterRenderer = character.GetComponentInChildren<SpriteRenderer>(true);
        Image portraitImage = portraitObject.GetComponent<Image>();
        portraitImage.sprite = portraitOverride != null ? portraitOverride :
            (characterRenderer != null ? characterRenderer.sprite : null);
        portraitImage.preserveAspect = true;
        portraitImage.raycastTarget = false;
        if (portraitImage.sprite == null && logMissingPortrait)
        {
            Debug.LogWarning($"CharacterHealthSystem: Portrait {characterName} belum tersedia; isi Portrait di Inspector.", this);
        }

        Text characterLabel = CreateLabel(group.transform, $"{characterName} Label", characterName,
            new Vector2(horizontalAnchor, 1f), new Vector2(alignRight ? -88f : 88f, -13f),
            new Vector2(150f, 28f), 20);
        characterLabel.rectTransform.pivot = new Vector2(alignRight ? 1f : 0f, 1f);
        characterLabel.alignment = alignRight ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
        characterLabel.color = alignRight
            ? new Color(1f, 0.8f, 0.48f, 1f)
            : new Color(0.62f, 0.88f, 1f, 1f);

        var hearts = new Image[heartCount];
        for (int i = 0; i < heartCount; i++)
        {
            var heartObject = new GameObject($"HP_{i + 1}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            heartObject.transform.SetParent(group.transform, false);
            var heartRect = heartObject.GetComponent<RectTransform>();
            heartRect.anchorMin = new Vector2(horizontalAnchor, 1f);
            heartRect.anchorMax = new Vector2(horizontalAnchor, 1f);
            heartRect.pivot = new Vector2(horizontalAnchor, 1f);
            float heartOffset = 88f + i * (HeartPixelSize + 6f);
            heartRect.anchoredPosition = new Vector2(alignRight ? -heartOffset : heartOffset, -49f);
            heartRect.sizeDelta = new Vector2(HeartPixelSize + 4f, HeartPixelSize + 4f);

            var image = heartObject.GetComponent<Image>();
            image.sprite = heartSprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            hearts[i] = image;
        }

        return hearts;
    }

    private void CreateGameOverHud()
    {
        gameOverCanvasObject = new GameObject("Caught Options Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = gameOverCanvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 300;

        var scaler = gameOverCanvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        CreateImage(gameOverCanvasObject.transform, "Dim Background", new Vector2(0f, 0f), new Vector2(1f, 1f),
            Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.65f));

        var panel = new GameObject("Caught Options", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(gameOverCanvasObject.transform, false);
        var panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(620f, 430f);
        panel.GetComponent<Image>().color = new Color(0.12f, 0.08f, 0.1f, 0.96f);

        CreateLabel(panel.transform, "Caught", "KETANGKAP", new Vector2(0.5f, 1f),
            new Vector2(0f, -42f), new Vector2(540f, 72f), 48);
        CreateLabel(panel.transform, "Caught Message", "Pilih apa yang ingin kamu lakukan",
            new Vector2(0.5f, 1f), new Vector2(0f, -125f), new Vector2(520f, 48f), 24);

        CreateButton(panel.transform, "Retry", "KEMBALI KE DAY 1", new Vector2(0.5f, 0.5f),
            new Vector2(0f, 38f), new Vector2(480f, 76f), ShowRestartConfirmation);
        CreateButton(panel.transform, "Main Menu", "MAIN MENU", new Vector2(0.5f, 0.5f),
            new Vector2(0f, -70f), new Vector2(480f, 76f), ShowMainMenuConfirmation);

        CreateConfirmationPopup(gameOverCanvasObject.transform);

        gameOverCanvasObject.SetActive(false);
    }

    private void CreateConfirmationPopup(Transform parent)
    {
        confirmationPopup = new GameObject("Confirmation Popup", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        confirmationPopup.transform.SetParent(parent, false);
        RectTransform popupRect = confirmationPopup.GetComponent<RectTransform>();
        popupRect.anchorMin = Vector2.zero;
        popupRect.anchorMax = Vector2.one;
        popupRect.offsetMin = Vector2.zero;
        popupRect.offsetMax = Vector2.zero;

        Image popupBackground = confirmationPopup.GetComponent<Image>();
        popupBackground.color = new Color(0f, 0f, 0f, 0.78f);
        popupBackground.raycastTarget = true;

        var dialog = new GameObject("Confirmation Dialog", typeof(RectTransform), typeof(Image));
        dialog.transform.SetParent(confirmationPopup.transform, false);
        RectTransform dialogRect = dialog.GetComponent<RectTransform>();
        dialogRect.anchorMin = new Vector2(0.5f, 0.5f);
        dialogRect.anchorMax = new Vector2(0.5f, 0.5f);
        dialogRect.pivot = new Vector2(0.5f, 0.5f);
        dialogRect.sizeDelta = new Vector2(560f, 330f);
        dialog.GetComponent<Image>().color = new Color(0.16f, 0.1f, 0.12f, 1f);

        CreateLabel(dialog.transform, "Confirmation Title", "KONFIRMASI",
            new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(500f, 62f), 36);
        confirmationMessage = CreateLabel(dialog.transform, "Confirmation Message", string.Empty,
            new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(490f, 82f), 24);

        CreateButton(dialog.transform, "Confirm", "YA, LANJUTKAN", new Vector2(0.5f, 0.5f),
            new Vector2(0f, -28f), new Vector2(420f, 64f), ConfirmPendingAction);
        CreateButton(dialog.transform, "Cancel", "BATAL", new Vector2(0.5f, 0.5f),
            new Vector2(0f, -108f), new Vector2(420f, 64f), CancelConfirmation);

        confirmationPopup.SetActive(false);
    }

    private static Image CreateImage(Transform parent, string objectName, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 offsetMin, Vector2 offsetMax, Color color)
    {
        var imageObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        imageObject.transform.SetParent(parent, false);
        var rect = imageObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        var image = imageObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static Text CreateLabel(Transform parent, string objectName, string label, Vector2 anchor,
        Vector2 position, Vector2 size, int fontSize)
    {
        var textObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        textObject.transform.SetParent(parent, false);
        var rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        var text = textObject.GetComponent<Text>();
        text.text = label;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }

    private static void CreateButton(Transform parent, string objectName, string label, Vector2 anchor,
        Vector2 position, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        var buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        var rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        var image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.3f, 0.18f, 0.2f, 1f);
        var button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(onClick);

        var textObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        textObject.transform.SetParent(buttonObject.transform, false);
        var textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        var text = textObject.GetComponent<Text>();
        text.text = label;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 24;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.raycastTarget = false;
    }

    private static Sprite CreateHeartSprite()
    {
        const int size = 32;
        const float scale = 0.86f;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "Pixel Heart",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = ((x + 0.5f) / size * 2f - 1f) / scale;
                float py = ((y + 0.5f) / size * 2f - 1f) / scale;
                bool outer = IsInsideHeart(px, py);
                bool inner = IsInsideHeart(px / 0.78f, py / 0.78f);

                Color color = !outer
                    ? new Color(0f, 0f, 0f, 0f)
                    : inner
                        ? new Color(1f, 0.2f, 0.28f, 1f)
                        : new Color(0.32f, 0.04f, 0.08f, 1f);
                texture.SetPixel(x, y, color);
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private static bool IsInsideHeart(float x, float y)
    {
        float x2 = x * x;
        float y2 = y * y;
        float boundary = Mathf.Pow(x2 + y2 - 1f, 3f) - x2 * y2 * y;
        return boundary <= 0f;
    }

    private void UpdateHealthHud()
    {
        SetHeartState(arayaHearts, arayaHealth);
        SetHeartState(ciputraHearts, ciputraHealth);
    }

    private static void SetHeartState(Image[] hearts, int currentHealth)
    {
        if (hearts == null)
        {
            return;
        }

        for (int i = 0; i < hearts.Length; i++)
        {
            hearts[i].color = i < currentHealth ? Color.white : new Color(0.28f, 0.28f, 0.28f, 0.75f);
        }
    }

    private static bool HasTagInParents(Transform target, string tag)
    {
        for (Transform current = target; current != null; current = current.parent)
        {
            if (current.CompareTag(tag))
            {
                return true;
            }
        }

        return false;
    }

    private void ShowGameOverOptions()
    {
        if (gameOverCanvasObject != null)
        {
            gameOverCanvasObject.SetActive(true);
        }
    }

    private void RestartDayOne()
    {
        playDayOneIntroAfterReload = true;
        SceneManager.LoadScene(gameplaySceneName);
    }

    private void ShowRestartConfirmation()
    {
        ShowConfirmation("Kembali ke Day 1? Progress permainan akan dimulai ulang.", RestartDayOne);
    }

    private void ShowMainMenuConfirmation()
    {
        ShowConfirmation("Kembali ke Main Menu? Permainan saat ini akan berakhir.", ReturnToMainMenu);
    }

    private void ShowConfirmation(string message, Action onConfirm)
    {
        confirmationMessage.text = message;
        pendingConfirmation = onConfirm;
        confirmationPopup.SetActive(true);
    }

    private void ConfirmPendingAction()
    {
        Action onConfirm = pendingConfirmation;
        pendingConfirmation = null;
        confirmationPopup.SetActive(false);
        onConfirm?.Invoke();
    }

    private void CancelConfirmation()
    {
        pendingConfirmation = null;
        confirmationPopup.SetActive(false);
    }

    private System.Collections.IEnumerator PlayDayOneRetryIntro()
    {
        yield return null;

        if (dayOneRetryIntroVideo == null)
        {
            Debug.LogError("CharacterHealthSystem: Video intro Day 1 belum di-assign.", this);
            yield break;
        }

        healthCanvas.enabled = false;
        Time.timeScale = 0f;
        if (!sleepManager.TryPlayCaughtVideo(dayOneRetryIntroVideo, FinishDayOneRetryIntro))
        {
            FinishDayOneRetryIntro();
        }
    }

    private void FinishDayOneRetryIntro()
    {
        sleepManager.HideVideoPanel();
        Time.timeScale = 1f;
        if (!isDefeated && healthCanvas != null)
        {
            healthCanvas.enabled = true;
        }
    }

    private void ReturnToMainMenu()
    {
        SceneManager.LoadScene(mainMenuSceneName);
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }

        DestroyEditorPreview();
        DestroyHealthPanelSprite();
        DestroyHeartSprite();
    }

    private void DestroyHealthPanelSprite()
    {
        if (healthPanelSprite == null)
        {
            return;
        }

        DestroyGeneratedObject(healthPanelSprite.texture);
        DestroyGeneratedObject(healthPanelSprite);
        healthPanelSprite = null;
    }

    private static Sprite CreateUiSprite()
    {
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
        {
            name = "Character Health UI Sprite",
            hideFlags = HideFlags.DontSave,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        texture.Apply();

        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f), 100f,
            0, SpriteMeshType.FullRect, new Vector4(1f, 1f, 1f, 1f));
        sprite.name = "Character Health UI Sprite";
        sprite.hideFlags = HideFlags.DontSave;
        return sprite;
    }

    private void DestroyHeartSprite()
    {
        if (heartSprite != null)
        {
            DestroyGeneratedObject(heartSprite.texture);
            DestroyGeneratedObject(heartSprite);
            heartSprite = null;
        }
    }

    private static void DestroyGeneratedObject(UnityEngine.Object generatedObject)
    {
        if (generatedObject == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Destroy(generatedObject);
        }
        else
        {
            DestroyImmediate(generatedObject);
        }
    }
}
