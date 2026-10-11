using UnityEngine;

public class EnemyAI : MonoBehaviour
{
    [Header("Movement Settings")]
    public Transform player;
    public float chaseSpeed = 3f;
    [SerializeField] private float patrolSpeed = 1.5f;
    [SerializeField] private float patrolDistance = 5f;
    [SerializeField] private float detectionRange = 5f;

    private bool isChasing;
    private bool isPatrolling;
    private bool isPursuingTarget;
    private bool movingToPatrolEnd;
    private Rigidbody2D rb;
    private Animator anim;
    private Transform ciputra;
    private Vector2 patrolStart;
    private Vector2 patrolEnd;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        patrolStart = transform.position;
        patrolEnd = patrolStart;
    }

    private void Start()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null) player = playerObject.transform;
        }
    }

    private void FixedUpdate()
    {
        if (rb == null)
        {
            return;
        }

        if (DayManager.Instance != null && DayManager.Instance.currentDay == 1)
        {
            isChasing = false;
            isPatrolling = false;
            isPursuingTarget = false;
            rb.linearVelocity = Vector2.zero;
            SetMovingAnimation(Vector2.zero, false);
            return;
        }

        Transform target = isChasing ? GetNearestTarget() : GetNearbyTarget();
        isPursuingTarget = target != null;
        if (target != null)
        {
            MoveTowards(target.position, chaseSpeed);
            return;
        }

        if (isPatrolling)
        {
            MoveOnPatrol();
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
            SetMovingAnimation(Vector2.zero, false);
        }
    }

    public void StartChase()
    {
        if (DayManager.Instance != null && DayManager.Instance.currentDay == 1)
        {
            return;
        }

        isPatrolling = false;
        isChasing = true;
    }

    public void StartPatrol()
    {
        StartPatrol(transform.position);
    }

    public void StartPatrol(Vector2 startPosition)
    {
        transform.position = startPosition;
        if (rb != null) rb.position = startPosition;
        isChasing = false;
        isPatrolling = true;
        isPursuingTarget = false;
        patrolStart = startPosition;
        patrolEnd = patrolStart + Vector2.right * patrolDistance;
        movingToPatrolEnd = true;
    }

    public void SetCiputraTarget(Transform target)
    {
        ciputra = target;
    }

    public void StopChase()
    {
        isChasing = false;
        isPatrolling = false;
        isPursuingTarget = false;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        SetMovingAnimation(Vector2.zero, false);
    }

    private void MoveOnPatrol()
    {
        Vector2 destination = movingToPatrolEnd ? patrolEnd : patrolStart;
        if (Vector2.Distance(rb.position, destination) <= 0.1f)
        {
            movingToPatrolEnd = !movingToPatrolEnd;
            destination = movingToPatrolEnd ? patrolEnd : patrolStart;
        }

        MoveTowards(destination, patrolSpeed);
    }

    private void MoveTowards(Vector2 destination, float speed)
    {
        Vector2 direction = (destination - rb.position).normalized;
        Vector2 velocity = direction * speed;
        if (WouldEnterSafeRoom(velocity))
        {
            rb.linearVelocity = Vector2.zero;
            SetMovingAnimation(Vector2.zero, false);
            return;
        }

        rb.linearVelocity = velocity;
        SetMovingAnimation(direction, direction.sqrMagnitude > 0f);
    }

    private bool WouldEnterSafeRoom(Vector2 velocity)
    {
        DayManager dayManager = DayManager.Instance;
        bool safeRoomBoundaryApplies = dayManager != null &&
            (dayManager.currentDay == 2 || (dayManager.currentDay == 3 && !dayManager.isNight));
        if (!safeRoomBoundaryApplies ||
            !dayManager.TryGetIntroSafeRoomBounds(out Bounds safeRoomBounds))
        {
            return false;
        }

        if (TryGetComponent(out Collider2D enemyCollider))
        {
            Vector2 extents = enemyCollider.bounds.extents;
            safeRoomBounds.Expand(new Vector3(extents.x * 2f, extents.y * 2f, 0f));
        }

        Vector2 nextPosition = rb.position + velocity * Time.fixedDeltaTime;
        return !safeRoomBounds.Contains(rb.position) && safeRoomBounds.Contains(nextPosition);
    }

    private void SetMovingAnimation(Vector2 direction, bool isMoving)
    {
        if (anim == null) return;
        anim.SetBool("IsMooving", isMoving);
        if (isMoving)
        {
            anim.SetFloat("MoveX", direction.x);
            anim.SetFloat("MoveY", direction.y);
        }
    }

    private Transform GetNearbyTarget()
    {
        Transform target = GetNearestTarget();
        return target != null && Vector2.Distance(transform.position, target.position) <= detectionRange
            ? target
            : null;
    }

    private Transform GetNearestTarget()
    {
        Transform nearest = null;
        float nearestDistance = float.PositiveInfinity;
        ConsiderTarget(player, ref nearest, ref nearestDistance);

        if (ciputra == null)
        {
            GameObject ciputraObject = GameObject.Find("Ciputra");
            if (ciputraObject != null) ciputra = ciputraObject.transform;
        }

        ConsiderTarget(ciputra, ref nearest, ref nearestDistance);
        return nearest;
    }

    private void ConsiderTarget(Transform candidate, ref Transform nearest, ref float nearestDistance)
    {
        if (candidate == null || !candidate.gameObject.activeInHierarchy) return;
        float distance = Vector2.Distance(transform.position, candidate.position);
        if (distance < nearestDistance)
        {
            nearest = candidate;
            nearestDistance = distance;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryDamageOnContact(collision.gameObject);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        TryDamageOnContact(collision.gameObject);
    }

    private void TryDamageOnContact(GameObject character)
    {
        if ((isChasing || isPursuingTarget) && CharacterHealthSystem.TryDamage(character))
        {
            if (anim != null)
            {
                anim.SetTrigger("Attack");
            }
        }
    }
}