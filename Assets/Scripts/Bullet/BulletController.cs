using UnityEngine;

public class BulletController : MonoBehaviour
{
    private float bulletSpeed;
    private float bulletLifeTime;
    private int damage;
    private bool isInitialized = false;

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

    void Start()
    {
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // 플레이어 본인이 쏜 총알에는 안 맞도록 예외 처리
        if (other.CompareTag("Player")) return;
        if (other.CompareTag("Bullet")) return;

        // Tactical cover must stop player shots before generic damage or outer-wall handling.
        if (other.GetComponentInParent<CoverObstacle>() != null)
        {
            Destroy(gameObject);
            return;
        }

        // 적, 보스, 항아리 등 IDamageable을 상속받은 모든 객체에 데미지!
        if (other.TryGetComponent<IDamageable>(out IDamageable target))
        {
            target.TakeDamage(damage);
            Destroy(gameObject);  
        } 
        else if(other.CompareTag("Wall"))
        {
            Destroy(gameObject);   
        }
    }
}
