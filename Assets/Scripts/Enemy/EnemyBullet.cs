using UnityEngine;
using System.Collections;

public class EnemyBullet : MonoBehaviour
{
    public int   damage   = 1;
    public float lifetime = 3f;

    // 풀 반환용 — BulletPool.Get()에서 주입
    public GameObject OriginalPrefab { get; set; }
    public uint ActivationId { get; private set; }

    // ── 지연 호밍 설정 (기본 비활성 — ActivateHoming()으로 발동) ──
    [Header("지연 호밍")]
    public Transform homingTarget;
    public float     homingSpeed         = 6f;
    public float     homingActivateDelay = 0.5f;

    [Header("바운스")]
    public int maxBounces = 0;
    private int _currentBounces;

    [Header("충돌 무시")]
    public bool ignoreWalls = false;

    private Rigidbody2D _rb;

    // 풀 이중 반환 방지 — 이미 반환된 탄에 ReturnToPool()이 다시 호출되면
    // 풀 Queue에 같은 오브젝트가 2번 들어가 탄 1개가 2발처럼 동작하는 문제 차단
    private bool _isPooled;

    void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
    }

    void OnEnable()
    {
        _isPooled = false;
        unchecked { ActivationId++; }
    }

    /// <summary>
    /// Boss.FireBullet()에서 발사 직후 호출 — 수명 타이머 시작.
    /// 풀 재사용 시에도 반드시 호출해야 함.
    /// </summary>
    public void Init(bool pierceWalls, float bulletLifetime)
    {
        ignoreWalls = pierceWalls;
        lifetime    = bulletLifetime;
        StartCoroutine(LifetimeRoutine(bulletLifetime));
    }

    private IEnumerator LifetimeRoutine(float duration)
    {
        yield return new WaitForSeconds(duration);
        ReturnToPool();
    }

    /// <summary>
    /// 수명 만료 / 벽 충돌 / 플레이어 피격 / ClearAllBullets 시 호출.
    /// 상태를 초기화하고 풀에 반환.
    /// </summary>
    public void ReturnToPool()
    {
        if (_isPooled) return;
        _isPooled = true;

        StopAllCoroutines();

        // 상태 초기화 (재사용 전 반드시 리셋)
        _currentBounces = 0;
        ignoreWalls     = false;
        homingTarget    = null;
        if (_rb != null) _rb.linearVelocity = Vector2.zero;

        if (OriginalPrefab != null && BulletPool.Instance != null)
            BulletPool.Instance.Return(OriginalPrefab, gameObject);
        else
            Destroy(gameObject);
    }

    /// <summary>homingActivateDelay 후 플레이어 방향으로 1회 방향 전환</summary>
    public void ActivateHoming()
    {
        StartCoroutine(HomingRoutine());
    }

    private IEnumerator HomingRoutine()
    {
        yield return new WaitForSeconds(homingActivateDelay);

        if (homingTarget == null || _rb == null) yield break;

        Vector2 toTarget = ((Vector2)homingTarget.position - (Vector2)transform.position).normalized;
        _rb.linearVelocity = toTarget * homingSpeed;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        // Cover is intentionally stronger than the outer-wall modifiers: piercing
        // and ricochet bullets always terminate on tactical room cover.
        if (other.GetComponentInParent<CoverObstacle>() != null)
        {
            ReturnToPool();
            return;
        }

        if (other.CompareTag("Wall"))
        {
            if (ignoreWalls) return;

            if (_currentBounces < maxBounces)
            {
                _currentBounces++;
                Bounce(other);
            }
            else
            {
                ReturnToPool();
            }
        }
    }

    private void Bounce(Collider2D wallCollider)
    {
        if (_rb == null) return;

        Vector2 n         = ((Vector2)transform.position - (Vector2)wallCollider.transform.position).normalized;
        Vector2 vel       = _rb.linearVelocity;
        Vector2 reflected = vel - 2 * Vector2.Dot(vel, n) * n;

        _rb.linearVelocity = reflected;

        float angle = Mathf.Atan2(reflected.y, reflected.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, 0, angle);
    }
}
