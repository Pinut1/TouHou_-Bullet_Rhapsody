using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 치르노 「⑨」
///
/// ── 전투 흐름 ─────────────────────────────────────────────
/// 노멀 구간 (maxHP 소진 시 스펠카드 0 발동)
///   - 아이시클 폴
///   - 프리즈 볼트
///   - 프리즈 버스트
///
/// 스펠카드 0 「퍼펙트 프리즈」
///   - 동심원 발사 → 정지 → 수렴(반전) → 재발사
///   - 유도탄 제거, 탄 수렴 방식으로 개편
///
/// 노멀 구간 2 (격파 후, 속도 상승 + 아이시클 레인 추가)
///
/// 스펠카드 1 「⑨식 프리즈 크로스」
///   - 링 발사 → 수렴 → 십자(+) → 45도 회전(X자)
///
/// ── Inspector 설정 ────────────────────────────────────────
/// spellCards[0]: 퍼펙트 프리즈
/// spellCards[1]: ⑨식 프리즈 크로스
/// </summary>
public class Boss_Cirno : Boss
{
    // ─────────────────────────────────────────────
    //  Inspector — 이동
    // ─────────────────────────────────────────────
    [Header("이동")]
    [SerializeField] private float preferredDist       = 5f;
    [SerializeField] private float distDeadzone        = 1.5f;
    [SerializeField] private float wallAvoidRadius     = 1.5f;
    [SerializeField] private float phase2SpeedMult     = 1.3f; // 노멀 2구간 이동속도 배율

    // ─────────────────────────────────────────────
    //  Inspector — 패턴 공통
    // ─────────────────────────────────────────────
    [Header("패턴 공통")]
    [SerializeField] private float patternCooldown     = 1.5f;

    // ─────────────────────────────────────────────
    //  Inspector — 패턴 1: 아이시클 폴
    // ─────────────────────────────────────────────
    [Header("패턴 1: 아이시클 폴")]
    [SerializeField] private int   icicleFallCount     = 8;
    [SerializeField] private float icicleFallInterval  = 0.4f;
    [SerializeField] private float icicleFallRadius    = 1.5f;
    [SerializeField] private float icicleWarningTime   = 0.8f;
    [SerializeField] private float icicleFallSpeed     = 8f;
    [SerializeField] private float icicleFallHeight    = 4f;
    [SerializeField] private float puddleDuration      = 2f;
    [SerializeField] private float icicleFallScale     = 3f;

    // ─────────────────────────────────────────────
    //  Inspector — 패턴 2: 프리즈 볼트
    // ─────────────────────────────────────────────
    [Header("패턴 2: 프리즈 볼트")]
    [SerializeField] private int   freezeBoltCount     = 3;
    [SerializeField] private float freezeBoltInterval  = 0.3f;
    [SerializeField] private float freezeBoltSpeed     = 8f;

    // ─────────────────────────────────────────────
    //  Inspector — 패턴 3: 프리즈 버스트
    // ─────────────────────────────────────────────
    [Header("패턴 3: 프리즈 버스트")]
    [SerializeField] private int   burstShotCount      = 3;
    [SerializeField] private int   burstBulletsPerShot = 5;
    [SerializeField] private float burstSpread         = 60f;
    [SerializeField] private float burstBulletSpeed    = 6f;
    [SerializeField] private float burstInterval       = 0.55f;

    // ─────────────────────────────────────────────
    //  Inspector — 노멀 2구간: 아이시클 레인 (백그라운드)
    // ─────────────────────────────────────────────
    [Header("노멀 2구간: 아이시클 레인 (백그라운드)")]
    [SerializeField] private float icicleRainInterval    = 0.9f;
    [SerializeField] private float icicleRainRadius      = 3f;
    [SerializeField] private float icicleRainScale       = 1.5f;
    [SerializeField] private float icicleRainWarningTime = 0.6f;
    [SerializeField] private float icicleRainFallSpeed   = 6f;
    [SerializeField] private float icicleRainFallHeight  = 5f;
    [SerializeField] private float icicleRainPuddleDur   = 1.5f;

