using UnityEngine;
using System;
using System.Collections;

public abstract class Boss : MonoBehaviour, IDamageable, ITrackableEnemy
{
    [Header("Base Stats")]
    public int maxHP = 1000;
    public float moveSpeed = 2f;

    // ─── 이벤트 (RoomController가 구독) ───────────────────────
    public Action<int> OnPhaseChanged;
    public Action OnBossDeath;
    // ──────────────────────────────────────────────────────────

    [Header("보스 데이터 (BossRegistry에서 주입됨)")]
    public BossData bossData;

    // ITrackableEnemy
    public bool IsDead => isDead;

    // 프로퍼티 — BossHPBar 등 외부에서 읽기 전용 접근
    public int CurrentHP => currentHP;

    protected int currentHP;
    protected int currentPhase = 1;
    protected bool isDead = false;
    protected bool isExecutingPattern = false;
    protected Transform player;
    protected Rigidbody2D rb;
    protected SpriteRenderer spriteRenderer;

    protected virtual void Start()
    {
        currentHP = maxHP;
        rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        player = GameObject.FindGameObjectWithTag("Player")?.transform;
        spriteRenderer = GetComponent<SpriteRenderer>();

        // BossData에서 스프라이트 적용
        ApplyBossData();

        StartCoroutine(BossLoop());
    }

    protected virtual void Update()
    {
        if (isDead || player == null) return;
        HandleMovement();
    }

    // ─────────────────────────────────────────────
    //  BossData 적용
    //  RoomController가 bossData를 주입한 뒤 Start에서 호출
    // ─────────────────────────────────────────────
    protected virtual void ApplyBossData()
    {
        if (bossData == null) return;

        // 스프라이트 적용
        if (spriteRenderer != null && bossData.bossSprite != null)
            spriteRenderer.sprite = bossData.bossSprite;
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

        // ── 집계 호출 ──────────────────────────────
        int score = bossData != null ? bossData.scoreValue : 50;
        GameData.Instance?.AddEnemyKill(score);
        GameData.Instance?.AddBossDefeat();
        // ──────────────────────────────────────────

        OnBossDeath?.Invoke();
        Destroy(gameObject, 0.5f);
    }
}
