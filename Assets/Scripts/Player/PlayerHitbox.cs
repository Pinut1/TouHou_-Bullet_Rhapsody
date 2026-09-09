using UnityEngine;

public class PlayerHitbox : MonoBehaviour
{
    private PlayerStats _stats;
    private PlayerCombatKit _kit;

    private void Awake()
    {
        InitializeRuntime();
    }

    public void InitializeRuntime()
    {
        _stats = GetComponentInParent<PlayerStats>();
        _kit = GetComponentInParent<PlayerCombatKit>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        EnemyBullet bullet = other.GetComponent<EnemyBullet>();
        if (bullet == null || _stats == null) return;
        _kit?.NotifyActualHitThisFrame();
        if (_stats.TryQueueDamage(bullet.damage)) bullet.ReturnToPool();
    }
}
