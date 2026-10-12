using UnityEngine;
using UnityEngine.UI;
using TMPro;

[ExecuteAlways]
public class GameplayHud : MonoBehaviour
{
    private const int MapTextureWidth = 704;
    private const int MapTextureHeight = 400;

    [Header("References")]
    [SerializeField] private DayManager dayManager;
    [SerializeField] private MathQuizManager mathQuizManager;
    [SerializeField] private SleepManager sleepManager;
    [SerializeField] private Transform araya;
    [SerializeField] private Transform ciputra;

    private Canvas hudCanvas;
    private Camera mapCamera;
    private RenderTexture mapTexture;
    private Sprite uiSprite;
    private RectTransform mapViewport;
    private RectTransform arayaMarker;
    private RectTransform ciputraMarker;
    private MapRoomMarker[] roomMarkers;
    private TextMeshProUGUI[] questTexts;
    private bool[] roomCompletionStates;
    private bool[] roomCompletionInitialized;
    private Bounds mapBounds;
    private bool hasMapBounds;
    private bool editorPreviewCreated;
    private bool dialogueOpen;
    private bool endingStarted;

    private sealed class MapRoomMarker
    {
        public QuizTrigger trigger;
        public RectTransform marker;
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

        if (dayManager == null || mathQuizManager == null || sleepManager == null ||
            araya == null || ciputra == null)
        {
            Debug.LogError("GameplayHud: Assign DayManager, MathQuizManager, SleepManager, Araya, dan Ciputra di Inspector.", this);
            enabled = false;
            return;
        }

        CreateCanvas();
        CreateMap();
        CreateQuestPanel();
    }

    private void Update()
    {
        if (!Application.isPlaying)
        {
            if (!editorPreviewCreated)
            {
                CreateEditorPreview();
            }

            if (editorPreviewCreated && mapCamera != null && hasMapBounds)
            {
                UpdateMarker(arayaMarker, araya.position, araya.gameObject.activeInHierarchy);
                UpdateMarker(ciputraMarker, ciputra.position, ciputra.gameObject.activeInHierarchy);
                UpdateRoomMarkers();
                mapCamera.Render();
            }

            if (editorPreviewCreated)
            {
                UpdateQuestObjectives();
            }

            return;
        }

        if (hudCanvas == null)
        {
            return;
        }

        if (endingStarted)
        {
            hudCanvas.enabled = false;
            return;
        }

        hudCanvas.enabled = !sleepManager.IsPlaying && !dialogueOpen;
        if (!hudCanvas.enabled)
        {
            return;
        }

        UpdateQuestObjectives();
        if (!hasMapBounds)
        {
            return;
        }

        UpdateMarker(arayaMarker, araya.position, araya.gameObject.activeInHierarchy);
        UpdateMarker(ciputraMarker, ciputra.position, ciputra.gameObject.activeInHierarchy);
        UpdateRoomMarkers();
    }

    public void SetDialogueOpen(bool isOpen)
    {
        dialogueOpen = isOpen;
        if (hudCanvas != null && Application.isPlaying)
        {
            hudCanvas.enabled = !endingStarted && !dialogueOpen &&
                (sleepManager == null || !sleepManager.IsPlaying);
        }
    }

    public void HideForEnding()
    {
        endingStarted = true;
        if (hudCanvas != null)
        {
            hudCanvas.enabled = false;
        }
    }

    private void OnDisable()
    {
        if (!Application.isPlaying)
        {
            DestroyEditorPreview();
        }
    }

    private void CreateEditorPreview()
    {
        if (Application.isPlaying || editorPreviewCreated ||
            dayManager == null || araya == null || ciputra == null)
        {
            return;
        }

        CreateCanvas(true);
        CreateMap(true);
        CreateQuestPanel();
        editorPreviewCreated = true;
    }

    private void DestroyEditorPreview()
    {
        if (!editorPreviewCreated && hudCanvas == null && mapCamera == null && mapTexture == null)
        {
            return;
        }

        if (hudCanvas != null)
        {
            DestroyGeneratedObject(hudCanvas.gameObject);
        }

        if (mapCamera != null)
        {
            DestroyGeneratedObject(mapCamera.gameObject);
        }

        if (mapTexture != null)
        {
            mapTexture.Release();
            DestroyGeneratedObject(mapTexture);
        }

        if (uiSprite != null)
        {
            DestroyGeneratedObject(uiSprite.texture);
            DestroyGeneratedObject(uiSprite);
        }

        hudCanvas = null;
        mapCamera = null;
        mapTexture = null;
        uiSprite = null;
        mapViewport = null;
        arayaMarker = null;
        ciputraMarker = null;
        roomMarkers = null;
        questTexts = null;
        roomCompletionStates = null;
        roomCompletionInitialized = null;
        hasMapBounds = false;
        editorPreviewCreated = false;
    }

