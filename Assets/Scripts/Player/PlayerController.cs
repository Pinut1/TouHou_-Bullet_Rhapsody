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
    private PlayerInventory inventory;

    [Header("Bomb System")]
    public GameObject bombPrefab;
    public Transform bombSpawnPoint; // 캐릭터 손이나 몸통 위치

    // Animator Parameter Hashes
    private static readonly int InputX = Animator.StringToHash("InputX");
    private static readonly int InputY = Animator.StringToHash("InputY");
    private static readonly int IsMoving = Animator.StringToHash("IsMoving");

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        inventory = GetComponent<PlayerInventory>();
        animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        // 퍽(런 성장) — 프리팹을 건드리지 않고 런타임에 붙인다. 이전 면에서 고른 퍽은 Awake에서 복원
        if (GetComponent<PlayerPerks>() == null) gameObject.AddComponent<PlayerPerks>();
        // DontDestroyOnLoad 제거 — 런 상태는 GameData가 보관, 플레이어는 씬 로컬
    }

    void FixedUpdate()
    {
        if (isRolling)
        {
            rb.linearVelocity = rollDirection * rollSpeed;  // 구르기는 보정 없이 고정!
        }
        else
        {
            float speedMultiplier = 1f;
            if (Time.timeScale > 0f && Time.timeScale < 1f)
            {
                speedMultiplier = 1f / Time.timeScale;
            }
            else if (Time.timeScale == 0f)
            {
                speedMultiplier = 0f;
            }
            rb.linearVelocity = moveInput * PlayerPerks.Scale(moveSpeed, StatType.MoveSpeedPercent) * speedMultiplier;
        }
    }

    void Update()
    {
        // 사망 시 입력 차단
        PlayerStats ps = GetComponent<PlayerStats>();
        if (ps != null && ps.isDead)
        {
            moveInput = Vector2.zero;
            rb.linearVelocity = Vector2.zero;
            UpdateAnimation();
            return;
        }

        // 컷씬 연출 중에는 입력 무시
        if (GameDirector.Instance != null && GameDirector.Instance.IsCutscenePlaying)
        {
            moveInput = Vector2.zero;
            UpdateAnimation();
            return;
        }

        // Legacy Input
        float x = Input.GetAxisRaw("Horizontal");
        float y = Input.GetAxisRaw("Vertical");
        
        moveInput = new Vector2(x, y).normalized;
        Rolling();
        UpdateAnimation();
        HandleBombThrow();
    }

    void HandleBombThrow()
    {
        if (Input.GetKeyDown(KeyCode.Q) && inventory != null && inventory.bombs > 0 && bombPrefab != null)
        {
            inventory.UseBomb(1);

            // 마우스 위치로 목표 지점 잡기
            Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            mousePos.z = 0f;

            // 폭탄 생성 및 투척 시작
            Vector3 spawnPos = bombSpawnPoint != null ? bombSpawnPoint.position : transform.position;
            GameObject bomb = Instantiate(bombPrefab, spawnPos, Quaternion.identity);
            BombProjectile proj = bomb.GetComponent<BombProjectile>();
            
            if (proj != null)
            {
                proj.ThrowTo(mousePos);
            }
        }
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
            rollCoolTimer = Mathf.Max(0.2f, PlayerPerks.Scale(rollCooldown, StatType.RollCooldownPercent));
            RunEvents.RaiseRolled();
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
