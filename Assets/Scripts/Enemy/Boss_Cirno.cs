using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 1면 보스 — 치르노 (⑨)
///
/// 상속 구조: Boss_Cirno → Boss → MonoBehaviour, IDamageable
///   Boss에서 제공: maxHP, moveSpeed, currentHP, currentPhase, isDead,
///                  isExecutingPattern, player, rb, TakeDamage, FireBullet, Die(base)
///
/// Phase 1 (HP 100%~40%): 아이시클 폴 / 프리즈 볼트 / 아이스 서클
/// Phase 2 (HP 40%~0%) : 스펠카드 「퍼펙트 프리즈」(프리즈 노바 + 아이시클 레인)
/// </summary>
public class Boss_Cirno : Boss
{
    // ─────────────────────────────────────────────
    //  Inspector — 페이즈
    //  (maxHP / moveSpeed 는 Boss 기반 클래스에 이미 있음 — Inspector 상단에 노출)
    // ─────────────────────────────────────────────
    [Header("페이즈 설정")]
    [SerializeField] private float phase2HPRatio   = 0.4f;  // 이 비율 이하 → 2페이즈 전환
    [SerializeField] private float phase2MoveSpeed = 3.5f;

    // ─────────────────────────────────────────────
    //  Inspector — 이동
    // ─────────────────────────────────────────────
    [Header("이동")]
    [SerializeField] private float preferredDist   = 5f;   // 플레이어와 유지 거리
    [SerializeField] private float distDeadzone    = 1.5f; // ±이 범위 내면 측면 이동
    [SerializeField] private float wallAvoidRadius = 1.5f; // 벽 감지 Raycast 반경

    // ─────────────────────────────────────────────
    //  Inspector — 패턴 공통
    // ─────────────────────────────────────────────
    [Header("패턴 공통")]
    [SerializeField] private float patternCooldown = 1.5f;

    // ─────────────────────────────────────────────
    //  Inspector — 패턴 1-1: 아이시클 폴
    // ─────────────────────────────────────────────
    [Header("패턴 1-1: 아이시클 폴")]
    [SerializeField] private int   icicleFallCount      = 8;
    [SerializeField] private float icicleFallInterval   = 0.4f;
    [SerializeField] private float icicleFallRadius     = 1.5f; // 플레이어 주변 좁은 범위로 제한
    [SerializeField] private float icicleWarningTime    = 0.8f;
    [SerializeField] private float iciklePillarDuration = 0.5f;
    [SerializeField] private float puddleDuration       = 2f;
    [SerializeField] private float icicleFallScale      = 3f;

    // ─────────────────────────────────────────────
    //  Inspector — 패턴 1-2: 프리즈 볼트
    // ─────────────────────────────────────────────
    [Header("패턴 1-2: 프리즈 볼트")]
    [SerializeField] private int   freezeBoltCount     = 3;
    [SerializeField] private float freezeBoltInterval  = 0.3f;
    [SerializeField] private float freezeBoltSpeed     = 8f;
    [SerializeField] private float lastBoltHomingRange = 20f; // 마지막 탄 유도 각도 범위

    // ─────────────────────────────────────────────
    //  Inspector — 패턴 1-3: 프리즈 버스트
    //  플레이어 방향으로 부채꼴 탄막을 N회 발사
    // ─────────────────────────────────────────────
    [Header("패턴 1-3: 프리즈 버스트")]
    [SerializeField] private int   burstShotCount      = 3;    // 버스트 횟수
    [SerializeField] private int   burstBulletsPerShot = 5;    // 한 버스트당 발수
    [SerializeField] private float burstSpread         = 60f;  // 부채꼴 각도 범위 (°)
    [SerializeField] private float burstBulletSpeed    = 6f;   // 탄속
    [SerializeField] private float burstInterval       = 0.55f;// 버스트 간 딜레이

