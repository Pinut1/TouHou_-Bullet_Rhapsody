using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 보스 추상 기반 클래스
///
/// ── 스펠카드 시스템 ───────────────────────────────────────
/// 원작 동방 방식 — 노멀 HP / 스펠카드 HP 분리 관리
///
/// [전투 흐름]
/// 노멀 HP 0 → 스펠카드 선언 → 스펠카드 HP 0 → 격파
/// → 노멀 HP 리셋 → 다음 노멀 구간 → 반복
/// → 마지막 스펠카드 격파 → 사망
///
/// ── 탄막 관리 ────────────────────────────────────────────
/// FireBullet()으로 발사한 모든 탄은 _activeBullets에 자동 추적됨
/// ClearAllBullets() — 스펠카드 진입 시 호출하면 전체 소거
///
/// ── 자식 클래스 구현 가이드 ──────────────────────────────
/// 1. Start() override 시 마지막에 base.Start() 호출
///    (BossLoop 시작 + _spellTriggered 초기화)
/// 2. BossLoop()        — 노멀 패턴 루프
/// 3. ExecuteSpellCard() — 스펠카드별 패턴 (while isSpellActive 루프)
/// 4. OnSpellCardEnd()   — 격파 후 콜백
/// 5. HandleMovement()   — 이동 로직
/// 6. Inspector의 spellCards 배열에 스펠카드 등록
///
/// ── 로그 예시 ────────────────────────────────────────────
/// [노멀] HP: 3500 / 4000
/// [스펠카드 1] 선언: 어둠의 부호 「다크 사이드 오브 더 문」 | HP: 1000
/// [스펠카드 1] HP: 750 / 1000
/// [스펠카드 1] 격파!
/// [노멀] HP 리셋: 4000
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

        [Tooltip("스펠카드 일러스트 (없으면 null)")]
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

    // BossRegistry.BossEntry에서 주입받을 JSON 파일명 (확장자 제외)
    private string _dialogueKey;
    private bool _skipValidationDialogue;

    public void SetValidationDialogueSkipped(bool skip)
    {
        _skipValidationDialogue = ValidationRuntimeContext.IsActive && skip;
    }

    // Workshop cancellation is not a kill: no score, reward, death event or presentation.
    public void CancelValidationEncounter()
    {
        if (!ValidationRuntimeContext.IsActive || gameObject.scene.name != ValidationRuntimeContext.CombatSceneName) return;
        StopAllCoroutines();
        isDead = true;
        isExecutingPattern = false;
        isSpellActive = false;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        ClearAllBullets();
        StopOwnedCombatOnDeath();
    }

    // ─────────────────────────────────────────────
    //  이벤트
    // ─────────────────────────────────────────────
    public Action<int> OnPhaseChanged;
    public Action      OnBossDeathStarted;
    public Action      OnBossDeath;

    // ─────────────────────────────────────────────
    //  프로퍼티 (외부 접근용)
    // ─────────────────────────────────────────────
    public bool IsDead          => isDead;
    public bool IsDeathCompleted => _deathCompleted;
    public bool DidDeathPresentationFail => _deathPresentationFailed;
    public bool IsEntranceComplete { get; private set; }
    public bool IsSpellActive   => isSpellActive;   // BossHPBar UI용
    public int  CurrentHP       => currentHP;
    public int  CurrentSpellHP  => currentSpellHP;  // BossHPBar 스펠카드 슬라이더용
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

    // ─────────────────────────────────────────────
    //  스펠카드 관리
    // ─────────────────────────────────────────────
    private bool[]    _spellTriggered;
    private Coroutine _spellCoroutine;
    private bool _deathCompleted;
    private bool _deathPresentationFailed;

    // ─────────────────────────────────────────────
    //  탄막 추적 리스트
    //  FireBullet()으로 발사한 모든 탄이 자동 등록됨
    //  ClearAllBullets()로 전체 소거 가능
    // ─────────────────────────────────────────────
    private readonly List<GameObject> _activeBullets = new List<GameObject>();
    private readonly Dictionary<GameObject, uint> _activeBulletActivations = new Dictionary<GameObject, uint>();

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
    //  자식 클래스에서 override 시 마지막에 base.Start() 호출
    //  → 자식 Start()에서 필요한 세팅 완료 후 BossLoop 시작 보장
    // ─────────────────────────────────────────────
    protected virtual void Start()
    {
        currentHP = maxHP;
        rb        = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        player    = GameObject.FindGameObjectWithTag("Player")?.transform;
        spriteRenderer = GetComponent<SpriteRenderer>();

        // 스펠카드 발동 여부 배열 초기화
        _spellTriggered = new bool[spellCards?.Length ?? 0];

        ApplyBossData();

        // BossLoop 시작 — 자식 Start()의 마지막에 base.Start()를 호출하므로
        // 이 시점엔 자식의 모든 초기화가 완료된 상태
        StartCoroutine(BossLoop());
    }

    protected virtual void FixedUpdate()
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
    //  탄막 발사 — 발사한 탄을 _activeBullets에 자동 추적
    // ─────────────────────────────────────────────
    /// <summary>
    /// 보스 탄막 발사 — 추적 리스트 자동 등록, 옵션으로 벽 관통/수명 오버라이드.
    /// lifetime은 EnemyBullet.lifetime에 주입되어 Start()에서 소멸 타이머가 걸림.
    /// 기본 8s는 일반 직사/부채꼴용 — 포메이션 압박형 패턴은 15s 내외로 올려 사용.
    /// </summary>
    protected GameObject FireBullet(GameObject prefab, Vector2 pos, float angle, float speed,
                                    bool pierceWalls = false, float lifetime = 8f)
    {
        if (isDead || prefab == null) return null;

        Quaternion rot    = Quaternion.Euler(0, 0, angle);
        GameObject bullet = BulletPool.Instance.Get(prefab, pos, rot);

        if (bullet.TryGetComponent<Rigidbody2D>(out var bulletRb))
        {
            bulletRb.gravityScale   = 0f;
            bulletRb.linearVelocity = rot * Vector2.right * speed;
        }

        if (bullet.TryGetComponent<EnemyBullet>(out var eb))
            eb.Init(pierceWalls, lifetime);
        else
            Destroy(bullet, lifetime); // EnemyBullet 없는 프리팹 대비 fallback

        _activeBullets.Add(bullet);
        if (bullet.TryGetComponent<EnemyBullet>(out var trackedBullet))
            _activeBulletActivations[bullet] = trackedBullet.ActivationId;
        return bullet;
    }

    // ─────────────────────────────────────────────
    //  탄막 전체 소거
    //  스펠카드 진입 시 호출 — 노멀 패턴 탄막을 모두 제거
    // ─────────────────────────────────────────────
    protected void ClearAllBullets()
    {
        foreach (var b in _activeBullets)
        {
            if (b == null) continue;
            if (b.TryGetComponent<EnemyBullet>(out var eb))
            {
                if (_activeBulletActivations.TryGetValue(b, out uint activation) && eb.ActivationId == activation)
                    eb.ReturnToPool();
            }
            else
                Destroy(b);
        }
        _activeBullets.Clear();
        _activeBulletActivations.Clear();

        // FireBullet()을 거치지 않고 발사된 탄 안전망 (활성 오브젝트만 검색됨)
        DevLog.Log("[Boss] 탄막 전체 소거 완료");
    }

    // ─────────────────────────────────────────────
    //  런타임 적 소환 (대요정, 레밀리아 등 소환 기믹용)
    //  자식 클래스에서 직접 호출
    // ─────────────────────────────────────────────
    protected GameObject SummonEnemy(GameObject prefab, Vector2 pos)
    {
        if (prefab == null)
        {
            Debug.LogWarning("[Boss] SummonEnemy: prefab이 null입니다.");
            return null;
        }

        GameObject enemy = Instantiate(prefab, pos, Quaternion.identity);
        Debug.Log($"[Boss] 적 소환: {prefab.name} at {pos}");
        return enemy;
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

            DevLog.Log($"[스펠카드 {currentSpellIndex + 1}] HP: " +
                       $"{currentSpellHP} / {spellCards[currentSpellIndex].spellCardHP}");

            if (currentSpellHP <= 0)
                BreakSpellCard(currentSpellIndex); // void — 즉시 실행, 이중 호출 방지

            return;
        }

        // 노멀 HP 깎기
        currentHP -= damage;
        currentHP  = Mathf.Max(0, currentHP);

        DevLog.Log($"[노멀] HP: {currentHP} / {maxHP}");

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
    //  컷씬 → 자식 클래스 패턴 위임
    // ─────────────────────────────────────────────
    private IEnumerator RunSpellCard(int index)
    {
        isSpellActive     = true;
        currentSpellIndex = index;
        currentSpellHP    = spellCards[index].spellCardHP;
        rb.linearVelocity = Vector2.zero;

        // 노멀 HP 풀 회복 (스펠카드는 별도 HP바)
        currentHP = maxHP;

        // 노멀 패턴 탄막 전체 소거
        ClearAllBullets();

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

        // 컷씬 중 timeScale=0이라 노멀 패턴이 멈춰 있지만, 컷씬이 끝나면
        // 진행 중이던 패턴 코루틴이 이어서 탄을 쏠 수 있음 (중첩 탄막 버그)
        // → 패턴이 끝날 때까지 대기 후 잔여 탄을 한 번 더 소거
        // ⚠️ 자식 보스의 패턴 코루틴은 종료 시 반드시 isExecutingPattern = false로
        //    되돌릴 것 — 안 하면 이 while이 영원히 빠져나오지 못함
        while (isExecutingPattern && !isDead)
            yield return null;
        ClearAllBullets();

        // 자식 클래스 패턴 실행
        // 자식의 ExecuteSpellCard()에서 while (isSpellActive && !isDead)로 반복 관리
        yield return StartCoroutine(ExecuteSpellCard(index));
    }

    // ─────────────────────────────────────────────
    //  스펠카드 격파 — void로 변경
    //  IEnumerator였을 때 이중 호출 문제 해결
    //  TakeDamage()에서 즉시 실행되어 isSpellActive가 바로 반영됨
    // ─────────────────────────────────────────────
    private void BreakSpellCard(int index)
    {
        // 이중 호출 방지 — 이미 처리됐으면 무시
        if (!isSpellActive) return;

        isSpellActive  = false;
        currentSpellHP = 0;

        Debug.Log($"[스펠카드 {index + 1}] 격파!");

        // 진행 중인 스펠카드 패턴 코루틴 중단
        if (_spellCoroutine != null)
        {
            StopCoroutine(_spellCoroutine);
            _spellCoroutine = null;
        }

        // 스펠카드 종료 시 탄막 소거
        ClearAllBullets();

        // 마지막 스펠카드 격파 → 사망
        if (index >= spellCards.Length - 1)
        {
            Debug.Log("[Boss] 마지막 스펠카드 격파 → 사망");
            Die();
            return;
        }

        // 노멀 HP 리셋 (다음 노멀 구간)
        currentHP = maxHP;
        Debug.Log($"[노멀] HP 리셋: {currentHP}");

        // 자식 클래스 종료 콜백
        OnSpellCardEnd(index);
    }

    // ─────────────────────────────────────────────
    //  자식 클래스 override 포인트
    // ─────────────────────────────────────────────

    /// <summary>
    /// 스펠카드별 패턴 코루틴.
    /// while (isSpellActive && !isDead) 로 반복 관리할 것.
    /// </summary>
    protected virtual IEnumerator ExecuteSpellCard(int index) { yield break; }

    /// <summary>스펠카드 격파 후 콜백 — 노멀 2구간 전환 등 보스별 처리</summary>
    protected virtual void OnSpellCardEnd(int index) { }

    /// <summary>노멀 패턴 루프</summary>
    protected abstract IEnumerator BossLoop();

    /// <summary>기존 호환성 유지용</summary>
    protected virtual void CheckPhase() { }

    // ─────────────────────────────────────────────
    //  Die
    // ─────────────────────────────────────────────
    protected void Die()
    {
        if (isDead) return;
        isDead = true;
        isExecutingPattern = false;
        isSpellActive = false;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        StopAllCoroutines();

        ClearAllBullets();
        OnBossDeathStarted?.Invoke();

        try
        {
            StopOwnedCombatOnDeath();
        }
        catch (Exception exception)
        {
            FailDeathPresentation(exception);
            return;
        }

        StartCoroutine(DieSequence());
    }

    private IEnumerator DieSequence()
    {
        bool completed = true;
        yield return RunPresentationSafely(OnDeathPresentation(), exception =>
        {
            completed = false;
            FailDeathPresentation(exception);
        });

        if (!completed || _deathPresentationFailed) yield break;

        int score = bossData != null ? bossData.scoreValue : 50;
        GameData.Instance?.AddEnemyKill(score);
        GameData.Instance?.AddBossDefeat();

        _deathCompleted = true;
        InvokeBossDeathSafely();
        Destroy(gameObject, 0.5f);
    }

    /// <summary>Derived bosses synchronously release owned hazards/summons here.</summary>
    protected virtual void StopOwnedCombatOnDeath() { }

    /// <summary>Derived bosses may prepend presentation, then yield base for defeat dialogue.</summary>
    protected virtual IEnumerator OnDeathPresentation()
    {
        if (_skipValidationDialogue && ValidationRuntimeContext.IsActive) yield break;
        if (_defeatLines != null && _defeatLines.Length > 0 && DialogueSystem.Instance != null)
            yield return DialogueSystem.Instance.PlayDialogue(_defeatLines);
    }

    private IEnumerator RunPresentationSafely(IEnumerator root, Action<Exception> onError)
    {
        if (root == null) yield break;
        var stack = new Stack<IEnumerator>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            IEnumerator current = stack.Peek();
            bool advanced;
            object yielded = null;
            try
            {
                advanced = current.MoveNext();
                if (advanced) yielded = current.Current;
            }
            catch (Exception exception)
            {
                onError?.Invoke(exception);
                yield break;
            }

            if (!advanced)
            {
                (current as IDisposable)?.Dispose();
                stack.Pop();
            }
            else if (yielded is IEnumerator nested)
            {
                stack.Push(nested);
            }
            else
            {
                yield return yielded;
            }
        }
    }

    private void FailDeathPresentation(Exception exception)
    {
        _deathPresentationFailed = true;
        DialogueSystem.Instance?.CancelCurrentConversation();
        GameDirector.Instance?.CancelCurrentCutscene();
        Debug.LogException(exception, this);
        Debug.LogError("[Boss] 사망 연출 실패 — 클리어 이벤트를 보내지 않았습니다.", this);
    }

    private void InvokeBossDeathSafely()
    {
        Delegate[] subscribers = OnBossDeath?.GetInvocationList();
        if (subscribers == null) return;
        foreach (Delegate subscriber in subscribers)
        {
            try { ((Action)subscriber).Invoke(); }
            catch (Exception exception) { Debug.LogException(exception, this); }
        }
    }

    protected virtual void OnDisable()
    {
        if (isDead && !_deathCompleted)
        {
            DialogueSystem.Instance?.CancelCurrentConversation();
            GameDirector.Instance?.CancelCurrentCutscene();
        }
    }

    // ─────────────────────────────────────────────
    //  대화 라인 주입
    // ─────────────────────────────────────────────
    public void SetDialogueLines(BossRegistry.CharacterDialogueSet[] byChar,
                                 DialogueLine[]                       defaultLines)
    {
        // GameData 없는 DebugScene에서도 동작하도록 null 가드
        var selected = GameData.Instance != null
            ? GameData.Instance.selectedCharacter
            : default;
        var set = byChar?.FirstOrDefault(d => d.character == selected);
        _entranceLines = set?.lines ?? defaultLines;
    }

    public void SetDefeatDialogueLines(BossRegistry.CharacterDialogueSet[] byChar,
                                       DialogueLine[]                       defaultLines)
    {
        var selected = GameData.Instance != null
            ? GameData.Instance.selectedCharacter
            : default;
        var set = byChar?.FirstOrDefault(d => d.character == selected);
        _defeatLines = set?.lines ?? defaultLines;
    }

    /// <summary>입장 대화 JSON 파일 키를 주입합니다 (파일명, 확장자 제외).</summary>
    public void SetDialogueKey(string key)
    {
        _dialogueKey = key;
    }

    // ─────────────────────────────────────────────
    //  등장 연출 + 대화
    // ─────────────────────────────────────────────
    protected IEnumerator EntranceAndDialogue()
    {
        yield return StartCoroutine(EntranceSequence());

        DialogueSystem dialogue = DialogueSystem.Instance;
        if (dialogue == null || (_skipValidationDialogue && ValidationRuntimeContext.IsActive))
        {
            IsEntranceComplete = true;
            yield break;
        }

        if (!string.IsNullOrEmpty(_dialogueKey))
        {
            string characterKey = GameData.Instance != null
                ? GameData.Instance.selectedCharacter.ToString().ToLowerInvariant()
                : "default";
            yield return dialogue.PlayDialogueFromJson(_dialogueKey, characterKey);
        }
        else if (_entranceLines != null && _entranceLines.Length > 0)
        {
            yield return dialogue.PlayDialogue(_entranceLines);
        }
        IsEntranceComplete = true;
    }

    protected virtual IEnumerator EntranceSequence()
    {
        yield return new WaitForSecondsRealtime(0.5f);
    }
}
