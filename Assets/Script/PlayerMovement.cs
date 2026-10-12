using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    private float moveSpeed = 5f;
    private Rigidbody2D rb;
    private Vector2 moveInput;
    private Animator animator;
    private Collider2D playerCollider;
    private bool hasEnteredIntroSafeRoom;
    private bool isShowingKey;
    private bool movementEnabled = true;
    private bool hasPlayedKeyPickupAnimation;
    private Coroutine keyPickupCoroutine;

    [Header("Audio Settings")]
    public AudioSource footstepAudio;
    public float stepInterval = 0.4f;
    private float stepTimer;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        playerCollider = GetComponent<Collider2D>();
    }

    void Update()
    {
        if (!movementEnabled)
        {
            animator.SetFloat("Speed", 0f);
            return;
        }

        if (isShowingKey)
        {
            animator.SetFloat("Speed", 0f);
            animator.SetFloat("MoveX", 0f);
            animator.SetFloat("MoveY", 1f);
            return;
        }

        // Kirim kecepatan gerak ke Animator
        animator.SetFloat("Speed", moveInput.magnitude);

        // Update animasi & logika langkah kaki saat karakter bergerak
        if (moveInput.magnitude > 0.1f)
        {
            animator.SetFloat("MoveX", moveInput.x);
            animator.SetFloat("MoveY", moveInput.y);

            // Hitung mundur timer langkah
            stepTimer -= Time.deltaTime;
            if (stepTimer <= 0f)
            {
                if (footstepAudio != null && footstepAudio.clip != null)
                {
                    footstepAudio.pitch = Random.Range(0.85f, 1.15f);
                    footstepAudio.PlayOneShot(footstepAudio.clip); // Menggunakan PlayOneShot agar suara selalu terpicu
                }

                stepTimer = stepInterval;
            }
        }
        else
        {
            stepTimer = 0f; // Reset timer saat berhenti
        }
    }

    void FixedUpdate()
    {
        if (!movementEnabled || isShowingKey)
        {
            if (rb != null) rb.linearVelocity = Vector2.zero;
            return;
        }

        DayManager dayManager = DayManager.Instance;
        if (dayManager != null && dayManager.IntroRoomLockActive &&
            dayManager.TryGetIntroSafeRoomBounds(out Bounds safeRoomBounds))
        {
            if (!hasEnteredIntroSafeRoom && safeRoomBounds.Contains(rb.position))
            {
                hasEnteredIntroSafeRoom = true;
            }

            if (hasEnteredIntroSafeRoom)
            {
                Vector2 desiredPosition = rb.position + moveInput * moveSpeed * Time.fixedDeltaTime;
                Vector2 colliderExtents = playerCollider != null
                    ? (Vector2)playerCollider.bounds.extents
                    : Vector2.zero;
                Vector2 minPosition = (Vector2)safeRoomBounds.min + colliderExtents;
                Vector2 maxPosition = (Vector2)safeRoomBounds.max - colliderExtents;
                Vector2 lockedPosition = new Vector2(
                    Mathf.Clamp(desiredPosition.x, minPosition.x, maxPosition.x),
                    Mathf.Clamp(desiredPosition.y, minPosition.y, maxPosition.y));

                if (lockedPosition != desiredPosition)
                {
                    rb.MovePosition(lockedPosition);
                    rb.linearVelocity = Vector2.zero;
                    return;
                }
            }
        }

        // Pergerakan Rigidbody2D lebih stabil diproses di FixedUpdate
        rb.linearVelocity = moveInput * moveSpeed;
    }

    public void OnMove(InputValue value)
    {
        moveInput = movementEnabled ? value.Get<Vector2>() : Vector2.zero;
    }

    public void SetMovementEnabled(bool enabled)
    {
        movementEnabled = enabled;
        if (!enabled)
        {
            moveInput = Vector2.zero;
            if (rb != null) rb.linearVelocity = Vector2.zero;
        }
    }

    public void PlayKeyPickupAnimation(Sprite keySprite)
    {
        if (hasPlayedKeyPickupAnimation || keySprite == null)
        {
            return;
        }

        hasPlayedKeyPickupAnimation = true;
        if (keyPickupCoroutine != null)
        {
            StopCoroutine(keyPickupCoroutine);
        }

        keyPickupCoroutine = StartCoroutine(RaiseKey(keySprite));
    }

    private IEnumerator RaiseKey(Sprite keySprite)
    {
        isShowingKey = true;
        rb.linearVelocity = Vector2.zero;

        GameObject keyObject = new GameObject("Araya Raised Key");
        keyObject.transform.SetParent(transform, false);
        keyObject.transform.localScale = Vector3.one * 2.5f;
        SpriteRenderer keyRenderer = keyObject.AddComponent<SpriteRenderer>();
        keyRenderer.sprite = keySprite;

        SpriteRenderer characterRenderer = GetComponent<SpriteRenderer>();
        if (characterRenderer != null)
        {
            keyRenderer.sortingLayerID = characterRenderer.sortingLayerID;
            keyRenderer.sortingOrder = characterRenderer.sortingOrder + 5;
        }

        const float raiseDuration = 0.45f;
        const float holdDuration = 0.7f;
        const float lowerDuration = 0.25f;
        Vector3 handPosition = new Vector3(0.24f, 0.16f, 0f);
        Vector3 raisedPosition = new Vector3(0.2f, 0.72f, 0f);
        float elapsed = 0f;

        while (elapsed < raiseDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / raiseDuration);
            float easedProgress = Mathf.SmoothStep(0f, 1f, progress);
            keyObject.transform.localPosition = Vector3.Lerp(handPosition, raisedPosition, easedProgress);
            keyObject.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-55f, 0f, easedProgress));
            yield return null;
        }

        keyObject.transform.localPosition = raisedPosition;
        keyObject.transform.localRotation = Quaternion.identity;
        yield return new WaitForSeconds(holdDuration);

        elapsed = 0f;
        while (elapsed < lowerDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / lowerDuration);
            Color color = keyRenderer.color;
            color.a = 1f - progress;
            keyRenderer.color = color;
            yield return null;
        }

        Destroy(keyObject);
        isShowingKey = false;
        keyPickupCoroutine = null;
    }
}