using System.Collections;
using UnityEngine;

// Bu script tek baþýna bir objeye atýlmayacak, diðerleri bundan miras alacak via 'abstract'
public abstract class EnemyBase : MonoBehaviour
{
    protected enum EnemyState { Patrol, Chase, Attack }
    protected EnemyState currentState;

    // --- Referanslar (Protected yaptýk ki çocuklar eriþebilsin) ---
    protected Transform playerTransform;
    protected EnemyPathfinding pathfinding;
    protected Animator myAnimator;
    protected Knockback knockback;
    protected Rigidbody2D rb;

    // --- ORTAK AYARLAR ---
    [Header("Base: Mesafe Ayarlarý")]
    [SerializeField] protected float detectionRange = 10f;
    [SerializeField] protected float attackRange = 1.5f;
    [SerializeField] protected LayerMask playerLayer;

    [Header("Base: Hareket Ayarlarý")]
    [SerializeField] protected float patrolMoveSpeed = 1f;
    [SerializeField] protected float chaseMoveSpeed = 3f;
    [SerializeField] protected float patrolWaitTime = 2f;
    [SerializeField] protected float patrolRadius = 5f;

    [Header("Base: Duvar Kontrolü")]
    [SerializeField] protected float wallCheckDistance = 1f;
    [SerializeField] protected LayerMask wallLayer;
    [SerializeField] protected float maxPatrolDuration = 10f;

    [Header("Base: Saldýrý Cooldown")]
    [SerializeField] protected float attackCooldown = 1.5f;
    protected float timeSinceLastAttack = 0f;
    protected bool isAttacking = false;

    // Devriye deðiþkenleri
    private Vector2 startPosition;
    private Vector2 currentPatrolTarget;
    private float currentPatrolTimer = 0f;
    private float timeSinceArrivedAtPatrolPoint = 0f;

    protected virtual void Awake()
    {
        pathfinding = GetComponent<EnemyPathfinding>();
        myAnimator = GetComponent<Animator>();
        knockback = GetComponent<Knockback>();
        rb = GetComponent<Rigidbody2D>();
    }

    protected virtual void Start()
    {
        if (PlayerController.Instance != null)
            playerTransform = PlayerController.Instance.transform;

        currentState = EnemyState.Patrol;
        startPosition = transform.position;
        SetNewPatrolPoint();
        timeSinceLastAttack = attackCooldown;
    }

    protected virtual void Update()
    {
        if (playerTransform == null) return;
        if (knockback != null && knockback.gettingKnockedBack) return;

        // Saldýrý anýnda hareket kilidi çocuk sýnýflarda özelleþtirilecek
        if (ShouldStopMoving()) return;

        HandleStateMachine();
        ManageAttackTimers();
    }

    protected virtual void FixedUpdate()
    {
        if (playerTransform == null || ShouldStopMoving()) return;

        switch (currentState)
        {
            case EnemyState.Patrol:
                HandlePatrol();
                break;
            case EnemyState.Chase:
                HandleChase();
                break;
            case EnemyState.Attack:
                // Saldýrý hareketi çocuk sýnýfta yönetilir (Gerekirse)
                break;
        }
    }

    // --- DURUM MAKÝNESÝ ---
    void HandleStateMachine()
    {
        EnemyState previousState = currentState;
        bool isPlayerInAttackRange = Physics2D.OverlapCircle(transform.position, attackRange, playerLayer);
        bool isPlayerInDetectionRange = Physics2D.OverlapCircle(transform.position, detectionRange, playerLayer);

        if (isPlayerInAttackRange) currentState = EnemyState.Attack;
        else if (isPlayerInDetectionRange) currentState = EnemyState.Chase;
        else currentState = EnemyState.Patrol;

        // Saldýrýya giriþ/çýkýþ anýnda yapýlacaklar
        if (currentState == EnemyState.Attack && previousState != EnemyState.Attack)
        {
            pathfinding.enabled = false;
            rb.linearVelocity = Vector2.zero;
        }
        if (currentState != EnemyState.Attack && previousState == EnemyState.Attack)
        {
            pathfinding.enabled = true;
        }
    }

    // --- HAREKET MANTIÐI ---
    void HandleChase()
    {
        pathfinding.moveSpeed = chaseMoveSpeed;
        Vector2 directionToPlayer = (playerTransform.position - transform.position).normalized;

        RaycastHit2D hit = Physics2D.Raycast(transform.position, directionToPlayer, wallCheckDistance, wallLayer);
        if (hit.collider != null) pathfinding.MoveTo(Vector2.zero);
        else pathfinding.MoveTo(directionToPlayer);
    }

    void HandlePatrol()
    {
        pathfinding.moveSpeed = patrolMoveSpeed;

        if (Vector2.Distance(transform.position, currentPatrolTarget) < 0.5f)
        {
            pathfinding.MoveTo(Vector2.zero);
            currentPatrolTimer = 0f;
            timeSinceArrivedAtPatrolPoint += Time.fixedDeltaTime;

            if (timeSinceArrivedAtPatrolPoint >= patrolWaitTime)
                SetNewPatrolPoint();
        }
        else
        {
            currentPatrolTimer += Time.fixedDeltaTime;
            if (currentPatrolTimer >= maxPatrolDuration)
            {
                SetNewPatrolPoint();
                return;
            }

            Vector2 direction = (currentPatrolTarget - (Vector2)transform.position).normalized;
            RaycastHit2D hit = Physics2D.Raycast(transform.position, direction, wallCheckDistance, wallLayer);

            if (hit.collider != null) SetNewPatrolPoint();
            else pathfinding.MoveTo(direction);
        }
    }

    void SetNewPatrolPoint()
    {
        currentPatrolTarget = startPosition + Random.insideUnitCircle * patrolRadius;
        timeSinceArrivedAtPatrolPoint = 0f;
        currentPatrolTimer = 0f;
    }

    // --- SALDIRI YÖNETÝMÝ ---
    void ManageAttackTimers()
    {
        if (currentState == EnemyState.Attack)
        {
            timeSinceLastAttack += Time.deltaTime;
            if (timeSinceLastAttack >= attackCooldown && !isAttacking)
            {
                timeSinceLastAttack = 0f;
                PerformAttack(); // Çocuk sýnýfýn saldýrýsýný çaðýr
            }
        }
    }

    // Çocuk sýnýflar (Slime/Mantar) bu fonksiyonlarý kendi istediði gibi dolduracak
    protected abstract void PerformAttack();

    // Hareket edip edemeyeceðini kontrol eden fonksiyon
    protected virtual bool ShouldStopMoving()
    {
        return false; // Varsayýlan olarak durmaz
    }

    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(startPosition, patrolRadius);
    }
}