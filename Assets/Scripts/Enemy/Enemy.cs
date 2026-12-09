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

    [Header("상대 플레이어 인식 대기 시간")]
    [Tooltip("소환 직후 플레이어 인식 전까지 대기 시간 (초)")]
    public float activationDelay = 1.5f;
    private bool _isActivated = false;

    protected virtual void Awake()
    {
        maxHealth = data != null ? data.maxHealth : 100;
    }

    protected virtual void Start()
    {
        currentHealth = maxHealth;
        
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
        }

        // 플레이어 인식 대기 코루틴 시작
        if (activationDelay > 0f)
            StartCoroutine(ActivateAfterDelay());
        else
            _isActivated = true;
    }

    IEnumerator ActivateAfterDelay()
    {
        yield return new WaitForSeconds(activationDelay);
        _isActivated = true;
    }

    void FixedUpdate()
    {
        if (data == null || player == null || isTriggered || !_isActivated) return;

        if (sr != null)
        {
            sr.flipX = player.position.x < transform.position.x;
        }

        switch (data.enemyType)
        {
            case EnemyType.Shooter:  UpdateShooter();  break;
            case EnemyType.Spreader: UpdateSpreader(); break;
            case EnemyType.Bomber:   UpdateBomber();   break;
            case EnemyType.Chaser:   UpdateChaser();   break;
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
            rb.constraints = RigidbodyConstraints2D.FreezeAll;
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
        float   angle     = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        GameObject bullet = BulletPool.Instance.Get(data.bulletPrefab, transform.position, Quaternion.Euler(0, 0, angle));
        if (bullet.TryGetComponent<Rigidbody2D>(out var rb))
            rb.linearVelocity = direction * data.bulletSpeed;
        if (bullet.TryGetComponent<EnemyBullet>(out var eb))
            eb.Init(false, eb.lifetime);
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
        float   baseAngle     = Mathf.Atan2(baseDirection.y, baseDirection.x) * Mathf.Rad2Deg;
        float   startAngle    = baseAngle - (data.spreadAngle * (data.bulletsPerShot - 1) / 2f);

        for (int i = 0; i < data.bulletsPerShot; i++)
        {
            float  angle = startAngle + (data.spreadAngle * i);
            Vector2 dir  = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));

            GameObject bullet = BulletPool.Instance.Get(data.bulletPrefab, transform.position, Quaternion.Euler(0, 0, angle));
            if (bullet.TryGetComponent<Rigidbody2D>(out var rb))
                rb.linearVelocity = dir * data.bulletSpeed;
            if (bullet.TryGetComponent<EnemyBullet>(out var eb))
                eb.Init(false, eb.lifetime);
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

        Destroy(gameObject);
    }

    public virtual void TakeDamage(int damage)
    {
        if (isDying) return;
        currentHealth -= damage;
        if (currentHealth <= 0)
        {
            Die();
        }
    }

    // 같은 프레임에 여러 번 맞아도(관통·분열·폭발) 처치는 한 번만 — Destroy는 프레임 끝에 일어난다
    protected bool isDying;

    protected virtual void Die()
    {
        if (isDying) return;
        isDying = true;
        StopAllCoroutines();
        RunEvents.RaiseEnemyKilled(transform.position);

        // ── 집계 호출 ──────────────────────────────
        // EnemyData.scoreValue 기준으로 점수 누적
        int score = data != null ? data.scoreValue : 1;
        GameData.Instance?.AddEnemyKill(score);
        // ──────────────────────────────────────────

        Destroy(gameObject);
    }

    void OnCollisionEnter2D(Collision2D other)
    {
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
