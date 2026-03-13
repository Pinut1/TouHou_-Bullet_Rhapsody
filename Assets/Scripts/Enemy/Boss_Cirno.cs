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
/// Phase 1 (HP 100%~40%): 아이시클 폴 / 프리즈 볼트 / 프리즈 버스트
/// Phase 2 (HP 40%~0%) : 스펠카드 「퍼펙트 프리즈」(프리즈 노바 + 아이시클 레인 + 바운스 레이저)
/// </summary>
public class Boss_Cirno : Boss
{
    #region ══ Inspector 변수 ══════════════════════════════════════════

    #region 페이즈 설정
    [Header("페이즈 설정")]
    [SerializeField] private float phase2HPRatio   = 0.4f;  // 이 비율 이하 → 2페이즈 전환
    [SerializeField] private float phase2MoveSpeed = 3.5f;
    #endregion

    #region 이동
    [Header("이동")]
    [SerializeField] private float preferredDist   = 5f;
    [SerializeField] private float distDeadzone    = 1.5f;
    [SerializeField] private float wallAvoidRadius = 1.5f;
    #endregion

    #region 패턴 공통
    [Header("패턴 공통")]
    [SerializeField] private float patternCooldown = 1.5f;
    #endregion

    #region 패턴 1-1: 아이시클 폴
    [Header("패턴 1-1: 아이시클 폴")]
    [SerializeField] private int   icicleFallCount      = 8;
    [SerializeField] private float icicleFallInterval   = 0.4f;
    [SerializeField] private float icicleFallRadius     = 1.5f;
    [SerializeField] private float icicleWarningTime    = 0.8f;
    [SerializeField] private float iciklePillarDuration = 0.5f;
    [SerializeField] private float puddleDuration       = 2f;
    #endregion

    #region 패턴 1-2: 프리즈 볼트
    [Header("패턴 1-2: 프리즈 볼트")]
    [SerializeField] private int   freezeBoltCount     = 3;
    [SerializeField] private float freezeBoltInterval  = 0.3f;
    [SerializeField] private float freezeBoltSpeed     = 8f;
    [SerializeField] private float lastBoltHomingRange = 20f;
    #endregion

    #region 패턴 1-3: 프리즈 버스트
    [Header("패턴 1-3: 프리즈 버스트")]
    [SerializeField] private int   burstShotCount      = 3;
    [SerializeField] private int   burstBulletsPerShot = 5;
    [SerializeField] private float burstSpread         = 60f;
    [SerializeField] private float burstBulletSpeed    = 6f;
    [SerializeField] private float burstInterval       = 0.55f;
    #endregion

    #region 패턴 2-1: 프리즈 노바
    [Header("페이즈 2: 프리즈 노바")]
    [SerializeField] private int   novaLayers             = 3;
    [SerializeField] private int   novaBulletsPerLayer     = 16;
    [SerializeField] private float novaBaseSpeed           = 5f;
    [SerializeField] private float novaSpeedPerLayer       = 1f;
    [SerializeField] private float novaLayerDelay          = 0.2f;
    [SerializeField] private float novaLayerAngleOffset    = 5f;
    [SerializeField] private float novaFreezeDelay         = 1.5f;
    [SerializeField] private float novaFrozenDuration      = 1.5f;
    [SerializeField] private float novaCooldown            = 2f;
    [Tooltip("탄막 재가동 직후 플레이어를 향해 일제 발사하는 추격탄")]
    [SerializeField] private int   novaHomingBurstCount    = 3;
    [SerializeField] private int   novaHomingCount         = 5;
    [SerializeField] private float novaHomingSpread        = 25f;
    [SerializeField] private float novaHomingSpeed         = 7f;
    [SerializeField] private float novaHomingInterval      = 0.45f;
    [SerializeField] private float novaHomingDelay         = 0.3f;
    [SerializeField] private float novaHomingActivateDelay = 0.5f;
    #endregion

    #region 패턴 2-2: 바운스 레이저
    [Header("페이즈 2: 바운스 레이저")]
    [SerializeField] private int   bounceLaserCount      = 8;
    [SerializeField] private float bounceLaserSpeed      = 12f;
    [SerializeField] private int   bounceLaserMaxBounces = 2;
    [SerializeField] private float bounceLaserCooldown   = 3f;
    #endregion

