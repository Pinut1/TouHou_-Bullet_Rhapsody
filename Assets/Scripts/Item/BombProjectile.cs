using UnityEngine;
using System.Collections;

public class BombProjectile : MonoBehaviour
{
    [Header("Explosion Settings")]
    public float explosionRadius = 3f;
    public int damage = 50;
    public int playerDamage = 1; // 기획 규칙: 플레이어 팀킬 폭발 데미지
    public float timeToExplode = 2.0f;
    public float throwSpeed = 10f; // 던지는 속도
    
    [Header("Visuals")]
    public GameObject explosionEffectPrefab;
    public SpriteRenderer sr;

    private float timer = 0f;
    private Rigidbody2D rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        // 만약 에디터에서 안 넣었을 경우를 대비해 자동 추가
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody2D>();
        }
        
        // 튕기는 물리 세팅 강제 적용
        rb.gravityScale = 0f;
        rb.linearDamping = 3f; // 스케이트 타듯 미끄러지다가 멈추는 마찰력
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.freezeRotation = true;
        
        // 2D 물리 재질(PhysicsMaterial2D)을 코드로 생성하여 튕기도록 설정
        PhysicsMaterial2D bounceMat = new PhysicsMaterial2D("BombBounce");
        bounceMat.bounciness = 0.8f;   // 벽에 맞으면 통통 튕기는 정도
        bounceMat.friction = 0.0f;
        
        // Collider2D가 있을 경우 재질 적용
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            col.sharedMaterial = bounceMat;
        }
    }

    public void ThrowTo(Vector2 target)
    {
        // 마우스 목표 지점 방향 계산
        Vector2 direction = (target - (Vector2)transform.position).normalized;

        // 물리 엔진(Rigidbody)을 이용해 튕기는 직선으로 냅다 던짐
        if (rb != null)
        {
            rb.linearVelocity = direction * throwSpeed;
        }

        StartCoroutine(ExplosionTimer());
    }

    private IEnumerator ExplosionTimer()
    {
        while (timer < timeToExplode)
        {
            timer += Time.deltaTime;
            float percent = timer / timeToExplode;

            // 빨갛게 깜빡이기 (점점 빠르게)
            if (sr != null)
            {
                sr.color = Color.Lerp(Color.white, Color.red, percent);
            }

            yield return null;
        }

        // 폭발 직전 멈춤
        if (rb != null) rb.linearVelocity = Vector2.zero;
        Explode();
    }

    private void Explode()
    {
        // 1. 폭발 이펙트 생성
        if (explosionEffectPrefab != null)
        {
            Instantiate(explosionEffectPrefab, transform.position, Quaternion.identity);
        }

        // 2. 데미지 범위 판정
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, explosionRadius);
        foreach (Collider2D hit in hits)
        {
            // 폭탄 자기는 무시
            if (hit.gameObject == gameObject) continue;

            // [수정점 1] 플레이어 타격 (보스 데미지에 영향 안 주게 폭탄 스크립트 안에서 1칸으로 못 박음!)
            if (hit.TryGetComponent<PlayerStats>(out PlayerStats ps))
            {
                ps.TakeDamage(playerDamage);
            }
            // [수정점 2] 그 외 일반 데미지를 받는 보스, 적들
            else if (hit.TryGetComponent<IDamageable>(out IDamageable target))
            {
                target.TakeDamage(damage);
            }
            
            // "폭발"에만 상호작용하는 대상 (숨겨진 벽, 바위 등)
            if (hit.TryGetComponent<IExplodable>(out IExplodable explodable))
            {
                explodable.OnExplosionHit(damage);
            }
        }

        Destroy(gameObject); // 자체 파괴
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }
}
