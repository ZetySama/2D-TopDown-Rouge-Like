using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem; // 1. BU KÜTÜPHANEYÝ EKLE

public class Staff : MonoBehaviour, IWeapon
{
    // Input Sistemini dinlemek için gerekli deðiþken
    private PlayerControls playerControls;

    // --- UNITY METOTLARI (Setup) ---

    private void Awake()
    {
        playerControls = new PlayerControls();
    }

    private void OnEnable()
    {
        playerControls.Enable();
    }

    private void OnDisable()
    {
        playerControls.Disable();
    }

    private void Start()
    {
        // Fareye týklandýðýnda Attack fonksiyonunu çalýþtýr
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
        // Asa saldýrýsý anlýk olduðu için attacking durumunu hemen kapatýyoruz
        ActiveWeapon.Instance.ToggleIsAttacking(false);
    }

    private void MouseFollowWithOffset()
    {
        // Eski kod: Vector3 mousePos = Input.mousePosition;
        // YENÝ KOD:
        if (Mouse.current == null) return;
        Vector3 mousePos = Mouse.current.position.ReadValue();

        Vector3 playerScreenPoint = Camera.main.WorldToScreenPoint(PlayerController.Instance.transform.position);

        // Açýyý hesapla
        float angle = Mathf.Atan2(mousePos.y, mousePos.x) * Mathf.Rad2Deg;

        // Fare oyuncunun solunda mý saðýnda mý kontrolü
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