    // ─────────────────────────────────────────────
    //  Inspector — 스펠카드 0: 퍼펙트 프리즈 (개편)
    //  동심원 발사 → 정지 → 수렴(반전) → 재발사
    // ─────────────────────────────────────────────
    [Header("스펠카드 0: 퍼펙트 프리즈")]
    [SerializeField] private int   novaLayers           = 3;
    [SerializeField] private int   novaBulletsPerLayer  = 16;
    [SerializeField] private float novaBaseSpeed        = 5f;
    [SerializeField] private float novaSpeedPerLayer    = 1f;
    [SerializeField] private float novaLayerDelay       = 0.2f;
    [SerializeField] private float novaLayerAngleOffset = 5f;
    [SerializeField] private float novaFreezeDelay      = 1.5f;  // 발사 후 정지까지 시간
    [SerializeField] private float novaFrozenDuration   = 1.0f;  // 정지 유지 시간
    [SerializeField] private float novaReturnSpeed      = 6f;    // 수렴 속도
    [SerializeField] private float novaReturnDuration   = 1.2f;  // 수렴에 걸리는 시간
    [SerializeField] private float novaPauseDuration    = 0.5f;  // 수렴 완료 후 멈춤 시간
    [SerializeField] private float novaSecondSpeed      = 7f;    // 2차 발사 속도 (더 빠름)
    [SerializeField] private float novaCooldown         = 1.5f;  // 사이클 간 쿨다운

    // ─────────────────────────────────────────────
    //  Inspector — 스펠카드 1: ⑨식 프리즈 크로스
    //  링 발사 → 수렴 → 십자(+) → X자 회전
    // ─────────────────────────────────────────────
    [Header("스펠카드 1: ⑨식 프리즈 크로스")]
    [SerializeField] private int   ringBulletCount      = 24;    // 링 탄 수
    [SerializeField] private float ringSpeed            = 4f;    // 링 발사 속도
    [SerializeField] private float ringExpandDuration   = 1.5f;  // 링이 퍼지는 시간
    [SerializeField] private float ringFreezeWait       = 0.3f;  // 정지 대기
    [SerializeField] private float ringReturnSpeed      = 7f;    // 수렴 속도
    [SerializeField] private float ringReturnDuration   = 1.2f;  // 수렴 시간
    [SerializeField] private float ringPauseDuration    = 0.4f;  // 수렴 완료 후 멈춤 (DPS 타이밍)
    [SerializeField] private int   crossBulletsPerArm   = 8;     // 십자 팔당 탄 수
    [SerializeField] private float crossBulletSpeed     = 6f;    // 십자 탄속
    [SerializeField] private float crossBulletSpacing   = 0.3f;  // 십자 탄 간격
    [SerializeField] private float crossRotateDuration  = 0.8f;  // + → X 회전 시간
    [SerializeField] private float crossCooldown        = 1.2f;  // 사이클 간 쿨다운

    // ─────────────────────────────────────────────
    //  Inspector — 레퍼런스
    // ─────────────────────────────────────────────
    [Header("레퍼런스")]
    [SerializeField] private GameObject iceBulletPrefab;
    [SerializeField] private GameObject warningCirclePrefab;
    [SerializeField] private GameObject slowPuddlePrefab;

    // ─────────────────────────────────────────────
    //  Private State
    // ─────────────────────────────────────────────
    private bool isPhase2Normal = false; // 스펠카드 0 격파 후 노멀 2구간

    private Vector2 lateralDrift          = Vector2.zero;
    private float   lateralTimer          = 0f;
    private float   lateralChangeInterval = 1.5f;

    private Coroutine icicleRainCoroutine;
    private Animator  anim;
    private BossBGMController bgm;

