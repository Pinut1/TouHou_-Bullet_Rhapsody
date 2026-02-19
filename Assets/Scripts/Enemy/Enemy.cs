using UnityEngine;

public class Enemy : MonoBehaviour
{
    public int maxHealth = 100;
    protected int currentHealth;

    protected virtual void Start()
    {
        currentHealth = maxHealth;
    }

    public virtual void TakeDamage(int damage)
    {
        currentHealth -= damage;
        if (currentHealth <= 0)
        {
            Die();
        }
    }

    protected virtual void Die()
    {
        // 적 처치 시 불렛타임 게이지 회복
        if (TimeManager.instance != null)
            TimeManager.instance.AddGauge(15f);

        Destroy(gameObject);
    }
}
