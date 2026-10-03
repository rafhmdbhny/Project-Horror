using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    private float moveSpeed = 5f;
    private Rigidbody2D rb;
    private Vector2 moveInput;
    private Animator animator;

    [Header("Audio Settings")]
    public AudioSource footstepAudio;
    public float stepInterval = 0.4f;
    private float stepTimer;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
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
        // Pergerakan Rigidbody2D lebih stabil diproses di FixedUpdate
        rb.linearVelocity = moveInput * moveSpeed;
    }

    public void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>();
    }
}