    private readonly List<GameObject> spawnedObjects = new List<GameObject>();

    // ─────────────────────────────────────────────
    //  Start
    // ─────────────────────────────────────────────
    protected override void Start()
    {
        currentHP      = maxHP;
        rb             = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        player         = GameObject.FindWithTag("Player")?.transform;
        anim           = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        ApplyBossData();

        bgm = GetComponentInChildren<BossBGMController>();
        if (bgm == null) bgm = FindFirstObjectByType<BossBGMController>();
        if (bgm != null && bossData?.bossBGM != null)
            bgm.PlayBGM(bossData.bossBGM);

        RoomController room = FindFirstObjectByType<RoomController>();
        if (room != null) room.RegisterBoss(this);
        else Debug.LogWarning("[Boss_Cirno] RoomController를 찾지 못했습니다.");

        // 마지막에 base.Start() 호출 — 모든 초기화 완료 후 BossLoop 시작 보장
        base.Start();
    }

    // ─────────────────────────────────────────────
    //  BossLoop — 노멀 패턴 루프
    // ─────────────────────────────────────────────
    protected override IEnumerator BossLoop()
    {
        yield return StartCoroutine(EntranceAndDialogue());
        yield return new WaitForSeconds(2f);

        while (!isDead)
        {
            if (isSpellActive) { yield return null; continue; }

            isExecutingPattern = true;
            int next = PickPattern(3, -1);

            switch (next)
            {
                case 0: yield return StartCoroutine(Pattern_IcicleFall());  break;
                case 1: yield return StartCoroutine(Pattern_FreezeBolt());  break;
                case 2: yield return StartCoroutine(Pattern_FreezeBurst()); break;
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
    //  ExecuteSpellCard
    // ─────────────────────────────────────────────
    protected override IEnumerator ExecuteSpellCard(int index)
    {
        while (isSpellActive && !isDead)
        {
            switch (index)
            {
                case 0: yield return StartCoroutine(SpellCard0_PerfectFreeze()); break;
                case 1: yield return StartCoroutine(SpellCard1_FreezeCross());   break;
            }
        }
    }

    // ─────────────────────────────────────────────
    //  OnSpellCardEnd
    // ─────────────────────────────────────────────
    protected override void OnSpellCardEnd(int index)
    {
        if (index == 0)
        {
            isPhase2Normal = true;
            // 아이시클 레인 백그라운드 시작
            icicleRainCoroutine = StartCoroutine(IcicleRain_Background());
            Debug.Log("[Boss_Cirno] 스펠카드 0 격파 → 노멀 2구간 + 아이시클 레인 시작");
        }
    }

    // ─────────────────────────────────────────────
    //  스펠카드 0: 퍼펙트 프리즈 (개편)
    //  동심원 발사 → 정지 → 수렴 → 재발사
    // ─────────────────────────────────────────────
    private IEnumerator SpellCard0_PerfectFreeze()
    {
        if (!isSpellActive) yield break;

        // 1. 동심원 3레이어 발사 — 각도와 속도 기록
        var bullets = new List<(Rigidbody2D rb, float angle, float speed)>();

        for (int layer = 0; layer < novaLayers; layer++)
        {
            if (!isSpellActive || isDead) yield break;

            for (int i = 0; i < novaBulletsPerLayer; i++)
            {
                float angle = (i * (360f / novaBulletsPerLayer)) + (layer * novaLayerAngleOffset);
                float speed = novaBaseSpeed + (layer * novaSpeedPerLayer);

                GameObject b = FireIce(angle, speed);
                if (b != null && b.TryGetComponent<Rigidbody2D>(out var brb))
                    bullets.Add((brb, angle, speed));
            }
            yield return new WaitForSeconds(novaLayerDelay);
        }

        // 2. 퍼지는 동안 대기
        yield return new WaitForSeconds(novaFreezeDelay);
        if (!isSpellActive || isDead) yield break;

        // 3. 탄 정지
        foreach (var (brb, _, _) in bullets)
            if (brb != null) brb.linearVelocity = Vector2.zero;

        yield return new WaitForSeconds(novaFrozenDuration);
        if (!isSpellActive || isDead) yield break;

        // 4. 수렴 — 치르노 방향으로 반전
        float elapsed = 0f;
        while (elapsed < novaReturnDuration)
        {
            if (!isSpellActive || isDead) yield break;

            foreach (var (brb, angle, _) in bullets)
            {
                if (brb == null) continue;
                // 발사 방향 반대 = 치르노 방향으로 수렴
                Vector2 returnDir = -(Quaternion.Euler(0, 0, angle) * Vector2.right);
                brb.linearVelocity = returnDir * novaReturnSpeed;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        // 5. 수렴된 탄 제거 (치르노 근처에 도달한 탄)
        foreach (var (brb, _, _) in bullets)
            if (brb != null) Destroy(brb.gameObject);
        bullets.Clear();

        // 6. 잠깐 멈춤 (플레이어 DPS 타이밍)
        yield return new WaitForSeconds(novaPauseDuration);
        if (!isSpellActive || isDead) yield break;

        // 7. 2차 발사 — 더 빠르게
        for (int layer = 0; layer < novaLayers; layer++)
        {
            if (!isSpellActive || isDead) yield break;

            for (int i = 0; i < novaBulletsPerLayer; i++)
            {
                float angle = (i * (360f / novaBulletsPerLayer)) + (layer * novaLayerAngleOffset);
                float speed = novaSecondSpeed + (layer * novaSpeedPerLayer);
                FireIce(angle, speed);
            }
            yield return new WaitForSeconds(novaLayerDelay);
        }

        yield return new WaitForSeconds(novaCooldown);
    }

    // ─────────────────────────────────────────────
    //  스펠카드 1: ⑨식 프리즈 크로스
    //  링 발사 → 수렴 → 십자(+) → X자 회전
    // ─────────────────────────────────────────────
    private IEnumerator SpellCard1_FreezeCross()
    {
        if (!isSpellActive) yield break;

        // 1. 링 발사 — 균등 간격 원형
        var ringBullets = new List<(Rigidbody2D rb, float angle)>();

        for (int i = 0; i < ringBulletCount; i++)
        {
            float angle = i * (360f / ringBulletCount);
            GameObject b = FireIce(angle, ringSpeed);
            if (b != null && b.TryGetComponent<Rigidbody2D>(out var brb))
                ringBullets.Add((brb, angle));
        }

        // 2. 링이 퍼지는 동안 대기
        yield return new WaitForSeconds(ringExpandDuration);
        if (!isSpellActive || isDead) yield break;

        // 3. 링 정지
        foreach (var (brb, _) in ringBullets)
            if (brb != null) brb.linearVelocity = Vector2.zero;

        yield return new WaitForSeconds(ringFreezeWait);
        if (!isSpellActive || isDead) yield break;

        // 4. 수렴 — 치르노 방향으로 반전
        float elapsed = 0f;
        while (elapsed < ringReturnDuration)
        {
            if (!isSpellActive || isDead) yield break;

            foreach (var (brb, angle) in ringBullets)
            {
                if (brb == null) continue;
                Vector2 returnDir = -(Quaternion.Euler(0, 0, angle) * Vector2.right);
                brb.linearVelocity = returnDir * ringReturnSpeed;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        // 5. 수렴된 탄 제거
        foreach (var (brb, _) in ringBullets)
            if (brb != null) Destroy(brb.gameObject);
        ringBullets.Clear();

        // 6. 잠깐 멈춤 (DPS 타이밍)
        yield return new WaitForSeconds(ringPauseDuration);
        if (!isSpellActive || isDead) yield break;

        // 7. 십자(+) 탄막 발사 — 상하좌우 4방향
        var crossBullets = new List<(Rigidbody2D rb, float baseAngle)>();
        float[] crossAngles = { 0f, 90f, 180f, 270f }; // 우, 위, 좌, 아래

        foreach (float baseAngle in crossAngles)
        {
            for (int i = 0; i < crossBulletsPerArm; i++)
            {
                if (!isSpellActive || isDead) yield break;

                Vector2 dir      = Quaternion.Euler(0, 0, baseAngle) * Vector2.right;
                Vector2 spawnPos = (Vector2)transform.position + dir * (i * crossBulletSpacing);

                GameObject b = base.FireBullet(iceBulletPrefab, spawnPos, baseAngle, crossBulletSpeed);
                if (b != null && b.TryGetComponent<Rigidbody2D>(out var brb))
                    crossBullets.Add((brb, baseAngle));
            }
        }

        // 8. + → X자 회전 (45도)
        elapsed = 0f;
        while (elapsed < crossRotateDuration)
        {
            if (!isSpellActive || isDead) yield break;

            float t        = elapsed / crossRotateDuration;
            float rotAngle = Mathf.Lerp(0f, 45f, t);

            foreach (var (brb, baseAngle) in crossBullets)
            {
                if (brb == null) continue;
                float newAngle = baseAngle + rotAngle;
                brb.linearVelocity = Quaternion.Euler(0, 0, newAngle) * Vector2.right * crossBulletSpeed;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        yield return new WaitForSeconds(crossCooldown);
    }

    // ─────────────────────────────────────────────
    //  노멀 2구간 백그라운드: 아이시클 레인
    // ─────────────────────────────────────────────
    private IEnumerator IcicleRain_Background()
    {
        while (!isDead && isPhase2Normal)
        {
            if (player != null)
            {
                Vector2 strikePos = (Vector2)player.position + Random.insideUnitCircle * icicleRainRadius;
                StartCoroutine(IcicleRainStrike(strikePos));
            }
            yield return new WaitForSeconds(icicleRainInterval);
        }
    }

    private IEnumerator IcicleRainStrike(Vector2 pos)
    {
        GameObject warning = null;
        if (warningCirclePrefab != null)
        {
            warning = Instantiate(warningCirclePrefab, pos, Quaternion.identity);
            Track(warning);
        }

        yield return new WaitForSeconds(icicleRainWarningTime);
        Untrack(warning);
        if (warning != null) Destroy(warning);
        if (isDead) yield break;

        if (iceBulletPrefab != null)
        {
            Vector2    spawnPos = pos + Vector2.up * icicleRainFallHeight;
            GameObject icicle   = Instantiate(iceBulletPrefab, spawnPos, Quaternion.identity);
            Track(icicle);
            icicle.transform.localScale = Vector3.one * icicleRainScale;

            if (icicle.TryGetComponent<Rigidbody2D>(out var prb))
                prb.linearVelocity = Vector2.down * icicleRainFallSpeed;
            if (icicle.TryGetComponent<EnemyBullet>(out var eb))
                eb.ignoreWalls = true;

            float fallTime = icicleRainFallHeight / icicleRainFallSpeed;
            yield return new WaitForSeconds(fallTime);

            Untrack(icicle);
            if (icicle != null) Destroy(icicle);

            if (slowPuddlePrefab != null)
            {
                GameObject puddle = Instantiate(slowPuddlePrefab, pos, Quaternion.identity);
                Track(puddle);
                Destroy(puddle, icicleRainPuddleDur);
            }
        }
    }

    // ─────────────────────────────────────────────
    //  노멀 패턴 1: 아이시클 폴
    // ─────────────────────────────────────────────
    private IEnumerator Pattern_IcicleFall()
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

    private IEnumerator IcicleStrike(Vector2 pos)
    {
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

        if (iceBulletPrefab != null)
        {
            Vector2    spawnPos = pos + Vector2.up * icicleFallHeight;
            GameObject icicle   = Instantiate(iceBulletPrefab, spawnPos, Quaternion.identity);
            Track(icicle);
            icicle.transform.localScale = Vector3.one * icicleFallScale;

            if (icicle.TryGetComponent<Rigidbody2D>(out var prb))
                prb.linearVelocity = Vector2.down * icicleFallSpeed;
            if (icicle.TryGetComponent<EnemyBullet>(out var eb))
                eb.ignoreWalls = true;

            float fallTime = icicleFallHeight / icicleFallSpeed;
            yield return new WaitForSeconds(fallTime);

            Untrack(icicle);
            if (icicle != null) Destroy(icicle);

            if (slowPuddlePrefab != null)
            {
                GameObject puddle = Instantiate(slowPuddlePrefab, pos, Quaternion.identity);
                Track(puddle);
                Destroy(puddle, puddleDuration);
            }
        }
    }

    // ─────────────────────────────────────────────
    //  노멀 패턴 2: 프리즈 볼트
    // ─────────────────────────────────────────────
    private IEnumerator Pattern_FreezeBolt()
    {
        for (int i = 0; i < freezeBoltCount; i++)
        {
            if (player == null || isDead) yield break;

            Vector2 toPlayer = ((Vector2)player.position - (Vector2)transform.position).normalized;
            float   angle    = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;
            FireIce(angle, freezeBoltSpeed);
            yield return new WaitForSeconds(freezeBoltInterval);
        }
    }

    // ─────────────────────────────────────────────
    //  노멀 패턴 3: 프리즈 버스트
    // ─────────────────────────────────────────────
    private IEnumerator Pattern_FreezeBurst()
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
                FireIce(baseAngle + spreadAngle, burstBulletSpeed);
            }

            yield return new WaitForSeconds(burstInterval);
        }
    }

    // ─────────────────────────────────────────────
    //  HandleMovement
    // ─────────────────────────────────────────────
    protected override void HandleMovement()
    {
        if (isSpellActive || isDead || player == null) return;

        float   dist     = Vector2.Distance(transform.position, player.position);
        Vector2 toPlayer = ((Vector2)player.position - (Vector2)transform.position).normalized;
        float   speed    = isPhase2Normal ? moveSpeed * phase2SpeedMult : moveSpeed;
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
            UpdateLateralDrift(toPlayer, speed);
            desired = lateralDrift;
        }

        desired += ComputeWallAvoidance();
        rb.AddForce((desired - rb.linearVelocity) * 10f);

        UpdateAnimator();
    }

    private void UpdateLateralDrift(Vector2 toPlayer, float speed)
    {
        lateralTimer += Time.fixedDeltaTime;
        if (lateralTimer >= lateralChangeInterval)
        {
            lateralTimer = 0f;
            Vector2 perp = new Vector2(-toPlayer.y, toPlayer.x);
            lateralDrift          = perp * (Random.value > 0.5f ? 1f : -1f) * speed;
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
    //  Die
    // ─────────────────────────────────────────────
    protected override void Die()
    {
        if (isDead) return;

        if (icicleRainCoroutine != null) StopCoroutine(icicleRainCoroutine);
        CleanupSpawnedObjects();
        rb.linearVelocity = Vector2.zero;

        bgm?.FadeOut();
        base.Die();
    }

    private void CleanupSpawnedObjects()
    {
        foreach (GameObject obj in spawnedObjects)
            if (obj != null) Destroy(obj);
        spawnedObjects.Clear();
    }

    // ─────────────────────────────────────────────
    //  탄막 발사 래퍼
    // ─────────────────────────────────────────────
    private GameObject FireIce(float angle, float speed)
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

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0f, 0.5f, 1f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, preferredDist);
        Gizmos.color = new Color(1f, 0.4f, 0f, 0.7f);
        Gizmos.DrawWireSphere(transform.position, wallAvoidRadius);
    }
}