    private void CreateCanvas(bool editorPreview = false)
    {
        var canvasObject = new GameObject("Gameplay HUD Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        if (editorPreview)
        {
            canvasObject.hideFlags = HideFlags.DontSaveInEditor;
        }

        hudCanvas = canvasObject.GetComponent<Canvas>();
        hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        hudCanvas.sortingOrder = 20;

        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
    }

    private void CreateMap(bool editorPreview = false)
    {
        GameObject mapPanel = CreatePanel("School Map Panel", hudCanvas.transform, new Color(0.12f, 0.08f, 0.1f, 0.94f));
        RectTransform panelRect = mapPanel.GetComponent<RectTransform>();
        SetBottomRight(panelRect, new Vector2(460f, 310f), new Vector2(-20f, 20f));

        CreateLabel(mapPanel.transform, "Map Title", "PETA SEKOLAH", 20, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(16f, -4f), new Vector2(420f, 28f));

        var viewportObject = new GameObject("Map Viewport", typeof(RectTransform), typeof(RawImage), typeof(RectMask2D));
        viewportObject.transform.SetParent(mapPanel.transform, false);
        mapViewport = viewportObject.GetComponent<RectTransform>();
        mapViewport.anchorMin = Vector2.zero;
        mapViewport.anchorMax = Vector2.one;
        mapViewport.offsetMin = new Vector2(14f, 14f);
        mapViewport.offsetMax = new Vector2(-14f, -64f);

        var rawImage = viewportObject.GetComponent<RawImage>();
        rawImage.raycastTarget = false;
        mapTexture = new RenderTexture(MapTextureWidth, MapTextureHeight, 16, RenderTextureFormat.ARGB32)
        {
            name = "School Minimap"
        };
        mapTexture.Create();
        rawImage.texture = mapTexture;

        CreateMapCamera((float)MapTextureWidth / MapTextureHeight, editorPreview);
        arayaMarker = CreateMapMarker("Araya Marker", "A", new Color(0.3f, 0.85f, 1f, 1f));
        ciputraMarker = CreateMapMarker("Ciputra Marker", "C", new Color(1f, 0.72f, 0.24f, 1f));
        CreateLabel(mapPanel.transform, "Map Legend", "A: ARAYA   C: CIPUTRA   1-3: RUANG KUIS", 12, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(16f, -32f), new Vector2(420f, 20f));

        QuizTrigger[] triggers = dayManager.allNotebookTriggers;
        roomMarkers = new MapRoomMarker[triggers == null ? 0 : triggers.Length];
        for (int i = 0; i < roomMarkers.Length; i++)
        {
            if (triggers[i] == null)
            {
                Debug.LogError($"GameplayHud: Notebook/QuizTrigger index {i} belum di-assign pada DayManager.", dayManager);
                continue;
            }

            roomMarkers[i] = new MapRoomMarker
            {
                trigger = triggers[i],
                marker = CreateMapMarker($"Room {i + 1} Marker", (i + 1).ToString(), new Color(1f, 0.35f, 0.3f, 1f))
            };
        }

        hasMapBounds = TryGetWorldBounds(out mapBounds);
        if (!hasMapBounds)
        {
            if (!editorPreview)
            {
                Debug.LogError("GameplayHud: Tidak menemukan renderer dunia untuk membentuk peta sekolah.", this);
            }

            return;
        }

        FitMapCamera();
    }

    private void CreateMapCamera(float mapAspect, bool editorPreview)
    {
        GameObject cameraObject = new GameObject("School Map Camera", typeof(Camera));
        if (editorPreview)
        {
            cameraObject.hideFlags = HideFlags.DontSaveInEditor;
        }

        mapCamera = cameraObject.GetComponent<Camera>();
        mapCamera.orthographic = true;
        mapCamera.clearFlags = CameraClearFlags.SolidColor;
        mapCamera.backgroundColor = new Color(0.07f, 0.08f, 0.1f, 1f);
        mapCamera.targetTexture = mapTexture;
        mapCamera.enabled = !editorPreview;
        mapCamera.aspect = mapAspect > 0f ? mapAspect : (float)MapTextureWidth / MapTextureHeight;

        int uiLayer = LayerMask.NameToLayer("UI");
        if (uiLayer >= 0)
        {
            mapCamera.cullingMask &= ~(1 << uiLayer);
        }
    }

    private RectTransform CreateMapMarker(string objectName, string label, Color color)
    {
        var markerObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        markerObject.transform.SetParent(mapViewport, false);
        RectTransform markerRect = markerObject.GetComponent<RectTransform>();
        markerRect.anchorMin = Vector2.zero;
        markerRect.anchorMax = Vector2.zero;
        markerRect.pivot = new Vector2(0.5f, 0.5f);
        markerRect.sizeDelta = new Vector2(25f, 25f);

        Image markerImage = markerObject.GetComponent<Image>();
        markerImage.sprite = GetUiSprite();
        markerImage.color = color;
        markerImage.raycastTarget = false;

        Text markerLabel = CreateLabel(markerObject.transform, "Label", label, 15, TextAnchor.MiddleCenter,
            Vector2.zero, Vector2.zero, Vector2.zero);
        RectTransform labelRect = markerLabel.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
        markerLabel.color = Color.black;
        markerLabel.fontStyle = FontStyle.Bold;
        markerLabel.raycastTarget = false;
        return markerRect;
    }

    private void CreateQuestPanel()
    {
        GameObject questPanel = CreatePanel("Math Quiz Quest Panel", hudCanvas.transform, new Color(0.12f, 0.08f, 0.1f, 0.94f));
        RectTransform panelRect = questPanel.GetComponent<RectTransform>();
        SetBottomLeft(panelRect, new Vector2(540f, 240f), new Vector2(20f, 20f));

        CreateQuestLabel(questPanel.transform, "Quest Title", "QUEST LOG", 30,
            new Vector2(18f, -12f), new Vector2(500f, 42f));

        QuizTrigger[] triggers = dayManager.allNotebookTriggers;
        questTexts = new TextMeshProUGUI[triggers == null ? 0 : triggers.Length];
        roomCompletionStates = new bool[questTexts.Length];
        roomCompletionInitialized = new bool[questTexts.Length];
        for (int i = 0; i < questTexts.Length; i++)
        {
            questTexts[i] = CreateQuestLabel(questPanel.transform, $"Room {i + 1} Quest",
                string.Empty, 27, new Vector2(22f, -66f - i * 48f), new Vector2(496f, 40f));

            Shadow shadow = questTexts[i].gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            shadow.effectDistance = new Vector2(1f, -1f);
        }

        UpdateQuestObjectives();
    }

    private static TextMeshProUGUI CreateQuestLabel(Transform parent, string objectName, string value,
        float fontSize, Vector2 position, Vector2 size)
    {
        var textObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);

        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (text.font == null)
        {
            Debug.LogError("GameplayHud: TMP font 'LiberationSans SDF' tidak ditemukan di Resources.", textObject);
        }

        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.color = Color.white;
        text.enableWordWrapping = false;
        text.raycastTarget = false;
        return text;
    }

