using UnityEngine;
using System.Collections;

public class Enemy : MonoBehaviour, IDamageable, ITrackableEnemy
{
    [Header("데이터 에셋 연결")]
    public EnemyData data;
    
    [HideInInspector]
    public int maxHealth;

    // ITrackableEnemy
    public bool IsDead => currentHealth <= 0;
    protected int currentHealth;

    private Transform player;
    private Rigidbody2D rb;
    private SpriteRenderer sr;

    // Movement vars
    private Vector2 moveDirection;
    private float moveTimer = 0f;

    // Shooting vars
    private float nextFireTime = 0f;

    // Bomber vars
    private bool isTriggered = false;

    protected virtual void Awake()
    {
        // Spawner가 수정할 수 있도록 Awake에서 초기화
        maxHealth = data != null ? data.maxHealth : 100;
    }

    protected virtual void Start()
    {
        // Spawner 등에 의해 곱해진 maxHealth를 현재 체력에 대입
        currentHealth = maxHealth;
        
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
        }
    }

    void Update()
    {
        // 데이터 에셋 연결이 안 되어있거나, 플레이어가 없으면 작동 중지
        if (data == null || player == null || isTriggered) return;

        // 좌우 반전
        if (sr != null)
        {
            sr.flipX = player.position.x < transform.position.x;
        }

        // 데이터 에셋의 타입에 따라 다른 행동 적용
        switch (data.enemyType)
        {
            case EnemyType.Shooter:
                UpdateShooter();
                break;
            case EnemyType.Spreader:
                UpdateSpreader();
                break;
            case EnemyType.Bomber:
                UpdateBomber();
                break;
            case EnemyType.Chaser:
                UpdateChaser();
                break;
        }
    }

    private void HandleRandomMovement()
    {
        moveTimer += Time.deltaTime;
        if (moveTimer >= data.moveChangeTime)
        {
            moveTimer = 0f;
            moveDirection = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)).normalized;
        }
        if (rb != null)
        {
            rb.AddForce((moveDirection * data.moveSpeed - rb.linearVelocity) * 10f);
        }
    }

    private void UpdateShooter()
    {
        HandleRandomMovement();
        
        if (Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + data.fireRate;
            if (data.bulletsPerBurst > 1)
                StartCoroutine(BurstShot());
            else
                ShootSingle();
        }
    }

    private void UpdateSpreader()
    {
        HandleRandomMovement();

        if (Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + data.fireRate;
            SpreadShot();
        }
    }

    private void UpdateBomber()
    {
        float dist = Vector2.Distance(transform.position, player.position);

        if (dist <= data.detectRange)
        {
            Vector2 direction = (player.position - transform.position).normalized;
            rb.AddForce((direction * data.moveSpeed - rb.linearVelocity) * 10f);
        }
        else
        {
            rb.AddForce((Vector2.zero - rb.linearVelocity) * 10f);
        }

        if (dist <= data.fuseRange)
        {
            isTriggered = true;
            rb.linearVelocity = Vector2.zero;
            rb.constraints = RigidbodyConstraints2D.FreezeAll; // 폭발 중에는 밀리지 않도록 완전 고정!
            StartCoroutine(ExplodeSequence());
        }
    }

    private void UpdateChaser()
    {
        Vector2 direction = (player.position - transform.position).normalized;
        rb.AddForce((direction * data.moveSpeed - rb.linearVelocity) * 10f);
    }

    private void ShootSingle()
    {
        if (data.bulletPrefab == null) return;

        Vector2 direction = (player.position - transform.position).normalized;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        GameObject bullet = Instantiate(data.bulletPrefab, transform.position, Quaternion.Euler(0, 0, angle));
        if (bullet.GetComponent<Rigidbody2D>() != null)
        {
            bullet.GetComponent<Rigidbody2D>().linearVelocity = direction * data.bulletSpeed;
        }
    }

    private IEnumerator BurstShot()
    {
        for (int i = 0; i < data.bulletsPerBurst; i++)
        {
            if (player == null) break;
            ShootSingle();
            yield return new WaitForSeconds(data.burstInterval);
        }
    }

    private void SpreadShot()
    {
        if (data.bulletPrefab == null) return;

        Vector2 baseDirection = (player.position - transform.position).normalized;
        float baseAngle = Mathf.Atan2(baseDirection.y, baseDirection.x) * Mathf.Rad2Deg;

        float startAngle = baseAngle - (data.spreadAngle * (data.bulletsPerShot - 1) / 2f);

        for (int i = 0; i < data.bulletsPerShot; i++)
        {
            float angle = startAngle + (data.spreadAngle * i);
            Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));

            GameObject bullet = Instantiate(data.bulletPrefab, transform.position, Quaternion.Euler(0, 0, angle));
            if (bullet.GetComponent<Rigidbody2D>() != null)
            {
                bullet.GetComponent<Rigidbody2D>().linearVelocity = dir * data.bulletSpeed;
            }
        }
    }

    private IEnumerator ExplodeSequence()
    {
        float timer = 0;
        float flashInterval = 0.1f;
        while (timer < data.fuseTime)
        {
            if (sr != null) sr.color = Color.red;
            yield return new WaitForSeconds(flashInterval);
            if (sr != null) sr.color = Color.white;
            yield return new WaitForSeconds(flashInterval);
            timer += (flashInterval * 2f);
        }

        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, data.explosionRange);
        foreach (var hit in hits)
        {
            if (hit.CompareTag("Player"))
            {
                PlayerStats ps = hit.GetComponent<PlayerStats>();
                if (ps != null)
                    ps.TakeDamage(data.explosionDamage);
            }
        }

        // 폭발 시 이펙트나 사운드 연출 등을 넣을 수 있습니다.

        Destroy(gameObject);
    }

    public virtual void TakeDamage(int damage)
    {
        currentHealth -= damage;
        if (currentHealth <= 0)
        {
            Die();
        }
    }

    protected virtual void Die()
    {
        StopAllCoroutines();
        // 적 처치 시 불렛타임 게이지 회복 (예제)
        // if (TimeManager.instance != null) TimeManager.instance.AddGauge(15f);

        Destroy(gameObject);
    }

    void OnCollisionEnter2D(Collision2D other)
    {
        // Chaser뿐만 아니라, 모든 몹이 몸통 박치기 데미지를 주도록 변경
        if (data != null && data.contactDamage > 0)
        {
            if (other.gameObject.CompareTag("Player"))
            {
                PlayerStats ps = other.gameObject.GetComponent<PlayerStats>();
                if (ps != null)
                    ps.TakeDamage(data.contactDamage);
            }
        }
    }

    void OnCollisionStay2D(Collision2D other)
    {
        // 계속 비비고 있을 때 무적 시간이 끝나면 연타로 맞도록 Stay 추가
        if (data != null && data.contactDamage > 0)
        {
            if (other.gameObject.CompareTag("Player"))
            {
                PlayerStats ps = other.gameObject.GetComponent<PlayerStats>();
                if (ps != null)
                    ps.TakeDamage(data.contactDamage); // TakeDamage 안에 무적 시간 처리가 있어서 연타 방지됨
            }
        }
    }

    // 인스펙터-씬 뷰에서 기즈모로 거리 확인 (자폭병)
    void OnDrawGizmosSelected()
    {
        if (data != null && data.enemyType == EnemyType.Bomber)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, data.detectRange);

            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, data.fuseRange);

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, data.explosionRange);
        }
    }
}
