using UnityEngine;

public class SlimeAI : EnemyBase
{
    [Header("Slime Özel Ayarlar")]
    [SerializeField] private float lungeForce = 12f;

    // Base scriptteki PerformAttack'i eziyoruz (Override)
    protected override void PerformAttack()
    {
        isAttacking = true;
        myAnimator.SetTrigger("Attack");

        // Slime saldýrý sýrasýnda hareket edemez, ama pathfinding'i durdurmak yeterli
        pathfinding.enabled = false;
        rb.linearVelocity = Vector2.zero;
    }

    // Animation Event tarafýndan çaðrýlacak
    public void ApplyAttackLunge()
    {
        if (playerTransform == null) return;
        Vector2 directionToPlayer = (playerTransform.position - transform.position).normalized;
        rb.AddForce(directionToPlayer * lungeForce, ForceMode2D.Impulse);
    }

    // Animation Event tarafýndan çaðrýlacak
    public void FinishAttack()
    {
        isAttacking = false;
        pathfinding.enabled = true;
    }

    // Slime saldýrýrken base hareket mantýðýný durdursun mu?
    protected override bool ShouldStopMoving()
    {
        // Slime saldýrý animasyonu sýrasýnda script kontrolünde hareket etmemeli
        // (Zaten Lunge fizik ile itiyor)
        return isAttacking;
    }
}