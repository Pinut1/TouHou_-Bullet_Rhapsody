using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class Boss_Cirno : MonoBehaviour, IDamageable
{
    [Header("Boss Stats")]
    public string bossName = "치르노";
    public int maxHP = 1000;
    public int currentHP;
    public bool isDead = false;
    public float moveSpeed = 2f;
    public float maintainDistance = 5f; // 플레이어와 유지하려는 거리

    [Header("References")]
    public GameObject iceBulletPrefab; 
    public GameObject warningCirclePrefab; // 파란 원형 예고 (없으면 임시로 빈 오브젝트 사용)
    public GameObject slowPuddlePrefab;    // 얼음 장판 (없으면 생략 가능)
    private Transform player;

    // 페이즈 관리 (Phase 1: 100%~40%, Phase 2: 40%~0%)
    private int currentPhase = 1;
    private bool isExecutingPattern = false;
    
    // 애니메이션 제어용
    private Animator anim;

    void Start()
    {
        currentHP = maxHP;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;

        anim = GetComponent<Animator>();

        StartCoroutine(BossLogicLoop());
    }

    void Update()
    {
        if (isDead || player == null) return;
        
        // 이동 로직: 플레이어와 일정 거리(maintainDistance)를 유지. 가까우면 멀어짐.
        float dist = Vector2.Distance(transform.position, player.position);
        Vector2 dirToPlayer = (player.position - transform.position).normalized;
        Vector2 currentMoveDir = Vector2.zero;

        // 패턴 시전 중일 때는 제자리에 멈춰서 공격에 집중하되, "플레이어를 바라보게(dirToPlayer)" 설정합니다.
        if (isExecutingPattern)
        {
            currentMoveDir = dirToPlayer;
        }
        else
        {
            if (dist < maintainDistance - 1f)
            {
                // 너무 가까우면 뒤로 도망
                currentMoveDir = -dirToPlayer;
                transform.Translate(currentMoveDir * moveSpeed * Time.deltaTime);
            }
            else if (dist > maintainDistance + 1f)
            {
                // 너무 멀면 천천히 다가감 (탄막 피하기 좋게 너무 멀지 않도록)
                currentMoveDir = dirToPlayer;
                transform.Translate(currentMoveDir * moveSpeed * 0.5f * Time.deltaTime);
            }
            else
            {
                // 가만히 서 있을 때도 플레이어를 쳐다봄
                currentMoveDir = dirToPlayer;
            }
        }

        //  애니메이터에 X, Y 방향 넘겨주기 (블렌드 트리용)
        if (anim != null && currentMoveDir != Vector2.zero)
        {
            anim.SetFloat("MoveX", currentMoveDir.x);
            anim.SetFloat("MoveY", currentMoveDir.y);
        }
    }

    public void TakeDamage(int damage)
    {
        if (isDead) return;

        currentHP -= damage;

        if (currentHP <= maxHP * 0.4f && currentPhase == 1)
        {
            EnterPhase2();
        }

        if (currentHP <= 0)
        {
            Die();
        }
    }

    private void EnterPhase2()
    {
        currentPhase = 2;
        Debug.Log("스펠카드 선언! 💠 동부호 「퍼펙트 프리즈」");
        // 기존 패턴 강제 중지 및 2페이즈 루프 재시작
        StopAllCoroutines();
        StartCoroutine(SpellCard_PerfectFreeze_Loop());
    }

    private void Die()
    {
        isDead = true;
        StopAllCoroutines();
        Debug.Log("치르노 격파!");
        Destroy(gameObject, 0.5f);
    }

    // ============================================
    // 1페이즈 로직 루프
    // ============================================
    IEnumerator BossLogicLoop()
    {
        yield return new WaitForSeconds(2f);

        while (!isDead && currentPhase == 1)
        {
            isExecutingPattern = true;
            int patternRoll = Random.Range(0, 3); // 0, 1, 2

            switch (patternRoll)
            {
                case 0: yield return StartCoroutine(Pattern1_IcicleFall()); break;
                case 1: yield return StartCoroutine(Pattern1_FreezeBolt()); break;
                case 2: yield return StartCoroutine(Pattern1_IceCircle()); break;
            }

            isExecutingPattern = false;
            yield return new WaitForSeconds(1.5f); // 패턴 간 대기
        }
    }

    // ============================================
    // 1-1: 아이시클 폴 (바닥 예고 후 그 자리에 얼음 기둥 생성)
    // ============================================
    IEnumerator Pattern1_IcicleFall()
    {
        Debug.Log("패턴 1-1: 아이시클 폴");
        for (int i = 0; i < 8; i++) // 8~12개
        {
            if (player == null) break;
            // 플레이어 주변 랜덤 위치
            Vector2 strikePos = (Vector2)player.position + Random.insideUnitCircle * 4f;
            
            // 0.5초 예고 후 타격 코루틴 실행 (비동기 병렬 처리)
            StartCoroutine(IcicleStrike(strikePos));

            yield return new WaitForSeconds(0.4f); // 다음 타격점 생성까지의 간격
        }
    }

    IEnumerator IcicleStrike(Vector2 pos)
    {
        // 1. 파란 예고 원형 생성 (없을 때를 대비해 투명한 빈 오브젝트라도 돌림)
        GameObject warning = null;
        if (warningCirclePrefab != null)
        {
            warning = Instantiate(warningCirclePrefab, pos, Quaternion.identity);
            // 점점 진해지는 연출 등을 스크립트나 애니메이션으로 넣으면 좋습니다.
        }

        // 2. 0.8초 예고 대기 (기 피하기 시간)
        yield return new WaitForSeconds(0.8f);

        // 3. 예고 원 삭제
        if (warning != null) Destroy(warning);

        // 4. "그 자리에 뚝 떨어지는" 얼음 기둥 생성
        // 이미 가지고 있는 iceBulletPrefab을 이동속도 0으로 꽂아버립니다.
        if (iceBulletPrefab != null)
        {
            GameObject pillar = Instantiate(iceBulletPrefab, pos, Quaternion.identity);
            
            // 물리 이동값 제거 (가만히 서서 데미지 판정만 주기 위함)
            Rigidbody2D rb = pillar.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = Vector2.zero;

            // 0.5초 뒤 파괴
            Destroy(pillar, 0.5f);
        }

        // 5. 바닥에 얼음 장판 남기기
        if (slowPuddlePrefab != null)
        {
            GameObject puddle = Instantiate(slowPuddlePrefab, pos, Quaternion.identity);
            Destroy(puddle, 2f); // 2초 유지
        }
    }

    // 기존 CreateSlowPuddle 함수는 통합했으니 제거 가능

    // ============================================
    // 1-2: 프리즈 볼트 (직선 얼음탄 3연사, 3발째 약간 유도)
    // ============================================
    IEnumerator Pattern1_FreezeBolt()
    {
        Debug.Log("패턴 1-2: 프리즈 볼트");
        if (player == null) yield break;

        for (int i = 0; i < 3; i++)
        {
            if (player == null) break;

            Vector2 dirToPlayer = (player.position - transform.position).normalized;
            float angle = Mathf.Atan2(dirToPlayer.y, dirToPlayer.x) * Mathf.Rad2Deg;

            FireBullet(transform.position, angle, 8f);

            yield return new WaitForSeconds(0.3f);
        }
    }

    // ============================================
    // 1-3: 아이스 서클 (방사형 12발 -> 2초 후 15도 회전 12발)
    // ============================================
    IEnumerator Pattern1_IceCircle()
    {
        Debug.Log("패턴 1-3: 아이스 서클");
        // 1차 12발
        for (int i = 0; i < 12; i++)
        {
            float angle = i * 30f; // 30도 간격
            FireBullet(transform.position, angle, 4f); // 느림
        }

        yield return new WaitForSeconds(2f);

        // 2차 12발 (15도 회전)
        for (int i = 0; i < 12; i++)
        {
            float angle = (i * 30f) + 15f;
            FireBullet(transform.position, angle, 4f);
        }
    }

    // ============================================
    // 2페이즈: 💠 동부호 「퍼펙트 프리즈」
    // (프리즈 노바 1.5초 후 정지 + 아이시클 레인 동시 진행)
    // ============================================
    IEnumerator SpellCard_PerfectFreeze_Loop()
    {
        yield return new WaitForSeconds(1f); // 전환 연출 대기

        // 1. 아이시클 레인 백그라운드 코루틴 실행
        Coroutine icicleRain = StartCoroutine(Phase2_IcicleRain_Background());

        // 2. 프리즈 노바 메인 루프
        while (!isDead && currentPhase == 2)
        {
            yield return StartCoroutine(Phase2_FreezeNova());
            yield return new WaitForSeconds(2f); // 노바 쿨타임
        }

        if (icicleRain != null) StopCoroutine(icicleRain);
    }

    IEnumerator Phase2_FreezeNova()
    {
        Debug.Log("퍼펙트 프리즈: 노바 발사");
        List<Rigidbody2D> activeBullets = new List<Rigidbody2D>();

        // 방사형 16발 * 3겹
        for (int layer = 0; layer < 3; layer++)
        {
            for (int i = 0; i < 16; i++)
            {
                float angle = (i * 22.5f) + (layer * 5f); // 나선형으로 약간씩 비틈
                GameObject bullet = FireBullet(transform.position, angle, 5f + (layer * 1f));
                
                if (bullet != null)
                {
                    activeBullets.Add(bullet.GetComponent<Rigidbody2D>());
                }
            }
            yield return new WaitForSeconds(0.2f); // 겹 사이 딜레이
        }

        // 1.5초 후 전체 정지
        yield return new WaitForSeconds(1.5f);
        Debug.Log("탄막 정지!");

        // 속도와 방향 저장
        Dictionary<Rigidbody2D, Vector2> savedVelocities = new Dictionary<Rigidbody2D, Vector2>();
        foreach (var rb in activeBullets)
        {
            if (rb != null)
            {
                savedVelocities[rb] = rb.linearVelocity;
                rb.linearVelocity = Vector2.zero; // 정지
            }
        }

        // 정지 유지 시간
        yield return new WaitForSeconds(1.5f);
        Debug.Log("탄막 재가동!");

        // 정지 해제 후 재이동 (플레이어 조준으로 변환해주면 더 악랄하지만, 원본대로 직진)
        foreach (var rb in activeBullets)
        {
            if (rb != null && savedVelocities.ContainsKey(rb))
            {
                rb.linearVelocity = savedVelocities[rb];
            }
        }
    }

    IEnumerator Phase2_IcicleRain_Background()
    {
        // 2페이즈 내내 플레이어 궤적 주변에 얼음 기둥이 타격하는 백그라운드 공격
        while (!isDead && currentPhase == 2)
        {
            if (player != null)
            {
                Vector2 strikePos = new Vector2(
                    player.position.x + Random.Range(-4f, 4f), 
                    player.position.y + Random.Range(-4f, 4f)
                );
                // 방금 수정한 기둥 찍기 함수 재활용
                StartCoroutine(IcicleStrike(strikePos));
            }
            yield return new WaitForSeconds(1.5f); // 1.5초마다 1발씩
        }
    }

    // ============================================
    // 유틸: 총알 생성 (각도, 속도 적용 후 반환)
    // ============================================
    private GameObject FireBullet(Vector2 startPos, float angle, float speed)
    {
        if (iceBulletPrefab == null)
        {
            Debug.LogWarning("[Boss_Cirno] 🚨 Ice Bullet Prefab이 비어있어서 총알을 쏠 수 없습니다! Inspector를 확인해주세요.");
            return null;
        }

        Quaternion rot = Quaternion.Euler(0, 0, angle);
        GameObject bullet = Instantiate(iceBulletPrefab, startPos, rot);
        
        Rigidbody2D rb = bullet.GetComponent<Rigidbody2D>();
        if (rb == null) rb = bullet.AddComponent<Rigidbody2D>();
        
        rb.gravityScale = 0f;
        rb.linearVelocity = rot * Vector2.right * speed;
        
        Destroy(bullet, 8f); // 8초 뒤 소멸되게 넉넉히

        return bullet;
    }
}