    // ─────────────────────────────────────────────
    //  Inspector — 페이즈 2: 프리즈 노바
    // ─────────────────────────────────────────────
    [Header("페이즈 2: 프리즈 노바")]
    [SerializeField] private int   novaLayers          = 3;
    [SerializeField] private int   novaBulletsPerLayer  = 16;
    [SerializeField] private float novaBaseSpeed        = 5f;
    [SerializeField] private float novaSpeedPerLayer    = 1f;
    [SerializeField] private float novaLayerDelay       = 0.2f;
    [SerializeField] private float novaLayerAngleOffset = 5f;
    [SerializeField] private float novaFreezeDelay      = 1.5f;
    [SerializeField] private float novaFrozenDuration   = 1.5f;
    [SerializeField] private float novaCooldown         = 2f;
    [Tooltip("탄막 재가동 직후 플레이어를 향해 일제 발사하는 추격탄")]
    [SerializeField] private int   novaHomingBurstCount = 3;    // 버스트 횟수
    [SerializeField] private int   novaHomingCount      = 5;    // 버스트 1회당 발수
    [SerializeField] private float novaHomingSpread     = 25f;  // 부채꼴 각도 (°)
    [SerializeField] private float novaHomingSpeed      = 7f;   // 탄속
    [SerializeField] private float novaHomingInterval   = 0.45f;// 버스트 간 딜레이
    [SerializeField] private float novaHomingDelay      = 0.3f; // 재가동 후 첫 버스트 딜레이
    [SerializeField] private float novaHomingActivateDelay = 0.5f; // 직진 후 꺾이기까지 대기 시간

    // ─────────────────────────────────────────────
    //  Inspector — 페이즈 2: 바운스 레이저
    // ─────────────────────────────────────────────
    [Header("페이즈 2: 바운스 레이저 (신규)")]
    [SerializeField] private int   bounceLaserCount = 8;
    [SerializeField] private float bounceLaserSpeed = 12f;
    [SerializeField] private int   bounceLaserMaxBounces = 2;
    [SerializeField] private float bounceLaserCooldown = 3f;

    // ─────────────────────────────────────────────
    //  Inspector — 페이즈 2: 아이시클 레인 (백그라운드)
    // ─────────────────────────────────────────────
    [Header("페이즈 2: 아이시클 레인 (백그라운드)")]
    [SerializeField] private float icicleRainInterval = 0.9f;  // 간격 줄여서 더 촘촘하게
    [SerializeField] private float icicleRainRadius   = 3f;    // 반경 키워서 방 전체 커버
    [SerializeField] private float icicleRainScale    = 1.5f;    // 크기 키워서 방 전체 커버
    [SerializeField] private float icicleRainDuration = 5f;    // 지속 시간
    [SerializeField] private float slowPuddleDuration = 2f;    // 감속 장판 지속 시간
    // ─────────────────────────────────────────────
    //  Inspector — 스펠카드 연출
    // ─────────────────────────────────────────────
    [Header("스펠카드 연출")]
    [SerializeField] private Sprite            spellCardIllustration;
    [SerializeField] private string            spellCardName = "동부호 「퍼펙트 프리즈」";
    [SerializeField] private float             spellCardDisplayTime = 2.5f;

    [Header("BGM")]
    [SerializeField] private BossBGMController bgm;

    // ─────────────────────────────────────────────
    //  Inspector — 레퍼런스
    // ─────────────────────────────────────────────
    [Header("레퍼런스")]
    [SerializeField] private GameObject iceBulletPrefab;
    [SerializeField] private GameObject bounceLaserPrefab; // 2페이즈 레이저 전용 프리팹
    [SerializeField] private GameObject warningCirclePrefab;
    [SerializeField] private GameObject slowPuddlePrefab;

    // ─────────────────────────────────────────────
    //  Private State (Boss에 없는 것만 선언)
    // ─────────────────────────────────────────────
    private bool phaseTransitioning = false;
    private int  lastPatternIndex   = -1;
    private Animator anim;

    // 이동 — 측면 드리프트
    private Vector2 lateralDrift          = Vector2.zero;
    private float   lateralTimer          = 0f;
    private float   lateralChangeInterval = 1.5f;

    // 코루틴 핸들
    private Coroutine bossLoopCoroutine;
    private Coroutine backgroundCoroutine;
    private Coroutine phase2PatternCoroutine;

    // 생성된 오브젝트 추적 (예고 원·얼음 기둥 등 — 페이즈 전환 시 정리)
    private readonly List<GameObject> spawnedObjects = new List<GameObject>();

