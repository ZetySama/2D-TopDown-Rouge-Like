using System.Collections;
using UnityEngine;

public class MushroomAI : EnemyBase
{
    [Header("Mantar Özel Ayarlar")]
    [SerializeField] private float explosionRadius = 3f;
    [SerializeField] private AudioSource explosionSource;
    [SerializeField] private bool drawExplosionGizmo = true;

    protected override void PerformAttack()
    {
        isAttacking = true;
        // Mantara özel bool parametresi
        myAnimator.SetBool("isExploding", true);
        myAnimator.SetTrigger("Attack");

        pathfinding.enabled = false;
        rb.linearVelocity = Vector2.zero;
    }

    // Animation Event tarafýndan çaðrýlacak
    public void TriggerExplosion()
    {
        StartCoroutine(ExplosionRoutine());
    }

    private IEnumerator ExplosionRoutine()
    {
        // 1. Hasar Verme
        Collider2D player = Physics2D.OverlapCircle(transform.position, explosionRadius, playerLayer);
        if (player != null)
        {
            Debug.Log("<color=red>BOOM! Player hasar yedi!</color>");
            // player.GetComponent<PlayerHealth>().TakeDamage(1);
        }

        // 2. Ses Çalma
        if (explosionSource != null) explosionSource.Play();

        // 3. Mantarý Görünmez Yap
        GetComponent<SpriteRenderer>().enabled = false;
        GetComponent<Collider2D>().enabled = false;
        rb.simulated = false;

        var canvas = GetComponentInChildren<Canvas>();
        if (canvas) canvas.enabled = false;

        // 4. Ses Bitene Kadar Bekle
        float waitTime = (explosionSource != null && explosionSource.clip != null) ? explosionSource.clip.length : 0.1f;
        yield return new WaitForSeconds(waitTime);

        // 5. Yok Et
        Destroy(gameObject);
    }

    // Mantar saldýrýrken tamamen kilitlenir
    protected override bool ShouldStopMoving()
    {
        return isAttacking;
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected(); // Base gizmo'larý çiz

        if (drawExplosionGizmo)
        {
            Gizmos.color = new Color(1, 0.5f, 0, 0.5f); // Turuncu
            Gizmos.DrawWireSphere(transform.position, explosionRadius);
        }
    }
}