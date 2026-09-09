using UnityEngine;
using System.Collections;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;

/// <summary>
/// 루미아 「어둠의 요괴」
///
/// ── 전투 흐름 ─────────────────────────────────────────────
/// 노멀 구간  (maxHP 소진 시 스펠카드 0 발동)
///   - 다크 스프레드
///   - 다크 커튼
///
/// 스펠카드 0 「어둠의 부호 「다크 사이드 오브 더 문」」
///   - 동심원 3레이어, 웨이브마다 전체 회전
///   - spellCards[0].spellCardHP 소진 시 격파
///
/// 노멀 구간 2 (격파 후, 속도 상승 + 나이트 레인 추가)
///   - maxHP 소진 시 스펠카드 1 발동
///
/// 스펠카드 1 「경계 「어둠과 빛의 나선」」
///   - 나선 2줄 + 역방향 소형 탄 + 방사형 8발
///   - spellCards[1].spellCardHP 소진 시 격파 → 사망
///
/// ── Inspector 설정 ────────────────────────────────────────
/// spellCards[0].spellCardName: 어둠의 부호 「다크 사이드 오브 더 문」
/// spellCards[1].spellCardName: 경계 「어둠과 빛의 나선」
/// </summary>
public class Boss_Rumia : Boss
{
    [Header("이동")]
    [SerializeField] private float preferredDist   = 4f;
    [SerializeField] private float distDeadzone    = 1.2f;
    [SerializeField] private float wallAvoidRadius = 1.5f;

    [Header("패턴 공통")]
    [SerializeField] private float patternCooldown = 1.8f;
    [SerializeField] private float phase2SpeedMult = 1.4f;

    [Header("패턴 1: 다크 스프레드")]
    [SerializeField] private int   spreadCount        = 8;
    [SerializeField] private float spreadBulletSpeed  = 3f;
    [SerializeField] private int   spreadWaveCount    = 2;
    [SerializeField] private float spreadWaveInterval = 0.8f;

    [Header("패턴 2: 다크 커튼")]
    [SerializeField] private int   lineCount           = 5;
    [SerializeField] private float lineSpacing         = 0.6f;
    [SerializeField] private int   curtainWaveCount    = 5;
    [SerializeField] private float curtainWaveInterval = 0.25f;
    [SerializeField] private float curtainBulletSpeed  = 5f;

    [Header("패턴 3: 나이트 레인")]
    [SerializeField] private int   rainCount       = 6;
    [SerializeField] private float rainRadius      = 2.5f;
    [SerializeField] private float rainInterval    = 0.5f;
    [SerializeField] private float rainWarningTime = 0.6f;
    [SerializeField] private float rainBulletSpeed = 5f;
    [SerializeField] private float rainFallHeight  = 4f;
    [SerializeField] private float rainBulletScale = 1f;

    [Header("스펠카드 0: 다크 사이드 오브 더 문")]
    [SerializeField] private int   moonLayers           = 3;
    [SerializeField] private int   moonBulletsPerLayer  = 8;
    [SerializeField] private float moonBaseSpeed        = 3f;
    [SerializeField] private float moonSpeedPerLayer    = 1f;
    [SerializeField] private float moonLayerAngleOffset = 22.5f;
    [SerializeField] private float moonLayerDelay       = 0.15f;
    [SerializeField] private int   moonWaveCount        = 6;
    [SerializeField] private float moonWaveInterval     = 1.8f;
    [SerializeField] private float moonWaveRotation     = 15f;

    [Header("스펠카드 1: 나선")]
    [SerializeField] private int   spiralBulletsPerArm = 20;
    [SerializeField] private float spiralAngleStep     = 18f;
    [SerializeField] private float spiralSpeedBase     = 4f;
    [SerializeField] private float spiralFireInterval  = 0.06f;

