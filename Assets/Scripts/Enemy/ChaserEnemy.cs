using UnityEngine;

public class ChaserEnemy : Enemy
{
    [Header("Chase")]
    public float moveSpeed = 4f;
    public int contactDamage = 1;

    private Transform player;
    private Rigidbody2D rb;
    private SpriteRenderer sr;

    protected override void Start()
    {
        base.Start();
        maxHealth = 30;
        currentHealth = maxHealth;
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        player = GameObject.FindWithTag("Player").transform;
    }

    void Update()
    {
        if (player == null) return;

        // 플레이어 방향으로 직선 이동
        Vector2 direction = (player.position - transform.position).normalized;
        rb.linearVelocity = direction * moveSpeed;

        // 스프라이트 좌우 반전
        sr.flipX = player.position.x < transform.position.x;
    }

    void OnCollisionEnter2D(Collision2D other)
    {
        if (other.gameObject.CompareTag("Player"))
        {
            // 접촉 데미지
            PlayerHealth ph = other.gameObject.GetComponent<PlayerHealth>();
            if (ph != null)
                ph.TakeDamage(contactDamage);
        }
    }
}
