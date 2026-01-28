using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem; // Unity'nin yeni Input System'i için GEREKLÝ

public class Sword : MonoBehaviour, IWeapon
{
    // --- DEÐÝÞKENLER ---

    [Header("Weapon Settings")]
    [SerializeField] private GameObject slashAnimPrefab;
    [SerializeField] private Transform slashAnimSpawnPoint;

    // Code A'dan gelen Saldýrý Hýzý deðiþkeni
    [SerializeField] private float swordAttackCD = .5f;

    [Header("Audio Settings")]
    [Tooltip("Kýlýç sallama ses klibi")]
    [SerializeField] private AudioClip swordSwingSound;
    private AudioSource myAudioSource;
    private Transform weaponCollider;

    // --- REFERANSLAR ---

    private Animator myAnimator;
    private GameObject slashAnim;

    // --- UNITY METOTLARI ---

    private void Awake()
    {
        myAnimator = GetComponent<Animator>();
        myAudioSource = GetComponentInParent<AudioSource>();
    }

    private void Start()
    {
        // PlayerController.Instance kullanýmý Singleton yapýna baðlýdýr, 
        // eðer hata alýrsan GetComponentInParent<PlayerController>() ile deðiþtir.
        weaponCollider = PlayerController.Instance.GetWeaponCollider();

        // SpawnPoint kontrolü
        if (slashAnimSpawnPoint == null)
        {
            GameObject point = GameObject.Find("SlashSpawnPoint");
            if (point != null) slashAnimSpawnPoint = point.transform;
        }
    }

    private void Update()
    {
        MouseFollowWithOffset();
    }

    // --- ÖZEL METOTLAR ---

    public void Attack()
    {
        myAnimator.SetTrigger("Attack");
        weaponCollider.gameObject.SetActive(true);

        // SpawnPoint null ise hata vermemesi için kontrol
        if (slashAnimSpawnPoint != null)
        {
            slashAnim = Instantiate(slashAnimPrefab, slashAnimSpawnPoint.position, Quaternion.identity);
            slashAnim.transform.parent = this.transform.parent;
        }

        // Ses Efekti
        if (swordSwingSound != null && myAudioSource != null)
        {
            myAudioSource.PlayOneShot(swordSwingSound);
        }

        // Cooldown sürecini baþlat
        StartCoroutine(AttackCDRoutine());
    }

    private IEnumerator AttackCDRoutine()
    {
        yield return new WaitForSeconds(swordAttackCD);
        ActiveWeapon.Instance.ToggleIsAttacking(false);
    }

    public void DoneAttackingAnimEvent()
    {
        weaponCollider.gameObject.SetActive(false);
    }

    public void SwingUpFlipAnimEvent()
    {
        slashAnim.gameObject.transform.rotation = Quaternion.Euler(-180, 0, 0);

        if (PlayerController.Instance.FacingLeft)
        {
            slashAnim.GetComponent<SpriteRenderer>().flipX = true;
        }
    }

    public void SwingDownFlipAnimEvent()
    {
        slashAnim.gameObject.transform.rotation = Quaternion.Euler(0, 0, 0);

        if (PlayerController.Instance.FacingLeft)
        {
            slashAnim.GetComponent<SpriteRenderer>().flipX = true;
        }
    }

    // --- HATAYI ÇÖZEN KISIM BURASI ---
    private void MouseFollowWithOffset()
    {
        // HATA ÇÖZÜMÜ: Input.mousePosition YERÝNE Mouse.current.position.ReadValue() KULLANIYORUZ

        if (Mouse.current == null) return; // Fare takýlý deðilse hata vermesin

        Vector3 mousePos = Mouse.current.position.ReadValue();
        Vector3 playerScreenPoint = Camera.main.WorldToScreenPoint(PlayerController.Instance.transform.position);

        float angle = Mathf.Atan2(mousePos.y, mousePos.x) * Mathf.Rad2Deg;

        if (mousePos.x < playerScreenPoint.x)
        {
            ActiveWeapon.Instance.transform.rotation = Quaternion.Euler(0, -180, angle);
            weaponCollider.transform.rotation = Quaternion.Euler(0, -180, 0);
        }
        else
        {
            ActiveWeapon.Instance.transform.rotation = Quaternion.Euler(0, 0, angle);
            weaponCollider.transform.rotation = Quaternion.Euler(0, 0, 0);
        }
    }
}