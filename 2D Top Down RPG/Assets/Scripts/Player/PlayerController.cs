using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.InputSystem;

// DEÐÝÞÝKLÝK 1: Singleton<PlayerController>'dan miras alýyor
public class PlayerController : Singleton<PlayerController> 
{
    public bool FacingLeft { get { return facingLeft; } set { facingLeft = value; } }

    // DEÐÝÞÝKLÝK 2: 'Instance' deðiþkenini sildik çünkü Singleton sýnýfýndan otomatik geliyor.

    [SerializeField] private float moveSpeed = 1f;
    [SerializeField] private float dashSpeed = 4f;
    [SerializeField] private TrailRenderer myTrailRenderer;
    [SerializeField] private Transform weaponCollider;

    [Tooltip("Dash AudioSource'u")]
    [SerializeField] private AudioSource dashSound;

    private PlayerControls playerControls;
    private Vector2 movement;
    private Rigidbody2D rb;
    private Animator myAanimator;
    private SpriteRenderer mySpriteRender;

    private bool facingLeft = false;
    private bool isDashing = false;

    // DEÐÝÞÝKLÝK 3: 'protected override void Awake()' yapýldý ve 'base.Awake()' eklendi.
    protected override void Awake()
    {
        base.Awake(); // Singleton kurulumunu yap (Kalýcý ol)

        playerControls = new PlayerControls();
        rb = GetComponent<Rigidbody2D>();
        myAanimator = GetComponent<Animator>();
        mySpriteRender = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        playerControls.Combat.Dash.performed += _ => Dash();
    }

    private void OnEnable()
    {
        playerControls.Enable();
    }

    private void OnDisable()
    {
        // Null kontrolü (Player yok edilirken hata vermemesi için)
        if (playerControls != null)
            playerControls.Disable();
    }

    public Transform GetWeaponCollider()
    {
        return weaponCollider;
    }


    private void PlayerInput()
    {
        movement = playerControls.Player.Move.ReadValue<Vector2>();
        myAanimator.SetFloat("moveX", movement.x);
        myAanimator.SetFloat("moveY", movement.y);
    }

    private void Move()
    {
        Vector2 newPosition = rb.position + movement * moveSpeed * Time.fixedDeltaTime;
        rb.MovePosition(newPosition);
    }

    private void Update()
    {
        PlayerInput();
    }
    private void FixedUpdate()
    {
        AdjustPlayerFacingDirection();
        Move();
    }

    private void AdjustPlayerFacingDirection()
    {
        // Kamera yoksa hata vermemesi için kontrol
        if (Camera.main == null) return;

        Vector2 mousePos = Mouse.current.position.ReadValue();
        Vector3 playerScreenPoint = Camera.main.WorldToScreenPoint(transform.position);

        if (mousePos.x < playerScreenPoint.x)
        {
            mySpriteRender.flipX = true;
            FacingLeft = true;
        }
        else
        {
            mySpriteRender.flipX = false;
            FacingLeft = false;
        }

    }
    private void Dash()
    {
        if (!isDashing)
        {
            isDashing = true;
            moveSpeed *= dashSpeed;
            myTrailRenderer.emitting = true;

            if (dashSound != null)
            {
                dashSound.Play();
            }

            StartCoroutine(EndDashRoutine());
        }
    }


    private IEnumerator EndDashRoutine()
    {
        float dashTime = .2f;
        float dashCD = .25f;
        yield return new WaitForSeconds(dashTime);
        moveSpeed /= dashSpeed;
        myTrailRenderer.emitting = false;
        yield return new WaitForSeconds(dashCD);
        isDashing = false;
    }
}