    private void UpdateQuestObjectives()
    {
        if (questTexts == null)
        {
            return;
        }

        bool questOneCompleted = dayManager != null && dayManager.CanStartMissions;
        QuizTrigger[] triggers = dayManager != null ? dayManager.allNotebookTriggers : null;
        if (dayManager != null && dayManager.IsFinalNight)
        {
            for (int i = 0; i < questTexts.Length; i++)
            {
                if (questTexts[i] != null)
                {
                    questTexts[i].text = i == 0
                        ? "01  Find the exit key in a locker"
                        : i == 1
                            ? "02  Avoid the enemy"
                            : i == 2
                                ? "03  Escape through the exit"
                                : string.Empty;
                    questTexts[i].color = i == 0
                        ? new Color(1f, 0.86f, 0.58f, 1f)
                        : Color.white;
                }
            }
            return;
        }

        for (int i = 0; i < questTexts.Length; i++)
        {
            if (questTexts[i] == null)
            {
                continue;
            }

            if (!questOneCompleted)
            {
                questTexts[i].text = i == 0
                    ? "01  Talk with Legendary Cat first"
                    : $"0{i + 1}  Locked - finish Quest 1 first";
                questTexts[i].color = i == 0
                    ? new Color(1f, 0.86f, 0.58f, 1f)
                    : new Color(0.62f, 0.6f, 0.62f, 1f);
                continue;
            }

            bool completed = triggers != null && i < triggers.Length &&
                triggers[i] != null && !triggers[i].gameObject.activeSelf;
            questTexts[i].text = completed
                ? $"0{i + 1}  DONE - Math Quiz at Room {i + 1}"
                : $"0{i + 1}  Complete Math Quiz at Room {i + 1}";
            questTexts[i].color = completed
                ? new Color(0.5f, 1f, 0.65f, 1f)
                : Color.white;
        }
    }

