using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 대요정 「치르노의 소꿉친구」 — 스테이지 2 보스
///
/// ── 전투 흐름 ────────────────────────────────────────────────
/// 노멀 구간
///   - 요정 소환 : 방 가장자리 2마리 소환, 생존 중 탄막 밀도 ↑
///   - 네이처 스파크 : 플레이어 방향 60도 부채꼴 7발
///   - 루미너스 체이스 : 약하게 유도되는 빛 구체 2발
///
/// 스펠카드 0 「요정「스타 오브 더 이너 문」」
///   - 8방향 방사탄을 회전하며 연사
///   - 요정 3마리 소환 → 생존 수에 비례해 회전 속도 증가
///   - 요정 처치 → 안전지대 넓어짐
///
/// 스펠카드 1 「우정「프리즘 서클」」
///   - 대요정 주변 삼각형 포메이션에 요정 3마리 고정 소환
///   - 각 요정이 자기 방향으로 3갈래 탄막 발사
///   - 대요정은 원형 방사탄 추가
///   - 요정 처치 → 해당 방향 안전지대 생성
///
/// 스펠카드 2 「요정부「루미너스 스톰」」
///   - 바깥 고리의 탄막이 2초 동안 대요정에게 수렴
///   - 중심에서 전방향 폭발 후 1.5초 공격 기회
///
/// ── HP 권장 (Inspector 세팅) ───────────────────────────────
///   maxHP               : 250   (2면 기준, 치르노보다 살짝 낮음)
///   spellCards[0].HP    : 300   (스타 오브 더 이너 문)
///   spellCards[1].HP    : 350   (프리즘 서클)
///   spellCards[2].HP    : 350   (루미너스 스톰, 비교 검증용)
///
/// ── Inspector 설정 ─────────────────────────────────────────
/// spellCards[0]: 요정「스타 오브 더 이너 문」
/// spellCards[1]: 우정「프리즘 서클」
/// spellCards[2]: 요정부「루미너스 스톰」
/// fairyPrefab: Nomal_Enemy_01 프리팹
/// bulletPrefab: Enemy_Purple_Bullet_01 프리팹
/// </summary>
public class Boss_Daiyousei : Boss
{
    // ─────────────────────────────────────────────
    //  Inspector — 이동
    // ─────────────────────────────────────────────
    [Header("이동")]
    [SerializeField] private float preferredDist    = 4.5f;
    [SerializeField] private float distDeadzone     = 1.5f;
    [SerializeField] private float wallAvoidRadius  = 1.5f;

    // ─────────────────────────────────────────────
    //  Inspector — 패턴 공통
    // ─────────────────────────────────────────────
    [Header("패턴 공통")]
    [SerializeField] private float patternCooldown  = 1.5f;

    // ─────────────────────────────────────────────
    //  Inspector — 노멀 패턴 1: 요정 소환
    // ─────────────────────────────────────────────
    [Header("노멀 패턴 1: 요정 소환")]
    [SerializeField] private int   summonCount         = 2;       // 소환 수
    [SerializeField] private float summonRadius        = 3.5f;    // 보스 기준 소환 반경
    [SerializeField] private int   summonShotCount     = 3;       // 소환 후 산탄 발수 (기본)
    [SerializeField] private int   summonShotBonusPerFairy = 1;   // 요정 1마리당 추가 발수
    [SerializeField] private float summonShotSpread    = 45f;
    [SerializeField] private float summonShotSpeed     = 4f;
    [SerializeField] private float summonShotInterval  = 0.3f;

    // ─────────────────────────────────────────────
    //  Inspector — 노멀 패턴 2: 네이처 스파크
    // ─────────────────────────────────────────────
    [Header("노멀 패턴 2: 네이처 스파크")]
    [SerializeField] private int   natureSparkCount    = 7;
    [SerializeField] private float natureSparkSpread   = 60f;
    [SerializeField] private float natureSparkSpeed    = 5f;
    [SerializeField] private float natureSparkInterval = 2f;

