/* using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 1면 보스 — 치르노 (⑨)
///
/// 상속 구조: Boss_Cirno → Boss → MonoBehaviour, IDamageable
///
/// [변경사항]
/// - spellCardIllustration, spellCardName, spellCardDisplayTime, bgm
///   → Inspector 직접 연결 제거. 전부 base.bossData에서 읽어옴.
/// - bossData는 RoomController가 스폰 시 주입.
///
/// Phase 1 (HP 100%~40%): 아이시클 폴 / 프리즈 볼트 / 프리즈 버스트
/// Phase 2 (HP 40%~0%) : 스펠카드 「퍼펙트 프리즈」(프리즈 노바 + 아이시클 레인)
/// </summary>
public class Boss_Cirno : Boss
{
    // ─────────────────────────────────────────────
    //  Inspector — 페이즈
    // ─────────────────────────────────────────────
    [Header("페이즈 설정")]
    [SerializeField] private float phase2HPRatio   = 0.4f;
    [SerializeField] private float phase2MoveSpeed = 3.5f;

    // ─────────────────────────────────────────────
    //  Inspector — 이동
    // ─────────────────────────────────────────────
    [Header("이동")]
    [SerializeField] private float preferredDist   = 5f;
    [SerializeField] private float distDeadzone    = 1.5f;
    [SerializeField] private float wallAvoidRadius = 1.5f;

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
    [SerializeField] private float icicleFallRadius     = 1.5f;
    [SerializeField] private float icicleWarningTime    = 0.8f;
    [SerializeField] private float icicleFallSpeed      = 8f;   // 낙하 속도 (Rumia NightRain 참고)
    [SerializeField] private float icicleFallHeight     = 4f;   // 낙하 시작 높이 (위쪽)
    [SerializeField] private float puddleDuration       = 2f;   // 슬로우 웅덩이 지속 시간
    [SerializeField] private float icicleFallScale      = 3f;

    // ─────────────────────────────────────────────
    //  Inspector — 패턴 1-2: 프리즈 볼트
    // ─────────────────────────────────────────────
    [Header("패턴 1-2: 프리즈 볼트")]
    [SerializeField] private int   freezeBoltCount     = 3;
    [SerializeField] private float freezeBoltInterval  = 0.3f;
    [SerializeField] private float freezeBoltSpeed     = 8f;
    [SerializeField] private float lastBoltHomingRange = 20f;

    // ─────────────────────────────────────────────
    //  Inspector — 패턴 1-3: 프리즈 버스트
    // ─────────────────────────────────────────────
    [Header("패턴 1-3: 프리즈 버스트")]
    [SerializeField] private int   burstShotCount      = 3;
    [SerializeField] private int   burstBulletsPerShot = 5;
    [SerializeField] private float burstSpread         = 60f;
    [SerializeField] private float burstBulletSpeed    = 6f;
    [SerializeField] private float burstInterval       = 0.55f;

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
    [SerializeField] private int   novaHomingBurstCount = 3;
    [SerializeField] private int   novaHomingCount      = 5;
    [SerializeField] private float novaHomingSpread     = 25f;
    [SerializeField] private float novaHomingSpeed      = 7f;
    [SerializeField] private float novaHomingInterval   = 0.45f;
    [SerializeField] private float novaHomingDelay      = 0.3f;
    [SerializeField] private float novaHomingActivateDelay = 0.5f;

    // ─────────────────────────────────────────────
    //  Inspector — 페이즈 2: 아이시클 레인
    // ─────────────────────────────────────────────
    [Header("페이즈 2: 아이시클 레인 (백그라운드)")]
    [SerializeField] private float icicleRainInterval    = 0.9f;
    [SerializeField] private float icicleRainRadius      = 3f;
    [SerializeField] private float icicleRainScale       = 1.5f;
    [SerializeField] private float icicleRainWarningTime = 0.6f;  // Rumia rainWarningTime 대응
    [SerializeField] private float icicleRainFallSpeed   = 6f;    // Rumia rainBulletSpeed 대응
    [SerializeField] private float icicleRainFallHeight  = 5f;    // 낙하 시작 높이
    [SerializeField] private float icicleRainPuddleDur   = 1.5f;  // 레인 착지 웅덩이 지속

    // ─────────────────────────────────────────────
    //  Inspector — 레퍼런스 (패턴용 프리팹만 남김)
    //  BGM/스펠카드 데이터는 bossData에서 읽음
    // ─────────────────────────────────────────────
    [Header("레퍼런스")]
    [SerializeField] private GameObject iceBulletPrefab;
    [SerializeField] private GameObject warningCirclePrefab;
    [SerializeField] private GameObject slowPuddlePrefab;

    // ─────────────────────────────────────────────
    //  BGM 컨트롤러 — Start에서 자동 탐색
    // ─────────────────────────────────────────────
    private BossBGMController bgm;

    // ─────────────────────────────────────────────
    //  Private State
    // ─────────────────────────────────────────────
    private bool phaseTransitioning = false;
    private int  lastPatternIndex   = -1;
    private Animator anim;

    private Vector2 lateralDrift          = Vector2.zero;
    private float   lateralTimer          = 0f;
    private float   lateralChangeInterval = 1.5f;

    private Coroutine bossLoopCoroutine;
    private Coroutine backgroundCoroutine;
    private Coroutine phase2PatternCoroutine;

    private readonly List<GameObject> spawnedObjects = new List<GameObject>();

    // ─────────────────────────────────────────────
    //  Start
    // ─────────────────────────────────────────────
    protected override void Start()
    {
        currentHP = maxHP;
        rb        = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        player    = GameObject.FindWithTag("Player")?.transform;
        anim      = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        // BossData 적용 (스프라이트 등)
        ApplyBossData();

        // BGM 컨트롤러 탐색 후 재생
        bgm = GetComponentInChildren<BossBGMController>();
        if (bgm == null) bgm = FindObjectOfType<BossBGMController>();

        if (bgm != null && bossData?.bossBGM != null)
            bgm.PlayBGM(bossData.bossBGM);

        bossLoopCoroutine = StartCoroutine(BossLoop());

        // RoomController에 보스 등록
        RoomController room = FindObjectOfType<RoomController>();
        if (room != null) room.RegisterBoss(this);
        else Debug.LogWarning("[Boss_Cirno] RoomController를 찾지 못했습니다.");
    }

    // ─────────────────────────────────────────────
    //  HandleMovement
    // ─────────────────────────────────────────────
    protected override void HandleMovement()
    {
        if (phaseTransitioning) return;
        UpdateMovement();
        UpdateAnimator();
    }

    private void UpdateMovement()
    {
        float   dist     = Vector2.Distance(transform.position, player.position);
        Vector2 toPlayer = ((Vector2)player.position - (Vector2)transform.position).normalized;
        float   speed    = (currentPhase == 2) ? phase2MoveSpeed : moveSpeed;
        Vector2 desired  = Vector2.zero;

        if (isExecutingPattern)
        {
            desired = toPlayer * speed * 0.15f;
        }
        else if (dist < preferredDist - distDeadzone)
        {
            desired = -toPlayer * speed;
        }
        else if (dist > preferredDist + distDeadzone)
        {
            desired = toPlayer * speed * 0.6f;
        }
        else
        {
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
    //  BossLoop
    // ─────────────────────────────────────────────
    protected override IEnumerator BossLoop()
{
    // ── 등장 연출 + 대화 ──────────────────────────────
    yield return StartCoroutine(EntranceAndDialogue());

    yield return new WaitForSeconds(2f);

    // ── 전투 패턴 ────────────────────────────────────
    while (!isDead && currentPhase == 1)
    {
        isExecutingPattern = true;
        int next = PickPattern(3, lastPatternIndex);
        lastPatternIndex = next;

        switch (next)
        {
            case 0: yield return StartCoroutine(Pattern1_IcicleFall());  break;
            case 1: yield return StartCoroutine(Pattern1_FreezeBolt());  break;
            case 2: yield return StartCoroutine(Pattern1_FreezeBurst()); break;
        }

        isExecutingPattern = false;
        yield return new WaitForSeconds(patternCooldown);
    }
}


protected override IEnumerator EntranceSequence()
{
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
    //  페이즈 전환 — bossData에서 스펠카드 정보 읽음
    // ─────────────────────────────────────────────
    private IEnumerator EnterPhase2()
    {
        phaseTransitioning = true;
        currentPhase       = 2;

        if (bossLoopCoroutine   != null) StopCoroutine(bossLoopCoroutine);
        if (backgroundCoroutine != null) StopCoroutine(backgroundCoroutine);
        CleanupSpawnedObjects();

        rb.linearVelocity  = Vector2.zero;
        isExecutingPattern = false;

        // bossData에서 스펠카드 정보 읽기
        if (bossData != null)
            Debug.Log("스펠카드 선언! 💠 " + bossData.spellCardName);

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

        phaseTransitioning = false;

        if (currentHP <= 0) { Die(); yield break; }

        backgroundCoroutine    = StartCoroutine(Phase2_IcicleRain_Background());
        phase2PatternCoroutine = StartCoroutine(Phase2PatternLoop());
    }

    private IEnumerator Phase2PatternLoop()
    {
        while (!isDead && currentPhase == 2)
        {
            isExecutingPattern = true;
            yield return StartCoroutine(Phase2_FreezeNova());
            isExecutingPattern = false;
            yield return new WaitForSeconds(novaCooldown);
        }
    }

    // ─────────────────────────────────────────────
    //  Die (override) — BGM 페이드아웃 후 base.Die()
    // ─────────────────────────────────────────────
    protected override void Die()
    {
        if (isDead) return;

        if (bossLoopCoroutine      != null) StopCoroutine(bossLoopCoroutine);
        if (backgroundCoroutine    != null) StopCoroutine(backgroundCoroutine);
        if (phase2PatternCoroutine != null) StopCoroutine(phase2PatternCoroutine);
        StopAllCoroutines();

        CleanupSpawnedObjects();
        rb.linearVelocity = Vector2.zero;

        bgm?.FadeOut();
        Debug.Log("치르노 격파!");
        base.Die();
    }

    private void CleanupSpawnedObjects()
    {
        foreach (GameObject obj in spawnedObjects)
            if (obj != null) Destroy(obj);
        spawnedObjects.Clear();
    }

    // ─────────────────────────────────────────────
    //  패턴 1-1: 아이시클 폴
    // ─────────────────────────────────────────────
    private IEnumerator Pattern1_IcicleFall()
    {
        for (int i = 0; i < icicleFallCount; i++)
        {
            if (player == null || isDead) yield break;
            Vector2 strikePos = (Vector2)player.position + Random.insideUnitCircle * icicleFallRadius;
            StartCoroutine(IcicleStrike(strikePos));
            yield return new WaitForSeconds(icicleFallInterval);
        }
        yield return new WaitForSeconds(icicleWarningTime);
    }

    private IEnumerator IcicleStrike(Vector2 pos, float scale = -1f)
    {
        float useScale = scale < 0f ? icicleFallScale : scale;

        // 예고 서클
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

        // 위에서 낙하탄 생성 (Rumia NightRain 방식)
        if (iceBulletPrefab != null)
        {
            Vector2    spawnPos = pos + Vector2.up * icicleFallHeight;
            GameObject icicle   = Instantiate(iceBulletPrefab, spawnPos, Quaternion.identity);
            Track(icicle);
            icicle.transform.localScale = Vector3.one * useScale;

            if (icicle.TryGetComponent<Rigidbody2D>(out var prb))
                prb.linearVelocity = Vector2.down * icicleFallSpeed;

            if (icicle.TryGetComponent<EnemyBullet>(out var eb))
                eb.ignoreWalls = true;

            // 착지까지 대기 (높이 / 속도)
            float fallTime = icicleFallHeight / icicleFallSpeed;
            yield return new WaitForSeconds(fallTime);

            Untrack(icicle);
            if (icicle != null) Destroy(icicle);

            // 착지 지점에 슬로우 웅덩이
            if (slowPuddlePrefab != null)
            {
                GameObject puddle = Instantiate(slowPuddlePrefab, pos, Quaternion.identity);
                Track(puddle);
                Destroy(puddle, puddleDuration);
            }
        }
    }

    // ─────────────────────────────────────────────
    //  패턴 1-2: 프리즈 볼트
    // ─────────────────────────────────────────────
    private IEnumerator Pattern1_FreezeBolt()
    {
        for (int i = 0; i < freezeBoltCount; i++)
        {
            if (player == null || isDead) yield break;

            Vector2 toPlayer = ((Vector2)player.position - (Vector2)transform.position).normalized;
            float   angle    = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;

            if (i == freezeBoltCount - 1)
                angle += Random.Range(-lastBoltHomingRange * 0.5f, lastBoltHomingRange * 0.5f);

            FireBullet(angle, freezeBoltSpeed);
            yield return new WaitForSeconds(freezeBoltInterval);
        }
    }

    // ─────────────────────────────────────────────
    //  패턴 1-3: 프리즈 버스트
    // ─────────────────────────────────────────────
    private IEnumerator Pattern1_FreezeBurst()
    {
        for (int b = 0; b < burstShotCount; b++)
        {
            if (player == null || isDead) yield break;

            Vector2 toPlayer  = ((Vector2)player.position - (Vector2)transform.position).normalized;
            float   baseAngle = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;

            for (int i = 0; i < burstBulletsPerShot; i++)
            {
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
        var novaBullets = new List<(Rigidbody2D rb, Vector2 vel)>();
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
                    if (b.TryGetComponent<EnemyBullet>(out var eb))
                        eb.lifetime = novaBulletLifetime;

                    novaBullets.Add((brb, brb.linearVelocity));
                }
            }
            yield return new WaitForSeconds(novaLayerDelay);
        }

        yield return new WaitForSeconds(novaFreezeDelay);
        foreach (var (brb, _) in novaBullets)
            if (brb != null) brb.linearVelocity = Vector2.zero;

        yield return new WaitForSeconds(novaFrozenDuration);
        foreach (var (brb, vel) in novaBullets)
            if (brb != null) brb.linearVelocity = vel;

        yield return new WaitForSeconds(novaHomingDelay);
        yield return StartCoroutine(FireHomingBurst());
    }

    // ─────────────────────────────────────────────
    //  페이즈 2: 추격탄 버스트
    // ─────────────────────────────────────────────
    private IEnumerator FireHomingBurst()
    {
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
    // ─────────────────────────────────────────────
    //  페이즈 2: 아이시클 레인 (백그라운드)
    //  Rumia NightRain 구조 참고 — 전용 설정값 사용
    // ─────────────────────────────────────────────
    private IEnumerator Phase2_IcicleRain_Background()
    {
        while (!isDead && currentPhase == 2)
        {
            if (player != null)
            {
                Vector2 strikePos = (Vector2)player.position + Random.insideUnitCircle * icicleRainRadius;
                StartCoroutine(IcicleRainStrike(strikePos));
            }
            yield return new WaitForSeconds(icicleRainInterval);
        }
    }

    // Rumia RainStrike와 동일한 구조 — Phase 2 레인 전용 설정 사용
    private IEnumerator IcicleRainStrike(Vector2 pos)
    {
        // 예고 서클
        GameObject warning = null;
        if (warningCirclePrefab != null)
        {
            warning = Instantiate(warningCirclePrefab, pos, Quaternion.identity);
            Track(warning);
        }

        yield return new WaitForSeconds(icicleRainWarningTime);  // 전용 경고 시간

        Untrack(warning);
        if (warning != null) Destroy(warning);
        if (isDead) yield break;

        // 위에서 낙하
        if (iceBulletPrefab != null)
        {
            Vector2    spawnPos = pos + Vector2.up * icicleRainFallHeight;
            GameObject icicle   = Instantiate(iceBulletPrefab, spawnPos, Quaternion.identity);
            Track(icicle);
            icicle.transform.localScale = Vector3.one * icicleRainScale;  // 전용 크기

            if (icicle.TryGetComponent<Rigidbody2D>(out var prb))
                prb.linearVelocity = Vector2.down * icicleRainFallSpeed;  // 전용 속도

            if (icicle.TryGetComponent<EnemyBullet>(out var eb))
                eb.ignoreWalls = true;

            float fallTime = icicleRainFallHeight / icicleRainFallSpeed;
            yield return new WaitForSeconds(fallTime);

            Untrack(icicle);
            if (icicle != null) Destroy(icicle);

            // 착지 웅덩이
            if (slowPuddlePrefab != null)
            {
                GameObject puddle = Instantiate(slowPuddlePrefab, pos, Quaternion.identity);
                Track(puddle);
                Destroy(puddle, icicleRainPuddleDur);  // 전용 웅덩이 지속 시간
            }
        }
    }

    // ─────────────────────────────────────────────
    //  유틸
    // ─────────────────────────────────────────────
    private GameObject FireBullet(float angle, float speed)
        => base.FireBullet(iceBulletPrefab, transform.position, angle, speed);

    private int PickPattern(int count, int exclude)
    {
        if (count <= 1) return 0;
        int next;
        do { next = Random.Range(0, count); }
        while (next == exclude);
        return next;
    }

    private void Track(GameObject obj)   { if (obj != null) spawnedObjects.Add(obj); }
    private void Untrack(GameObject obj) { if (obj != null) spawnedObjects.Remove(obj); }

    // ─────────────────────────────────────────────
    //  Gizmos
    // ─────────────────────────────────────────────
    void OnDrawGizmosSelected()
    {
        Vector3 pos = transform.position;

        Gizmos.color = new Color(0f, 0.5f, 1f, 0.6f);
        Gizmos.DrawWireSphere(pos, preferredDist);

        Gizmos.color = new Color(0.3f, 0.9f, 1f, 0.35f);
        Gizmos.DrawWireSphere(pos, Mathf.Max(0f, preferredDist - distDeadzone));

        Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.25f);
        Gizmos.DrawWireSphere(pos, preferredDist + distDeadzone);

        Gizmos.color = new Color(1f, 0.4f, 0f, 0.7f);
        Gizmos.DrawWireSphere(pos, wallAvoidRadius);
    }
} */