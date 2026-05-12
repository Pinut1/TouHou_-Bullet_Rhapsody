using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 보스 탄막 오브젝트 풀 — 프리팹별 Queue로 관리.
/// Boss.FireBullet() / EnemyBullet.ReturnToPool()에서만 사용.
/// 씬에 배치 불필요 — Instance 접근 시 자동 생성.
/// </summary>
public class BulletPool : MonoBehaviour
{
    private static BulletPool _instance;
    public static BulletPool Instance
    {
        get
        {
            if (_instance == null)
            {
                var go = new GameObject("BulletPool");
                _instance = go.AddComponent<BulletPool>();
            }
            return _instance;
        }
    }

    private readonly Dictionary<GameObject, Queue<GameObject>> _pools = new();

    void Awake()
    {
        if (_instance != null && _instance != this) { Destroy(gameObject); return; }
        _instance = this;
    }

    void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }

    /// <summary>풀에서 탄을 꺼내 활성화. 없으면 새로 Instantiate.</summary>
    public GameObject Get(GameObject prefab, Vector2 pos, Quaternion rot)
    {
        if (!_pools.TryGetValue(prefab, out var queue))
            _pools[prefab] = queue = new Queue<GameObject>();

        GameObject bullet;
        while (queue.Count > 0)
        {
            bullet = queue.Dequeue();
            if (bullet != null)
            {
                bullet.transform.SetPositionAndRotation(pos, rot);
                bullet.SetActive(true);
                return bullet;
            }
        }

        bullet = Instantiate(prefab, pos, rot);
        if (bullet.TryGetComponent<EnemyBullet>(out var eb))
            eb.OriginalPrefab = prefab;
        return bullet;
    }

    /// <summary>탄을 풀에 반환. EnemyBullet.ReturnToPool()에서 호출.</summary>
    public void Return(GameObject prefab, GameObject bullet)
    {
        if (bullet == null) return;
        bullet.SetActive(false);

        if (!_pools.TryGetValue(prefab, out var queue))
            _pools[prefab] = queue = new Queue<GameObject>();
        queue.Enqueue(bullet);
    }
}
