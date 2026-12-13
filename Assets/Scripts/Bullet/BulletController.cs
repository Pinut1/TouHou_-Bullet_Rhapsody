using System.Collections.Generic;
using UnityEngine;

public class BulletController : MonoBehaviour
{
    private float bulletSpeed;
    private float bulletLifeTime;
    private int damage;
    private bool isInitialized = false;

    // 퍽 효과 — WeaponController.FireBullet에서 Init 직후 주입
    private int pierceLeft;
    private int splitCount;
    private float homing;
    private bool isFragment;
    private float nextRetarget;
    private Transform homingTarget;
    private readonly HashSet<Collider2D> alreadyHit = new HashSet<Collider2D>();

    Rigidbody2D rb;

    // WeaponController에서 Instantiate 직후 호출
    public void Init(float speed, float lifeTime, int dmg)
    {
        bulletSpeed = speed;
        bulletLifeTime = lifeTime;
        damage = dmg;
        isInitialized = true;

        rb = GetComponent<Rigidbody2D>();
        rb.linearVelocity = transform.right * bulletSpeed;
        Destroy(gameObject, bulletLifeTime);
    }

    public void ApplyPerks(int pierce, int split, float homingStrength)
    {
        pierceLeft = pierce;
        splitCount = split;
        homing = homingStrength;
    }

    void Start()
    {
    }

    void FixedUpdate()
    {
        if (!isInitialized || homing <= 0f) return;

        // 0.15초마다 가장 가까운 적을 다시 찾고, 그쪽으로 진행 방향을 조금씩 튼다
        if (Time.time >= nextRetarget)
        {
            nextRetarget = Time.time + 0.15f;
            homingTarget = FindNearestEnemy(8f);
        }
        if (homingTarget == null) return;

        Vector2 toTarget = (Vector2)homingTarget.position - rb.position;
        float maxTurn = 90f * homing * Time.fixedDeltaTime;
        Vector2 dir = Vector3.RotateTowards(rb.linearVelocity.normalized, toTarget.normalized, maxTurn * Mathf.Deg2Rad, 0f);
        rb.linearVelocity = dir * bulletSpeed;
        transform.right = dir;
    }

    Transform FindNearestEnemy(float radius)
    {
        Transform best = null;
        float bestDist = float.MaxValue;
        foreach (var hit in Physics2D.OverlapCircleAll(transform.position, radius, LayerMask.GetMask("Enemy")))
        {
            if (hit.GetComponentInParent<IDamageable>() == null) continue;
            float d = ((Vector2)hit.transform.position - (Vector2)transform.position).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = hit.transform; }
        }
        return best;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // 플레이어 본인이 쏜 총알에는 안 맞도록 예외 처리
        if (other.CompareTag("Player")) return;
        if (other.CompareTag("Bullet")) return;

        // 적, 보스, 항아리 등 IDamageable을 상속받은 모든 객체에 데미지!
        if (other.TryGetComponent<IDamageable>(out IDamageable target))
        {
            // 관통 중인 탄이 같은 대상에 여러 번 맞지 않게
            if (!alreadyHit.Add(other)) return;

            target.TakeDamage(damage);
            if (splitCount > 0 && !isFragment) SpawnFragments(other);

            if (pierceLeft > 0) { pierceLeft--; return; }
            Destroy(gameObject);
        }
        else if(other.CompareTag("Wall"))
        {
            Destroy(gameObject);
        }
    }

    // 분열: 맞은 자리에서 작은 파편이 부채꼴로 퍼진다 (파편은 다시 갈라지지 않음)
    void SpawnFragments(Collider2D hitTarget)
    {
        float baseAngle = Mathf.Atan2(rb.linearVelocity.y, rb.linearVelocity.x) * Mathf.Rad2Deg;
        for (int i = 0; i < splitCount; i++)
        {
            float angle = baseAngle + (i - (splitCount - 1) / 2f) * 30f;
            GameObject frag = Instantiate(gameObject, transform.position, Quaternion.Euler(0, 0, angle));
            frag.transform.localScale = transform.localScale * 0.6f;
            var bullet = frag.GetComponent<BulletController>();
            bullet.isFragment = true;
            bullet.alreadyHit.Add(hitTarget);
            bullet.Init(bulletSpeed * 0.8f, 0.5f, Mathf.Max(1, damage * 2 / 3));
        }
    }
}
