using UnityEngine;
using System.Collections;
using UnityEngine.Rendering.Universal; // Light2D

/// <summary>
/// 1면 보스 — 루미아 「어둠의 요괴」
///
/// 상속 구조: Boss_Rumia → Boss → MonoBehaviour, IDamageable
///
/// [시야 제한 기믹]
/// - 씬의 Global Light 2D를 어둡게 설정 (Intensity 0.15)
/// - 플레이어 오브젝트에 Point Light 2D를 붙여 주변만 밝음
/// - 루미아 처치 시 Global Light 복원
///
/// Phase 1 (HP 100%~50%): 다크 스프레드 / 쉐도우 볼트
/// Phase 2 (HP 50%~ 0%): 위 2개 + 나이트 레인 추가
/// </summary>
public class Boss_Rumia : Boss
{
    // ─────────────────────────────────────────────
    //  Inspector — 페이즈
    // ─────────────────────────────────────────────
    [Header("페이즈 설정")]
    [SerializeField] private float phase2HPRatio   = 0.5f;  // HP 50% 이하 → Phase 2
    [SerializeField] private float phase2MoveSpeed = 2.5f;

    // ─────────────────────────────────────────────
    //  Inspector — 이동 (Cirno와 동일한 구조)
    // ─────────────────────────────────────────────
    [Header("이동")]
    [SerializeField] private float preferredDist   = 4f;
    [SerializeField] private float distDeadzone    = 1.2f;
    [SerializeField] private float wallAvoidRadius = 1.5f;

    // ─────────────────────────────────────────────
    //  Inspector — 패턴 공통
    // ─────────────────────────────────────────────
    [Header("패턴 공통")]
    [SerializeField] private float patternCooldown = 1.8f;

    // ─────────────────────────────────────────────
    //  Inspector — 패턴 1: 다크 스프레드
    //  방사형 8발, 느리고 예측 가능 (튜토리얼용)
    // ─────────────────────────────────────────────
    [Header("패턴 1: 다크 스프레드")]
    [SerializeField] private int   spreadCount        = 8;
    [SerializeField] private float spreadBulletSpeed  = 3f;
    [SerializeField] private int   spreadWaveCount    = 2;     // 몇 번 발사할지
    [SerializeField] private float spreadWaveInterval = 0.8f;

    // ─────────────────────────────────────────────
    //  Inspector — 패턴 2: 다크 커튼
    //  플레이어 방향으로 5줄 평행 탄막
    // ─────────────────────────────────────────────
    [Header("패턴 2: 다크 커튼")]
    [SerializeField] private int   lineCount           = 5;
    [SerializeField] private float lineSpacing         = 0.6f;
    [SerializeField] private int   curtainWaveCount    = 5;
    [SerializeField] private float curtainWaveInterval = 0.25f;
    [SerializeField] private float curtainBulletSpeed  = 5f;

    // ─────────────────────────────────────────────
    //  Inspector — 패턴 3 (Phase 2): 나이트 레인
    //  어둠 속 낙하탄 — 플레이어 주변 무작위 위치
    // ─────────────────────────────────────────────
    [Header("패턴 3 (Phase 2): 나이트 레인")]
    [SerializeField] private int   rainCount        = 6;
    [SerializeField] private float rainRadius       = 2.5f;
    [SerializeField] private float rainInterval     = 0.5f;
    [SerializeField] private float rainWarningTime  = 0.6f;
    [SerializeField] private float rainBulletSpeed  = 5f;
    [SerializeField] private float rainFallHeight   = 4f;    // 낙하 시작 높이 추가
    [SerializeField] private float rainBulletScale; // 낙하탄 크기 배율 (1 = 기본)

    // ─────────────────────────────────────────────
    //  Inspector — 시야 제한 기믹
    // ─────────────────────────────────────────────
    [Header("시야 제한 기믹")]
    [Tooltip("씬의 Global Light 2D 오브젝트 연결")]
    [SerializeField] private Light2D globalLight;
    [SerializeField] private float   darkIntensity    = 0.15f;  // 전투 중 어두움
    [SerializeField] private float   normalIntensity  = 1.0f;   // 전투 후 밝음
    [SerializeField] private float   lightRestoreTime = 1.5f;   // 복원 시간

    // ─────────────────────────────────────────────
    //  Inspector — 레퍼런스
    // ─────────────────────────────────────────────
    [Header("레퍼런스")]
    [SerializeField] private GameObject darkBulletPrefab;
    [SerializeField] private GameObject warningCirclePrefab;

    // ─────────────────────────────────────────────
    //  Private State
    // ─────────────────────────────────────────────
    private bool phaseTransitioning  = false;
    private int  lastPatternIndex    = -1;
    private BossBGMController bgm;