    // ─────────────────────────────────────────────
    //  Inspector — 노멀 패턴 3: 루미너스 체이스
    // ─────────────────────────────────────────────
    [Header("노멀 패턴 3: 루미너스 체이스")]
    [SerializeField] private int   chaseBulletCount    = 2;
    [SerializeField] private float chaseLaunchSpread   = 35f;
    [SerializeField] private float chaseLaunchSpeed    = 3f;
    [SerializeField] private float chaseHomingSpeed    = 4.5f;
    [SerializeField] private float chaseHomingDelay    = 0.6f;
    [SerializeField] private float chaseLifetime       = 3f;

    // ─────────────────────────────────────────────
    //  Inspector — 스펠카드 0: 스타 오브 더 이너 문
    // ─────────────────────────────────────────────
    [Header("스펠카드 0: 스타 오브 더 이너 문")]
    [SerializeField] private int   starDirections      = 8;       // 방사 방향 수
    [SerializeField] private float starBulletSpeed     = 4.5f;
    [SerializeField] private float starFireInterval    = 0.7f;    // 한 사이클 발사 간격
    [SerializeField] private float starRotateBase      = 18f;     // 기본 회전각 (도/사이클)
    [SerializeField] private float starRotatePerFairy  = 12f;     // 요정 1마리당 추가 회전각
    [SerializeField] private int   sc0SummonCount      = 3;       // 소환 요정 수

    // ─────────────────────────────────────────────
    //  Inspector — 스펠카드 1: 프리즘 서클
    // ─────────────────────────────────────────────
    [Header("스펠카드 1: 프리즘 서클")]
    [SerializeField] private float prismFormationRadius = 2.5f;   // 삼각형 반경
    [SerializeField] private int   prismFairyShotCount  = 3;      // 각 요정 3갈래
    [SerializeField] private float prismFairyShotSpread = 50f;
    [SerializeField] private float prismFairyShotSpeed  = 4.5f;
    [SerializeField] private float prismFairyFireInterval = 1.0f;
    [SerializeField] private int   prismCenterRadial    = 8;      // 대요정 원형 탄 수
    [SerializeField] private float prismCenterSpeed     = 3.5f;
    [SerializeField] private float prismCenterFireInterval = 1.2f;

    // ─────────────────────────────────────────────
    //  Inspector — 스펠카드 2: 루미너스 스톰
    // ─────────────────────────────────────────────
    [Header("스펠카드 2: 루미너스 스톰")]
    [SerializeField] private int   stormBulletCount     = 16;
    [SerializeField] private float stormSpawnRadius     = 6f;
    [SerializeField] private float stormConvergeTime    = 2f;
    [SerializeField] private float stormExplosionSpeed  = 6f;
    [SerializeField] private float stormAttackWindow    = 1.5f;

    // ─────────────────────────────────────────────
    //  Inspector — 레퍼런스
    // ─────────────────────────────────────────────
    [Header("레퍼런스")]
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private GameObject fairyPrefab;   // Nomal_Enemy_01

    // ─────────────────────────────────────────────
    //  Private State
    // ─────────────────────────────────────────────
    private float _currentRotation = 0f;

    private readonly List<GameObject> _normalSummons = new();
    private readonly List<GameObject> _sc0Summons    = new();
    private readonly List<GameObject> _sc1Summons    = new();

    private BossBGMController _bgm;

