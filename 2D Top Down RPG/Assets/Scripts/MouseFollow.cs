using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem; // 1. BU KÜTÜPHANEYÝ EKLE

public class MouseFollow : MonoBehaviour
{
    private void Update()
    {
        FaceMouse();
    }

    private void FaceMouse()
    {
        // Eski kod: Vector3 mousePosition = Input.mousePosition;
        // YENÝ KOD:
        if (Mouse.current == null) return; // Fare baðlý deðilse hata vermesin
        Vector3 mousePosition = Mouse.current.position.ReadValue();

        mousePosition = Camera.main.ScreenToWorldPoint(mousePosition);

        Vector2 direction = transform.position - mousePosition;

        transform.right = -direction;
    }
}