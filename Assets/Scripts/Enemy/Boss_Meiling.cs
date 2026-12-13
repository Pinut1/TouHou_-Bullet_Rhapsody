using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 홍 메이링 「화려한 대륙의 문지기」 — 홍마관 3면 보스
///
/// ── 전투 흐름 ─────────────────────────────────────────────
/// 노멀 구간  (maxHP 소진 시 스펠카드 0 발동)
///   - 무지개 고리: 일곱 색 탄으로 된 고리를 엇갈려 3번
///   - 기공장: 잠깐 기를 모았다가(경고) 플레이어 쪽으로 큰 탄 부채꼴 + 뒤따르는 작은 탄
///
/// 스펠카드 0 「화부 「방화현란」」
///   - 꽃잎 6장: 탄이 퍼졌다가 멈추고, 꽃잎 모양으로 방향을 틀어 다시 날아간다
///   - spellCards[0].spellCardHP 소진 시 격파
///
/// 노멀 구간 2 (격파 후, 속도 상승 + 돌진 발차기 추가)
///   - 돌진 발차기: 경고선 뒤 플레이어 쪽으로 돌진, 지나간 자리에 탄을 흘리고 잠시 뒤 양옆으로 퍼진다
///
/// 스펠카드 1 「채부 「극채태풍」」
///   - 서로 반대로 도는 무지개 나선 2줄 + 주기적인 큰 탄 고리
///   - spellCards[1].spellCardHP 소진 시 격파 → 사망
///
/// ── 탄 ───────────────────────────────────────────────────
/// rainbowBullets / orbBullets: 빨주노초하파보 순서의 프리팹 배열 (Tools > Meiling > Build Assets가 채움)
/// </summary>
public class Boss_Meiling : Boss
{
    [Header("이동")]
    [SerializeField] private float preferredDist = 3.5f;
    [SerializeField] private float distDeadzone  = 1f;

    [Header("패턴 공통")]
    [SerializeField] private float patternCooldown = 1.5f;
    [SerializeField] private float phase2SpeedMult = 1.3f;

    [Header("패턴 1: 무지개 고리")]
    [SerializeField] private int   ringCount        = 28;
    [SerializeField] private float ringSpeed        = 3.2f;
    [SerializeField] private int   ringWaveCount    = 3;
    [SerializeField] private float ringWaveInterval = 0.6f;

    [Header("패턴 2: 기공장")]
    [SerializeField] private float palmChargeTime   = 0.5f;
    [SerializeField] private int   palmOrbCount     = 5;
    [SerializeField] private float palmSpread       = 40f;
    [SerializeField] private float palmOrbSpeed     = 4.5f;
    [SerializeField] private int   palmTrailCount   = 8;
    [SerializeField] private float palmTrailSpeed   = 6f;
    [SerializeField] private float palmTrailInterval = 0.05f;

    [Header("패턴 3: 돌진 발차기 (노멀 2구간)")]
    [SerializeField] private float dashWarnTime    = 0.6f;
    [SerializeField] private float dashDistance    = 6f;
    [SerializeField] private float dashTime        = 0.35f;
    [SerializeField] private float dashDropInterval = 0.04f;
    [SerializeField] private float dashBurstDelay  = 0.5f;
    [SerializeField] private float dashBurstSpeed  = 2.8f;

    [Header("스펠카드 0: 방화현란")]
    [SerializeField] private int   flowerPetals     = 6;
    [SerializeField] private int   flowerPerPetal   = 7;
    [SerializeField] private float flowerOutSpeed   = 5f;
    [SerializeField] private float flowerStopTime   = 0.45f;
    [SerializeField] private float flowerHoldTime   = 0.35f;
    [SerializeField] private float flowerTurn       = 50f;
    [SerializeField] private float flowerSecondSpeed = 2.6f;
    [SerializeField] private float flowerWaveInterval = 1.6f;
    [SerializeField] private int   flowerWaveCount  = 5;