    #region 패턴 2-BG: 아이시클 레인 (백그라운드)
    [Header("페이즈 2: 아이시클 레인 (백그라운드)")]
    [SerializeField] private float icicleRainInterval = 0.9f;
    [SerializeField] private float icicleRainRadius   = 3f;
    [SerializeField] private float slowPuddleDuration = 2f;
    #endregion

    // 스펠카드 연출 & BGM 변수들 전부 삭제 (BossData 로 이관)

    #region 레퍼런스 (프리팹)
    [Header("레퍼런스")]
    [SerializeField] private GameObject iceBulletPrefab;
    [SerializeField] private GameObject bounceLaserPrefab; // 2페이즈 레이저 전용
    [SerializeField] private GameObject warningCirclePrefab;
    [SerializeField] private GameObject slowPuddlePrefab;
    #endregion

    #endregion // Inspector 변수

    #region ══ 내부 상태 ══════════════════════════════════════════════

    private bool     phaseTransitioning = false;
    private int      lastPatternIndex   = -1;
    private Animator anim;

    // 보스방 중앙 좌표 (RoomController.roomCenter에서 자동으로 받아옴)
    private Vector2 roomCenter;

    // 이동 — 측면 드리프트
    private Vector2 lateralDrift          = Vector2.zero;
    private float   lateralTimer          = 0f;
    private float   lateralChangeInterval = 1.5f;

    // 2페이즈 무작위 배회 (Wander) 용
    private Vector2 phase2TargetPos;
    private float   phase2MoveTimer = 0f;

    // 코루틴 핸들
    private Coroutine bossLoopCoroutine;
    private Coroutine backgroundCoroutine;
    private Coroutine phase2PatternCoroutine;

    // 생성된 오브젝트 추적 (예고 원·얼음 기둥 — 페이즈 전환 시 정리)
    private readonly List<GameObject> spawnedObjects = new List<GameObject>();

    #endregion

    #region ══ 초기화 & 종료 ══════════════════════════════════════════

    protected override void Start()
    {
        InitBoss();
        anim = GetComponent<Animator>();

        bossLoopCoroutine = StartCoroutine(BossLoop());

        // 보스방 입장 시점에 생성되므로, 이 위치가 현재 방의 중앙(기준점)이 됩니다.
        // 기존 FindObjectOfType는 다른 방(시작방 등)을 찾을 위험이 있어 제거.
        roomCenter = transform.position;
        phase2TargetPos = roomCenter;
    }

    protected override void Die()
    {
        if (isDead) return;

        if (bossLoopCoroutine      != null) StopCoroutine(bossLoopCoroutine);
        if (backgroundCoroutine    != null) StopCoroutine(backgroundCoroutine);
        if (phase2PatternCoroutine != null) StopCoroutine(phase2PatternCoroutine);
        StopAllCoroutines();

        CleanupSpawnedObjects();
        rb.linearVelocity = Vector2.zero;

        Debug.Log("치르노 격파!");
        base.Die();
    }

    private void CleanupSpawnedObjects()
    {
        foreach (GameObject obj in spawnedObjects)
            if (obj != null) Destroy(obj);
        spawnedObjects.Clear();
    }

    #endregion

    #region ══ 이동 시스템 ════════════════════════════════════════════

    protected override void HandleMovement()
    {
        if (phaseTransitioning) return;
        UpdateMovement();
        UpdateAnimator();
    }

