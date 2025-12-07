using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Cinemachine; // <-- 1. Cinemachine kütüphanesini ekleyin

public class DamageSource : MonoBehaviour
{
    [SerializeField] private int damageAmount = 1;

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Düþmana (EnemyHealth) vurduk mu?
        if (other.gameObject.GetComponent<EnemyHealth>())
        {
            EnemyHealth enemyHealth = other.gameObject.GetComponent<EnemyHealth>();
            enemyHealth.TakeDamage(damageAmount);

            // --- 2. YENÝ EKLENEN KISIM: KAMERA SARSINTISI ---
            // Bu objenin (Kýlýcýn) üzerindeki 'Impulse Source' bileþenini bul
            CinemachineImpulseSource impulseSource = GetComponent<CinemachineImpulseSource>();

            // Eðer bileþen varsa, sarsýntýyý tetikle
            if (impulseSource != null)
            {
                impulseSource.GenerateImpulse();
            }
            // -------------------------------------------------
        }
    }
}