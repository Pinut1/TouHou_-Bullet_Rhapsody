using UnityEngine;
using System;
using System.Collections;
using System.Linq;

/// <summary>
/// 보스 추상 기반 클래스
///
/// ── 스펠카드 시스템 ───────────────────────────────────────
/// 원작 동방 방식으로 노멀 HP / 스펠카드 HP를 분리 관리합니다.
///
/// [HP 구조]
/// 노멀 HP (maxHP)
///   └─ 0 도달 시 → 다음 SpellCardEntry 스펠카드 선언
///
/// 스펠카드 HP (SpellCardEntry.spellCardHP)
///   └─ 0 도달 시 → 스펠카드 격파 → 노멀 HP 리셋 → 다음 노멀 구간
///   └─ 마지막 스펠카드 격파 → 사망
///
/// [로그 예시]
/// [노멀] HP: 3500 / 4000
/// [스펠카드 1] 선언: 어둠의 부호 「다크 사이드 오브 더 문」 | HP: 1000
/// [스펠카드 1] HP: 750 / 1000
/// [스펠카드 1] 격파!
/// [노멀] HP 리셋: 4000
///
/// ── 자식 클래스 구현 가이드 ──────────────────────────────
/// 1. ExecuteSpellCard(int index) — 스펠카드별 패턴 코루틴 구현
/// 2. OnSpellCardEnd(int index)   — 격파 후 처리 (노멀 구간 전환 등)
/// 3. BossLoop()                  — 노멀 패턴 루프 구현
/// 4. HandleMovement()            — 이동 로직 구현
/// 5. Inspector에서 spellCards 배열에 스펠카드 등록
/// </summary>
public abstract class Boss : MonoBehaviour, IDamageable, ITrackableEnemy
{
    // ─────────────────────────────────────────────
    //  스펠카드 엔트리
    // ─────────────────────────────────────────────
    [System.Serializable]
    public class SpellCardEntry
    {
        [Tooltip("스펠카드 이름 (컷씬 및 로그에 표시)")]
        public string spellCardName         = "스펠카드";

        [Tooltip("스펠카드 일러스트 (없으면 BossData 기본값 사용)")]
        public Sprite spellCardIllustration;

        [Tooltip("컷씬 표시 시간 (초)")]
        public float  displayTime           = 2f;

        [Tooltip("스펠카드 전용 HP — 격파하려면 이 HP를 0으로 만들어야 함")]
        public int    spellCardHP           = 1000;
    }

    // ─────────────────────────────────────────────
    //  Inspector — 기본 스탯
    // ─────────────────────────────────────────────
    [Header("Base Stats")]
    public int   maxHP     = 1000;
    public float moveSpeed = 2f;

    // ─────────────────────────────────────────────
    //  Inspector — 스펠카드 목록
    // ─────────────────────────────────────────────
    [Header("스펠카드 목록 (발동 순서대로 등록)")]
    public SpellCardEntry[] spellCards;

    // ─────────────────────────────────────────────
    //  Inspector — 보스 데이터
    // ─────────────────────────────────────────────
    [Header("보스 데이터 (BossRegistry에서 주입됨)")]
    public BossData bossData;

    // ─────────────────────────────────────────────
    //  이벤트
    // ─────────────────────────────────────────────
    public Action<int> OnPhaseChanged;
    public Action      OnBossDeath;

    // ─────────────────────────────────────────────
    //  ITrackableEnemy / 프로퍼티
    // ─────────────────────────────────────────────
    public bool IsDead        => isDead;
    public int  CurrentHP     => currentHP;
    public int  CurrentSpellHP    => currentSpellHP;
    public bool IsSpellActive  => isSpellActive;   // BossHPBar UI용
    public int  CurrentSpellMaxHP =>
        (spellCards != null && currentSpellIndex >= 0 && currentSpellIndex < spellCards.Length)
            ? spellCards[currentSpellIndex].spellCardHP
            : 0;

    // ─────────────────────────────────────────────
    //  HP 상태
    // ─────────────────────────────────────────────
    protected int currentHP        = 0;
    protected int currentSpellHP   = 0;
    protected int currentSpellIndex = -1;

    // ─────────────────────────────────────────────
    //  상태 플래그
    // ─────────────────────────────────────────────
    protected bool isDead             = false;
    protected bool isExecutingPattern = false;
    protected bool isSpellActive      = false;

