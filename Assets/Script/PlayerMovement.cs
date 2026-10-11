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
        moveInput = value.Get<Vector2>();
    }
}