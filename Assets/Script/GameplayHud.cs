using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;

[ExecuteAlways]
public class GameplayHud : MonoBehaviour
{
    private const int MapTextureWidth = 704;
    private const int MapTextureHeight = 400;
    private static readonly string[] LockerObjectiveLabels =
    {
        "FIND KEY: LOCKER 1",
        "FIND KEY: LOCKER 2",
        "FIND KEY: LOCKER 3",
        "FIND KEY: LOCKER 4",
        "FIND KEY: LOCKER 5"
    };
    private static readonly string[] LockerObjectiveIds =
    {
        "locker-1", "locker-2", "locker-3", "locker-4", "locker-5"
    };
    private static readonly string[] NotebookObjectiveLabels =
    {
        "GO TO NOTEBOOK 1", "GO TO NOTEBOOK 2", "GO TO NOTEBOOK 3"
    };
    private static readonly string[] NotebookObjectiveIds =
    {
        "notebook-1", "notebook-2", "notebook-3"
    };

    [Header("References")]
    [SerializeField] private DayManager dayManager;
    [SerializeField] private MathQuizManager mathQuizManager;
    [SerializeField] private SleepManager sleepManager;
    [SerializeField] private Transform araya;
    [SerializeField] private Transform ciputra;
    [SerializeField] private Material particleDustMaterial;

    private Canvas hudCanvas;
    private Camera mapCamera;
    private RenderTexture mapTexture;
    private Sprite uiSprite;
    private Sprite vignetteSprite;
    private Texture2D vignetteTexture;
    private Sprite scanlineSprite;
    private Texture2D scanlineTexture;
    private RectTransform mapViewport;
    private RectTransform arayaMarker;
    private RectTransform ciputraMarker;
    private RectTransform exitObjectiveMarker;
    private GameObject directionPanel;
    private RectTransform directionArrowRect;
    private TextMeshProUGUI directionLabel;
    private FloorPathGuide[] floorPathGuides;
    private string activeObjectiveId;
    private string displayedObjectiveLabel;
    private int displayedObjectiveDistance = -1;
    private MapRoomMarker[] roomMarkers;
    private TextMeshProUGUI[] questTexts;
    private bool[] roomCompletionStates;
    private bool[] roomCompletionInitialized;
    private Bounds mapBounds;
    private bool hasMapBounds;
    private bool editorPreviewCreated;
    private bool dialogueOpen;
    private bool endingStarted;
    private static bool cutscenePlaying;
    public static bool IsCutscenePlaying => cutscenePlaying;
    private readonly List<DustEmitter> dustEmitters = new List<DustEmitter>();

    private sealed class MapRoomMarker
    {
        public QuizTrigger trigger;
        public RectTransform marker;
    }

    private void UpdateObjectiveGuide()
    {
        Transform target = GetActiveObjectiveTarget(out string objectiveLabel, out string objectiveId);
        bool hasTarget = target != null;

        if (directionPanel != null)
        {
            if (directionPanel.activeSelf != hasTarget)
            {
                directionPanel.SetActive(hasTarget);
            }
        }

        if (hasTarget)
        {
            Vector2 direction = (Vector2)(target.position - araya.position);
            if (direction.sqrMagnitude > 0.0001f && directionArrowRect != null)
            {
                directionArrowRect.localRotation = Quaternion.Euler(
                    0f, 0f, Vector2.SignedAngle(Vector2.up, direction));
            }

            int distance = Mathf.RoundToInt(direction.magnitude);
            if (directionLabel != null &&
                (displayedObjectiveLabel != objectiveLabel || displayedObjectiveDistance != distance))
            {
                directionLabel.text = $"{objectiveLabel} - {distance}m";
                displayedObjectiveLabel = objectiveLabel;
                displayedObjectiveDistance = distance;
            }
        }

        if (exitObjectiveMarker != null)
        {
            UpdateMarker(exitObjectiveMarker, hasTarget ? target.position : Vector3.zero, hasTarget);
        }

        if (activeObjectiveId != objectiveId)
        {
            activeObjectiveId = objectiveId;
            for (int i = 0; floorPathGuides != null && i < floorPathGuides.Length; i++)
            {
                FloorPathGuide guide = floorPathGuides[i];
                if (guide != null)
                {
                    guide.SetTrailActive(hasTarget && guide.ObjectiveId == objectiveId);
                }
            }
        }
    }

