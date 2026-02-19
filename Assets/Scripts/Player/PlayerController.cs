using UnityEngine;

public class PlayerController : MonoBehaviour
{

    private static readonly int IsRolling_Anim = Animator.StringToHash("IsRolling");

    public float moveSpeed = 5f;
    
    [Header("Rolling")]
    public float rollSpeed = 4f;       // 구르기 속도
    public float rollDuration = 0.76f;   // (초) 구르는 시간
    public float rollCooldown = 1f;     // (초) 쿨타임
    private float rollTimer = 0f;       // 구르기 남은 시간
    private float rollCoolTimer = 0f;   // 쿨타임 남은 시간
    public bool isRolling = false;     // 구르는 중?
    public bool isInvincible = false;  // 무적 중?
    private Vector2 rollDirection;     // 구르기 방향 (고정)


    private Rigidbody2D rb;
    private Animator animator;
    private Vector2 moveInput;

    // Animator Parameter Hashes
    private static readonly int InputX = Animator.StringToHash("InputX");
    private static readonly int InputY = Animator.StringToHash("InputY");
    private static readonly int IsMoving = Animator.StringToHash("IsMoving");

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        animator.updateMode = AnimatorUpdateMode.UnscaledTime;
    }

    void FixedUpdate()
    {
        if (isRolling)
        {
            rb.linearVelocity = rollDirection * rollSpeed;  // 구르기는 보정 없이 고정!
        }
        else
        {
            // 불렛타임 속도 보정 (플레이어만 정상 속도로!)
            float speedMultiplier = (Time.timeScale < 1f) ? (1f / Time.timeScale) : 1f;
            rb.linearVelocity = moveInput * moveSpeed * speedMultiplier;
        }
    }

    void Update()
    {
        // Legacy Input
        float x = Input.GetAxisRaw("Horizontal");
        float y = Input.GetAxisRaw("Vertical");
        
        moveInput = new Vector2(x, y).normalized;
        Rolling();
        UpdateAnimation();
        
    }

    void Rolling()
    {
        if(Input.GetKeyDown(KeyCode.Space) && !isRolling && rollCoolTimer <= 0)
        {
            // 구르기 시작할 때
            isRolling = true;
            animator.SetBool(IsRolling_Anim, true);
            isInvincible = true;
            rollDirection = moveInput;  // 구르기 방향 고정!
            rollTimer = rollDuration;
            rollCoolTimer = rollCooldown;
        }

        
        if(rollCoolTimer > 0)
        {
            rollCoolTimer -= Time.deltaTime;
        }

        if(isRolling)
        {
            rollTimer -= Time.deltaTime;
            if(rollTimer <= 0)
            {
                isRolling = false;
                animator.SetBool(IsRolling_Anim, false); // ← 추가
                isInvincible = false;
            }
        }   
    }


    void UpdateAnimation()
    {

        bool isMoving = moveInput.sqrMagnitude > 0.01f;
        animator.SetBool(IsMoving, isMoving);

        if (isMoving)
        {
            animator.SetFloat(InputX, moveInput.x);
            animator.SetFloat(InputY, moveInput.y);
        }
    }
}
