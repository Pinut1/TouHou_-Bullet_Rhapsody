using UnityEngine;
using System;
using System.Collections;
using System.Linq; // FirstOrDefault 사용
public abstract class Boss : MonoBehaviour, IDamageable, ITrackableEnemy
{
    [Header("Base Stats")]
    public int maxHP = 1000;
    public float moveSpeed = 2f;

    // ─── 이벤트 (RoomController가 구독) ───────────────────────
    public Action<int> OnPhaseChanged;
    public Action OnBossDeath;
    // ──────────────────────────────────────────────────────────

    // BossRegistry.BossEntry에서 주입받을 대화 라인
    private DialogueLine[] _entranceLines;
    private DialogueLine[] _defeatLines;   // 격파 후 대사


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
        if (isDead) return;
        isDead = true;
        StopAllCoroutines();

        // 집계 호출
        int score = bossData != null ? bossData.scoreValue : 50;
        GameData.Instance?.AddEnemyKill(score);
        GameData.Instance?.AddBossDefeat();

        // 격파 대사가 있으면 재생 후 OnBossDeath, 없으면 즉시 발동
        StartCoroutine(DieSequence());
    }

    private IEnumerator DieSequence()
    {
        // 격파 대사 재생 (있을 경우)
        if (_defeatLines != null && _defeatLines.Length > 0 && DialogueSystem.Instance != null)
            yield return StartCoroutine(DialogueSystem.Instance.PlayDialogue(_defeatLines));

        OnBossDeath?.Invoke();
        Destroy(gameObject, 0.5f);
    }

    
    // ── 주입 메서드 (RoomController에서 호출) ────────────
    public void SetDialogueLines(BossRegistry.CharacterDialogueSet[] byChar,
                                 DialogueLine[]                       defaultLines)
    {
        var set = byChar?.FirstOrDefault(
            d => d.character == GameData.Instance.selectedCharacter);
        _entranceLines = set?.lines ?? defaultLines;
    }

    /// <summary>격파 후 대사 주입 — RoomController에서 호출</summary>
    public void SetDefeatDialogueLines(BossRegistry.CharacterDialogueSet[] byChar,
                                       DialogueLine[]                       defaultLines)
    {
        var set = byChar?.FirstOrDefault(
            d => d.character == GameData.Instance.selectedCharacter);
        _defeatLines = set?.lines ?? defaultLines;
    }
    
// ── 등장 연출 + 대화 ────────────────────────────────
protected IEnumerator EntranceAndDialogue()
{
    // 1. 등장 연출 (자식 클래스 override)
    yield return StartCoroutine(EntranceSequence());

    // 2. 비주얼노벨 대화
    if (_entranceLines != null && _entranceLines.Length > 0)
    {
        if (DialogueSystem.Instance != null)
            yield return StartCoroutine(
                DialogueSystem.Instance.PlayDialogue(_entranceLines));
    }
}

// ── 기본 등장 연출 (override 가능) ──────────────────
protected virtual IEnumerator EntranceSequence()
{
    yield return new WaitForSecondsRealtime(0.5f);
}
}