    [Header("스펠카드 1: 역방향 소형 탄")]
    [SerializeField] private int   scatterCount        = 16;
    [SerializeField] private float scatterSpeed        = 1.5f;
    [SerializeField] private float scatterAngleStep    = 22.5f;
    [SerializeField] private float scatterFireInterval = 0.1f;
    [SerializeField] private float scatterScale        = 0.6f;

    [Header("스펠카드 1: 방사형")]
    [SerializeField] private int   radialCount        = 8;
    [SerializeField] private float radialSpeed        = 6f;
    [SerializeField] private float radialFireDelay    = 0.5f;
    [SerializeField] private int   spell1WaveCount    = 4;
    [SerializeField] private float spell1WaveInterval = 2.5f;

    [Header("시야 제한 기믹")]
    [Tooltip("없으면 GlobalLight 태그로 자동 탐색")]
    [SerializeField] private Light2D globalLight;
    [SerializeField] private float   darkIntensity    = 0.15f;
    [SerializeField] private float   normalIntensity  = 1.0f;
    [SerializeField] private float   lightRestoreTime = 1.5f;

    [Header("탄막 프리팹")]
    [SerializeField] private GameObject darkBulletPrefab;
    [SerializeField] private GameObject moonBulletPrefab;
    [SerializeField] private GameObject spiralBulletPrefab;
    [SerializeField] private GameObject warningCirclePrefab;

    private bool isPhase2Normal = false;
    private BossBGMController bgm;
    private readonly List<GameObject> _ownedRainObjects = new();

    protected override void Start()
    {
        currentHP      = maxHP;
        rb             = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        player         = GameObject.FindWithTag("Player")?.transform;
        spriteRenderer = GetComponent<SpriteRenderer>();

        ApplyBossData();

        bgm = GetComponentInChildren<BossBGMController>();
        if (bgm == null) bgm = FindFirstObjectByType<BossBGMController>();
        if (bgm != null && bossData?.bossBGM != null)
            bgm.PlayBGM(bossData.bossBGM);

        if (globalLight == null)
        {
            var lightObj = GameObject.FindWithTag("GlobalLight");
            if (lightObj != null)
                globalLight = lightObj.GetComponent<Light2D>();
            else
                Debug.LogWarning("[Boss_Rumia] GlobalLight 태그 오브젝트를 찾을 수 없습니다.");
        }

        if (globalLight != null) globalLight.intensity = darkIntensity;
        else Debug.LogWarning("[Boss_Rumia] globalLight null — 시야 제한 기믹 동작 안 함.");

        PlayerLightController.Instance?.Enable();

        RoomController room = FindFirstObjectByType<RoomController>();
        if (room != null) room.RegisterBoss(this);

        // 마지막에 base.Start() 호출 — 모든 초기화 완료 후 BossLoop 시작 보장
        base.Start();
    }