    private void UpdateRoomMarkers()
    {
        if (roomMarkers == null)
        {
            return;
        }

        for (int i = 0; i < roomMarkers.Length; i++)
        {
            MapRoomMarker room = roomMarkers[i];
            if (room == null || room.trigger == null || room.marker == null)
            {
                continue;
            }

            bool completed = !room.trigger.gameObject.activeSelf;
            if (!roomCompletionInitialized[i] || roomCompletionStates[i] != completed)
            {
                roomCompletionStates[i] = completed;
                roomCompletionInitialized[i] = true;

                Image image = room.marker.GetComponent<Image>();
                image.color = completed ? new Color(0.25f, 0.85f, 0.45f, 1f) : new Color(1f, 0.35f, 0.3f, 1f);
            }

            UpdateMarker(room.marker, room.trigger.transform.position, room.trigger.gameObject.scene.IsValid());
        }
    }

    private void UpdateMarker(RectTransform marker, Vector3 worldPosition, bool isVisible)
    {
        if (marker == null)
        {
            return;
        }

        marker.gameObject.SetActive(isVisible);
        if (!isVisible)
        {
            return;
        }

        float halfWidth = mapCamera.orthographicSize * mapCamera.aspect;
        float halfHeight = mapCamera.orthographicSize;
        float x = 0.5f + (worldPosition.x - mapBounds.center.x) / (2f * halfWidth);
        float y = 0.5f + (worldPosition.y - mapBounds.center.y) / (2f * halfHeight);
        marker.anchoredPosition = new Vector2(
            Mathf.Clamp01(x) * mapViewport.rect.width,
            Mathf.Clamp01(y) * mapViewport.rect.height);
    }

    private void FitMapCamera()
    {
        float halfHeight = Mathf.Max(mapBounds.extents.y, mapBounds.extents.x / mapCamera.aspect) * 1.06f;
        mapCamera.orthographicSize = Mathf.Max(halfHeight, 1f);
        mapCamera.transform.position = new Vector3(mapBounds.center.x, mapBounds.center.y, -100f);
    }

    private static bool TryGetWorldBounds(out Bounds bounds)
    {
        Renderer[] renderers = FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        bool found = false;
        bounds = default;

        foreach (Renderer renderer in renderers)
        {
            if (renderer == null || renderer.gameObject.layer == LayerMask.NameToLayer("UI"))
            {
                continue;
            }

            if (renderer.GetComponentInParent<Canvas>() != null)
            {
                continue;
            }

            if (!found)
            {
                bounds = renderer.bounds;
                found = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        return found;
    }

    private GameObject CreatePanel(string objectName, Transform parent, Color color)
    {
        var panel = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        panel.transform.SetParent(parent, false);
        Image image = panel.GetComponent<Image>();
        image.sprite = GetUiSprite();
        image.type = Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = false;

        Outline outline = panel.GetComponent<Outline>();
        outline.effectColor = new Color(0.58f, 0.36f, 0.4f, 0.95f);
        outline.effectDistance = new Vector2(2f, 2f);
        outline.useGraphicAlpha = true;
        return panel;
    }

    private static Text CreateLabel(Transform parent, string objectName, string value, int fontSize,
        TextAnchor alignment, Vector2 anchor, Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        var textObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        textObject.transform.SetParent(parent, false);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;

        Text text = textObject.GetComponent<Text>();
        text.text = value;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }

    private static void SetBottomRight(RectTransform rect, Vector2 size, Vector2 offset)
    {
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = offset;
        rect.sizeDelta = size;
    }

    private static void SetBottomLeft(RectTransform rect, Vector2 size, Vector2 offset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = Vector2.zero;
        rect.anchoredPosition = offset;
        rect.sizeDelta = size;
    }

    private Sprite GetUiSprite()
    {
        if (uiSprite != null)
        {
            return uiSprite;
        }

        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
        {
            name = "Gameplay HUD UI Sprite",
            hideFlags = HideFlags.DontSave,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        texture.Apply();

        uiSprite = Sprite.Create(texture, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f), 100f,
            0, SpriteMeshType.FullRect, new Vector4(1f, 1f, 1f, 1f));
        uiSprite.name = "Gameplay HUD UI Sprite";
        uiSprite.hideFlags = HideFlags.DontSave;
        return uiSprite;
    }

    private void OnDestroy()
    {
        DestroyEditorPreview();
    }

    private static void DestroyGeneratedObject(Object generatedObject)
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
