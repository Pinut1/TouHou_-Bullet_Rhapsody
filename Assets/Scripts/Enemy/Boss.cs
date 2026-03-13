using UnityEngine;
using System.Collections;

public abstract class Boss : MonoBehaviour, IDamageable, ITrackableEnemy
{
    public bool IsDead => isDead;
    [Header("Base Stats")]
    public int maxHP = 1000;
    public float moveSpeed = 2f;

    // ── 이벤트 ──────────────────────────
    public event System.Action<int> OnPhaseChanged;
    public event System.Action OnBossDeath;

    protected int currentHP;
    protected int currentPhase = 1;
    protected bool isDead = false;
    protected bool isExecutingPattern = false;
    protected Transform player;
    protected Rigidbody2D rb;

    protected virtual void Start()
    {
        InitBoss();
        StartCoroutine(BossLoop());
    }

    /// <summary>
    /// 공통 초기화만 수행 (BossLoop 시작 X).
    /// 서브클래스에서 BossLoop 핸들을 직접 저장하고 싶다면
    /// base.Start() 대신 InitBoss()를 호출한 뒤 직접 StartCoroutine(BossLoop())하세요.
    /// </summary>
    protected void InitBoss()
    {
        currentHP = maxHP;
        rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        player = GameObject.FindGameObjectWithTag("Player")?.transform;
    }

    protected virtual void Update()
    {
        if (isDead || player == null) return;
        HandleMovement();
    }

    protected virtual void HandleMovement() { }

    protected GameObject FireBullet(GameObject prefab, Vector2 pos, float angle, float speed)
    {
        if (prefab == null) return null;

        Quaternion rot = Quaternion.Euler(0, 0, angle);
        GameObject bullet = Instantiate(prefab, pos, rot);

        if (bullet.TryGetComponent<Rigidbody2D>(out var bulletRb))
        {
            bulletRb.gravityScale = 0f;
            bulletRb.linearVelocity = rot * Vector2.right * speed;
        }

        Destroy(bullet, 8f);
        return bullet;
    }

    public void TakeDamage(int damage)
    {
        if (isDead) return;
        currentHP -= damage;
        CheckPhase();
        if (currentHP <= 0) Die();
    }

    protected void ChangePhase(int newPhase)
    {
        currentPhase = newPhase;
        OnPhaseChanged?.Invoke(newPhase);
    }

    protected abstract IEnumerator BossLoop();
    protected abstract void CheckPhase();

    protected virtual void Die()
    {
        isDead = true;
        OnBossDeath?.Invoke();
        StopAllCoroutines();
        Destroy(gameObject, 0.5f);
    }
}
