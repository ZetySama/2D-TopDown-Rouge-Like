using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyAI : MonoBehaviour
{
    private enum EnemyState { Patrol, Chase, Attack }
    private EnemyState currentState;

    // --- Referanslar ---
    private Transform playerTransform;
    private EnemyPathfinding pathfinding;
    private Animator myAnimator;
    private Knockback knockback;
    private Rigidbody2D rb;

    // --- Kilit Mekanizmas� ---
    private bool isAttacking = false;

    // --- AI GENEL AYARLAR ---
    [Header("Mesafe Ayarlar�")]
    [Tooltip("D��man�n oyuncuyu fark edece�i mesafe.")]
    [SerializeField] private float detectionRange = 10f;
    [Tooltip("D��man�n durup sald�raca�� (veya patlayaca��) mesafe.")]
    [SerializeField] private float attackRange = 1.5f;
    [SerializeField] private LayerMask playerLayer;

    [Header("Sald�r� Ayarlar�")]
    [Tooltip("Sald�r�lar aras� bekleme s�resi.")]
    [SerializeField] private float attackCooldown = 1.5f;
    private float timeSinceLastAttack = 0f;

    [Tooltip("��ARETL�: Sald�r�rken donar (Mantar).\n��ARETS�Z: Sald�r�rken hareket edebilir (Slime).")]
    [SerializeField] private bool lockStateOnAttack = false;

    // --- SALDIRI T�P�NE �ZEL AYARLAR ---
    [Header("Slime Ayarlar� (At�lma)")]
    [SerializeField] private float lungeForce = 12f;

    [Header("Mantar Ayarlar� (Patlama)")]
    [SerializeField] private float explosionRadius = 3f;
    [SerializeField] private bool drawExplosionGizmo = true;

    // --- G�NCEL SES AYARI ---
    [Tooltip("Patlama sesini �alacak olan AudioSource bile�eni.")]
    [SerializeField] private AudioSource explosionSource;
    // ------------------------

    [Header("Hareket Ayarlar�")]
    [SerializeField] private float patrolMoveSpeed = 1f;
    [SerializeField] private float chaseMoveSpeed = 3f;
    [SerializeField] private float patrolWaitTime = 2f;
    [SerializeField] private float patrolRadius = 5f;

    [Header("Duvar & Tak�lma Kontrol�")]
    [SerializeField] private float wallCheckDistance = 1f;
    [SerializeField] private LayerMask wallLayer;
    [SerializeField] private float maxPatrolDuration = 10f;
    private float currentPatrolTimer = 0f;

    private Vector2 startPosition;
    private Vector2 currentPatrolTarget;
    private float timeSinceArrivedAtPatrolPoint = 0f;


    void Awake()
    {
        pathfinding = GetComponent<EnemyPathfinding>();
        myAnimator = GetComponent<Animator>();
        knockback = GetComponent<Knockback>();
        rb = GetComponent<Rigidbody2D>();
    }

    void Start()
    {
        if (PlayerController.Instance != null)
        {
            playerTransform = PlayerController.Instance.transform;
        }

        currentState = EnemyState.Patrol;
        startPosition = transform.position;
        SetNewPatrolPoint();

        // �lk sald�r�ya haz�r ba�la (Beklemesiz)
        timeSinceLastAttack = attackCooldown;
    }

    void Update()
    {
        if (playerTransform == null) return;
        if (knockback != null && knockback.gettingKnockedBack) return;

        // K�L�T KONTROL� (Mantar sald�r�yorsa d���nmeyi durdur)
        if (isAttacking && lockStateOnAttack) return;

        // Durum Belirleme
        EnemyState previousState = currentState;
        bool isPlayerInAttackRange = Physics2D.OverlapCircle(transform.position, attackRange, playerLayer);
        bool isPlayerInDetectionRange = Physics2D.OverlapCircle(transform.position, detectionRange, playerLayer);

        if (isPlayerInAttackRange) currentState = EnemyState.Attack;
        else if (isPlayerInDetectionRange) currentState = EnemyState.Chase;
        else currentState = EnemyState.Patrol;

        // Sald�r�ya Giri� (Hareketi Durdur)
        if (currentState == EnemyState.Attack && previousState != EnemyState.Attack)
        {
            pathfinding.enabled = false;
            rb.linearVelocity = Vector2.zero;
        }
        // Sald�r�dan ��k�� (Hareketi Ba�lat)
        if (currentState != EnemyState.Attack && previousState == EnemyState.Attack)
        {
            pathfinding.enabled = true;
        }
    }

    void FixedUpdate()
    {
        if (playerTransform == null) return;

        // K�L�T KONTROL� (Mantar sald�r�yorsa hareket etme)
        if (isAttacking && lockStateOnAttack) return;

        switch (currentState)
        {
            case EnemyState.Patrol:
                HandlePatrol();
                break;

            case EnemyState.Chase:
                pathfinding.moveSpeed = chaseMoveSpeed;
                Vector2 directionToPlayer = (playerTransform.position - transform.position).normalized;

                // Duvar Kontrol� (Kovalarken)
                RaycastHit2D hit = Physics2D.Raycast(transform.position, directionToPlayer, wallCheckDistance, wallLayer);
                if (hit.collider != null) pathfinding.MoveTo(Vector2.zero);
                else pathfinding.MoveTo(directionToPlayer);
                break;

            case EnemyState.Attack:
                HandleAttack();
                break;
        }
    }

    // --- PATROL FONKS�YONLARI ---
    private void HandlePatrol()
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

    private void SetNewPatrolPoint()
    {
        currentPatrolTarget = startPosition + Random.insideUnitCircle * patrolRadius;
        timeSinceArrivedAtPatrolPoint = 0f;
        currentPatrolTimer = 0f;
    }

    // --- SALDIRI Y�NET�M� ---
    void HandleAttack()
    {
        timeSinceLastAttack += Time.fixedDeltaTime;

        // S�re dolduysa ve �u an zaten sald�rm�yorsak
        if (timeSinceLastAttack >= attackCooldown && !isAttacking)
        {
            timeSinceLastAttack = 0f;
            isAttacking = true;

            // Mantar i�in patlama kilidini a� (Slime'da yoksa hata vermez, sadece uyar� verir)
            myAnimator.SetBool("isExploding", true);

            // Her ikisi i�in de sald�r� animasyonunu ba�lat
            myAnimator.SetTrigger("Attack");

            // Hareketi durdur
            pathfinding.enabled = false;
            rb.linearVelocity = Vector2.zero;
        }
    }

    // SLIME ���N: Sald�r� bitince kilidi a� (Animation Event ile �a�r�l�r)
    public void FinishAttack()
    {
        isAttacking = false;
        pathfinding.enabled = true;
    }

    // ========================================================================
    // EVENT FONKS�YONLARI
    // ========================================================================

    // 1. SLIME ���N: At�lma (Lunge)
    public void ApplyAttackLunge()
    {
        if (playerTransform == null) return;
        Vector2 directionToPlayer = (playerTransform.position - transform.position).normalized;
        rb.AddForce(directionToPlayer * lungeForce, ForceMode2D.Impulse);
    }

    // 2. MANTAR ���N: Patlama (Explosion) - Coroutine Ba�lat�r
    public void TriggerExplosion()
    {
        StartCoroutine(ExplosionRoutine());
    }

    private IEnumerator ExplosionRoutine()
    {
        // 1. Hasar Kontrol�
        Collider2D player = Physics2D.OverlapCircle(transform.position, explosionRadius, playerLayer);
        if (player != null)
        {
            Debug.Log("<color=red>BOOM! Player hasar yedi!</color>");
            // player.GetComponent<PlayerHealth>().TakeDamage(1);
        }

        // 2. Sesi �al
        if (explosionSource != null)
        {
            explosionSource.Play();
        }

        // 3. Mantar� G�r�nmez ve Etkisiz Yap (Ses �alarken)
        GetComponent<SpriteRenderer>().enabled = false;
        GetComponent<Collider2D>().enabled = false;
        rb.simulated = false;
        // Varsa �zerindeki Canvas'� da kapat
        var canvas = GetComponentInChildren<Canvas>();
        if (canvas) canvas.enabled = false;

        // 4. Sesin Bitmesini Bekle
        float waitTime = 0f;
        if (explosionSource != null && explosionSource.clip != null)
        {
            waitTime = explosionSource.clip.length;
        }

        // Ses uzunlu�u kadar (veya en az 0.1 sn) bekle
        yield return new WaitForSeconds(Mathf.Max(waitTime, 0.1f));

        // 5. Objeyi Yok Et
        Destroy(gameObject);
    }

    // Gizmo'lar
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(startPosition, patrolRadius);

        if (drawExplosionGizmo)
        {
            Gizmos.color = new Color(1, 0.5f, 0, 0.5f);
            Gizmos.DrawWireSphere(transform.position, explosionRadius);
        }

        if (Application.isPlaying && (currentState == EnemyState.Patrol || currentState == EnemyState.Chase))
        {
            Vector2 direction = Vector2.zero;
            if (currentState == EnemyState.Patrol)
                direction = (currentPatrolTarget - (Vector2)transform.position).normalized;
            else if (playerTransform != null)
                direction = (playerTransform.position - transform.position).normalized;

            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.position, (Vector2)transform.position + (direction * wallCheckDistance));
        }
    }
}