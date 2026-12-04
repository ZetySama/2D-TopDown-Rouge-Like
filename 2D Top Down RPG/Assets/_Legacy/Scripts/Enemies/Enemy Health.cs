using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI; // <-- UI (Slider) i�in gerekli

public class EnemyHealth : MonoBehaviour
{
    [SerializeField] private int startingHealth = 3;
    [SerializeField] private Slider healthSlider;


    [Tooltip("�l�m animasyonunun yakla��k ne kadar s�rd��� (saniye).")]
    [SerializeField] private float deathAnimationTime = 1f;
    private Animator myAnimator;
    private Collider2D myCollider;
    private EnemyPathfinding pathfinding;
    private Rigidbody2D rb;
    private bool isDead = false;

    // --- SES DE���KENLER� ---
    [SerializeField] private AudioSource deathsound;
    [SerializeField] private AudioSource takeDamageSound; // <-- YEN� (Hasar alma sesini buraya atay�n)
    // -------------------------

    private int currentHealth;
    private Knockback knockback;
    private Flash flash;

    private void Awake()
    {
        knockback = GetComponent<Knockback>();
        flash = GetComponent<Flash>();
        myAnimator = GetComponent<Animator>();
        myCollider = GetComponent<Collider2D>();
        pathfinding = GetComponent<EnemyPathfinding>();
        rb = GetComponent<Rigidbody2D>();
    }

    private void Start()
    {
        currentHealth = startingHealth;
        if (healthSlider != null)
        {
            healthSlider.maxValue = startingHealth;
            healthSlider.value = currentHealth;
        }
    }

    public void TakeDamage(int damage)
    {
        // E�er zaten �l�yorsa, tekrar hasar almas�n (ve ses �almas�n)
        if (isDead) return;

        // --- YEN� EKLENEN KISIM ---
        // Hasar ald���nda sesi �al
        if (takeDamageSound != null)
        {
            takeDamageSound.Play();
        }
        // -------------------------

        currentHealth -= damage;

        if (healthSlider != null)
        {
            healthSlider.value = currentHealth;
        }

        if (knockback != null)
        {
            knockback.GetKnockedBack(PlayerController.Instance.transform, 15f);
        }

        StartCoroutine(flash.FlashRoutine());
    }

    public void DetectDeath()
    {
        if (currentHealth <= 0 && !isDead) 
        {
            isDead = true;
            Debug.Log(gameObject.name + " öldü!");

            // 1. Animasyonu tetikle
            if (myAnimator) myAnimator.SetTrigger("Death");

            // 2. �l�m sesini �al
            if (deathsound) deathsound.Play();

            // 3. D��man� "pasif" hale getir
            if (pathfinding) pathfinding.enabled = false;
            if (myCollider) myCollider.enabled = false;
            if (rb) rb.linearVelocity = Vector2.zero;
            if (knockback) knockback.enabled = false;

            // 4. Can bar�n� gizle
            if (healthSlider != null)
            {
                healthSlider.gameObject.SetActive(false);
            }

            StartCoroutine(DestroyAfterAnimation(deathAnimationTime));
        }
    }

    private IEnumerator DestroyAfterAnimation(float animationDelay)
    {
        float soundDelay = 0f;

        // �l�m sesi klibinin uzunlu�unu al
        if (deathsound != null && deathsound.clip != null)
        {
            soundDelay = deathsound.clip.length;
        }

        // Animasyon ve ses s�resinden en uzun olan� bekle
        float timeToWait = Mathf.Max(animationDelay, soundDelay);

        yield return new WaitForSeconds(timeToWait);

        // Obje bittikten sonra yok et
        Destroy(gameObject);
    }
}