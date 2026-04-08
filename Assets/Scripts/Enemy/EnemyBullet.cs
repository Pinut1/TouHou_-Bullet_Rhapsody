using UnityEngine;
using System.Collections;

public class EnemyBullet : MonoBehaviour
{
    public int   damage   = 1;
    public float lifetime = 3f;  // Instantiate 직후 외부에서 변경 가능 (Start() 전에 적용됨)

    // ── 지연 호밍 설정 (기본 비활성 — ActivateHoming()으로 발동) ──
    // 발사 직후 직진하다가 homingActivateDelay 후 플레이어 방향으로 1회 꺾임
    [Header("지연 호밍")]
    public Transform homingTarget;
    public float     homingSpeed         = 6f;
    public float     homingActivateDelay = 0.5f; // 직진 유지 시간 (초)

    [Header("바운스 (상단 Inspector에서 횟수 설정)")]
    public int       maxBounces = 0;             // 0이면 안 튕기고 소멸
    private int      currentBounces = 0;

    [Header("충돌 무시")]
    public bool      ignoreWalls = false;        // 위에서 떨어지는 낙하탄 등에 사용

    private Rigidbody2D rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Start()
    {
        Destroy(gameObject, lifetime);
    }

    /// <summary>
    /// 외부에서 호출 — homingActivateDelay 후 플레이어 방향으로 1회 방향 전환
    /// </summary>
    public void ActivateHoming()
    {
        StartCoroutine(HomingRoutine());
    }

    private IEnumerator HomingRoutine()
    {
        yield return new WaitForSeconds(homingActivateDelay);

        if (homingTarget == null || rb == null) yield break;

        Vector2 toTarget = ((Vector2)homingTarget.position - (Vector2)transform.position).normalized;
        rb.linearVelocity = toTarget * homingSpeed;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Wall"))
        {
            if (ignoreWalls) return;

            if (currentBounces < maxBounces)
            {
                currentBounces++;
                Bounce(other);
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }

    private void Bounce(Collider2D wallCollider)
    {
        if (rb == null) return;

        // 벽 중심에서 총알 중심을 향하는 방향을 대략적인 노멀 벡터로 사용
        Vector2 n = ((Vector2)transform.position - (Vector2)wallCollider.transform.position).normalized;
        
        // 반사 벡터 계산 R = V - 2(V·N)N
        Vector2 vel = rb.linearVelocity;
        Vector2 reflected = vel - 2 * Vector2.Dot(vel, n) * n;

        rb.linearVelocity = reflected;
        
        // 회전도 속도 방향에 맞게 변경
        float angle = Mathf.Atan2(reflected.y, reflected.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, 0, angle);
    }
}