    // ─────────────────────────────────────────────
    //  Start
    // ─────────────────────────────────────────────
// Boss_Rumia.cs의 Start() 부분만 교체하면 됩니다.
// 아래 코드로 기존 Start()를 통째로 교체하세요.

protected override void Start()
{
    currentHP = maxHP;
    rb        = GetComponent<Rigidbody2D>();
    rb.freezeRotation = true;
    player    = GameObject.FindWithTag("Player")?.transform;
    spriteRenderer = GetComponent<SpriteRenderer>();

    ApplyBossData();

    bgm = GetComponentInChildren<BossBGMController>();
    if (bgm == null) bgm = FindFirstObjectByType<BossBGMController>();
    if (bgm != null && bossData?.bossBGM != null)
        bgm.PlayBGM(bossData.bossBGM);

    // ── 수정: Inspector 연결 대신 런타임에 태그로 탐색 ──────
    // Instantiate 후 씬 오브젝트 참조가 끊기는 문제 해소
    // Unity 씬에서 Global Light 2D 오브젝트에 "GlobalLight" 태그를 달아두면 됩니다
    if (globalLight == null)
    {
        var lightObj = GameObject.FindWithTag("GlobalLight");
        if (lightObj != null)
            globalLight = lightObj.GetComponent<Light2D>();
        else
            Debug.LogWarning("[Boss_Rumia] 'GlobalLight' 태그 오브젝트를 찾을 수 없습니다. " +
                             "씬의 Global Light 2D 오브젝트에 태그를 추가해주세요.");
    }
    // ───────────────────────────────────────────────────────

    // 시야 제한 적용
    if (globalLight != null)
        globalLight.intensity = darkIntensity;
    else
        Debug.LogWarning("[Boss_Rumia] globalLight가 null입니다. 시야 제한 기믹이 동작하지 않습니다.");

    // 플레이어 주변 조명 켜기
    PlayerLightController.Instance?.Enable();

    StartCoroutine(BossLoop());

    RoomController room = FindFirstObjectByType<RoomController>();
    if (room != null) room.RegisterBoss(this);
}
    // ─────────────────────────────────────────────
    //  BossLoop
    // ─────────────────────────────────────────────
    protected override IEnumerator BossLoop()
{
    // ── 등장 연출 + 대화 ──────────────────────────────
    yield return StartCoroutine(EntranceAndDialogue());

    yield return new WaitForSeconds(1.5f);

    // ── 전투 패턴 ────────────────────────────────────
    while (!isDead)
    {
        isExecutingPattern = true;
        int patternCount = (currentPhase == 1) ? 2 : 3;
        int next = PickPattern(patternCount, lastPatternIndex);
        lastPatternIndex = next;

        switch (next)
        {
            case 0: yield return StartCoroutine(Pattern_DarkSpread());  break;
            case 1: yield return StartCoroutine(Pattern_DarkCurtain()); break;
            case 2: yield return StartCoroutine(Pattern_NightRain());   break;
        }

        isExecutingPattern = false;
        yield return new WaitForSeconds(patternCooldown);
    }
}

protected override IEnumerator EntranceSequence()
{
    // 루미아 등장 연출 자리 (나중에 효과 스프라이트 등 추가)
    yield return new WaitForSecondsRealtime(0.3f);
}

    // ─────────────────────────────────────────────
    //  CheckPhase
    // ─────────────────────────────────────────────
    protected override void CheckPhase()
    {
        if (currentPhase == 1 && currentHP <= maxHP * phase2HPRatio && !phaseTransitioning)
            StartCoroutine(EnterPhase2());
    }

    // ─────────────────────────────────────────────
    //  페이즈 전환
    // ─────────────────────────────────────────────
    private IEnumerator EnterPhase2()
    {
        phaseTransitioning = true;
        currentPhase       = 2;

        rb.linearVelocity  = Vector2.zero;
        isExecutingPattern = false;

        // 스펠카드 연출
        if (GameDirector.Instance != null && bossData != null)
        {
            yield return StartCoroutine(
                GameDirector.Instance.PlaySpellCardCutscene(
                    bossData.spellCardIllustration,
                    bossData.spellCardName,
                    bossData.spellCardDisplayTime
                )
            );
        }

        moveSpeed           = phase2MoveSpeed;
        phaseTransitioning  = false;

        if (currentHP <= 0) { Die(); yield break; }
    }

    // ─────────────────────────────────────────────
    //  Die — 시야 복원 후 base.Die()
    // ─────────────────────────────────────────────
    protected override void Die()
    {
        if (isDead) return;
        bgm?.FadeOut();
        StartCoroutine(RestoreLightThenDie());
    }

    private IEnumerator RestoreLightThenDie()
    {
        // 빛 서서히 복원
        if (globalLight != null)
        {
            float elapsed = 0f;
            float start   = globalLight.intensity;
            while (elapsed < lightRestoreTime)
            {
                elapsed += Time.deltaTime;
                globalLight.intensity = Mathf.Lerp(start, normalIntensity, elapsed / lightRestoreTime);
                yield return null;
            }
            globalLight.intensity = normalIntensity;
        }

        // 플레이어 주변 조명 끄기 (Global Light 복원 완료 후)
        PlayerLightController.Instance?.Disable();

        base.Die();
    }

