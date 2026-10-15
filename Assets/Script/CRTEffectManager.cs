using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class CRTEffectManager : MonoBehaviour
{
    /// <summary>The lowest alpha used by the scanline overlay.</summary>
    [Tooltip("Lowest alpha used by the scanline overlay.")]
    [Range(0f, 1f)]
    public float minAlpha = 0.08f;

    /// <summary>The highest alpha used by the scanline overlay.</summary>
    [Tooltip("Highest alpha used by the scanline overlay.")]
    [Range(0f, 1f)]
    public float maxAlpha = 0.22f;

    /// <summary>Pulse speed or random alpha changes per second.</summary>
    [Tooltip("Pulse speed or random alpha changes per second.")]
    [Min(0.01f)]
    public float flickerSpeed = 12f;

    /// <summary>Uses stepped random flicker instead of a smooth pulse.</summary>
    [Tooltip("Enable for sharp random flicker; disable for a smooth pulse.")]
    public bool useRandomFlicker;

    private Image targetImage;
    private float initialAlpha;
    private float currentAlpha;
    private float flickerTimer;

    private void Awake()
    {
        targetImage = GetComponent<Image>();
        initialAlpha = targetImage.color.a;
    }

    private void OnEnable()
    {
        currentAlpha = Mathf.Clamp01(minAlpha);
        flickerTimer = 0f;
        ApplyAlpha(currentAlpha);
    }

    private void Update()
    {
        float lowAlpha = Mathf.Clamp01(Mathf.Min(minAlpha, maxAlpha));
        float highAlpha = Mathf.Clamp01(Mathf.Max(minAlpha, maxAlpha));

        if (useRandomFlicker)
        {
            flickerTimer += Time.unscaledDeltaTime;
            float interval = 1f / Mathf.Max(flickerSpeed, 0.01f);
            if (flickerTimer >= interval)
            {
                flickerTimer = 0f;
                currentAlpha = Random.Range(lowAlpha, highAlpha);
                ApplyAlpha(currentAlpha);
            }

            return;
        }

        float pulse = (Mathf.Sin(Time.unscaledTime * flickerSpeed) + 1f) * 0.5f;
        ApplyAlpha(Mathf.Lerp(lowAlpha, highAlpha, pulse));
    }

    private void OnDisable()
    {
        if (targetImage != null)
        {
            ApplyAlpha(initialAlpha);
        }
    }

    private void OnValidate()
    {
        minAlpha = Mathf.Clamp01(minAlpha);
        maxAlpha = Mathf.Clamp01(maxAlpha);
        flickerSpeed = Mathf.Max(0.01f, flickerSpeed);
    }

    private void ApplyAlpha(float alpha)
    {
        Color imageColor = targetImage.color;
        imageColor.a = alpha;
        targetImage.color = imageColor;
    }
}