    // ─────────────────────────────────────────────
    //  Start (Boss.Start() 대신 직접 초기화 → BossLoop 핸들 확보)
    // ─────────────────────────────────────────────
    protected override void Start()
    {
        // base.Start()와 동일 초기화 (핸들을 직접 저장하기 위해 base 호출 대신 수동 설정)
        currentHP = maxHP;
        rb        = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        player    = GameObject.FindWithTag("Player")?.transform;
        anim      = GetComponent<Animator>();

        bossLoopCoroutine = StartCoroutine(BossLoop());

        // BGM — Inspector 미연결 시 자신 또는 자식에서 탐색
        if (bgm == null)
            bgm = GetComponentInChildren<BossBGMController>();

        bgm?.Play();

        // RoomController에 보스 등록 → 방 클리어 조건에 포함
        RoomController room = FindObjectOfType<RoomController>();
        if (room != null) room.RegisterBoss(this);
        else Debug.LogWarning("[Boss_Cirno] RoomController를 찾지 못했습니다. 방 클리어가 작동하지 않을 수 있습니다.");
    }

    // ─────────────────────────────────────────────
    //  HandleMovement — Boss.Update()에서 매 프레임 호출
    // ─────────────────────────────────────────────
    protected override void HandleMovement()
    {
        if (phaseTransitioning) return;
        UpdateMovement();
        UpdateAnimator();
    }

    // ─────────────────────────────────────────────
    //  이동 시스템
    //  ▸ 거리 기반 접근 / 후퇴 / 측면 드리프트
    //  ▸ Raycast 4방향 벽 감지 → 밀어내기
    // ─────────────────────────────────────────────
    private void UpdateMovement()
    {
        float   dist     = Vector2.Distance(transform.position, player.position);
        Vector2 toPlayer = ((Vector2)player.position - (Vector2)transform.position).normalized;
        float   speed    = (currentPhase == 2) ? phase2MoveSpeed : moveSpeed;
        Vector2 desired  = Vector2.zero;

        if (isExecutingPattern)
        {
            // 패턴 중: 완전 정지 대신 아주 느리게 선회 (자연스러운 느낌)
            desired = toPlayer * speed * 0.15f;
        }
        else if (dist < preferredDist - distDeadzone)
        {
            // 너무 가깝다 → 후퇴
            desired = -toPlayer * speed;
        }
        else if (dist > preferredDist + distDeadzone)
        {
            // 너무 멀다 → 천천히 접근
            desired = toPlayer * speed * 0.6f;
        }
        else
        {
            // 적정 거리 → 측면 드리프트 (가만히 서있지 않도록)
            UpdateLateralDrift(toPlayer);
            desired = lateralDrift * speed;
        }

        desired += ComputeWallAvoidance();
        rb.AddForce((desired - rb.linearVelocity) * 10f);
    }

    private void UpdateLateralDrift(Vector2 toPlayer)
    {
        lateralTimer += Time.deltaTime;
        if (lateralTimer >= lateralChangeInterval)
        {
            lateralTimer = 0f;
            Vector2 perp = new Vector2(-toPlayer.y, toPlayer.x);
            lateralDrift          = perp * (Random.value > 0.5f ? 1f : -1f);
            lateralChangeInterval = Random.Range(1f, 2.5f);
        }
    }

    private Vector2 ComputeWallAvoidance()
    {
        Vector2 avoidance = Vector2.zero;
        int     wallMask  = LayerMask.GetMask("Wall");

        Vector2[] dirs = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
        foreach (Vector2 dir in dirs)
        {
            RaycastHit2D hit = Physics2D.Raycast(transform.position, dir, wallAvoidRadius, wallMask);
            if (hit.collider != null)
            {
                float strength = 1f - (hit.distance / wallAvoidRadius);
                avoidance -= dir * strength * moveSpeed;
            }
        }
        return avoidance;
    }

    private void UpdateAnimator()
    {
        if (anim == null) return;
        Vector2 vel = rb.linearVelocity;
        if (vel.sqrMagnitude > 0.01f)
        {
            anim.SetFloat("MoveX", vel.x);
            anim.SetFloat("MoveY", vel.y);
        }
    }

