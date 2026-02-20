using UnityEngine;

[System.Serializable]
public class LootEntry
{
    public ItemData item;
    public int weight = 10;  // 가중치 (높을수록 자주 나옴)
}

public class RewardManager : MonoBehaviour
{
    public LootEntry[] lootTable;  // 가중치 테이블

    public void SpawnReward(Vector3 position)
    {
        if (lootTable == null || lootTable.Length == 0) return;

        // 가중치 합산
        int totalWeight = 0;
        foreach (var entry in lootTable)
            totalWeight += entry.weight;

        // 랜덤 뽑기
        int roll = Random.Range(0, totalWeight);
        int cumulative = 0;

        foreach (var entry in lootTable)
        {
            cumulative += entry.weight;
            if (roll < cumulative)
            {
                Debug.Log("보상: " + entry.item.itemName + " (확률 " + 
                    (entry.weight * 100f / totalWeight).ToString("F1") + "%)");

                GameObject pickup = Instantiate(entry.item.worldPrefab, position, Quaternion.identity);
                pickup.GetComponent<ItemPickup>().itemData = entry.item;
                return;
            }
        }
    }
}