    private Transform GetActiveObjectiveTarget(out string label, out string objectiveId)
    {
        label = string.Empty;
        objectiveId = string.Empty;
        if (dayManager == null)
        {
            return null;
        }

        if (dayManager.IsFinalNight)
        {
            LockerKeyManager lockerManager = LockerKeyManager.Instance;
            if (lockerManager != null && lockerManager.hasKey)
            {
                label = "GO TO EXIT";
                objectiveId = "exit";
                return dayManager.ExitObjectiveTarget;
            }

            if (lockerManager != null && lockerManager.KeyLocker != null)
            {
                int lockerIndex = lockerManager.KeyLockerIndex;
                if (lockerIndex < 0)
                {
                    return null;
                }

                label = lockerIndex < LockerObjectiveLabels.Length
                    ? LockerObjectiveLabels[lockerIndex]
                    : "FIND KEY: CHECK MAP";
                objectiveId = lockerIndex < LockerObjectiveIds.Length
                    ? LockerObjectiveIds[lockerIndex]
                    : "locker";
                return lockerManager.KeyLocker.transform;
            }

            return null;
        }

        if (dayManager.AreDailyMissionsComplete)
        {
            label = "GO TO BEDROOM";
            objectiveId = "bedroom";
            return dayManager.BedroomObjectiveTarget;
        }

        CiputraInteraction ciputraNote = dayManager.NoteCiputra;
        if (dayManager.currentDay == 2 && dayManager.CanStartMissions &&
            ciputraNote != null && ciputraNote.IsDay2Available && !ciputraNote.HasActivated)
        {
            label = "FIND CIPUTRA'S NOTE";
            objectiveId = "ciputra-note";
            return ciputraNote.transform;
        }

        QuizTrigger[] triggers = dayManager.allNotebookTriggers;
        if (dayManager.CanStartMissions && triggers != null)
        {
            for (int i = 0; i < triggers.Length; i++)
            {
                if (triggers[i] != null && triggers[i].gameObject.activeSelf)
                {
                    label = i < NotebookObjectiveLabels.Length
                        ? NotebookObjectiveLabels[i]
                        : "GO TO THE NEXT NOTEBOOK";
                    objectiveId = i < NotebookObjectiveIds.Length
                        ? NotebookObjectiveIds[i]
                        : "notebook";
                    return triggers[i].transform;
                }
            }
        }

        return null;
    }

    private sealed class DustEmitter
    {
        public Camera camera;
        public ParticleSystem.ShapeModule shape;
        public float orthographicSize;
        public float aspect;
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

        cutscenePlaying = false;
        CreateCanvas();
        CreateVignette();
        CreateScanlineOverlay();
        CreateCameraDust(dayManager.CameraAraya, "Araya Camera Dust");
        CreateCameraDust(dayManager.CameraCiputra, "Ciputra Camera Dust");
        AddSafeRoomLightFlicker();
        CreateMap();
        CreateQuestPanel();
        CreateDirectionGuide();
        floorPathGuides = FindObjectsByType<FloorPathGuide>(FindObjectsSortMode.None);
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
                UpdateObjectiveGuide();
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

        hudCanvas.enabled = !sleepManager.IsPlaying && !dialogueOpen && !cutscenePlaying;
        UpdateCameraDustBounds();
        if (!hudCanvas.enabled)
        {
            return;
        }