    private void UpdateMovement()
    {
        float   speed    = (currentPhase == 2) ? phase2MoveSpeed : moveSpeed;
        Vector2 desired  = Vector2.zero;
        
        if (isExecutingPattern && currentPhase == 1)
        {
            desired = Vector2.zero;  // 1페이즈 패턴 실행 중: 정지
        }
        else if (currentPhase == 2)
        {
            // 2페이즈: 중앙 멈춤 없이 방 안(중앙 반경 4)을 무작위로 계속 돌아다님
            phase2MoveTimer -= Time.deltaTime;
            if (phase2MoveTimer <= 0f || Vector2.Distance(transform.position, phase2TargetPos) < 1f)
            {
                phase2TargetPos = roomCenter + Random.insideUnitCircle * 4f;
                phase2MoveTimer = Random.Range(1.5f, 3f);
            }
            Vector2 toTarget = (phase2TargetPos - (Vector2)transform.position).normalized;
            desired = toTarget * speed;
        }
        else
        {
            // 1페이즈: 플레이어와 적정 거리 유지
            float   dist     = Vector2.Distance(transform.position, player.position);
            Vector2 toPlayer = ((Vector2)player.position - (Vector2)transform.position).normalized;

            if (dist < preferredDist - distDeadzone)
                desired = -toPlayer * speed;
            else if (dist > preferredDist + distDeadzone)
                desired = toPlayer * speed * 0.6f;
            else
            {
                UpdateLateralDrift(toPlayer);
                desired = lateralDrift * speed;
            }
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
        Vector2   avoidance = Vector2.zero;
        int       wallMask  = LayerMask.GetMask("Wall");
        Vector2[] dirs      = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };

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

    #endregion

    #region ══ 페이즈 관리 (BossLoop / CheckPhase / EnterPhase2) ══════

    protected override IEnumerator BossLoop()
    {
        yield return new WaitForSeconds(2f);

        while (!isDead && currentPhase == 1)
        {
            isExecutingPattern = true;

            int next         = PickPattern(3, lastPatternIndex);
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
        // currentPhase == 2가 되면 자연스럽게 루프 종료
        // Phase 2는 CheckPhase → EnterPhase2 코루틴에서 처리
    }

    protected override void CheckPhase()
    {
        if (currentPhase == 1 && currentHP <= maxHP * phase2HPRatio && !phaseTransitioning)
            StartCoroutine(EnterPhase2());
    }

    private IEnumerator EnterPhase2()
    {
        phaseTransitioning = true;
        
        // 페이즈 변경 이벤트를 발송 (이를 수신한 RoomController가 컷씬을 재생함)
        ChangePhase(2);

        if (bossLoopCoroutine   != null) StopCoroutine(bossLoopCoroutine);
        if (backgroundCoroutine != null) StopCoroutine(backgroundCoroutine);
        CleanupSpawnedObjects();

        rb.linearVelocity  = Vector2.zero;
        isExecutingPattern = false;

        Debug.Log("스펠카드 발동! 컷씬 대기 중...");

        // RoomController가 발생시킨 외부 컷씬 연출이 끝날 때까지 대기
        while (GameDirector.Instance != null && GameDirector.Instance.IsCutscenePlaying)
            yield return null;

        phaseTransitioning = false;

        if (currentHP <= 0) { Die(); yield break; }

        backgroundCoroutine    = StartCoroutine(Phase2_IcicleRain_Background());
        phase2PatternCoroutine = StartCoroutine(Phase2PatternLoop());

        yield return phase2PatternCoroutine;

        if (backgroundCoroutine != null) StopCoroutine(backgroundCoroutine);
    }

    private IEnumerator Phase2PatternLoop()
    {
        while (!isDead && currentPhase == 2)
        {
            isExecutingPattern = true;
            yield return StartCoroutine(Phase2_FreezeNova());
            isExecutingPattern = false;
            yield return new WaitForSeconds(novaCooldown);

            if (isDead) yield break;
        }
    }

    #endregion

    #region ══ 페이즈 1 패턴 ═════════════════════════════════════════

    #region 패턴 1-1: 아이시클 폴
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
        yield return new WaitForSeconds(icicleWarningTime);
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

        // 2. 얼음 기둥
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
    #endregion

    #region 패턴 1-2: 프리즈 볼트
    private IEnumerator Pattern1_FreezeBolt()
    {
        Debug.Log("프리즈 볼트");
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
    #endregion

    #region 패턴 1-3: 프리즈 버스트
    /// <summary>플레이어 방향 부채꼴 탄막을 N회 연속 발사. 각 버스트마다 플레이어 위치를 재조준.</summary>
    private IEnumerator Pattern1_FreezeBurst()
    {
        Debug.Log("프리즈 버스트");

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
    #endregion

    #endregion // 페이즈 1 패턴

    #region ══ 페이즈 2 패턴 ═════════════════════════════════════════

    #region 패턴 2-1: 프리즈 노바 (+ 추격탄)
    private IEnumerator Phase2_FreezeNova()
    {
        Debug.Log("프리즈 노바");

        var   novaBullets       = new List<(Rigidbody2D rb, Vector2 vel)>();
        float novaBulletLifetime = novaFreezeDelay + novaFrozenDuration + novaHomingDelay
                                   + (novaHomingBurstCount * novaHomingInterval) + 2f;

        for (int layer = 0; layer < novaLayers; layer++)
        {
            for (int i = 0; i < novaBulletsPerLayer; i++)
            {
                float      angle = (i * (360f / novaBulletsPerLayer)) + (layer * novaLayerAngleOffset);
                float      speed = novaBaseSpeed + (layer * novaSpeedPerLayer);
                GameObject b     = FireBullet(angle, speed);

                if (b != null && b.TryGetComponent<Rigidbody2D>(out var brb))
                {
                    if (b.TryGetComponent<EnemyBullet>(out var eb))
                        eb.lifetime = novaBulletLifetime;
                    novaBullets.Add((brb, brb.linearVelocity));
                }
            }
            yield return new WaitForSeconds(novaLayerDelay);
        }

        // 탄막 정지
        yield return new WaitForSeconds(novaFreezeDelay);

        foreach (var (brb, _) in novaBullets)
            if (brb != null && brb.gameObject != null)
                brb.linearVelocity = Vector2.zero;

        // 탄막 재가동
        yield return new WaitForSeconds(novaFrozenDuration);

        foreach (var (brb, vel) in novaBullets)
            if (brb != null && brb.gameObject != null)
                brb.linearVelocity = vel;

        // 추격탄 버스트
        yield return new WaitForSeconds(novaHomingDelay);
        yield return StartCoroutine(FireHomingBurst());
    }

    /// <summary>산탄처럼 퍼지며 발사 → 각 탄이 플레이어를 향해 선회 추적</summary>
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
    #endregion

    #region 패턴 2-BG: 아이시클 레인 (백그라운드)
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
    #endregion

    #endregion // 페이즈 2 패턴

    #region ══ 유틸리티 ══════════════════════════════════════════════

    /// <summary>보스 위치에서 iceBulletPrefab 기본 탄 발사 (편의 래핑)</summary>
    private GameObject FireBullet(float angle, float speed)
        => base.FireBullet(iceBulletPrefab, transform.position, angle, speed);

    /// <summary>직전에 사용한 패턴과 다른 패턴을 무작위 선택</summary>
    private int PickPattern(int count, int exclude)
    {
        if (count <= 1) return 0;
        int next;
        do { next = Random.Range(0, count); } while (next == exclude);
        return next;
    }

    private void Track(GameObject obj)   { if (obj != null) spawnedObjects.Add(obj); }
    private void Untrack(GameObject obj) { if (obj != null) spawnedObjects.Remove(obj); }

    #endregion

    #region ══ Gizmos (에디터 전용) ═══════════════════════════════════

    void OnDrawGizmosSelected()
    {
        Vector3 pos = transform.position;

        // 선호 거리
        Gizmos.color = new Color(0f, 0.5f, 1f, 0.6f);
        Gizmos.DrawWireSphere(pos, preferredDist);

        // 데드존 안쪽 경계
        Gizmos.color = new Color(0.3f, 0.9f, 1f, 0.35f);
        Gizmos.DrawWireSphere(pos, Mathf.Max(0f, preferredDist - distDeadzone));

        // 데드존 바깥 경계
        Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.25f);
        Gizmos.DrawWireSphere(pos, preferredDist + distDeadzone);

        // 벽 감지 반경
        Gizmos.color = new Color(1f, 0.4f, 0f, 0.7f);
        Gizmos.DrawWireSphere(pos, wallAvoidRadius);

        // 4방향 Ray
        Vector2[] rayDirs = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
        for (int i = 0; i < rayDirs.Length; i++)
        {
            Vector2 dir = rayDirs[i];
            Vector3 end = pos + (Vector3)(dir * wallAvoidRadius);

            if (Application.isPlaying)
            {
                int          wallMask = LayerMask.GetMask("Wall");
                RaycastHit2D hit      = Physics2D.Raycast(pos, dir, wallAvoidRadius, wallMask);
                if (hit.collider != null)
                {
                    Gizmos.color = Color.yellow;
                    Gizmos.DrawLine(pos, (Vector3)hit.point);
                    Gizmos.DrawWireSphere((Vector3)hit.point, 0.12f);
                    Gizmos.color = new Color(1f, 0.2f, 0f, 0.3f);
                    Gizmos.DrawLine((Vector3)hit.point, end);
                }
                else
                {
                    Gizmos.color = new Color(1f, 0.5f, 0.1f, 0.5f);
                    Gizmos.DrawLine(pos, end);
                }
            }
            else
            {
                Gizmos.color = new Color(1f, 0.5f, 0.1f, 0.5f);
                Gizmos.DrawLine(pos, end);
            }
        }
    }

    #endregion
}
