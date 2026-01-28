using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem; // 1. BU KÜTÜPHANEYÝ MUTLAKA EKLE

public class Staff : MonoBehaviour, IWeapon
{
    // Input sistemini tanýmlýyoruz
    private PlayerControls playerControls;

    // --- UNITY METOTLARI ---

    private void Awake()
    {
        // Kontrolleri oluþtur
        playerControls = new PlayerControls();
    }

    private void OnEnable()
    {
        // Script açýlýnca dinlemeyi baþlat
        playerControls.Enable();
    }

    private void OnDisable()
    {
        // Script kapanýnca dinlemeyi durdur
        playerControls.Disable();
    }

    private void Start()
    {
        // Týklama olduðunda Attack fonksiyonunu çalýþtýr
        playerControls.Combat.Attack.started += _ => Attack();
    }

    private void Update()
    {
        MouseFollowWithOffset();
    }

    // --- ÖZEL METOTLAR ---

    public void Attack()
    {
        Debug.Log("Staff Attack");

        // Asalar genelde animasyon bitiþini beklemez, büyüyü hemen atar.
        // Ama þimdilik Sword mantýðýyla ayný býrakýyorum.
        ActiveWeapon.Instance.ToggleIsAttacking(false);
    }

    private void MouseFollowWithOffset()
    {
        // HATA ÇÖZÜMÜ: Input.mousePosition yerine bunu kullanýyoruz
        if (Mouse.current == null) return;
        Vector3 mousePos = Mouse.current.position.ReadValue();

        // PlayerController.Instance.transform.position kullanarak oyuncu konumunu alýyoruz
        Vector3 playerScreenPoint = Camera.main.WorldToScreenPoint(PlayerController.Instance.transform.position);

        float angle = Mathf.Atan2(mousePos.y, mousePos.x) * Mathf.Rad2Deg;

        if (mousePos.x < playerScreenPoint.x)
        {
            ActiveWeapon.Instance.transform.rotation = Quaternion.Euler(0, -180, angle);
        }
        else
        {
            ActiveWeapon.Instance.transform.rotation = Quaternion.Euler(0, 0, angle);
        }
    }
}