        UpdateQuestObjectives();
        UpdateObjectiveGuide();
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
                !cutscenePlaying && (sleepManager == null || !sleepManager.IsPlaying);
        }
    }

    public static void SetCutscenePlaying(bool isPlaying)
    {
        cutscenePlaying = isPlaying;
        GameplayHud hud = FindFirstObjectByType<GameplayHud>();
        if (hud != null && hud.hudCanvas != null && Application.isPlaying)
        {
            hud.hudCanvas.enabled = !isPlaying && !hud.endingStarted && !hud.dialogueOpen &&
                (hud.sleepManager == null || !hud.sleepManager.IsPlaying);
        }

        CharacterHealthSystem.RefreshCutsceneVisibility();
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

        if (vignetteSprite != null)
        {
            DestroyGeneratedObject(vignetteSprite);
        }
        if (vignetteTexture != null)
        {
            DestroyGeneratedObject(vignetteTexture);
        }
        if (scanlineSprite != null)
        {
            DestroyGeneratedObject(scanlineSprite);
        }
        if (scanlineTexture != null)
        {
            DestroyGeneratedObject(scanlineTexture);
        }
        hudCanvas = null;
        mapCamera = null;
        mapTexture = null;
        uiSprite = null;
        vignetteSprite = null;
        vignetteTexture = null;
        scanlineSprite = null;
        scanlineTexture = null;
        dustEmitters.Clear();
        mapViewport = null;
        arayaMarker = null;
        ciputraMarker = null;
        exitObjectiveMarker = null;
        directionPanel = null;
        directionArrowRect = null;
        directionLabel = null;
        floorPathGuides = null;
        activeObjectiveId = null;
        displayedObjectiveLabel = null;
        displayedObjectiveDistance = -1;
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
        exitObjectiveMarker = CreateMapMarker("Objective Marker", "!",
            new Color(1f, 0.86f, 0.18f, 1f));
        exitObjectiveMarker.sizeDelta = new Vector2(34f, 34f);
        exitObjectiveMarker.SetAsLastSibling();
        exitObjectiveMarker.gameObject.SetActive(false);
    }

    private void CreateVignette()
    {
        const int textureSize = 128;
        vignetteTexture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false)
        {
            name = "Gameplay Vignette",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave
        };

        Color[] pixels = new Color[textureSize * textureSize];
        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                float nx = (x / (textureSize - 1f) - 0.5f) * 2f;
                float ny = (y / (textureSize - 1f) - 0.5f) * 2f;
                float radius = Mathf.Sqrt((nx * nx + ny * ny) * 0.5f);
                float alpha = Mathf.SmoothStep(0.42f, 1f, radius) * 0.38f;
                pixels[y * textureSize + x] = new Color(0f, 0f, 0f, alpha);
            }
        }

        vignetteTexture.SetPixels(pixels);
        vignetteTexture.Apply(false, true);
        vignetteSprite = Sprite.Create(vignetteTexture,
            new Rect(0f, 0f, textureSize, textureSize), new Vector2(0.5f, 0.5f));
        GameObject vignetteObject = new GameObject("Gameplay Vignette",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        vignetteObject.transform.SetParent(hudCanvas.transform, false);
        vignetteObject.transform.SetAsFirstSibling();
        RectTransform rect = vignetteObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        Image image = vignetteObject.GetComponent<Image>();
        image.sprite = vignetteSprite;
        image.raycastTarget = false;
    }

    private void CreateScanlineOverlay()
    {
        const int textureHeight = 512;
        scanlineTexture = new Texture2D(1, textureHeight, TextureFormat.RGBA32, false)
        {
            name = "Gameplay CRT Scanlines",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave
        };

        Color[] pixels = new Color[textureHeight];
        for (int y = 0; y < textureHeight; y++)
        {
            pixels[y] = y % 4 == 0
                ? new Color(0f, 0f, 0f, 0.65f)
                : Color.clear;
        }

        scanlineTexture.SetPixels(pixels);
        scanlineTexture.Apply(false, true);
        scanlineSprite = Sprite.Create(scanlineTexture,
            new Rect(0f, 0f, 1f, textureHeight), new Vector2(0.5f, 0.5f), 100f);
        scanlineSprite.name = "Gameplay CRT Scanlines";

        GameObject overlayObject = new GameObject("CRT Scanline Overlay",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CRTEffectManager));
        overlayObject.transform.SetParent(hudCanvas.transform, false);
        RectTransform rect = overlayObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = overlayObject.GetComponent<Image>();
        image.sprite = scanlineSprite;
        image.type = Image.Type.Simple;
        image.raycastTarget = false;

        CRTEffectManager effect = overlayObject.GetComponent<CRTEffectManager>();
        effect.minAlpha = 0.08f;
        effect.maxAlpha = 0.22f;
        effect.flickerSpeed = 12f;
        effect.useRandomFlicker = false;
    }

    private void CreateCameraDust(Camera targetCamera, string emitterName)
    {
        if (targetCamera == null)
        {
            Debug.LogError("GameplayHud: Kamera untuk efek debu belum di-assign.", this);
            return;
        }

        if (particleDustMaterial == null)
        {
            Debug.LogError("GameplayHud: Material efek debu belum di-assign.", this);
            return;
        }

        GameObject dustObject = new GameObject(emitterName);
        dustObject.transform.SetParent(targetCamera.transform, false);
        dustObject.transform.localPosition = new Vector3(0f, 0f, 5f);
        ParticleSystem particles = dustObject.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = particles.main;
        main.loop = true;
        main.duration = 16f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(12f, 20f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.015f, 0.08f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.075f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.72f, 0.74f, 0.76f, 0.09f),
            new Color(0.88f, 0.88f, 0.84f, 0.18f));
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.maxParticles = 32;
        main.cullingMode = ParticleSystemCullingMode.Automatic;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 1.2f;
        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        ParticleSystem.NoiseModule noise = particles.noise;
        noise.enabled = true;
        noise.strength = 0.035f;
        noise.frequency = 0.15f;
        noise.scrollSpeed = 0.08f;

        ParticleSystemRenderer renderer = dustObject.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = particleDustMaterial;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sortingLayerName = "UI";
        renderer.sortingOrder = 0;
        UpdateDustBounds(targetCamera, shape);
        particles.Play();
        particles.Emit(20);

        dustEmitters.Add(new DustEmitter
        {
            camera = targetCamera,
            shape = shape,
            orthographicSize = targetCamera.orthographicSize,
            aspect = GetCameraViewportAspect(targetCamera)
        });
    }

    private static void UpdateDustBounds(Camera targetCamera, ParticleSystem.ShapeModule shape)
    {
        float aspect = GetCameraViewportAspect(targetCamera);
        float height = targetCamera.orthographic
            ? targetCamera.orthographicSize * 2f
            : targetCamera.nearClipPlane * Mathf.Tan(targetCamera.fieldOfView * 0.5f * Mathf.Deg2Rad) * 2f;
        shape.scale = new Vector3(height * aspect, height, 0.15f);
    }

    private static float GetCameraViewportAspect(Camera targetCamera)
    {
        float viewportHeight = Screen.height * targetCamera.rect.height;
        float viewportWidth = Screen.width * targetCamera.rect.width;
        return viewportHeight > 0f && viewportWidth > 0f
            ? viewportWidth / viewportHeight
            : targetCamera.aspect;
    }

    private void UpdateCameraDustBounds()
    {
        foreach (DustEmitter emitter in dustEmitters)
        {
            if (emitter.camera == null ||
                (Mathf.Approximately(emitter.orthographicSize, emitter.camera.orthographicSize) &&
                 Mathf.Approximately(emitter.aspect, GetCameraViewportAspect(emitter.camera))))
            {
                continue;
            }

            UpdateDustBounds(emitter.camera, emitter.shape);
            emitter.orthographicSize = emitter.camera.orthographicSize;
            emitter.aspect = GetCameraViewportAspect(emitter.camera);
        }
    }

    private void AddSafeRoomLightFlicker()
    {
        GameObject safeRoom = GameObject.Find("Light Safe Room");
        if (safeRoom == null)
        {
            Debug.LogWarning("GameplayHud: Lampu 'Light Safe Room' tidak ditemukan; efek kedip dilewati.", this);
            return;
        }

        UnityEngine.Rendering.Universal.Light2D light = safeRoom.GetComponent<UnityEngine.Rendering.Universal.Light2D>();
        if (light == null)
        {
            Debug.LogError("GameplayHud: Objek 'Light Safe Room' tidak memiliki Light2D.", safeRoom);
            return;
        }

        if (safeRoom.GetComponent<LightFlicker2D>() == null)
        {
            safeRoom.AddComponent<LightFlicker2D>();
        }
    }

    private void CreateMapCamera(float mapAspect, bool editorPreview)
    {
        GameObject cameraObject = new GameObject("School Map Camera", typeof(Camera),
            typeof(UniversalAdditionalCameraData));
        if (editorPreview)
        {
            cameraObject.hideFlags = HideFlags.DontSaveInEditor;
        }

        mapCamera = cameraObject.GetComponent<Camera>();
        UniversalAdditionalCameraData cameraData = cameraObject.GetComponent<UniversalAdditionalCameraData>();
        cameraData.renderType = CameraRenderType.Base;
        cameraData.renderPostProcessing = false;
        mapCamera.orthographic = true;
        mapCamera.clearFlags = CameraClearFlags.SolidColor;
        mapCamera.backgroundColor = new Color(0.07f, 0.08f, 0.1f, 1f);
        mapCamera.targetTexture = mapTexture;
        mapCamera.enabled = !editorPreview;
        mapCamera.aspect = mapAspect > 0f ? mapAspect : (float)MapTextureWidth / MapTextureHeight;
        mapCamera.nearClipPlane = 0.01f;
        mapCamera.farClipPlane = 1000f;
        mapCamera.useOcclusionCulling = false;

        Camera arayaCamera = dayManager.CameraAraya;
        if (arayaCamera != null)
        {
            mapCamera.cullingMask = arayaCamera.cullingMask;
            UniversalAdditionalCameraData arayaCameraData =
                arayaCamera.GetComponent<UniversalAdditionalCameraData>();
            if (arayaCameraData != null)
            {
                cameraData.SetRenderer(0);
            }
        }
        else
        {
            int uiLayer = LayerMask.NameToLayer("UI");
            if (uiLayer >= 0)
            {
                mapCamera.cullingMask &= ~(1 << uiLayer);
            }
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

    private void CreateDirectionGuide()
    {
        directionPanel = CreatePanel("Objective Direction Guide", hudCanvas.transform,
            new Color(0.12f, 0.08f, 0.1f, 0.94f));
        RectTransform panelRect = directionPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 1f);
        panelRect.anchorMax = new Vector2(0.5f, 1f);
        panelRect.pivot = new Vector2(0.5f, 1f);
        panelRect.anchoredPosition = new Vector2(0f, -18f);
        panelRect.sizeDelta = new Vector2(560f, 64f);

        directionArrowRect = CreateQuestLabel(directionPanel.transform, "Objective Direction Arrow",
            "▲", 42f, new Vector2(12f, -4f), new Vector2(52f, 52f)).rectTransform;
        directionArrowRect.anchorMin = new Vector2(0f, 0.5f);
        directionArrowRect.anchorMax = new Vector2(0f, 0.5f);
        directionArrowRect.pivot = new Vector2(0.5f, 0.5f);
        directionArrowRect.anchoredPosition = new Vector2(36f, 0f);
        directionArrowRect.sizeDelta = new Vector2(52f, 52f);

        directionLabel = CreateQuestLabel(directionPanel.transform, "Objective Direction Label",
            string.Empty, 23f, new Vector2(76f, -12f), new Vector2(466f, 40f));
        directionLabel.alignment = TextAlignmentOptions.MidlineLeft;
        directionPanel.SetActive(false);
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
            bool hasKey = LockerKeyManager.Instance != null && LockerKeyManager.Instance.hasKey;
            for (int i = 0; i < questTexts.Length; i++)
            {
                if (questTexts[i] != null)
                {
                    questTexts[i].text = i == 0
                        ? hasKey ? "01  Go to the exit" : "01  Run and find a key at a locker"
                        : string.Empty;
                    questTexts[i].color = new Color(1f, 0.86f, 0.58f, 1f);
                }
            }
            return;
        }

        if (dayManager != null && dayManager.AreDailyMissionsComplete)
        {
            for (int i = 0; i < questTexts.Length; i++)
            {
                if (questTexts[i] != null)
                {
                    questTexts[i].text = i == 0 ? "01  Go to the bedroom" : string.Empty;
                    questTexts[i].color = new Color(1f, 0.86f, 0.58f, 1f);
                }
            }
            return;
        }

        CiputraInteraction ciputraNote = dayManager != null ? dayManager.NoteCiputra : null;
        bool needsCiputraInteraction = dayManager != null && dayManager.currentDay == 2 &&
            questOneCompleted && ciputraNote != null && ciputraNote.IsDay2Available &&
            !ciputraNote.HasActivated;

        for (int i = 0; i < questTexts.Length; i++)
        {
            if (questTexts[i] == null)
            {
                continue;
            }

            if (needsCiputraInteraction)
            {
                questTexts[i].text = i == 0
                    ? "01  Find Ciputra's note - press F"
                    : $"0{i + 1}  Locked - wake Ciputra first";
                questTexts[i].color = i == 0
                    ? new Color(1f, 0.86f, 0.58f, 1f)
                    : new Color(0.62f, 0.6f, 0.62f, 1f);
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
