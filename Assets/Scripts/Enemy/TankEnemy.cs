using UnityEngine;

public class TankEnemy : Enemy
{
    [Header("Shooting")]
    public GameObject bulletPrefab;
    public float fireRate = 2.5f;
    public float bulletSpeed = 4f;
    public int bulletsPerShot = 3;    // 한 번에 발사할 탄 수
    public float spreadAngle = 15f;   // 탄 사이 각도

    [Header("Movement")]
    public float moveSpeed = 1f;
    public float moveChangeTime = 3f;
    private Vector2 moveDirection;
    private float moveTimer = 0f;

    private float nextFireTime = 0f;
    private Transform player;
    private Rigidbody2D rb;
    private SpriteRenderer sr;

    protected override void Start()
    {
        base.Start();
        maxHealth     = 300;
        currentHealth = maxHealth;
        rb     = GetComponent<Rigidbody2D>();
        sr     = GetComponent<SpriteRenderer>();
        player = GameObject.FindWithTag("Player")?.transform;
    }

    void Update()
    {
        if (player == null || IsDead) return;

        sr.flipX = player.position.x < transform.position.x;

        if (Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + fireRate;
            SpreadShot();
        }

        moveTimer += Time.deltaTime;
        if (moveTimer >= moveChangeTime)
        {
            moveTimer     = 0f;
            moveDirection = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)).normalized;
        }
    }

    void FixedUpdate()
    {
        if (player == null || IsDead) return;
        rb.linearVelocity = moveDirection * moveSpeed;
    }

    void SpreadShot()
    {
        if (bulletPrefab == null) return;

        Vector2 baseDirection = (player.position - transform.position).normalized;
        float   baseAngle     = Mathf.Atan2(baseDirection.y, baseDirection.x) * Mathf.Rad2Deg;
        float   startAngle    = baseAngle - (spreadAngle * (bulletsPerShot - 1) / 2f);

        for (int i = 0; i < bulletsPerShot; i++)
        {
            float   angle = startAngle + (spreadAngle * i);
            Vector2 dir   = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));

            GameObject bullet = BulletPool.Instance.Get(bulletPrefab, transform.position, Quaternion.Euler(0, 0, angle));
            if (bullet.TryGetComponent<Rigidbody2D>(out var brb))
                brb.linearVelocity = dir * bulletSpeed;
            if (bullet.TryGetComponent<EnemyBullet>(out var eb))
                eb.Init(false, eb.lifetime);
        }
    }
}
