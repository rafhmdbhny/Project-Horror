using UnityEngine;
using UnityEngine.UI;

public class UIKeyAnimator : MonoBehaviour
{
    [Header("Sprite Animation Settings")]
    public Image uiImage;               // Untuk Canvas UI (Image)
    public SpriteRenderer spriteRenderer; // Untuk World Space Sprite
    public Sprite[] animFrames;         // Masukkan spr_F_0, spr_F_1, spr_F_2, spr_F_3
    public float frameRate = 8f;        // Kecepatan animasi (frame per detik)

    private int currentFrame = 0;
    private float timer = 0f;

    private void Awake()
    {
        if (uiImage == null) uiImage = GetComponent<Image>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        currentFrame = 0;
        timer = 0f;
        UpdateSprite();
    }

    private void Update()
    {
        if (animFrames == null || animFrames.Length == 0) return;

        timer += Time.deltaTime;
        float frameDuration = 1f / Mathf.Max(frameRate, 0.01f);

        if (timer >= frameDuration)
        {
            timer -= frameDuration;
            currentFrame = (currentFrame + 1) % animFrames.Length;
            UpdateSprite();
        }
    }

    private void UpdateSprite()
    {
        if (animFrames == null || animFrames.Length == 0) return;

        if (uiImage != null)
        {
            uiImage.sprite = animFrames[currentFrame];
        }
        else if (spriteRenderer != null)
        {
            spriteRenderer.sprite = animFrames[currentFrame];
        }
    }
}