    private bool[]    _spellTriggered;
    private Coroutine _spellCoroutine;

    // ─────────────────────────────────────────────
    //  컴포넌트 참조
    // ─────────────────────────────────────────────
    protected Transform      player;
    protected Rigidbody2D    rb;
    protected SpriteRenderer spriteRenderer;

    // ─────────────────────────────────────────────
    //  대화 라인
    // ─────────────────────────────────────────────
    private DialogueLine[] _entranceLines;
    private DialogueLine[] _defeatLines;

    // ─────────────────────────────────────────────
    //  Start
    // ─────────────────────────────────────────────
    protected virtual void Start()
    {
        currentHP       = maxHP;
        rb              = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        player          = GameObject.FindGameObjectWithTag("Player")?.transform;
        spriteRenderer  = GetComponent<SpriteRenderer>();

        _spellTriggered = new bool[spellCards?.Length ?? 0];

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
    // ─────────────────────────────────────────────
    protected virtual void ApplyBossData()
    {
        if (bossData == null) return;
        if (spriteRenderer != null && bossData.bossSprite != null)
            spriteRenderer.sprite = bossData.bossSprite;
    }

    protected virtual void HandleMovement() { }

    // ─────────────────────────────────────────────
    //  탄막 발사
    // ─────────────────────────────────────────────
    protected GameObject FireBullet(GameObject prefab, Vector2 pos, float angle, float speed)
    {
        if (prefab == null) return null;

        Quaternion rot    = Quaternion.Euler(0, 0, angle);
        GameObject bullet = Instantiate(prefab, pos, rot);

        if (bullet.TryGetComponent<Rigidbody2D>(out var bulletRb))
        {
            bulletRb.gravityScale   = 0f;
            bulletRb.linearVelocity = rot * Vector2.right * speed;
        }

        Destroy(bullet, 8f);
        return bullet;
    }

    // ─────────────────────────────────────────────
    //  TakeDamage — 노멀/스펠카드 HP 분기
    // ─────────────────────────────────────────────
    public void TakeDamage(int damage)
    {
        if (isDead) return;

        if (isSpellActive)
        {
            // 스펠카드 HP 깎기
            currentSpellHP -= damage;
            currentSpellHP  = Mathf.Max(0, currentSpellHP);

            Debug.Log($"[스펠카드 {currentSpellIndex + 1}] HP: " +
                      $"{currentSpellHP} / {spellCards[currentSpellIndex].spellCardHP}");

            if (currentSpellHP <= 0)
                StartCoroutine(BreakSpellCard(currentSpellIndex));

            return;
        }

        // 노멀 HP 깎기
        currentHP -= damage;
        currentHP  = Mathf.Max(0, currentHP);

        Debug.Log($"[노멀] HP: {currentHP} / {maxHP}");

        if (currentHP <= 0)
            TryTriggerNextSpellCard();
    }

    // ─────────────────────────────────────────────
    //  다음 스펠카드 발동 시도
    // ─────────────────────────────────────────────
    private void TryTriggerNextSpellCard()
    {
        if (isSpellActive || spellCards == null || spellCards.Length == 0)
        {
            Die();
            return;
        }

        int nextIndex = -1;
        for (int i = 0; i < _spellTriggered.Length; i++)
        {
            if (!_spellTriggered[i]) { nextIndex = i; break; }
        }

        if (nextIndex == -1)
        {
            Debug.Log("[Boss] 모든 스펠카드 소진 → 사망");
            Die();
            return;
        }

        _spellTriggered[nextIndex] = true;
        _spellCoroutine = StartCoroutine(RunSpellCard(nextIndex));
    }

    // ─────────────────────────────────────────────
    //  스펠카드 실행 (공통)
    // ─────────────────────────────────────────────
    private IEnumerator RunSpellCard(int index)
    {
        isSpellActive     = true;
        currentSpellIndex = index;
        currentSpellHP    = spellCards[index].spellCardHP;
        rb.linearVelocity = Vector2.zero;

        // 스펠카드 진입 시 노멀 HP 풀 회복
        // (스펠카드는 별도 HP바이므로 노멀 HP가 0인 채로 남아있으면 안 됨)
        currentHP = maxHP;

        Debug.Log($"[스펠카드 {index + 1}] 선언: {spellCards[index].spellCardName}" +
                  $" | HP: {currentSpellHP}");

        // 컷씬
        if (GameDirector.Instance != null)
        {
            yield return StartCoroutine(
                GameDirector.Instance.PlaySpellCardCutscene(
                    spellCards[index].spellCardIllustration,
                    spellCards[index].spellCardName,
                    spellCards[index].displayTime
                )
            );
        }

        // 자식 클래스 패턴 실행
        yield return StartCoroutine(ExecuteSpellCard(index));

        // 패턴 웨이브가 먼저 끝난 경우 → HP가 0 될 때까지 대기
        // (BossLoop은 isSpellActive == true인 동안 멈춰있으므로 여기서 대기해야 함)
        while (isSpellActive && !isDead)
            yield return null;
    }

    // ─────────────────────────────────────────────
    //  스펠카드 격파
    // ─────────────────────────────────────────────
    private IEnumerator BreakSpellCard(int index)
    {
        if (!isSpellActive) yield break;

        isSpellActive  = false;
        currentSpellHP = 0;

        Debug.Log($"[스펠카드 {index + 1}] 격파!");

        // 마지막 스펠카드 격파 → 사망
        if (index >= spellCards.Length - 1)
        {
            Debug.Log("[Boss] 마지막 스펠카드 격파 → 사망");
            Die();
            yield break;
        }

        // 노멀 HP 리셋
        currentHP = maxHP;
        Debug.Log($"[노멀] HP 리셋: {currentHP}");

        // 자식 클래스 종료 콜백
        OnSpellCardEnd(index);
    }

    // ─────────────────────────────────────────────
    //  자식 클래스 override 포인트
    // ─────────────────────────────────────────────

    /// <summary>스펠카드별 패턴 코루틴 — index 기반으로 구현</summary>
    protected virtual IEnumerator ExecuteSpellCard(int index) { yield break; }

    /// <summary>스펠카드 격파 후 콜백 — 노멀 구간 전환 등 보스별 처리</summary>
    protected virtual void OnSpellCardEnd(int index) { }

    /// <summary>노멀 패턴 루프</summary>
    protected abstract IEnumerator BossLoop();

    /// <summary>기존 호환성 유지용 — 스펠카드 시스템 사용 시 비워도 됨</summary>
    protected virtual void CheckPhase() { }

    // ─────────────────────────────────────────────
    //  Die
    // ─────────────────────────────────────────────
    protected virtual void Die()
    {
        if (isDead) return;
        isDead = true;
        StopAllCoroutines();

        int score = bossData != null ? bossData.scoreValue : 50;
        GameData.Instance?.AddEnemyKill(score);
        GameData.Instance?.AddBossDefeat();

        StartCoroutine(DieSequence());
    }

    private IEnumerator DieSequence()
    {
        if (_defeatLines != null && _defeatLines.Length > 0 && DialogueSystem.Instance != null)
            yield return StartCoroutine(DialogueSystem.Instance.PlayDialogue(_defeatLines));

        OnBossDeath?.Invoke();
        Destroy(gameObject, 0.5f);
    }

    // ─────────────────────────────────────────────
    //  대화 라인 주입
    // ─────────────────────────────────────────────
    public void SetDialogueLines(BossRegistry.CharacterDialogueSet[] byChar,
                                 DialogueLine[]                       defaultLines)
    {
        var set = byChar?.FirstOrDefault(
            d => d.character == GameData.Instance.selectedCharacter);
        _entranceLines = set?.lines ?? defaultLines;
    }

    public void SetDefeatDialogueLines(BossRegistry.CharacterDialogueSet[] byChar,
                                       DialogueLine[]                       defaultLines)
    {
        var set = byChar?.FirstOrDefault(
            d => d.character == GameData.Instance.selectedCharacter);
        _defeatLines = set?.lines ?? defaultLines;
    }

    // ─────────────────────────────────────────────
    //  등장 연출 + 대화
    // ─────────────────────────────────────────────
    protected IEnumerator EntranceAndDialogue()
    {
        yield return StartCoroutine(EntranceSequence());

        if (_entranceLines != null && _entranceLines.Length > 0 && DialogueSystem.Instance != null)
            yield return StartCoroutine(DialogueSystem.Instance.PlayDialogue(_entranceLines));
    }

    protected virtual IEnumerator EntranceSequence()
    {
        yield return new WaitForSecondsRealtime(0.5f);
    }
}