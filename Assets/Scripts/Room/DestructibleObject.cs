using UnityEngine;

public class DestructibleObject : MonoBehaviour, IExplodable
{
    [Header("Drops")]
    public LootTableData lootTable;     // 부서질 때 드랍할 아이템 테이블
    public int dropCount = 1;           // 드랍 개수
    
    [Header("Effects")]
    public GameObject breakEffectPrefab; // 부서질 때 파티클

    public void OnExplosionHit(int explDamage)
    {
        // 폭발 데미지를 받으면 무조건 부서짐
        DestroyObject();
    }

    public void DestroyObject()
    {
        // 1. 파티클 이펙트
        if (breakEffectPrefab != null)
        {
            Instantiate(breakEffectPrefab, transform.position, Quaternion.identity);
        }

        // 2. 아이템 드랍
        if (RewardManager.Instance != null && lootTable != null)
        {
            Vector3 basePos = transform.position;
            for (int i = 0; i < dropCount; i++)
            {
                // 약간씩 흩뿌려지게
                Vector3 spawnPos = basePos + new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.5f, 0.5f), 0f);
                RewardManager.Instance.SpawnReward(lootTable, spawnPos);
            }
        }

        // 3. 오브젝트 파괴
        Destroy(gameObject);
    }
}