    // ─────────────────────────────────────────────
    //  BossLoop (abstract 구현) — Phase 1 메인 루프
    // ─────────────────────────────────────────────
    protected override IEnumerator BossLoop()
    {
        yield return new WaitForSeconds(2f); // 등장 연출 대기

        while (!isDead && currentPhase == 1)
        {
            isExecutingPattern = true;

            int next         = PickPattern(3, lastPatternIndex);
            lastPatternIndex = next;

            switch (next)
            {
                case 0: yield return StartCoroutine(Pattern1_IcicleFall());   break;
                case 1: yield return StartCoroutine(Pattern1_FreezeBolt());   break;
                case 2: yield return StartCoroutine(Pattern1_FreezeBurst());  break;
            }

            isExecutingPattern = false;
            yield return new WaitForSeconds(patternCooldown);
        }
        // currentPhase == 2가 되면 자연스럽게 루프 종료
        // Phase 2는 CheckPhase → EnterPhase2 코루틴에서 처리
    }

    // ─────────────────────────────────────────────
    //  CheckPhase (abstract 구현) — TakeDamage 시 호출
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

        // Phase1 루프 강제 종료 + 생성 오브젝트 정리
        if (bossLoopCoroutine   != null) StopCoroutine(bossLoopCoroutine);
        if (backgroundCoroutine != null) StopCoroutine(backgroundCoroutine);
        CleanupSpawnedObjects();

        rb.linearVelocity  = Vector2.zero;
        isExecutingPattern = false;

        Debug.Log("스펠카드 선언! 💠 " + spellCardName);

        // ── 스펠카드 연출: GameDirector에 위임 ────────
        if (GameDirector.Instance != null)
        {
            yield return StartCoroutine(GameDirector.Instance.PlaySpellCardCutscene(spellCardIllustration, spellCardName, spellCardDisplayTime));
        }
    
        // ─────────────────────────────────────────────────────────────

        phaseTransitioning = false;

        // 전환 중 HP 0이 된 경우 대비
        if (currentHP <= 0) { Die(); yield break; }

        backgroundCoroutine = StartCoroutine(Phase2_IcicleRain_Background());

