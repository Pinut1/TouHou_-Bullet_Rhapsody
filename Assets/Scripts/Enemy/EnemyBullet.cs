using UnityEngine;

public class EnemyBullet : MonoBehaviour
{
    public int damage = 1;

    void Start()
    {
        Destroy(gameObject, 3f);  // 3초 후 자동 삭제
    }

    // 벽에 부딪히면 삭제 (Player 피격은 PlayerHitbox에서 처리)
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Wall"))
        {
            Destroy(gameObject);
        }
    }
}
