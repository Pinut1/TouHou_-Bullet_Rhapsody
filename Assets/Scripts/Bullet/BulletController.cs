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
        // Init이 안 불렸을 경우 기본값 (안전장치)
        if (!isInitialized)
        {
            Init(10f, 2f, 10);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if(other.CompareTag("Player"))
        {
            return;
        }

        Enemy enemy = other.GetComponent<Enemy>();
        if (enemy != null)
        {
            enemy.TakeDamage(damage);
            Destroy(gameObject);  
        } 
        else if(other.CompareTag("Wall"))
        {
            Destroy(gameObject);   
        }   
        else return;
    }
}