    // ─────────────────────────────────────────────
    //  Start
    // ─────────────────────────────────────────────
    protected override void Start()
    {
        rb             = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        player         = GameObject.FindWithTag("Player")?.transform;
        spriteRenderer = GetComponent<SpriteRenderer>();

        ApplyBossData();

        _bgm = GetComponentInChildren<BossBGMController>();
        if (_bgm == null) _bgm = FindFirstObjectByType<BossBGMController>();
        if (_bgm != null && bossData?.bossBGM != null)
            _bgm.PlayBGM(bossData.bossBGM);

        RoomController room = FindFirstObjectByType<RoomController>();
        if (room != null) room.RegisterBoss(this);

        SetupDialogues();

        if (bulletPrefab == null)
            Debug.LogError("[Boss_Daiyousei] bulletPrefab 미할당");
        if (fairyPrefab == null)
            Debug.LogWarning("[Boss_Daiyousei] fairyPrefab 미할당 — 소환 패턴 동작 안 함");
        if (spellCards == null || spellCards.Length < 3)
            Debug.LogWarning("[Boss_Daiyousei] spellCards 배열 길이 < 3");

        base.Start();
    }

    // ─────────────────────────────────────────────
    //  대사 설정
    // ─────────────────────────────────────────────
    private void SetupDialogues()
    {
        // 입장 대사 — 캐릭터별 분기 (스프라이트는 BossRegistry Inspector에서 연결)
        var reisenEntrance = new DialogueLine[]
        {
            new() { speakerName = "대요정", position = CharacterPosition.Right, text = "여긴... 함부로 못 지나가요." },
            new() { speakerName = "레이센", position = CharacterPosition.Left,  text = "홍마관 관계자야?" },
            new() { speakerName = "대요정", position = CharacterPosition.Right, text = "아니에요... 하지만 치르노 언니를 위해..." },
            new() { speakerName = "레이센", position = CharacterPosition.Left,  text = "치르노? 아까 그 애?" },
            new() { speakerName = "대요정", position = CharacterPosition.Right, text = "언니를 괴롭힌 사람은 용서 못 해요!" },
            new() { speakerName = "레이센", position = CharacterPosition.Left,  text = "괴롭힌 게 아니라... 아, 됐어. 설명해봤자..." },
            new() { speakerName = "대요정", position = CharacterPosition.Right, text = "각오하세요!" },
        };
        var reimuEntrance = new DialogueLine[]
        {
            new() { speakerName = "대요정", position = CharacterPosition.Right, text = "무녀님... 왜 치르노 언니를..." },
            new() { speakerName = "레이무", position = CharacterPosition.Left,  text = "내가 뭘 어쨌다고?" },
            new() { speakerName = "대요정", position = CharacterPosition.Right, text = "또 괴롭혔잖아요! 언니가 울고 있었어요!" },
            new() { speakerName = "레이무", position = CharacterPosition.Left,  text = "울긴 뭘 울어... 멀쩡히 도망갔는데." },
            new() { speakerName = "대요정", position = CharacterPosition.Right, text = "거짓말! 언니 복수할 거예요!" },
            new() { speakerName = "레이무", position = CharacterPosition.Left,  text = "...요정들은 왜 이렇게 단순해." },
        };
        var marisaEntrance = new DialogueLine[]
        {
            new() { speakerName = "대요정", position = CharacterPosition.Right, text = "마리사님도... 치르노 편이 아니었나요..." },
            new() { speakerName = "마리사", position = CharacterPosition.Left,  text = "응? 나 치르노랑 친한데?" },
            new() { speakerName = "대요정", position = CharacterPosition.Right, text = "그런데 왜 싸웠어요!" },
            new() { speakerName = "마리사", position = CharacterPosition.Left,  text = "아, 그냥 가볍게 한 판 한 거야! 친구끼리 그럴 수 있잖아!" },
            new() { speakerName = "대요정", position = CharacterPosition.Right, text = "친구는 그런 거 안 해요!" },
            new() { speakerName = "마리사", position = CharacterPosition.Left,  text = "환상향에선 싸우는 게 인사야!" },
            new() { speakerName = "대요정", position = CharacterPosition.Right, text = "이상한 인사법이네요!" },
        };

        SetDialogueLines(new BossRegistry.CharacterDialogueSet[]
        {
            new() { character = GameData.CharacterType.Reisen, lines = reisenEntrance },
            new() { character = GameData.CharacterType.Reimu,  lines = reimuEntrance  },
            new() { character = GameData.CharacterType.Marisa, lines = marisaEntrance },
        }, reisenEntrance);

        // 격파 대사
        var reisenDefeat = new DialogueLine[]
        {
            new() { speakerName = "대요정", position = CharacterPosition.Right, text = "언니... 미안해요... 제가 약해서..." },
            new() { speakerName = "레이센", position = CharacterPosition.Left,  text = "...강했어. 그 마음만으로도 충분해." },
            new() { speakerName = "대요정", position = CharacterPosition.Right, text = "...비켜드릴게요. 하지만 언니한테 나쁜 짓 하면 안 돼요!" },
        };
        var reimuDefeat = new DialogueLine[]
        {
            new() { speakerName = "대요정", position = CharacterPosition.Right, text = "역시... 무녀님은 강하네요... 치르노 언니도 이길 수 없었던..." },
            new() { speakerName = "레이무", position = CharacterPosition.Left,  text = "...치르노도 잘 있어. 걱정 마." },
            new() { speakerName = "대요정", position = CharacterPosition.Right, text = "정말요...? 그럼... 통과해도 좋아요." },
        };
        var marisaDefeat = new DialogueLine[]
        {
            new() { speakerName = "대요정", position = CharacterPosition.Right, text = "마리사님은... 역시 치르노 언니의 친구답네요..." },
            new() { speakerName = "마리사", position = CharacterPosition.Left,  text = "당연하지! 치르노랑은 오랜 친구야~" },
            new() { speakerName = "대요정", position = CharacterPosition.Right, text = "...알겠어요. 통과하세요. 언니도 분명 마리사님을 응원할 거예요." },
        };

        SetDefeatDialogueLines(new BossRegistry.CharacterDialogueSet[]
        {
            new() { character = GameData.CharacterType.Reisen, lines = reisenDefeat },
            new() { character = GameData.CharacterType.Reimu,  lines = reimuDefeat  },
            new() { character = GameData.CharacterType.Marisa, lines = marisaDefeat },
        }, reisenDefeat);
    }

