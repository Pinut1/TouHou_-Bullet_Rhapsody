using UnityEngine;
using System.Collections;

public class SuicideBomber : Enemy
{
    [Header("Movement")]
    public float moveSpeed = 2.5f;

    [Header("Explosion")]
    public float explosionRange = 1.5f;  // 폭발 데미지 범위
    public float fuseTime = 1f;          // 자폭까지 대기 시간
    public int explosionDamage = 2;
    public float detectRange = 5f;       // 추적 시작 범위
    public float fuseRange = 0.8f;       // 자폭 트리거 거리 (거의 붙었을 때)

    private Transform player;
    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private bool isTriggered = false;

    protected override void Start()
    {
        base.Start();
        maxHealth = 20;
        currentHealth = maxHealth;
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        player = GameObject.FindWithTag("Player").transform;
    }

    void Update()
    {
        if (player == null || isTriggered) return;

        float dist = Vector2.Distance(transform.position, player.position);

        // 감지 범위 안에 있을 때만 추적
        if (dist <= detectRange)
        {
            Vector2 direction = (player.position - transform.position).normalized;
            rb.linearVelocity = direction * moveSpeed;
            sr.flipX = player.position.x < transform.position.x;
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
        }

        // 거의 붙었을 때 자폭 시작
        if (dist <= fuseRange)
        {
            isTriggered = true;
            rb.linearVelocity = Vector2.zero;
            StartCoroutine(Explode());
        }
    }

    IEnumerator Explode()
    {
        // 경고: 빨갛게 깜빡
        float timer = 0;
        while (timer < fuseTime)
        {
            sr.color = Color.red;
            yield return new WaitForSeconds(0.1f);
            sr.color = Color.white;
            yield return new WaitForSeconds(0.1f);
            timer += 0.2f;
        }

        // 범위 내 플레이어에게 데미지
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, explosionRange);
        foreach (var hit in hits)
        {
            if (hit.CompareTag("Player"))
            {
                PlayerHealth ph = hit.GetComponent<PlayerHealth>();
                if (ph != null)
                    ph.TakeDamage(explosionDamage);
            }
        }

        // 게이지 회복 후 삭제
        if (TimeManager.instance != null)
            TimeManager.instance.AddGauge(15f);

        Destroy(gameObject);
    }

    // 총에 맞아 죽어도 폭발 없이 그냥 사망
    protected override void Die()
    {
        StopAllCoroutines();
        base.Die();
    }

    // Scene 뷰에서 범위 시각화
    void OnDrawGizmosSelected()
    {
        // 추적 범위 (노란색)
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectRange);

        // 자폭 트리거 범위 (초록색)
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, fuseRange);

        // 폭발 데미지 범위 (빨간색)
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, explosionRange);
    }
}
