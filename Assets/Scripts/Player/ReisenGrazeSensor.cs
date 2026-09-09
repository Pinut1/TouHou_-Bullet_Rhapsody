using UnityEngine;

public class ReisenGrazeSensor : MonoBehaviour
{
    private PlayerCombatKit _kit;

    public void Bind(PlayerCombatKit kit) => _kit = kit;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.layer != LayerMask.NameToLayer("Enemy_Bullet")) return;
        EnemyBullet bullet = other.GetComponent<EnemyBullet>();
        if (bullet != null) _kit?.QueueGrazeCandidate(bullet);
    }
}