    // ─────────────────────────────────────────────
    //  패턴 1: 다크 스프레드
    //  방사형 N발을 W회 발사
    // ─────────────────────────────────────────────
    private IEnumerator Pattern_DarkSpread()
    {
        for (int wave = 0; wave < spreadWaveCount; wave++)
        {
            if (isDead) yield break;

            float offset = wave % 2 == 0 ? 0f : 360f / spreadCount / 2f;
            for (int i = 0; i < spreadCount; i++)
            {
                float angle = i * (360f / spreadCount) + offset;
                base.FireBullet(darkBulletPrefab, transform.position, angle, spreadBulletSpeed);
            }

            yield return new WaitForSeconds(spreadWaveInterval);
        }
    }

    // ─────────────────────────────────────────────
    //  패턴 2: 다크 커튼
    //  플레이어 방향 기준 5줄 평행 탄막을 N웨이브 발사
    // ─────────────────────────────────────────────
    private IEnumerator Pattern_DarkCurtain()
    {
        if (player == null) yield break;

        // 발사 방향 & 수직축 (줄 간격용)
        Vector2 toPlayer = ((Vector2)player.position - (Vector2)transform.position).normalized;
        Vector2 perp     = new Vector2(-toPlayer.y, toPlayer.x); // 90도 수직
        float   angle    = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;

        for (int wave = 0; wave < curtainWaveCount; wave++)
        {
            if (isDead) yield break;

            // 5줄 동시 발사
            for (int i = 0; i < lineCount; i++)
            {
                float   offset   = (i - (lineCount - 1) / 2f) * lineSpacing;
                Vector2 spawnPos = (Vector2)transform.position + perp * offset;
                base.FireBullet(darkBulletPrefab, spawnPos, angle, curtainBulletSpeed);
            }

            yield return new WaitForSeconds(curtainWaveInterval);
        }
    }

    // ─────────────────────────────────────────────
    //  패턴 3 (Phase 2): 나이트 레인
    //  플레이어 주변 무작위 위치에 낙하탄
    //  (시야 제한으로 예고 서클 안 보이면 더 어려워짐)
    // ─────────────────────────────────────────────
    private IEnumerator Pattern_NightRain()
    {
        for (int i = 0; i < rainCount; i++)
        {
            if (player == null || isDead) yield break;

            Vector2 strikePos = (Vector2)player.position + Random.insideUnitCircle * rainRadius;

            // [TODO] 예고 서클 → 딜레이 → 낙하탄 발사 (Cirno IcicleStrike 참고)
            StartCoroutine(RainStrike(strikePos));

            yield return new WaitForSeconds(rainInterval);
        }
    }

    private IEnumerator RainStrike(Vector2 pos)
    {
        GameObject warning = null;
        if (warningCirclePrefab != null)
            warning = Instantiate(warningCirclePrefab, pos, Quaternion.identity);

        yield return new WaitForSeconds(rainWarningTime);

        if (warning != null) 
            Destroy(warning);

        if (isDead) yield break;

        if (darkBulletPrefab != null)
        {
            // 치르노의 낙하탄처럼 실제 높이에서 스폰시킵니다.
            Vector2 spawnPos = pos + Vector2.up * rainFallHeight;
            GameObject bullet = Instantiate(darkBulletPrefab, spawnPos, Quaternion.identity);

            // 낙하탄 크기 적용
            bullet.transform.localScale = Vector3.one * rainBulletScale;

            if (bullet.TryGetComponent<Rigidbody2D>(out var rbb))
            {
                // 낙하탄이므로 위에서 떨어지는 방향으로 발사
                rbb.linearVelocity = Vector2.down * rainBulletSpeed;
            }

            if (bullet.TryGetComponent<EnemyBullet>(out var eb))
            {
                // 공중에서 벽과 닿아 파괴되지 않도록 충돌 무시
                eb.ignoreWalls = true;
            }

            // 착지까지 대기 후 파괴 (웅덩이는 생략)
            float fallTime = rainFallHeight / rainBulletSpeed;
            yield return new WaitForSeconds(fallTime);

            if (bullet != null) Destroy(bullet);
        }
    }

    // ─────────────────────────────────────────────
    //  HandleMovement (Cirno와 동일한 구조)
    // ─────────────────────────────────────────────
    protected override void HandleMovement()
    {
        if (phaseTransitioning || isDead || player == null) return;

        float   dist     = Vector2.Distance(transform.position, player.position);
        Vector2 toPlayer = ((Vector2)player.position - (Vector2)transform.position).normalized;
        Vector2 desired  = Vector2.zero;

        if (isExecutingPattern)
            desired = toPlayer * moveSpeed * 0.15f;
        else if (dist < preferredDist - distDeadzone)
            desired = -toPlayer * moveSpeed;
        else if (dist > preferredDist + distDeadzone)
            desired = toPlayer * moveSpeed * 0.6f;

        rb.AddForce((desired - rb.linearVelocity) * 10f);
    }

    // ─────────────────────────────────────────────
    //  유틸
    // ─────────────────────────────────────────────
    private int PickPattern(int count, int exclude)
    {
        if (count <= 1) return 0;
        int next;
        do { next = Random.Range(0, count); }
        while (next == exclude);
        return next;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.3f, 0f, 0.3f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, preferredDist);
        Gizmos.DrawWireSphere(transform.position, wallAvoidRadius);
    }
}
