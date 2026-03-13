using UnityEngine;
using System;
using System.Collections;

public abstract class Boss : MonoBehaviour, IDamageable, ITrackableEnemy
{
    [Header("Base Stats")]
    public int maxHP = 1000;
    public float moveSpeed = 2f;

    // ─── 이벤트 (RoomController가 구독) ───────────────────────
    /// <summary>페이즈가 바뀔 때 새 페이즈 번호를 전달.</summary>
    public Action<int> OnPhaseChanged;
    /// <summary>보스가 사망했을 때 발동.</summary>
    public Action OnBossDeath;
    // ──────────────────────────────────────────────────────────

    [Header("보스 데이터 (BGM / 스펠카드 등 연출 정보)")]
    public BossData bossData;

    // ITrackableEnemy
    public bool IsDead => isDead;

    protected int currentHP;
    protected int currentPhase = 1;
    protected bool isDead = false;
    protected bool isExecutingPattern = false;
    protected Transform player;
    protected Rigidbody2D rb;

    protected virtual void Start()
    {
        currentHP = maxHP;
        rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        player = GameObject.FindGameObjectWithTag("Player")?.transform;
        StartCoroutine(BossLoop());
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

    protected abstract IEnumerator BossLoop();
    protected abstract void CheckPhase();

    protected virtual void Die()
    {
        isDead = true;
        StopAllCoroutines();
        OnBossDeath?.Invoke();   // RoomController에 사망 알림
        Destroy(gameObject, 0.5f);
    }
}
