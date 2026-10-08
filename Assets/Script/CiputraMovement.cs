using UnityEngine;

public class CiputraMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 5f;

    private Rigidbody2D rb;
    private Animator animator;
    private Vector2 movement;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
    }

    void Update()
    {
        // 1. Ambil Input Player 2 (Bisa pakai Input Axis custom atau Tombol Panah)
        float moveX = Input.GetAxisRaw("Horizontal2");
        float moveY = Input.GetAxisRaw("Vertical2");

        // Fallback pakai Tombol Panah kalau Input Manager "Horizontal2/Vertical2" belum di-setting
        if (moveX == 0 && moveY == 0)
        {
            if (Input.GetKey(KeyCode.RightArrow)) moveX = 1f;
            else if (Input.GetKey(KeyCode.LeftArrow)) moveX = -1f;

            if (Input.GetKey(KeyCode.UpArrow)) moveY = 1f;
            else if (Input.GetKey(KeyCode.DownArrow)) moveY = -1f;
        }

        // Normalisasi vektor biar kecepatan diagonal gak makin kenceng
        movement = new Vector2(moveX, moveY).normalized;

        // 2. Logika Transisi Blend Tree
        if (movement != Vector2.zero)
        {
            // Pas lagi jalan, update parameter moveX & moveY
            animator.SetFloat("moveX", movement.x);
            animator.SetFloat("moveY", movement.y);
            animator.SetBool("isMoving", true);
        }
        else
        {
            // Pas berhenti, moveX & moveY sengaja gak di-reset ke 0 biar Idle ngikutin arah terakhir
            animator.SetBool("isMoving", false);
        }
    }

    void FixedUpdate()
    {
        // 3. Pergerakan Fisika Rigidbody2D
        rb.MovePosition(rb.position + movement * moveSpeed * Time.fixedDeltaTime);
    }
}