        // Phase 2 메인 패턴 루프 (Nova 발사 -> 쿨타임 -> Bounds Laser -> 쿨타임 반복)
        phase2PatternCoroutine = StartCoroutine(Phase2PatternLoop());
    }

    private IEnumerator Phase2PatternLoop()
    {
        while (!isDead && currentPhase == 2)
        {
            // 1. 프리즈 노바 패턴
            isExecutingPattern = true;
            yield return StartCoroutine(Phase2_FreezeNova());
            isExecutingPattern = false;
            yield return new WaitForSeconds(novaCooldown);

            if (isDead) yield break;

            // 2. 바운스 레이저 패턴
            isExecutingPattern = true;
            yield return StartCoroutine(Phase2_BounceLaser());
            isExecutingPattern = false;
            yield return new WaitForSeconds(bounceLaserCooldown);
        }
    }

    // ─────────────────────────────────────────────
    //  Die (override) — 정리 후 base.Die() 호출
    // ─────────────────────────────────────────────
    protected override void Die()
    {
        if (isDead) return;

        if (bossLoopCoroutine   != null) StopCoroutine(bossLoopCoroutine);
        if (backgroundCoroutine != null) StopCoroutine(backgroundCoroutine);
        if (phase2PatternCoroutine != null) StopCoroutine(phase2PatternCoroutine);
        StopAllCoroutines(); // IcicleStrike 등 서브루틴 모두 정리

        CleanupSpawnedObjects();
        rb.linearVelocity = Vector2.zero;

        bgm?.FadeOut();
        Debug.Log("치르노 격파!");
        base.Die(); // isDead = true, Destroy(gameObject, 0.5f)
    }

    private void CleanupSpawnedObjects()
    {
        foreach (GameObject obj in spawnedObjects)
        {
            if (obj != null) Destroy(obj);
        }
        spawnedObjects.Clear();
    }

    // ─────────────────────────────────────────────
    //  패턴 1-1: 아이시클 폴
    // ─────────────────────────────────────────────
    private IEnumerator Pattern1_IcicleFall()
    {
        Debug.Log("아이스 폴");
        for (int i = 0; i < icicleFallCount; i++)
        {
            if (player == null || isDead) yield break;
            Vector2 strikePos = (Vector2)player.position + Random.insideUnitCircle * icicleFallRadius;
            StartCoroutine(IcicleStrike(strikePos));
            yield return new WaitForSeconds(icicleFallInterval);
        }
        yield return new WaitForSeconds(icicleWarningTime); // 마지막 기둥 착지까지 대기
    }

    private IEnumerator IcicleStrike(Vector2 pos)
    {
        // 1. 예고 원
        GameObject warning = null;
        if (warningCirclePrefab != null)
        {
            warning = Instantiate(warningCirclePrefab, pos, Quaternion.identity);
            Track(warning);
        }

        yield return new WaitForSeconds(icicleWarningTime);

        Untrack(warning);
        if (warning != null) Destroy(warning);
        if (isDead) yield break;

        // 2. 얼음 기둥 (속도 0으로 꽂힘)
        if (iceBulletPrefab != null)
        {
            GameObject pillar = Instantiate(iceBulletPrefab, pos, Quaternion.identity);
            Track(pillar);
            if (pillar.TryGetComponent<Rigidbody2D>(out var prb)) prb.linearVelocity = Vector2.zero;

            yield return new WaitForSeconds(iciklePillarDuration);

            Untrack(pillar);
            if (pillar != null) Destroy(pillar);
        }

        // 3. 얼음 장판
        if (slowPuddlePrefab != null)
        {
            GameObject puddle = Instantiate(slowPuddlePrefab, pos, Quaternion.identity);
            Track(puddle);
            Destroy(puddle, puddleDuration);
        }
    }

    // ─────────────────────────────────────────────
    //  패턴 1-2: 프리즈 볼트
    // ─────────────────────────────────────────────
    private IEnumerator Pattern1_FreezeBolt()
    {
        Debug.Log("프리즈 볼트");
        for (int i = 0; i < freezeBoltCount; i++)
        {
            if (player == null || isDead) yield break;

            Vector2 toPlayer = ((Vector2)player.position - (Vector2)transform.position).normalized;
            float   angle    = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;

            // 마지막 탄: 조준 각도를 약간 틀어 유도 효과
            if (i == freezeBoltCount - 1)
                angle += Random.Range(-lastBoltHomingRange * 0.5f, lastBoltHomingRange * 0.5f);

            FireBullet(angle, freezeBoltSpeed);
            yield return new WaitForSeconds(freezeBoltInterval);
        }
    }

    // ─────────────────────────────────────────────
    //  패턴 1-3: 프리즈 버스트
    //  플레이어 방향으로 부채꼴 탄막을 N회 연속 발사.
    //  각 버스트는 발사 시점의 플레이어 위치를 향해 재조준되므로
    //  이동 중인 플레이어를 압박하는 패턴.
    // ─────────────────────────────────────────────
    private IEnumerator Pattern1_FreezeBurst()
    {
        Debug.Log("프리즈 버스트");

        for (int b = 0; b < burstShotCount; b++)
        {
            if (player == null || isDead) yield break;

            // 발사 시점의 플레이어 방향으로 재조준
            Vector2 toPlayer  = ((Vector2)player.position - (Vector2)transform.position).normalized;
            float   baseAngle = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;

            for (int i = 0; i < burstBulletsPerShot; i++)
            {
                // 부채꼴: 균등 분배 (-spread/2 ~ +spread/2)
                float t           = (burstBulletsPerShot == 1) ? 0.5f : (float)i / (burstBulletsPerShot - 1);
                float spreadAngle = Mathf.Lerp(-burstSpread * 0.5f, burstSpread * 0.5f, t);
                FireBullet(baseAngle + spreadAngle, burstBulletSpeed);
            }

            yield return new WaitForSeconds(burstInterval);
        }
    }

    // ─────────────────────────────────────────────
    //  페이즈 2: 프리즈 노바
    // ─────────────────────────────────────────────
    private IEnumerator Phase2_FreezeNova()
    {
        Debug.Log("프리즈 노바");
        var novaBullets = new List<(Rigidbody2D rb, Vector2 vel)>();
        // 정지 + 재가동 + 유도탄까지 버텨야 하는 최소 수명
        float novaBulletLifetime = novaFreezeDelay + novaFrozenDuration + novaHomingDelay
                                   + (novaHomingBurstCount * novaHomingInterval) + 2f;

        for (int layer = 0; layer < novaLayers; layer++)
        {
            for (int i = 0; i < novaBulletsPerLayer; i++)
            {
                float angle  = (i * (360f / novaBulletsPerLayer)) + (layer * novaLayerAngleOffset);
                float speed  = novaBaseSpeed + (layer * novaSpeedPerLayer);
                GameObject b = FireBullet(angle, speed);

                if (b != null && b.TryGetComponent<Rigidbody2D>(out var brb))
                {
                    // Start() 호출 전에 lifetime 설정 → Destroy 타이머가 이 값으로 세팅됨
                    if (b.TryGetComponent<EnemyBullet>(out var eb))
                        eb.lifetime = novaBulletLifetime;

                    novaBullets.Add((brb, brb.linearVelocity));
                }
            }
            yield return new WaitForSeconds(novaLayerDelay);
        }

        yield return new WaitForSeconds(novaFreezeDelay);
        Debug.Log("[치르노] 탄막 정지!");
        foreach (var (brb, _) in novaBullets)
        {
            if (brb != null) brb.linearVelocity = Vector2.zero;
        }

        yield return new WaitForSeconds(novaFrozenDuration);
        Debug.Log("[치르노] 탄막 재가동!");
        foreach (var (brb, vel) in novaBullets)
        {
            if (brb != null) brb.linearVelocity = vel;
        }

        // ── 유도탄 버스트: 탄막 재가동 직후 플레이어를 향해 순차 발사 ──
        yield return new WaitForSeconds(novaHomingDelay);
        yield return StartCoroutine(FireHomingBurst());
    }

    // ─────────────────────────────────────────────
    //  페이즈 2: 추격탄 버스트
    //  산탄처럼 퍼지며 발사 → 각 탄이 플레이어를 향해 선회 추적
    // ─────────────────────────────────────────────
    private IEnumerator FireHomingBurst()
    {
        Debug.Log("[치르노] 추격탄 발사!");
        for (int burst = 0; burst < novaHomingBurstCount; burst++)
        {
            if (player == null || isDead) yield break;

            Vector2 toPlayer  = ((Vector2)player.position - (Vector2)transform.position).normalized;
            float   baseAngle = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;

            for (int i = 0; i < novaHomingCount; i++)
            {
                float t     = (novaHomingCount == 1) ? 0.5f : (float)i / (novaHomingCount - 1);
                float angle = baseAngle + Mathf.Lerp(-novaHomingSpread * 0.5f, novaHomingSpread * 0.5f, t);

                GameObject b = FireBullet(angle, novaHomingSpeed);

                // 직진 후 1회 꺾임 호밍 활성화
                if (b != null && b.TryGetComponent<EnemyBullet>(out var eb))
                {
                    eb.homingTarget        = player;
                    eb.homingSpeed         = novaHomingSpeed;
                    eb.homingActivateDelay = novaHomingActivateDelay;
                    eb.ActivateHoming();
                }
            }

            yield return new WaitForSeconds(novaHomingInterval);
        }
    }

    // ─────────────────────────────────────────────
    //  페이즈 2: 아이시클 레인 (백그라운드)
    // ─────────────────────────────────────────────
    private IEnumerator Phase2_IcicleRain_Background()
    {
        while (!isDead && currentPhase == 2)
        {
            if (player != null)
            {
                Vector2 strikePos = (Vector2)player.position + Random.insideUnitCircle * icicleRainRadius;
                StartCoroutine(IcicleStrike(strikePos));
            }
            yield return new WaitForSeconds(icicleRainInterval);
        }
    }

    // ─────────────────────────────────────────────
    //  페이즈 2: 다방향 바운스 레이저 (신규)
    // ─────────────────────────────────────────────
    private IEnumerator Phase2_BounceLaser()
    {
        Debug.Log("[치르노] 바운스 레이저 발사! " + bounceLaserCount);
        float angleStep = 360f / bounceLaserCount;
        
        // 발사 기준 각도 (약간 회전 줘서 매번 패턴이 다르게)
        float baseAngle = Random.Range(0f, 360f);

        for (int i = 0; i < bounceLaserCount; i++)
        {
            Debug.Log("[치르노] 바운스 레이저 발사! " + bounceLaserCount);
            float angle = baseAngle + (i * angleStep);
            
            // 기존 얼음탄 대신, 레이저 전용 프리팹 사용
            GameObject b = base.FireBullet(bounceLaserPrefab, transform.position, angle, bounceLaserSpeed);

            if (b != null && b.TryGetComponent<EnemyBullet>(out var eb))
            {
                // 벽에 특정 횟수만큼 튕김
                eb.maxBounces = bounceLaserMaxBounces;
                // 레이저 형식이므로 속도가 빠르고 멀리 가도록 lifetime 증가
                eb.lifetime = 10f; 
                
                Debug.Log("[치르노] 바운스 레이저 튕김");
            }
        }

        // 레이저 발사 직후 잠시 대기 (패턴의 여운)
        yield return new WaitForSeconds(0.5f);
    }

    // ─────────────────────────────────────────────
    //  유틸 — FireBullet (Boss.FireBullet 래핑)
    //  보스 위치에서 iceBulletPrefab을 발사
    // ─────────────────────────────────────────────
    private GameObject FireBullet(float angle, float speed)
    {
        return base.FireBullet(iceBulletPrefab, transform.position, angle, speed);
    }

    // ─────────────────────────────────────────────
    //  유틸 — 패턴 선택 (연속 동일 패턴 방지)
    // ─────────────────────────────────────────────
    private int PickPattern(int count, int exclude)
    {
        if (count <= 1) return 0;
        int next;
        do { next = Random.Range(0, count); }
        while (next == exclude);
        return next;
    }

    // ─────────────────────────────────────────────
    //  유틸 — 오브젝트 추적
    // ─────────────────────────────────────────────
    private void Track(GameObject obj)   { if (obj != null) spawnedObjects.Add(obj); }
    private void Untrack(GameObject obj) { if (obj != null) spawnedObjects.Remove(obj); }

    // ─────────────────────────────────────────────
    //  Gizmos
    // ─────────────────────────────────────────────
    void OnDrawGizmosSelected()
    {
        Vector3 pos = transform.position;

        // ── 이동 거리 범위 ──────────────────────────
        // 선호 거리 (진한 파란 원)
        Gizmos.color = new Color(0f, 0.5f, 1f, 0.6f);
        Gizmos.DrawWireSphere(pos, preferredDist);

        // 데드존 안쪽 경계 (밝은 청록 원) — 이 안으로 들어오면 후퇴 시작
        Gizmos.color = new Color(0.3f, 0.9f, 1f, 0.35f);
        Gizmos.DrawWireSphere(pos, Mathf.Max(0f, preferredDist - distDeadzone));

        // 데드존 바깥 경계 (연한 파란 원) — 이 밖으로 나가면 접근 시작
        Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.25f);
        Gizmos.DrawWireSphere(pos, preferredDist + distDeadzone);

        // ── 벽 감지 (Raycast) ──────────────────────
        // wallAvoidRadius 원 (주황 테두리)
        Gizmos.color = new Color(1f, 0.4f, 0f, 0.7f);
        Gizmos.DrawWireSphere(pos, wallAvoidRadius);

        // 4방향 Ray 선
        Vector2[] rayDirs  = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
        string[]  rayLabels = { "U", "D", "L", "R" };

        for (int i = 0; i < rayDirs.Length; i++)
        {
            Vector2 dir = rayDirs[i];
            Vector3 end = pos + (Vector3)(dir * wallAvoidRadius);

            if (Application.isPlaying)
            {
                // 플레이 중: 실제 Raycast 결과 반영
                int wallMask = LayerMask.GetMask("Wall");
                RaycastHit2D hit = Physics2D.Raycast(pos, dir, wallAvoidRadius, wallMask);
                if (hit.collider != null)
                {
                    // 벽 감지됨 → 노란색 선 + 히트 포인트 표시
                    Gizmos.color = Color.yellow;
                    Gizmos.DrawLine(pos, (Vector3)hit.point);
                    Gizmos.DrawWireSphere((Vector3)hit.point, 0.12f);
                    // 감지 강도 (빨간 나머지 구간)
                    Gizmos.color = new Color(1f, 0.2f, 0f, 0.3f);
                    Gizmos.DrawLine((Vector3)hit.point, end);
                }
                else
                {
                    // 미감지 → 연한 주황 선
                    Gizmos.color = new Color(1f, 0.5f, 0.1f, 0.5f);
                    Gizmos.DrawLine(pos, end);
                }
            }
            else
            {
                // 에디터 편집 중 (플레이 아님) → 항상 주황 선
                Gizmos.color = new Color(1f, 0.5f, 0.1f, 0.5f);
                Gizmos.DrawLine(pos, end);
            }
        }
    }
}