    // ── 노멀 패턴 루프 ──────────────────────────────────────
    protected override IEnumerator BossLoop()
    {
        yield return StartCoroutine(EntranceAndDialogue());
        yield return new WaitForSeconds(1.5f);

        while (!isDead)
        {
            if (isSpellActive) { yield return null; continue; }

            isExecutingPattern = true;

            int patternCount = isPhase2Normal ? 3 : 2;
            int next = PickPattern(patternCount, -1);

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
        yield return new WaitForSecondsRealtime(0.3f);
    }

    // ── Boss.cs에서 호출 — 스펠카드별 패턴 위임 ────────────
    protected override IEnumerator ExecuteSpellCard(int index)
    {
        // isSpellActive가 false가 될 때까지 (= HP 0 격파될 때까지) 패턴 반복
        while (isSpellActive && !isDead)
        {
            switch (index)
            {
                case 0: yield return StartCoroutine(SpellCard0_DarkSideOfTheMoon()); break;
                case 1: yield return StartCoroutine(SpellCard1_SpiralOfDarkness());  break;
            }
        }
    }

    // ── 격파 후 콜백 ─────────────────────────────────────────
    protected override void OnSpellCardEnd(int index)
    {
        if (index == 0)
        {
            isPhase2Normal = true;
            Debug.Log("[Boss_Rumia] 스펠카드 0 격파 → 노멀 2구간 진입");
        }
    }

    // ── 스펠카드 0: 다크 사이드 오브 더 문 ──────────────────
    private IEnumerator SpellCard0_DarkSideOfTheMoon()
    {
        float globalRotation = 0f;

        for (int wave = 0; wave < moonWaveCount; wave++)
        {
            if (isDead || !isSpellActive) break;

            for (int layer = 0; layer < moonLayers; layer++)
            {
                if (isDead || !isSpellActive) break;

                float speed       = moonBaseSpeed + layer * moonSpeedPerLayer;
                float angleOffset = layer * moonLayerAngleOffset + globalRotation;

                for (int i = 0; i < moonBulletsPerLayer; i++)
                {
                    float angle = i * (360f / moonBulletsPerLayer) + angleOffset;
                    FireMoon(angle, speed);
                }

                yield return new WaitForSeconds(moonLayerDelay);
            }

            globalRotation += moonWaveRotation;
            yield return new WaitForSeconds(moonWaveInterval);
        }
    }

    // ── 스펠카드 1: 어둠과 빛의 나선 ────────────────────────
    private IEnumerator SpellCard1_SpiralOfDarkness()
    {
        for (int wave = 0; wave < spell1WaveCount; wave++)
        {
            if (isDead || !isSpellActive) break;

            StartCoroutine(FireSpiralArm(clockwise: true));
            StartCoroutine(FireSpiralArm(clockwise: false));
            StartCoroutine(FireCounterScatter());

            yield return new WaitForSeconds(radialFireDelay);
            if (!isDead && isSpellActive) FireRadial();

            yield return new WaitForSeconds(spell1WaveInterval - radialFireDelay);
        }
    }

    private IEnumerator FireSpiralArm(bool clockwise)
    {
        float currentAngle = 0f;
        float direction    = clockwise ? 1f : -1f;

        for (int i = 0; i < spiralBulletsPerArm; i++)
        {
            if (isDead || !isSpellActive) yield break;
            FireSpiral(currentAngle, spiralSpeedBase);
            currentAngle += spiralAngleStep * direction;
            yield return new WaitForSeconds(spiralFireInterval);
        }
    }

    private IEnumerator FireCounterScatter()
    {
        float currentAngle = 0f;

        for (int i = 0; i < scatterCount; i++)
        {
            if (isDead || !isSpellActive) yield break;

            GameObject bullet = base.FireBullet(
                spiralBulletPrefab, transform.position, -currentAngle, scatterSpeed,
                pierceWalls: true, lifetime: 15f);

            if (bullet != null)
                bullet.transform.localScale = Vector3.one * scatterScale;

            currentAngle += scatterAngleStep;
            yield return new WaitForSeconds(scatterFireInterval);
        }
    }

    private void FireRadial()
    {
        for (int i = 0; i < radialCount; i++)
            FireSpiral(i * (360f / radialCount), radialSpeed);
    }

    // ── 노멀 패턴 ───────────────────────────────────────────
    private IEnumerator Pattern_DarkSpread()
    {
        float speedMult = isPhase2Normal ? phase2SpeedMult : 1f;

        for (int wave = 0; wave < spreadWaveCount; wave++)
        {
            if (isDead) yield break;

            float offset = wave % 2 == 0 ? 0f : 360f / spreadCount / 2f;
            for (int i = 0; i < spreadCount; i++)
                FireDark(i * (360f / spreadCount) + offset, spreadBulletSpeed * speedMult);

            yield return new WaitForSeconds(spreadWaveInterval);
        }
    }

    private IEnumerator Pattern_DarkCurtain()
    {
        if (player == null) yield break;

        float   speedMult = isPhase2Normal ? phase2SpeedMult : 1f;
        Vector2 toPlayer  = ((Vector2)player.position - (Vector2)transform.position).normalized;
        Vector2 perp      = new Vector2(-toPlayer.y, toPlayer.x);
        float   angle     = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;

        for (int wave = 0; wave < curtainWaveCount; wave++)
        {
            if (isDead) yield break;

            for (int i = 0; i < lineCount; i++)
            {
                float   offset   = (i - (lineCount - 1) / 2f) * lineSpacing;
                Vector2 spawnPos = (Vector2)transform.position + perp * offset;
                base.FireBullet(darkBulletPrefab, spawnPos, angle, curtainBulletSpeed * speedMult);
            }

            yield return new WaitForSeconds(curtainWaveInterval);
        }
    }

    private IEnumerator Pattern_NightRain()
    {
        for (int i = 0; i < rainCount; i++)
        {
            if (player == null || isDead) yield break;
            StartCoroutine(RainStrike(
                (Vector2)player.position + Random.insideUnitCircle * rainRadius));
            yield return new WaitForSeconds(rainInterval);
        }
    }

    private IEnumerator RainStrike(Vector2 pos)
    {
        GameObject warning = null;
        if (warningCirclePrefab != null)
        {
            warning = Instantiate(warningCirclePrefab, pos, Quaternion.identity);
            _ownedRainObjects.Add(warning);
        }

        yield return new WaitForSeconds(rainWarningTime);
        ReleaseOwnedRainObject(warning);
        if (isDead) yield break;

        if (darkBulletPrefab != null)
        {
            Vector2    spawnPos = pos + Vector2.up * rainFallHeight;
            GameObject bullet   = Instantiate(darkBulletPrefab, spawnPos, Quaternion.identity);
            _ownedRainObjects.Add(bullet);
            bullet.transform.localScale = Vector3.one * rainBulletScale;

            if (bullet.TryGetComponent<Rigidbody2D>(out var rbb))
                rbb.linearVelocity = Vector2.down * rainBulletSpeed;
            if (bullet.TryGetComponent<EnemyBullet>(out var eb))
                eb.ignoreWalls = true;

            yield return new WaitForSeconds(rainFallHeight / rainBulletSpeed);
            ReleaseOwnedRainObject(bullet);
        }
    }

    private void ReleaseOwnedRainObject(GameObject ownedObject)
    {
        if (ownedObject == null) return;
        _ownedRainObjects.Remove(ownedObject);
        Destroy(ownedObject);
    }

    private void DestroyOwnedRainObjects()
    {
        foreach (GameObject ownedObject in _ownedRainObjects)
            if (ownedObject != null) Destroy(ownedObject);
        _ownedRainObjects.Clear();
    }

    // ── 이동 ────────────────────────────────────────────────
    protected override void HandleMovement()
    {
        if (isSpellActive || isDead || player == null) return;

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

    protected override void StopOwnedCombatOnDeath()
    {
        bgm?.FadeOut();
        DestroyOwnedRainObjects();
    }

    protected override IEnumerator OnDeathPresentation()
    {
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

        PlayerLightController.Instance?.Disable();
        yield return base.OnDeathPresentation();
    }

    // ── 탄막 발사 래퍼 ──────────────────────────────────────
    private void FireDark(float angle, float speed)
        => base.FireBullet(darkBulletPrefab, transform.position, angle, speed);

    // 다크 사이드 오브 더 문 동심원 — 벽 관통 + 긴 수명 (6웨이브 1.8s 간격 ~11s 누적)
    private void FireMoon(float angle, float speed)
        => base.FireBullet(moonBulletPrefab, transform.position, angle, speed,
                           pierceWalls: true, lifetime: 15f);

    // 나선 — 벽 관통 + 긴 수명 (회전 팔이 오래 유지되어야 포메이션 성립)
    private void FireSpiral(float angle, float speed)
        => base.FireBullet(spiralBulletPrefab, transform.position, angle, speed,
                           pierceWalls: true, lifetime: 15f);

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