    [Header("스펠카드 1: 극채태풍")]
    [SerializeField] private float typhoonDuration   = 6f;
    [SerializeField] private float typhoonInterval   = 0.05f;
    [SerializeField] private float typhoonAngleStep  = 13f;
    [SerializeField] private float typhoonSpeed      = 3.6f;
    [SerializeField] private float typhoonOrbInterval = 1.5f;
    [SerializeField] private int   typhoonOrbCount   = 14;
    [SerializeField] private float typhoonOrbSpeed   = 2.4f;

    [Header("탄막 프리팹 (빨주노초하파보)")]
    [SerializeField] private GameObject[] rainbowBullets;
    [SerializeField] private GameObject[] orbBullets;
    [SerializeField] private GameObject   warningCirclePrefab;

    private bool isPhase2Normal = false;
    private bool isDashing      = false;
    private BossBGMController bgm;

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

        // 방 등록은 스폰한 RoomController가 한다 — 여기서 FindFirstObjectByType로 찾으면 보스방이 아닌 방이 잡혀 함께 클리어될 수 있다

        // 마지막에 base.Start() 호출 — 모든 초기화 완료 후 BossLoop 시작 보장
        base.Start();
    }

    // ── 노멀 패턴 루프 ──────────────────────────────────────
    protected override IEnumerator BossLoop()
    {
        yield return StartCoroutine(EntranceAndDialogue());
        yield return new WaitForSeconds(1.2f);

        int last = -1;
        while (!isDead)
        {
            if (isSpellActive) { yield return null; continue; }

            isExecutingPattern = true;

            int next = PickPattern(isPhase2Normal ? 3 : 2, last);
            last = next;
            switch (next)
            {
                case 0: yield return StartCoroutine(Pattern_RainbowRing()); break;
                case 1: yield return StartCoroutine(Pattern_Palm());        break;
                case 2: yield return StartCoroutine(Pattern_DashKick());    break;
            }

            isExecutingPattern = false;
            yield return new WaitForSeconds(patternCooldown / (isPhase2Normal ? phase2SpeedMult : 1f));
        }
    }

    protected override IEnumerator EntranceSequence()
    {
        yield return new WaitForSecondsRealtime(0.3f);
    }

    protected override IEnumerator ExecuteSpellCard(int index)
    {
        // isSpellActive가 false가 될 때까지 (= HP 0 격파될 때까지) 패턴 반복
        while (isSpellActive && !isDead)
        {
            switch (index)
            {
                case 0: yield return StartCoroutine(SpellCard0_GorgeousFlower()); break;
                case 1: yield return StartCoroutine(SpellCard1_Typhoon());        break;
                default: yield return null; break;
            }
        }
    }

    protected override void OnSpellCardEnd(int index)
    {
        if (index == 0)
        {
            isPhase2Normal = true;
            Debug.Log("[Boss_Meiling] 스펠카드 0 격파 → 노멀 2구간 진입 (돌진 발차기 추가)");
        }
    }

    // ── 노멀 패턴 ───────────────────────────────────────────
    private IEnumerator Pattern_RainbowRing()
    {
        float speedMult = isPhase2Normal ? phase2SpeedMult : 1f;

        for (int wave = 0; wave < ringWaveCount; wave++)
        {
            if (isDead) yield break;

            float offset = wave * (360f / ringCount / 2f);
            for (int i = 0; i < ringCount; i++)
                FireRainbow(i % RainbowLength, i * (360f / ringCount) + offset, ringSpeed * speedMult);

            yield return new WaitForSeconds(ringWaveInterval);
        }
    }

    private IEnumerator Pattern_Palm()
    {
        if (player == null) yield break;
        float speedMult = isPhase2Normal ? phase2SpeedMult : 1f;

        // 기 모으기 — 보스 발밑 경고
        GameObject warning = SpawnWarning(transform.position);
        yield return new WaitForSeconds(palmChargeTime);
        if (warning != null) Destroy(warning);
        if (isDead || player == null) yield break;

        float aim = AngleToPlayer();
        for (int i = 0; i < palmOrbCount; i++)
        {
            float angle = aim + (i - (palmOrbCount - 1) / 2f) * (palmSpread / Mathf.Max(1, palmOrbCount - 1));
            FireOrb(i % RainbowLength, angle, palmOrbSpeed * speedMult);
        }

        // 가운데 줄을 따라 작은 탄이 빠르게 뒤따른다
        for (int i = 0; i < palmTrailCount; i++)
        {
            if (isDead) yield break;
            FireRainbow(i % RainbowLength, aim, palmTrailSpeed * speedMult);
            yield return new WaitForSeconds(palmTrailInterval);
        }
    }

    private IEnumerator Pattern_DashKick()
    {
        if (player == null) yield break;

        Vector2 start = transform.position;
        Vector2 dir   = ((Vector2)player.position - start).normalized;
        Vector2 end   = start + dir * dashDistance;

        // 경고 — 돌진 경로 끝에 표시
        GameObject warning = SpawnWarning(end);
        yield return new WaitForSeconds(dashWarnTime);
        if (warning != null) Destroy(warning);
        if (isDead) yield break;

        // 벽을 넘지 않도록 물리 이동으로 돌진하고, 지나간 자리에 멈춘 탄을 남긴다
        isDashing = true;
        var dropped = new List<(GameObject bullet, int color)>();
        float elapsed = 0f, nextDrop = 0f;
        int color = 0;
        // 스펠카드가 시작되면(노멀 HP 0) 돌진을 멈춘다 — 컷신 뒤에 남은 돌진이 이어지지 않게
        while (elapsed < dashTime && !isDead && !isSpellActive)
        {
            rb.linearVelocity = dir * (dashDistance / dashTime);
            if (elapsed >= nextDrop)
            {
                var b = FireRainbow(color, 0f, 0f);
                if (b != null) dropped.Add((b, color));
                color = (color + 1) % RainbowLength;
                nextDrop += dashDropInterval;
            }
            elapsed += Time.deltaTime;
            yield return null;
        }
        rb.linearVelocity = Vector2.zero;
        isDashing = false;

        // 잠시 뒤 남은 탄이 돌진 방향의 양옆으로 퍼진다
        yield return new WaitForSeconds(dashBurstDelay);
        if (isSpellActive) yield break;
        float side = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90f;
        for (int i = 0; i < dropped.Count; i++)
            Relaunch(dropped[i].bullet, side + (i % 2 == 0 ? 0f : 180f), dashBurstSpeed);
    }

    // ── 스펠카드 0: 화부 「방화현란」 ───────────────────────
    // 꽃잎마다 탄이 바깥으로 퍼졌다 멈추고, 같은 방향으로 꺾여 다시 날아가 꽃잎 모양을 만든다
    private IEnumerator SpellCard0_GorgeousFlower()
    {
        float rotation = 0f;
        for (int wave = 0; wave < flowerWaveCount; wave++)
        {
            if (isDead || !isSpellActive) yield break;

            var petals = new List<(GameObject bullet, float angle)>();
            for (int p = 0; p < flowerPetals; p++)
            {
                float petalAngle = rotation + p * (360f / flowerPetals);
                for (int i = 0; i < flowerPerPetal; i++)
                {
                    // 꽃잎 하나 = 같은 방향, 속도만 다른 탄 여러 발 → 멈추면 한 줄로 늘어선다
                    float speed = flowerOutSpeed * (0.45f + 0.55f * i / Mathf.Max(1, flowerPerPetal - 1));
                    var b = FireRainbow(p % RainbowLength, petalAngle, speed, pierceWalls: true, lifetime: 12f);
                    if (b != null) petals.Add((b, petalAngle));
                }
            }

            yield return new WaitForSeconds(flowerStopTime);
            foreach (var (bullet, _) in petals) Relaunch(bullet, 0f, 0f);
            yield return new WaitForSeconds(flowerHoldTime);
            if (isDead || !isSpellActive) yield break;

            // 웨이브마다 꺾는 방향을 바꿔 시계·반시계 꽃잎이 번갈아 핀다
            float turn = wave % 2 == 0 ? flowerTurn : -flowerTurn;
            foreach (var (bullet, angle) in petals) Relaunch(bullet, angle + turn, flowerSecondSpeed);

            rotation += 360f / flowerPetals / 2f;
            yield return new WaitForSeconds(flowerWaveInterval);
        }
    }

    // ── 스펠카드 1: 채부 「극채태풍」 ───────────────────────
    private IEnumerator SpellCard1_Typhoon()
    {
        float elapsed = 0f, nextOrb = 0f;
        float angleA = 0f, angleB = 180f;
        int color = 0;

        while (elapsed < typhoonDuration)
        {
            if (isDead || !isSpellActive) yield break;

            FireRainbow(color, angleA, typhoonSpeed, pierceWalls: true, lifetime: 12f);
            FireRainbow((color + 3) % RainbowLength, angleB, typhoonSpeed, pierceWalls: true, lifetime: 12f);
            angleA += typhoonAngleStep;
            angleB -= typhoonAngleStep * 0.8f;
            color = (color + 1) % RainbowLength;

            if (elapsed >= nextOrb)
            {
                float offset = Random.Range(0f, 360f);
                for (int i = 0; i < typhoonOrbCount; i++)
                    FireOrb(i % RainbowLength, offset + i * (360f / typhoonOrbCount), typhoonOrbSpeed);
                nextOrb += typhoonOrbInterval;
            }

            yield return new WaitForSeconds(typhoonInterval);
            elapsed += typhoonInterval;
        }
    }

    // ── 이동 ────────────────────────────────────────────────
    protected override void HandleMovement()
    {
        if (isSpellActive || isDead || isDashing || player == null) return;

        float   dist     = Vector2.Distance(transform.position, player.position);
        Vector2 toPlayer = ((Vector2)player.position - (Vector2)transform.position).normalized;
        Vector2 desired  = Vector2.zero;

        // 문지기답게 거리를 좁혀 오고, 너무 붙으면 한 발 물러선다
        if (isExecutingPattern)
            desired = toPlayer * moveSpeed * 0.2f;
        else if (dist < preferredDist - distDeadzone)
            desired = -toPlayer * moveSpeed * 0.8f;
        else if (dist > preferredDist + distDeadzone)
            desired = toPlayer * moveSpeed;

        rb.AddForce((desired - rb.linearVelocity) * 10f);
    }

    protected override void Die()
    {
        if (isDead) return;
        bgm?.FadeOut();
        base.Die();
    }

    // ── 탄막 헬퍼 ───────────────────────────────────────────
    private int RainbowLength => rainbowBullets != null && rainbowBullets.Length > 0 ? rainbowBullets.Length : 1;

    private GameObject FireRainbow(int color, float angle, float speed, bool pierceWalls = false, float lifetime = 8f)
    {
        if (rainbowBullets == null || rainbowBullets.Length == 0) return null;
        return base.FireBullet(rainbowBullets[color % rainbowBullets.Length], transform.position, angle, speed, pierceWalls, lifetime);
    }

    private GameObject FireOrb(int color, float angle, float speed)
    {
        if (orbBullets == null || orbBullets.Length == 0) return null;
        return base.FireBullet(orbBullets[color % orbBullets.Length], transform.position, angle, speed);
    }

    // 이미 날아가는 탄의 방향·속도를 바꾼다 (풀로 돌아간 탄은 건드리지 않는다)
    private static void Relaunch(GameObject bullet, float angle, float speed)
    {
        if (bullet == null || !bullet.activeInHierarchy) return;
        if (!bullet.TryGetComponent<Rigidbody2D>(out var brb)) return;
        Quaternion rot = Quaternion.Euler(0, 0, angle);
        bullet.transform.rotation = rot;
        brb.linearVelocity = rot * Vector2.right * speed;
    }

    private GameObject SpawnWarning(Vector2 pos)
        => warningCirclePrefab != null ? Instantiate(warningCirclePrefab, pos, Quaternion.identity) : null;

    private float AngleToPlayer()
    {
        Vector2 d = (Vector2)player.position - (Vector2)transform.position;
        return Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
    }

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
        Gizmos.color = new Color(0.2f, 0.8f, 0.4f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, preferredDist);
    }
}
