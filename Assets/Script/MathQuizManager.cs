using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class MathQuizManager : MonoBehaviour
{
    [Header("UI References")]
    public GameObject quizPanel;
    public TextMeshProUGUI questionText;
    public TextMeshProUGUI buttonAText;
    public TextMeshProUGUI buttonBText;
    [SerializeField] private Camera arayaCamera;
    [SerializeField] private PlayerMovement arayaMovement;

    [Header("Script & Spawn References")]
    public EnemyAI enemy;
    public QuestManager questManager;
    public DayManager dayManager;
    public Transform bedSpawnPoint; // Titik spawn musuh di depan kasur

    [Header("Progress Tracking")]
    public int soalSelesaiCount = 0; // Menghitung berapa notebook selesai hari ini
    public int salahCount = 0;        // Menghitung berapa kali salah hari ini

    private int correctAnswer;
    private bool correctIsA;
    private int currentDifficulty = 1;
    private QuizTrigger currentActiveTrigger;
    private Canvas quizCanvas;
    private RectTransform quizViewport;
    private RectTransform quizPanelRect;
    private Image screenDimmer;
    private TextMeshProUGUI quizProgressText;
    private Sprite generatedUiSprite;

    private void Awake()
    {
        ConfigureQuizPresentation();
        HideQuiz();
    }

    public void SetDifficulty(int day)
    {
        currentDifficulty = day;
    }

    public void ShowQuizForTrigger(QuizTrigger trigger)
    {
        currentActiveTrigger = trigger;
        GenerateQuestionForCurrentProgress();
        UpdateQuizViewport();

        if (screenDimmer != null)
        {
            screenDimmer.gameObject.SetActive(true);
        }

        if (quizPanel != null)
        {
            quizPanel.SetActive(true);
        }
        arayaMovement.SetMovementEnabled(false);
    }

    public void HideQuiz()
    {
        if (screenDimmer != null)
        {
            screenDimmer.gameObject.SetActive(false);
        }

        if (quizPanel != null)
        {
            quizPanel.SetActive(false);
        }
        if (arayaMovement != null)
        {
            arayaMovement.SetMovementEnabled(true);
        }
    }

    void GenerateQuestionForCurrentProgress()
    {
        int currentDay = (dayManager != null) ? dayManager.currentDay : 1;
        if (quizProgressText != null)
        {
            quizProgressText.text = $"DAY {currentDay}  •  QUESTION {Mathf.Min(soalSelesaiCount + 1, 3)} / 3";
        }

        // SOAL ANOMALI HORROR (HANYA MUNCUL DI DAY 3 & NOTEBOOK KE-3)
        if (currentDay >= 3 && soalSelesaiCount == 2)
        {
            questionText.text = "<size=65%><color=#F0C879>FINAL QUESTION</color></size>\n<size=115%><b>? ? ?  ×  ? ? ?  =  ?</b></size>";

            correctIsA = Random.value > 0.5f;
            if (correctIsA)
            {
                buttonAText.text = "<color=#F0C879><b>A</b></color>   ? ? ?";
                buttonBText.text = "<color=#F0C879><b>B</b></color>   6 6 6";
            }
            else
            {
                buttonAText.text = "<color=#F0C879><b>A</b></color>   6 6 6";
                buttonBText.text = "<color=#F0C879><b>B</b></color>   ? ? ?";
            }
            return;
        }

        // SOAL NORMAL (Untuk Day 1, Day 2, dan Day 3 Notebook 1 & 2)
        int a = Random.Range(1, 10);
        int b = Random.Range(1, 10);
        correctAnswer = a * b;

        questionText.text = $"<size=65%><color=#F0C879>NOTEBOOK CHALLENGE</color></size>\n<size=115%><b>{a}  ×  {b}  =  ?</b></size>";

        int wrongAnswer = correctAnswer + Random.Range(1, 5);

        correctIsA = Random.value > 0.5f;
        if (correctIsA)
        {
            buttonAText.text = $"<color=#F0C879><b>A</b></color>   {correctAnswer}";
            buttonBText.text = $"<color=#F0C879><b>B</b></color>   {wrongAnswer}";
        }
        else
        {
            buttonAText.text = $"<color=#F0C879><b>A</b></color>   {wrongAnswer}";
            buttonBText.text = $"<color=#F0C879><b>B</b></color>   {correctAnswer}";
        }
    }

    private void ConfigureQuizPresentation()
    {
        if (quizPanel == null)
        {
            Debug.LogError("MathQuizManager: Quiz Panel belum di-assign.", this);
            return;
        }

        RectTransform panelRect = quizPanel.GetComponent<RectTransform>();
        if (panelRect == null)
        {
            Debug.LogError("MathQuizManager: Quiz Panel harus memiliki RectTransform.", quizPanel);
            return;
        }

        quizCanvas = quizPanel.GetComponentInParent<Canvas>();
        if (quizCanvas == null)
        {
            Debug.LogError("MathQuizManager: Quiz Panel harus berada di dalam Canvas.", quizPanel);
            return;
        }

        if (arayaCamera == null)
        {
            Debug.LogError("MathQuizManager: Kamera Araya belum di-assign.", this);
            return;
        }

        if (arayaMovement == null)
        {
            Debug.LogError("MathQuizManager: PlayerMovement Araya belum di-assign.", this);
            return;
        }

        quizCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        quizCanvas.worldCamera = null;
        quizCanvas.overrideSorting = true;
        quizCanvas.sortingOrder = 1000;
        quizCanvas.transform.localScale = Vector3.one;

        GameObject viewportObject = new GameObject("Araya Quiz Viewport", typeof(RectTransform));
        viewportObject.transform.SetParent(quizCanvas.transform, false);
        quizViewport = viewportObject.GetComponent<RectTransform>();
        quizViewport.pivot = Vector2.zero;
        quizViewport.sizeDelta = Vector2.zero;

        quizPanelRect = panelRect;
        quizPanelRect.SetParent(quizViewport, false);

        generatedUiSprite = CreateRoundedSprite();
        GameObject dimmerObject = new GameObject("Quiz Screen Dimmer",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        dimmerObject.transform.SetParent(quizViewport, false);

        RectTransform dimmerRect = dimmerObject.GetComponent<RectTransform>();
        dimmerRect.anchorMin = Vector2.zero;
        dimmerRect.anchorMax = Vector2.one;
        dimmerRect.offsetMin = Vector2.zero;
        dimmerRect.offsetMax = Vector2.zero;
        dimmerObject.transform.SetAsFirstSibling();

        screenDimmer = dimmerObject.GetComponent<Image>();
        screenDimmer.sprite = CreateWhiteSprite();
        screenDimmer.color = new Color(0.015f, 0.02f, 0.04f, 0.78f);
        screenDimmer.raycastTarget = true;
        dimmerObject.SetActive(false);

        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(460f, 300f);

        Image panelImage = quizPanel.GetComponent<Image>();
        if (panelImage != null)
        {
            panelImage.sprite = generatedUiSprite;
            panelImage.type = Image.Type.Sliced;
            panelImage.color = new Color(0.055f, 0.075f, 0.12f, 0.99f);
            panelImage.raycastTarget = true;
            AddOutline(panelImage, new Color(0.35f, 0.65f, 0.82f, 0.95f), new Vector2(2f, -2f));
        }

        CreatePanelAccent(quizPanel.transform, "Quiz Header Accent",
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(0f, -8f), new Vector2(390f, 3f),
            new Color(0.93f, 0.68f, 0.3f, 1f));

        CreatePanelLabel(quizPanel.transform, "Quiz Title", "SCHOOL NOTEBOOK",
            new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(400f, 32f),
            22f, new Color(0.94f, 0.96f, 1f, 1f), questionText != null ? questionText.font : null);
        quizProgressText = CreatePanelLabel(quizPanel.transform, "Quiz Progress",
            "DAY 1  •  QUESTION 1 / 3", new Vector2(0.5f, 1f),
            new Vector2(0f, -58f), new Vector2(400f, 22f),
            14f, new Color(0.63f, 0.76f, 0.86f, 1f), questionText != null ? questionText.font : null);
        CreatePanelLabel(quizPanel.transform, "Quiz Instruction", "PILIH JAWABAN YANG BENAR",
            new Vector2(0.5f, 0f), new Vector2(0f, 17f), new Vector2(400f, 22f),
            13f, new Color(0.63f, 0.76f, 0.86f, 1f), questionText != null ? questionText.font : null);

        ConfigureQuestionText();
        ConfigureAnswerButton(buttonAText, new Vector2(-105f, -65f), new Color(0.15f, 0.28f, 0.39f, 1f));
        ConfigureAnswerButton(buttonBText, new Vector2(105f, -65f), new Color(0.26f, 0.21f, 0.35f, 1f));
        UpdateQuizViewport();
    }

    private void UpdateQuizViewport()
    {
        if (quizViewport == null || arayaCamera == null)
        {
            return;
        }

        Rect cameraRect = arayaCamera.rect;
        quizViewport.anchorMin = cameraRect.min;
        quizViewport.anchorMax = cameraRect.max;
        quizViewport.offsetMin = Vector2.zero;
        quizViewport.offsetMax = Vector2.zero;

        if (quizPanelRect == null)
        {
            return;
        }

        RectTransform canvasRect = quizCanvas.transform as RectTransform;
        if (canvasRect == null)
        {
            Debug.LogError("MathQuizManager: Quiz Canvas harus memiliki RectTransform.", quizCanvas);
            return;
        }

        float viewportWidth = canvasRect.rect.width * cameraRect.width;
        float viewportHeight = canvasRect.rect.height * cameraRect.height;
        float scale = Mathf.Min(1f, (viewportWidth - 24f) / 460f, (viewportHeight - 24f) / 300f);
        quizPanelRect.localScale = Vector3.one * Mathf.Clamp(scale, 0.1f, 1f);
    }

    private void ConfigureQuestionText()
    {
        if (questionText == null)
        {
            Debug.LogError("MathQuizManager: Question Text belum di-assign.", this);
            return;
        }

        RectTransform rect = questionText.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, 23f);
        rect.sizeDelta = new Vector2(420f, 104f);
        rect.localScale = Vector3.one;

        questionText.fontSize = 28f;
        questionText.fontSizeMin = 22f;
        questionText.fontSizeMax = 34f;
        questionText.enableAutoSizing = true;
        questionText.alignment = TextAlignmentOptions.Center;
        questionText.color = Color.white;
        questionText.margin = new Vector4(12f, 6f, 12f, 6f);
        questionText.raycastTarget = false;
    }

    private void ConfigureAnswerButton(TextMeshProUGUI label, Vector2 position, Color color)
    {
        if (label == null)
        {
            Debug.LogError("MathQuizManager: Teks salah satu tombol jawaban belum di-assign.", this);
            return;
        }

        Transform buttonTransform = label.transform.parent;
        RectTransform buttonRect = buttonTransform as RectTransform;
        Image buttonImage = buttonTransform.GetComponent<Image>();
        Button button = buttonTransform.GetComponent<Button>();
        if (buttonRect == null || buttonImage == null || button == null)
        {
            Debug.LogError($"MathQuizManager: {buttonTransform.name} harus memiliki RectTransform, Image, dan Button.", buttonTransform);
            return;
        }

        buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.pivot = new Vector2(0.5f, 0.5f);
        buttonRect.anchoredPosition = position;
        buttonRect.sizeDelta = new Vector2(184f, 58f);

        buttonImage.sprite = generatedUiSprite;
        buttonImage.type = Image.Type.Sliced;
        buttonImage.color = color;
        buttonImage.raycastTarget = true;
        AddOutline(buttonImage, new Color(0.54f, 0.69f, 0.78f, 0.75f), new Vector2(1f, -1f));

        ColorBlock buttonColors = button.colors;
        buttonColors.normalColor = color;
        buttonColors.highlightedColor = Color.Lerp(color, new Color(0.48f, 0.65f, 0.75f), 0.35f);
        buttonColors.pressedColor = Color.Lerp(color, Color.black, 0.3f);
        buttonColors.selectedColor = buttonColors.highlightedColor;
        buttonColors.fadeDuration = 0.12f;
        button.colors = buttonColors;
        button.targetGraphic = buttonImage;
        button.transition = Selectable.Transition.ColorTint;

        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(8f, 4f);
        labelRect.offsetMax = new Vector2(-8f, -4f);
        labelRect.localScale = Vector3.one;
        label.fontSize = 26f;
        label.fontSizeMin = 20f;
        label.fontSizeMax = 30f;
        label.enableAutoSizing = true;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.margin = Vector4.zero;
        label.raycastTarget = false;
    }

    private static TextMeshProUGUI CreatePanelLabel(Transform parent, string objectName, string value,
        Vector2 anchor, Vector2 position, Vector2 size, float fontSize, Color color, TMP_FontAsset font)
    {
        GameObject labelObject = new GameObject(objectName,
            typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(parent, false);
        RectTransform rect = labelObject.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
        label.text = value;
        label.font = font != null ? font : Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        label.fontSize = fontSize;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = color;
        label.raycastTarget = false;
        label.enableAutoSizing = true;
        label.fontSizeMin = Mathf.Max(10f, fontSize - 3f);
        label.fontSizeMax = fontSize;
        return label;
    }

    private void CreatePanelAccent(Transform parent, string objectName,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size, Color color)
    {
        GameObject accentObject = new GameObject(objectName,
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        accentObject.transform.SetParent(parent, false);
        RectTransform rect = accentObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image image = accentObject.GetComponent<Image>();
        image.sprite = CreateWhiteSprite();
        image.color = color;
        image.raycastTarget = false;
    }

    private static void AddOutline(Graphic graphic, Color color, Vector2 distance)
    {
        Outline outline = graphic.GetComponent<Outline>();
        if (outline == null) outline = graphic.gameObject.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = distance;
        outline.useGraphicAlpha = true;
    }

    private static Sprite CreateWhiteSprite()
    {
        Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
        {
            name = "Quiz UI White Sprite",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f), 1f);
    }

    private static Sprite CreateRoundedSprite()
    {
        const int size = 64;
        const int radius = 10;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "Quiz Rounded Panel Sprite",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int cornerX = x < radius ? radius : (x >= size - radius ? size - radius - 1 : x);
                int cornerY = y < radius ? radius : (y >= size - radius ? size - radius - 1 : y);
                bool inCorner = (x < radius || x >= size - radius) &&
                    (y < radius || y >= size - radius);
                bool inside = !inCorner ||
                    (new Vector2(x - cornerX, y - cornerY).sqrMagnitude <= radius * radius);
                pixels[y * size + x] = inside ? Color.white : Color.clear;
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect,
            new Vector4(radius, radius, radius, radius));
    }

    public void OnButtonA() => CheckAnswer(correctIsA);
    public void OnButtonB() => CheckAnswer(!correctIsA);

    void CheckAnswer(bool isCorrect)
    {
        bool triggerJumpscare = false;
        int currentDay = (dayManager != null) ? dayManager.currentDay : 1;

        // 1. CEK BENAR ATAU SALAH
        if (isCorrect)
        {
            Debug.Log("Jawaban benar!");
        }
        else
        {
            salahCount++;
            Debug.Log($"Jawaban salah! Total salah hari ini: {salahCount}");

            // Syarat Musuh Mengejar: Harus Day 3 & 3x Salah
            if (currentDay >= 3 && salahCount >= 3)
            {
                triggerJumpscare = true;
            }
        }

        // 2. NOTEBOOK DIHITUNG SELESAI
        soalSelesaiCount++;

        if (currentActiveTrigger != null)
        {
            currentActiveTrigger.DisableTrigger();
        }

        HideQuiz();

        // 3. JIKA SYARAT JUMPSCARE DAY 3 TERPENUHI
        if (triggerJumpscare)
        {
            Debug.Log("KONDISI TERPENUHI: Day 3 & 3x Salah! Musuh spawn di depan kasur!");
            if (enemy != null)
            {
                if (bedSpawnPoint != null)
                {
                    enemy.transform.position = bedSpawnPoint.position;
                }

                enemy.gameObject.SetActive(true);
                enemy.StartChase();
            }
        }

        // 4. CEK APAKAH 3 NOTEBOOK SUDAH DIKERJAKAN
        if (soalSelesaiCount >= 3)
        {
            if (questManager != null) questManager.CompleteQuest();

            // Jika Musuh TIDAK mengejar (misal jawab benar semua di Day 3)
            if (!triggerJumpscare)
            {
                Debug.Log("Semua Notebook selesai! Kamu aman dan boleh tidur.");
                if (enemy != null) enemy.StopChase();
                if (dayManager != null) dayManager.SetCanSleep(true);
            }
            else
            {
                // Jika Musuh Mengejar, player TIDAK boleh tidur!
                Debug.Log("Semua Notebook selesai, TAPI musuh mengejarmu! Tidak bisa tidur!");
                if (dayManager != null) dayManager.SetCanSleep(false);
            }
        }
    }

    public void ResetQuizForNewDay()
    {
        soalSelesaiCount = 0;
        salahCount = 0; // Reset hitungan salah setiap berganti hari
    }
}