using UnityEngine;
using UnityEngine.InputSystem;

public class EnemyAI : MonoBehaviour
{
    [Header("Movement Settings")]
    public Transform player;
    public float chaseSpeed = 3f;

    private bool isChasing = false;
    private Rigidbody2D rb;
    private Animator anim;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();

        // Mencari Player otomatis jika belum diisi di Inspector
        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                player = playerObj.transform;
            }
        }
    }

    void Update()
    {
        // === TESTING MANUAL (Tombol T & R) ===
        if (Keyboard.current.tKey.wasPressedThisFrame)
        {
            StartChase();
            Debug.Log("Enemy mulai mengejar (test manual)");
        }

        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            StopChase();
            Debug.Log("Enemy berhenti mengejar (test manual)");
        }
    }

    void FixedUpdate()
    {
        if (isChasing && player != null)
        {
            // Hitung arah menuju Player
            Vector2 direction = (player.position - transform.position).normalized;
            rb.linearVelocity = direction * chaseSpeed;

            // Kirim parameter ke Animator untuk animasi Idle & Walk 4 arah
            if (anim != null)
            {
                anim.SetBool("IsMooving", true);
                anim.SetFloat("MoveX", direction.x);
                anim.SetFloat("MoveY", direction.y);
            }
        }
        else
        {
            rb.linearVelocity = Vector2.zero;

            // Set animasi kembali ke Idle saat diam
            if (anim != null)
            {
                anim.SetBool("IsMooving", false);
            }
        }
    }

    public void StartChase()
    {
        isChasing = true;
    }

    public void StopChase()
    {
        isChasing = false;
        rb.linearVelocity = Vector2.zero;

        if (anim != null)
        {
            anim.SetBool("IsMooving", false);
        }
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        // Memicu animasi memukul saat menyentuh Player
        if (collision.gameObject.CompareTag("Player"))
        {
            Debug.Log("Player ketangkap!");

            if (anim != null)
            {
                anim.SetTrigger("Attack");
            }
        }
    }
}