using UnityEngine;

public class ShootingEnemy : Enemy
{
    [Header("Shooting")]
    public GameObject bulletPrefab;
    public float fireRate = 2f;        // 몇 초마다 쏘는지
    public float bulletSpeed = 5f;
    private float nextFireTime = 0f;

    [Header("Movement")]
    public float moveSpeed = 2f;
    public float moveChangeTime = 2f;  // 몇 초마다 방향 변경
    private Vector2 moveDirection;
    private float moveTimer = 0f;

    private Transform player;

    Rigidbody2D rb;
        
    protected override void Start()
    {
        base.Start();
        rb = GetComponent<Rigidbody2D>();
        player = GameObject.FindWithTag("Player").transform;
    }

    void Update()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();

        if (player.position.x < transform.position.x)
            sr.flipX = true;
        else
            sr.flipX = false;

        if (player == null) return;

        // 일정 시간마다 플레이어 방향으로 발사
        if (Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + fireRate;
            Shoot();
        }

        Move();
     
    }

    void Move()
    {
        moveTimer += Time.deltaTime;
        if (moveTimer >= moveChangeTime)
        {
            moveTimer = 0f;
            moveDirection = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)).normalized;
        }
        rb.linearVelocity = moveDirection * moveSpeed;
    }

    void Shoot()
    {
        Vector2 direction = (player.position - transform.position).normalized;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        GameObject bullet = Instantiate(bulletPrefab, transform.position, 
            Quaternion.Euler(0, 0, angle));

        bullet.GetComponent<Rigidbody2D>().linearVelocity = direction * bulletSpeed;
    }
}