    // ─────────────────────────────────────────────
    //  이동 — 플레이어와 preferredDist 유지
    // ─────────────────────────────────────────────
    protected override void HandleMovement()
    {
        if (player == null || rb == null) return;

        // 루미너스 스톰의 수렴 중심과 공격 기회를 명확히 보이도록 시전 중에는 정지한다.
        if (isSpellActive && currentSpellIndex == 2)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 toPlayer = (Vector2)(player.position - transform.position);
        float dist       = toPlayer.magnitude;
        Vector2 dir      = toPlayer.normalized;

        Vector2 desiredVel = Vector2.zero;
        if (dist > preferredDist + distDeadzone)
            desiredVel = dir * moveSpeed;
        else if (dist < preferredDist - distDeadzone)
            desiredVel = -dir * moveSpeed;
        else
            desiredVel = Vector2.Perpendicular(dir).normalized * moveSpeed * 0.5f;

        desiredVel += WallAvoidance();
        rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, desiredVel, 0.15f);

        if (spriteRenderer != null)
            spriteRenderer.flipX = player.position.x < transform.position.x;
    }

    private Vector2 WallAvoidance()
    {
        Vector2 avoid = Vector2.zero;
        Vector2[] dirs = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
        foreach (var d in dirs)
        {
            var hit = Physics2D.Raycast(transform.position, d, wallAvoidRadius, LayerMask.GetMask("Wall"));
            if (hit.collider != null)
                avoid -= d * (wallAvoidRadius - hit.distance) / wallAvoidRadius;
        }
        return avoid * moveSpeed;
    }

    // ─────────────────────────────────────────────
    //  BossLoop — 노멀 패턴
    // ─────────────────────────────────────────────
    protected override IEnumerator BossLoop()
    {
        yield return StartCoroutine(EntranceAndDialogue());
        yield return new WaitForSeconds(1.5f);

        int lastPattern = -1;
        while (!isDead)
        {
            if (isSpellActive) { yield return null; continue; }

            isExecutingPattern = true;
            int next = PickPattern(3, lastPattern);
            switch (next)
            {
                case 0: yield return StartCoroutine(Pattern_SummonFairies()); break;
                case 1: yield return StartCoroutine(Pattern_NatureSpark());   break;
                case 2: yield return StartCoroutine(Pattern_LuminousChase()); break;
            }
            lastPattern = next;
            isExecutingPattern = false;
            yield return new WaitForSeconds(patternCooldown);
        }
    }

    // ─────────────────────────────────────────────
    //  노멀 패턴 1: 요정 소환 + 산탄
    // ─────────────────────────────────────────────
    private IEnumerator Pattern_SummonFairies()
    {
        // 가장자리 랜덤 위치에 요정 소환
        for (int i = 0; i < summonCount; i++)
        {
            float   angle = Random.Range(0f, 360f);
            Vector2 pos   = (Vector2)transform.position + new Vector2(
                Mathf.Cos(angle * Mathf.Deg2Rad),
                Mathf.Sin(angle * Mathf.Deg2Rad)) * summonRadius;

            var fairy = SummonEnemy(fairyPrefab, pos);
            if (fairy != null) _normalSummons.Add(fairy);
        }

        yield return new WaitForSeconds(0.5f);

        // 살아있는 요정 수에 비례해 탄 수 증가
        int aliveFairies = CountAlive(_normalSummons);
        int shots        = summonShotCount + aliveFairies * summonShotBonusPerFairy;

        for (int w = 0; w < shots; w++)
        {
            if (isDead || isSpellActive) yield break;
            FireSpread(3, summonShotSpread, summonShotSpeed);
            yield return new WaitForSeconds(summonShotInterval);
        }

        CleanDeadFromList(_normalSummons);
    }

    // ─────────────────────────────────────────────
    //  노멀 패턴 2: 네이처 스파크 (60도 부채꼴 7발)
    // ─────────────────────────────────────────────
    private IEnumerator Pattern_NatureSpark()
    {
        if (!isDead && !isSpellActive)
            FireSpread(natureSparkCount, natureSparkSpread, natureSparkSpeed);

        yield return new WaitForSeconds(natureSparkInterval);
    }

    // ─────────────────────────────────────────────
    //  노멀 패턴 3: 루미너스 체이스
    //  발사 후 잠시 지나 플레이어 방향으로 한 번만 꺾여 약한 유도를 표현한다.
    // ─────────────────────────────────────────────
    private IEnumerator Pattern_LuminousChase()
    {
        if (player == null || bulletPrefab == null) yield break;

        Vector2 toPlayer = ((Vector2)(player.position - transform.position)).normalized;
        float baseAngle  = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;
        float half       = chaseLaunchSpread * 0.5f;

        for (int i = 0; i < chaseBulletCount; i++)
        {
            if (isDead || isSpellActive) yield break;

            float angle = chaseBulletCount == 1
                ? baseAngle
                : baseAngle - half + i * (chaseLaunchSpread / (chaseBulletCount - 1));

            GameObject bullet = FireBullet(
                bulletPrefab,
                transform.position,
                angle,
                chaseLaunchSpeed,
                false,
                chaseLifetime);

            if (bullet != null && bullet.TryGetComponent<EnemyBullet>(out var enemyBullet))
            {
                enemyBullet.homingTarget        = player;
                enemyBullet.homingSpeed         = chaseHomingSpeed;
                enemyBullet.homingActivateDelay = chaseHomingDelay;
                enemyBullet.ActivateHoming();
            }
        }

        yield return new WaitForSeconds(chaseLifetime);
    }

    // ─────────────────────────────────────────────
    //  스펠카드 실행
    // ─────────────────────────────────────────────
    protected override IEnumerator ExecuteSpellCard(int index)
    {
        _currentRotation = 0f;
        while (isSpellActive && !isDead)
        {
            switch (index)
            {
                case 0: yield return StartCoroutine(SC0_StarOfInnerMoon()); break;
                case 1: yield return StartCoroutine(SC1_PrismCircle());     break;
                case 2: yield return StartCoroutine(SC2_LuminousStorm());   break;
            }
        }
    }

    protected override void OnSpellCardEnd(int index)
    {
        DestroyList(_sc0Summons);
        DestroyList(_sc1Summons);
        DestroyList(_normalSummons);
    }

    // ─────────────────────────────────────────────
    //  스펠카드 0: 스타 오브 더 이너 문
    //  8방향 방사탄 회전 연사 + 요정 소환 (생존 수 → 회전 속도)
    // ─────────────────────────────────────────────
    private IEnumerator SC0_StarOfInnerMoon()
    {
        // 첫 진입 시 요정 소환
        if (CountAlive(_sc0Summons) == 0)
        {
            for (int i = 0; i < sc0SummonCount; i++)
            {
                float   a   = i * (360f / sc0SummonCount);
                Vector2 pos = (Vector2)transform.position + new Vector2(
                    Mathf.Cos(a * Mathf.Deg2Rad),
                    Mathf.Sin(a * Mathf.Deg2Rad)) * summonRadius;
                var fairy = SummonEnemy(fairyPrefab, pos);
                if (fairy != null) _sc0Summons.Add(fairy);
            }
        }

        CleanDeadFromList(_sc0Summons);
        int alive = CountAlive(_sc0Summons);

        // 살아있는 요정 수에 따라 회전 속도 증가
        float rotStep = starRotateBase + alive * starRotatePerFairy;

        // 8방향 방사탄 발사
        FireRadial(starDirections, _currentRotation, starBulletSpeed);
        _currentRotation += rotStep;

        yield return new WaitForSeconds(starFireInterval);
    }

    // ─────────────────────────────────────────────
    //  스펠카드 1: 프리즘 서클
    //  삼각형 포메이션 요정 + 각자 3갈래 + 대요정 원형 방사탄
    // ─────────────────────────────────────────────
    private IEnumerator SC1_PrismCircle()
    {
        // 첫 진입 시 삼각형 포메이션에 요정 소환
        if (CountAlive(_sc1Summons) == 0)
        {
            for (int i = 0; i < 3; i++)
            {
                float   a   = i * 120f - 90f; // 위쪽부터 120도 간격
                Vector2 pos = (Vector2)transform.position + new Vector2(
                    Mathf.Cos(a * Mathf.Deg2Rad),
                    Mathf.Sin(a * Mathf.Deg2Rad)) * prismFormationRadius;
                var fairy = SummonEnemy(fairyPrefab, pos);
                if (fairy != null) _sc1Summons.Add(fairy);
            }
            yield return new WaitForSeconds(0.8f);
        }

        CleanDeadFromList(_sc1Summons);

        // 각 요정 → 자기 기준 플레이어 방향 3갈래 발사
        foreach (var fairy in _sc1Summons)
        {
            if (fairy == null || player == null) continue;
            Vector2 dir      = ((Vector2)(player.position - fairy.transform.position)).normalized;
            float   baseAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            float   half      = prismFairyShotSpread * 0.5f;
            for (int s = 0; s < prismFairyShotCount; s++)
            {
                float shotAngle = baseAngle - half + s * (prismFairyShotSpread / (prismFairyShotCount - 1));
                FireBullet(bulletPrefab, fairy.transform.position, shotAngle, prismFairyShotSpeed);
            }
        }

        // 대요정 → 원형 방사탄
        FireRadial(prismCenterRadial, _currentRotation, prismCenterSpeed);
        _currentRotation += 15f;

        yield return new WaitForSeconds(Mathf.Min(prismFairyFireInterval, prismCenterFireInterval));
    }

    // ─────────────────────────────────────────────
    //  스펠카드 2: 루미너스 스톰
    //  수렴(2초) → 중심 폭발 → 공격 기회(1.5초)의 3박자 패턴
    // ─────────────────────────────────────────────
    private IEnumerator SC2_LuminousStorm()
    {
        float convergeSpeed = stormSpawnRadius / Mathf.Max(0.1f, stormConvergeTime);
        float angleOffset   = Random.Range(0f, 360f);

        for (int i = 0; i < stormBulletCount; i++)
        {
            float angle = angleOffset + i * (360f / stormBulletCount);
            Vector2 outward = new Vector2(
                Mathf.Cos(angle * Mathf.Deg2Rad),
                Mathf.Sin(angle * Mathf.Deg2Rad));
            Vector2 spawnPos = (Vector2)transform.position + outward * stormSpawnRadius;

            FireBullet(
                bulletPrefab,
                spawnPos,
                angle + 180f,
                convergeSpeed,
                true,
                stormConvergeTime);
        }

        yield return new WaitForSeconds(stormConvergeTime);
        if (!isSpellActive || isDead) yield break;

        // 수렴탄이 중심에서 사라지는 순간 같은 방향의 폭발탄을 새로 발사한다.
        // 풀 재사용 탄의 소유권을 추적하지 않아도 되어 다른 적의 탄과 섞이지 않는다.
        for (int i = 0; i < stormBulletCount; i++)
        {
            float angle = angleOffset + i * (360f / stormBulletCount);
            FireBullet(
                bulletPrefab,
                transform.position,
                angle,
                stormExplosionSpeed,
                true,
                stormAttackWindow);
        }

        yield return new WaitForSeconds(stormAttackWindow);
    }

    // ─────────────────────────────────────────────
    //  사망
    // ─────────────────────────────────────────────
    protected override void Die()
    {
        if (isDead) return;
        isDead = true;

        DestroyList(_sc0Summons);
        DestroyList(_sc1Summons);
        DestroyList(_normalSummons);
        _bgm?.FadeOut();

        FinishDeath();
    }

    // ─────────────────────────────────────────────
    //  유틸 메서드
    // ─────────────────────────────────────────────

    // 부채꼴 탄막
    private void FireSpread(int count, float spread, float speed)
    {
        if (player == null || bulletPrefab == null) return;
        Vector2 dir       = ((Vector2)(player.position - transform.position)).normalized;
        float   baseAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        float   half      = spread * 0.5f;

        for (int i = 0; i < count; i++)
        {
            float angle = count == 1
                ? baseAngle
                : baseAngle - half + i * (spread / (count - 1));
            FireBullet(bulletPrefab, transform.position, angle, speed);
        }
    }

    // 원형 방사탄
    private void FireRadial(int count, float offsetDeg, float speed)
    {
        if (bulletPrefab == null) return;
        for (int i = 0; i < count; i++)
        {
            float angle = offsetDeg + i * (360f / count);
            FireBullet(bulletPrefab, transform.position, angle, speed);
        }
    }

    private int PickPattern(int count, int exclude)
    {
        if (count <= 1) return 0;
        int next;
        do { next = Random.Range(0, count); }
        while (next == exclude);
        return next;
    }

    private int CountAlive(List<GameObject> list)
    {
        int n = 0;
        foreach (var obj in list)
            if (obj != null) n++;
        return n;
    }

    private void CleanDeadFromList(List<GameObject> list)
        => list.RemoveAll(obj => obj == null);

    private void DestroyList(List<GameObject> list)
    {
        foreach (var obj in list)
            if (obj != null) Destroy(obj);
        list.Clear();
    }
}
