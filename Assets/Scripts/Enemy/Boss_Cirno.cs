using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 치르노 「⑨」  — 스테이지 1 보스 (튜토리얼성)
///
/// ── 전투 흐름 ─────────────────────────────────────────────
/// 노멀 구간 1  (maxHP 소진 시 스펠카드 0 발동)
///   - 아이시클 폴 / 프리즈 볼트 / 프리즈 버스트
///
/// 스펠카드 0 「퍼펙트 프리즈」
///   - 동심원 발사 → 정지 → 수렴(반전) → 재발사
///
/// 노멀 구간 2  (격파 후, 이동속도↑ + 탄속↑ + 아이시클 레인 백그라운드)
///
/// 스펠카드 1 「⑨식 프리즈 크로스」
///   - 링 발사 → 수렴 → 십자 레이저(+) 경고 점멸 → 발사 → +→X 회전 → 소멸
///
/// ── HP 분배 (권장 — 인스펙터 세팅 필요) ──────────────────
/// 체감상 SC0 ~72%, SC1 ~28% 구간 진입을 노리는 튜닝.
/// Boss.cs 아키텍처상 각 구간 HP는 별도 풀이므로, 아래 값으로 체감 트리거를 맞춤.
///   maxHP               : 300   (노멀 1·2 공유 풀)
///   spellCards[0].HP    : 350   (퍼펙트 프리즈)
///   spellCards[1].HP    : 400   (⑨식 프리즈 크로스)
///   총 1350 HP — 플레이어 평균 DPS 30 기준 ~45초 전투
///
/// ── 설계 의도 ────────────────────────────────────────────
/// 1면 보스 = dodge-reading 학습용. 패턴 반복 금지(직전 패턴 제외),
/// 경고 링으로 텔레그래프, 2차 진입 전까지 탄속 보수적.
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
    [SerializeField] private int   icicleFallCount     = 6;      // 1면 기준 소폭 완화 (8→6)
    [SerializeField] private float icicleFallInterval  = 0.45f;  // 경고 간격 확보
    [SerializeField] private float icicleFallRadius    = 1.7f;   // 낙하 범위 확장
    [SerializeField] private float icicleWarningTime   = 0.9f;   // 텔레그래프 시간 ↑
    [SerializeField] private float icicleFallSpeed     = 7f;     // 낙하 속도 완화 (8→7)
    [SerializeField] private float icicleFallHeight    = 4f;
    [SerializeField] private float puddleDuration      = 2f;
    [SerializeField] private float icicleFallScale     = 3f;

    // ─────────────────────────────────────────────
    //  Inspector — 패턴 2: 프리즈 볼트 (직격)
    // ─────────────────────────────────────────────
    [Header("패턴 2: 프리즈 볼트")]
    [SerializeField] private int   freezeBoltCount     = 3;
    [SerializeField] private float freezeBoltInterval  = 0.35f;
    [SerializeField] private float freezeBoltSpeed     = 6.5f;   // 1면 기준 완화 (8→6.5)

    // ─────────────────────────────────────────────
    //  Inspector — 패턴 3: 프리즈 버스트 (부채꼴)
    // ─────────────────────────────────────────────
    [Header("패턴 3: 프리즈 버스트")]
    [SerializeField] private int   burstShotCount      = 3;
    [SerializeField] private int   burstBulletsPerShot = 5;
    [SerializeField] private float burstSpread         = 55f;
    [SerializeField] private float burstBulletSpeed    = 5.5f;   // 1면 기준 완화 (6→5.5)
    [SerializeField] private float burstInterval       = 0.6f;

    // ─────────────────────────────────────────────
    //  Inspector — 노멀 2구간: 아이시클 레인 (백그라운드)
    // ─────────────────────────────────────────────
    [Header("노멀 2구간: 아이시클 레인 (백그라운드)")]
    [SerializeField] private float icicleRainInterval    = 1.3f;  // 0.9→1.3 (1면 공정성)
    [SerializeField] private float icicleRainRadius      = 3.2f;
    [SerializeField] private float icicleRainScale       = 1.5f;
    [SerializeField] private float icicleRainWarningTime = 0.75f; // 0.6→0.75 (텔레그래프 ↑)
    [SerializeField] private float icicleRainFallSpeed   = 6f;
    [SerializeField] private float icicleRainFallHeight  = 5f;
    [SerializeField] private float icicleRainPuddleDur   = 1.5f;

    // ─────────────────────────────────────────────
    //  Inspector — 스펠카드 0: 퍼펙트 프리즈 (개편)
    //  동심원 발사 → 정지 → 수렴(반전) → 재발사
    // ─────────────────────────────────────────────
    [Header("스펠카드 0: 퍼펙트 프리즈")]
    [SerializeField] private int   novaLayers           = 3;
    [SerializeField] private int   novaBulletsPerLayer  = 14;    // 16→14 (1면 기준 탄막 밀도 완화)
    [SerializeField] private float novaBaseSpeed        = 4f;    // 5→4 (초기 탄속 완화)
    [SerializeField] private float novaSpeedPerLayer    = 0.8f;  // 1→0.8
    [SerializeField] private float novaLayerDelay       = 0.22f;
    [SerializeField] private float novaLayerAngleOffset = 5f;
    [SerializeField] private float novaFreezeDelay      = 1.3f;  // 발사 후 정지까지
    [SerializeField] private float novaFrozenDuration   = 1.2f;  // 정지 유지 (1→1.2, 관찰 시간 확보)
    [SerializeField] private float novaReturnSpeed      = 5.5f;  // 수렴 속도 (6→5.5)
    [SerializeField] private float novaReturnDuration   = 1.1f;
    [SerializeField] private float novaPauseDuration    = 0.6f;  // DPS 타이밍
    [SerializeField] private float novaSecondSpeed      = 6f;    // 2차 발사 (7→6)
    [SerializeField] private float novaCooldown         = 1.8f;  // 1.5→1.8 (사이클 호흡)

    // ─────────────────────────────────────────────
    //  Inspector — 스펠카드 1: ⑨식 프리즈 크로스
    //  링 발사 → 수렴 → 십자(+) → X자 회전
    // ─────────────────────────────────────────────
    [Header("스펠카드 1: ⑨식 프리즈 크로스 — 링")]
    [SerializeField] private int   ringBulletCount      = 20;    // 24→20 (1면 탄막 완화)
    [SerializeField] private float ringSpeed            = 3.5f;  // 4→3.5
    [SerializeField] private float ringExpandDuration   = 1.5f;
    [SerializeField] private float ringFreezeWait       = 0.4f;
    [SerializeField] private float ringReturnSpeed      = 6f;
    [SerializeField] private float ringReturnDuration   = 1.2f;
    [SerializeField] private float ringPauseDuration    = 0.5f;  // DPS 타이밍

    [Header("스펠카드 1: 크로스 레이저")]
    [SerializeField] private float laserWarningDuration = 0.9f;  // 경고 점멸 시간
    [SerializeField] private float laserFreezeDuration  = 0.3f;  // 활성 후 회전 직전 + 유지
    [SerializeField] private float laserRotateDuration  = 1.2f;  // + → X 회전 시간
    [SerializeField] private float laserHoldAtXDuration = 0.4f;  // X 형태 유지 시간
    [SerializeField] private int   laserDamage          = 1;
    [SerializeField] private float laserActiveWidth     = 0.45f;
    [SerializeField] private float crossCooldown        = 1.4f;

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

    private readonly List<SpawnedObjectHandle> spawnedObjects = new List<SpawnedObjectHandle>();

    private readonly struct SpawnedObjectHandle
    {
        public readonly GameObject Object;
        public readonly EnemyBullet Bullet;
        public readonly uint ActivationId;

        public SpawnedObjectHandle(GameObject obj)
        {
            Object = obj;
            Bullet = obj != null ? obj.GetComponent<EnemyBullet>() : null;
            ActivationId = Bullet != null ? Bullet.ActivationId : 0;
        }

        public bool IsCurrent => Object != null &&
            (Bullet == null || (Object.activeInHierarchy && Bullet.ActivationId == ActivationId));
    }

    private readonly struct PatternBulletHandle
    {
        public readonly EnemyBullet Bullet;
        public readonly Rigidbody2D Body;
        public readonly uint ActivationId;
        public readonly float Angle;

        public PatternBulletHandle(GameObject obj, float angle)
        {
            Bullet = obj != null ? obj.GetComponent<EnemyBullet>() : null;
            Body = obj != null ? obj.GetComponent<Rigidbody2D>() : null;
            ActivationId = Bullet != null ? Bullet.ActivationId : 0;
            Angle = angle;
        }

        public bool IsCurrent => Body != null && Body.gameObject.activeInHierarchy &&
            (Bullet == null || Bullet.ActivationId == ActivationId);
    }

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

        // 프리팹 필수 레퍼런스 검증
        if (iceBulletPrefab == null)
            Debug.LogError("[Boss_Cirno] iceBulletPrefab 미할당 — 모든 패턴이 탄을 발사하지 않습니다.");
        if (warningCirclePrefab == null)
            Debug.LogWarning("[Boss_Cirno] warningCirclePrefab 미할당 — 아이시클 경고링 표시 안 됨.");
        if (spellCards == null || spellCards.Length < 2)
            Debug.LogWarning("[Boss_Cirno] spellCards 배열 길이 < 2 — 스펠카드 누락 가능성.");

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

        int lastPattern = -1;
        while (!isDead)
        {
            if (isSpellActive) { yield return null; continue; }

            isExecutingPattern = true;
            int next = PickPattern(3, lastPattern); // 직전 패턴 제외 — 예측 가능성 확보

            switch (next)
            {
                case 0: yield return StartCoroutine(Pattern_IcicleFall());  break;
                case 1: yield return StartCoroutine(Pattern_FreezeBolt());  break;
                case 2: yield return StartCoroutine(Pattern_FreezeBurst()); break;
            }

            lastPattern = next;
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
        var bullets = new List<PatternBulletHandle>();

        for (int layer = 0; layer < novaLayers; layer++)
        {
            if (!isSpellActive || isDead) yield break;

            for (int i = 0; i < novaBulletsPerLayer; i++)
            {
                float angle = (i * (360f / novaBulletsPerLayer)) + (layer * novaLayerAngleOffset);
                float speed = novaBaseSpeed + (layer * novaSpeedPerLayer);

                GameObject b = FireIcePiercing(angle, speed); // 동심원 형태 유지
                if (b != null) bullets.Add(new PatternBulletHandle(b, angle));
            }
            yield return new WaitForSeconds(novaLayerDelay);
        }

        // 2. 퍼지는 동안 대기
        yield return new WaitForSeconds(novaFreezeDelay);
        if (!isSpellActive || isDead) yield break;

        // 3. 탄 정지
        foreach (PatternBulletHandle bullet in bullets)
            if (bullet.IsCurrent) bullet.Body.linearVelocity = Vector2.zero;

        yield return new WaitForSeconds(novaFrozenDuration);
        if (!isSpellActive || isDead) yield break;

        // 4. 수렴 — 치르노 방향으로 반전
        float elapsed = 0f;
        while (elapsed < novaReturnDuration)
        {
            if (!isSpellActive || isDead) yield break;

            foreach (PatternBulletHandle bullet in bullets)
            {
                if (!bullet.IsCurrent) continue;
                // 발사 방향 반대 = 치르노 방향으로 수렴
                Vector2 returnDir = -(Quaternion.Euler(0, 0, bullet.Angle) * Vector2.right);
                bullet.Body.linearVelocity = returnDir * novaReturnSpeed;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        // 5. 수렴된 탄 제거 (치르노 근처에 도달한 탄)
        foreach (PatternBulletHandle bullet in bullets)
            ReleasePatternBullet(bullet);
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
                FireIcePiercing(angle, speed); // 2차 발사도 형태 유지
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
        var ringBullets = new List<PatternBulletHandle>();

        for (int i = 0; i < ringBulletCount; i++)
        {
            float angle = i * (360f / ringBulletCount);
            GameObject b = FireIcePiercing(angle, ringSpeed); // 링 형태 유지
            if (b != null) ringBullets.Add(new PatternBulletHandle(b, angle));
        }

        // 2. 링이 퍼지는 동안 대기
        yield return new WaitForSeconds(ringExpandDuration);
        if (!isSpellActive || isDead) yield break;

        // 3. 링 정지
        foreach (PatternBulletHandle bullet in ringBullets)
            if (bullet.IsCurrent) bullet.Body.linearVelocity = Vector2.zero;

        yield return new WaitForSeconds(ringFreezeWait);
        if (!isSpellActive || isDead) yield break;

        // 4. 수렴 — 치르노 방향으로 반전
        float elapsed = 0f;
        while (elapsed < ringReturnDuration)
        {
            if (!isSpellActive || isDead) yield break;

            foreach (PatternBulletHandle bullet in ringBullets)
            {
                if (!bullet.IsCurrent) continue;
                Vector2 returnDir = -(Quaternion.Euler(0, 0, bullet.Angle) * Vector2.right);
                bullet.Body.linearVelocity = returnDir * ringReturnSpeed;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        // 5. 수렴된 탄 제거
        foreach (PatternBulletHandle bullet in ringBullets)
            ReleasePatternBullet(bullet);
        ringBullets.Clear();

        // 6. 잠깐 멈춤 (DPS 타이밍)
        yield return new WaitForSeconds(ringPauseDuration);
        if (!isSpellActive || isDead) yield break;

        // 7. 십자 레이저 생성 — 4방향 동시 경고 → 발사 → 회전(+→X)
        //    기존 탄막 방식은 벽에 막혀 사라지는 문제로 레이저로 개편.
        //    RayCast 기반, Wall 레이어에서 자동으로 길이 축소.
        float[] crossAngles = { 0f, 90f, 180f, 270f };
        var lasers = new List<BossLaser>();

        foreach (float baseAngle in crossAngles)
        {
            var laser = BossLaser.Create(transform, laserDamage);
            laser.activeWidth = laserActiveWidth;
            laser.SetAngle(baseAngle);
            lasers.Add(laser);
            Track(laser.gameObject); // Die() 시 CleanupSpawnedObjects로 자동 제거
        }

        // 8. 전 레이저 동시 경고 점멸 (빨간색)
        var warnCoroutines = new List<Coroutine>();
        foreach (var laser in lasers)
            warnCoroutines.Add(StartCoroutine(laser.PlayWarning(laserWarningDuration)));

        float warnTimer = 0f;
        while (warnTimer < laserWarningDuration)
        {
            if (!isSpellActive || isDead) { CleanupLasers(lasers); yield break; }
            warnTimer += Time.deltaTime;
            yield return null;
        }

        // 9. + 형태 발사 — 짧게 유지해서 현재 형태 보여줌
        foreach (var laser in lasers) laser.Activate();

        float freezeTimer = 0f;
        while (freezeTimer < laserFreezeDuration)
        {
            if (!isSpellActive || isDead) { CleanupLasers(lasers); yield break; }
            freezeTimer += Time.deltaTime;
            yield return null;
        }

        // 10. + → X 회전 — 각 레이저 각도를 baseAngle+45°로 보간
        elapsed = 0f;
        while (elapsed < laserRotateDuration)
        {
            if (!isSpellActive || isDead) { CleanupLasers(lasers); yield break; }

            float t        = elapsed / laserRotateDuration;
            float rotAngle = Mathf.SmoothStep(0f, 45f, t);

            for (int i = 0; i < lasers.Count; i++)
                lasers[i].SetAngle(crossAngles[i] + rotAngle);

            elapsed += Time.deltaTime;
            yield return null;
        }

        // 11. X 형태 잠깐 유지
        float holdTimer = 0f;
        while (holdTimer < laserHoldAtXDuration)
        {
            if (!isSpellActive || isDead) { CleanupLasers(lasers); yield break; }
            holdTimer += Time.deltaTime;
            yield return null;
        }

        // 12. 소멸
        CleanupLasers(lasers);

        yield return new WaitForSeconds(crossCooldown);
    }

    private void CleanupLasers(List<BossLaser> lasers)
    {
        foreach (var laser in lasers)
        {
            if (laser == null) continue;
            laser.Deactivate();
            Untrack(laser.gameObject);
            Destroy(laser.gameObject);
        }
        lasers.Clear();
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
        ReleaseTracked(warning);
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

            ReleaseTracked(icicle);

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
        ReleaseTracked(warning);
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

            ReleaseTracked(icicle);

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
        float speedMult = isPhase2Normal ? phase2SpeedMult : 1f;

        for (int i = 0; i < freezeBoltCount; i++)
        {
            if (player == null || isDead) yield break;

            Vector2 toPlayer = ((Vector2)player.position - (Vector2)transform.position).normalized;
            float   angle    = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;
            FireIce(angle, freezeBoltSpeed * speedMult);
            yield return new WaitForSeconds(freezeBoltInterval);
        }
    }

    // ─────────────────────────────────────────────
    //  노멀 패턴 3: 프리즈 버스트
    // ─────────────────────────────────────────────
    private IEnumerator Pattern_FreezeBurst()
    {
        float speedMult = isPhase2Normal ? phase2SpeedMult : 1f;

        for (int b = 0; b < burstShotCount; b++)
        {
            if (player == null || isDead) yield break;

            Vector2 toPlayer  = ((Vector2)player.position - (Vector2)transform.position).normalized;
            float   baseAngle = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;

            for (int i = 0; i < burstBulletsPerShot; i++)
            {
                float t           = (burstBulletsPerShot == 1) ? 0.5f : (float)i / (burstBulletsPerShot - 1);
                float spreadAngle = Mathf.Lerp(-burstSpread * 0.5f, burstSpread * 0.5f, t);
                FireIce(baseAngle + spreadAngle, burstBulletSpeed * speedMult);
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
    protected override void StopOwnedCombatOnDeath()
    {
        if (icicleRainCoroutine != null) StopCoroutine(icicleRainCoroutine);
        CleanupSpawnedObjects();
        bgm?.FadeOut();
    }

    private void CleanupSpawnedObjects()
    {
        foreach (SpawnedObjectHandle handle in spawnedObjects)
            ReleaseHandle(handle);
        spawnedObjects.Clear();
    }

    // ─────────────────────────────────────────────
    //  탄막 발사 래퍼
    // ─────────────────────────────────────────────
    private GameObject FireIce(float angle, float speed)
        => base.FireBullet(iceBulletPrefab, transform.position, angle, speed);

    // 벽 관통 + 긴 수명 — 퍼펙트 프리즈 / 링 등 정지·수렴·재발사로 긴 사이클이 필요한 패턴
    private GameObject FireIcePiercing(float angle, float speed)
        => base.FireBullet(iceBulletPrefab, transform.position, angle, speed,
                           pierceWalls: true, lifetime: 15f);

    private int PickPattern(int count, int exclude)
    {
        if (count <= 1) return 0;
        int next;
        do { next = Random.Range(0, count); }
        while (next == exclude);
        return next;
    }

    private void Track(GameObject obj)
    {
        if (obj != null) spawnedObjects.Add(new SpawnedObjectHandle(obj));
    }

    private void Untrack(GameObject obj)
    {
        if (obj == null) return;
        spawnedObjects.RemoveAll(handle => handle.Object == obj);
    }

    private void ReleaseTracked(GameObject obj)
    {
        if (obj == null) return;
        int index = spawnedObjects.FindIndex(handle => handle.Object == obj);
        if (index < 0) return;
        SpawnedObjectHandle handle = spawnedObjects[index];
        spawnedObjects.RemoveAt(index);
        ReleaseHandle(handle);
    }

    private static void ReleaseHandle(SpawnedObjectHandle handle)
    {
        if (!handle.IsCurrent) return;
        if (handle.Bullet != null) handle.Bullet.ReturnToPool();
        else Destroy(handle.Object);
    }

    private static void ReleasePatternBullet(PatternBulletHandle handle)
    {
        if (!handle.IsCurrent) return;
        if (handle.Bullet != null) handle.Bullet.ReturnToPool();
        else Destroy(handle.Body.gameObject);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0f, 0.5f, 1f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, preferredDist);
        Gizmos.color = new Color(1f, 0.4f, 0f, 0.7f);
        Gizmos.DrawWireSphere(transform.position, wallAvoidRadius);
    }
}
