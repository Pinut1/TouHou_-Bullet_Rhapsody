using UnityEngine;

public class PlayerHitbox : MonoBehaviour
{
    private PlayerStats playerStats;
    private PlayerController playerController;

    void Start()
    {
        // 부모에서 컴포넌트 가져오기
        playerStats = GetComponentInParent<PlayerStats>();
        playerController = GetComponentInParent<PlayerController>();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        // 구르기 무적 중이면 무시
        if (playerController != null && playerController.isInvincible) return;

        // 적 총알 피격
        EnemyBullet bullet = other.GetComponent<EnemyBullet>();
        if (bullet != null && playerStats != null)
        {
            // PlayerStats가 가지고 있는 TakeDamage (IDamageable 구현체) 호출
            playerStats.TakeDamage(bullet.damage);
            Destroy(other.gameObject);
        }
    }
}
