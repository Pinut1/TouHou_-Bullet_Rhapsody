using UnityEngine;

public class PlayerBombController : MonoBehaviour
{
    [SerializeField, Range(1, 3)] private int defaultCapacity = 1;
    [SerializeField] private float immunitySeconds = 2f;

    public int Capacity => _inventory != null ? _inventory.BombCapacity : _configuredCapacity;
    public bool WasActivatedThisFrame { get; private set; }

    private PlayerInventory _inventory;
    private PlayerStats _stats;
    private bool _isReisen;
    private int _configuredCapacity;

    public void Initialize(bool isReisen, int restoredCapacity)
    {
        _isReisen = isReisen;
        _inventory = GetComponent<PlayerInventory>();
        _stats = GetComponent<PlayerStats>();
        if (!isReisen)
        {
            _configuredCapacity = _inventory != null ? _inventory.BombCapacity : 0;
            return;
        }
        _configuredCapacity = Mathf.Clamp(restoredCapacity > 0 ? restoredCapacity : defaultCapacity, 1, 3);
        if (_inventory != null) _inventory.SetBombCapacity(_configuredCapacity);
    }

    public bool TryActivate()
    {
        WasActivatedThisFrame = false;
        if (!_isReisen || _inventory == null || _stats == null || _inventory.Bombs <= 0 || _stats.isDead ||
            (TimeManager.Instance != null && TimeManager.Instance.IsGameplayPaused))
            return false;

        if (!_inventory.TryUseBomb()) return false;
        _stats.CancelPendingDamage();
        _stats.GrantImmunity(PlayerStats.ImmunitySource.Bomb, immunitySeconds);
        ClearEnemyBullets();
        WasActivatedThisFrame = true;
        return true;
    }

    private static void ClearEnemyBullets()
    {
        EnemyBullet[] bullets = FindObjectsByType<EnemyBullet>(FindObjectsSortMode.None);
        foreach (EnemyBullet bullet in bullets)
            if (bullet != null && bullet.gameObject.activeInHierarchy) bullet.ReturnToPool();
    }

    private void LateUpdate() => WasActivatedThisFrame = false;
}
