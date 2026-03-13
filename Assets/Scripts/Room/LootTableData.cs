using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class LootItem
{
    public ItemData item;
    public int weight = 10;
}

[CreateAssetMenu(fileName = "New Loot Table", menuName = "Loot/Loot Table")]
public class LootTableData : ScriptableObject
{
    public string tableName;
    public LootItem[] lootTable;

    public ItemData GetRandomItem(int playerLuck = 0)
    {
        if (lootTable == null || lootTable.Length == 0) return null;

        int totalWeight = 0;
        int[] currentWeights = new int[lootTable.Length];
        
        for (int i = 0; i < lootTable.Length; i++)
        {
            var entry = lootTable[i];

            // ★ item이 null인 슬롯은 가중치 0 (선택 불가)
            if (entry.item == null) { currentWeights[i] = 0; continue; }

            float luckMultiplier = 0f;
            switch (entry.item.rarity)
            {
                case ItemData.ItemRarity.Common:    luckMultiplier = 0f;                break;
                case ItemData.ItemRarity.Rare:      luckMultiplier = 0.10f * playerLuck; break;
                case ItemData.ItemRarity.SuperRare: luckMultiplier = 0.20f * playerLuck; break;
                case ItemData.ItemRarity.Unique:    luckMultiplier = 0.05f * playerLuck; break;
            }

            int finalWeight = Mathf.Max(1, Mathf.RoundToInt(entry.weight * (1f + luckMultiplier)));
            currentWeights[i] = finalWeight;
            totalWeight += finalWeight;
        }

        if (totalWeight == 0)
        {
            Debug.LogWarning($"[LootTable] '{tableName}' 전체 가중치 0 — 아이템 설정을 확인하세요.");
            return null;
        }

        int roll = Random.Range(0, totalWeight);
        int cumulative = 0;

        for (int i = 0; i < lootTable.Length; i++)
        {
            if (currentWeights[i] == 0) continue;
            cumulative += currentWeights[i];
            if (roll < cumulative)
            {
                Debug.Log($"[LootTable] '{tableName}' roll={roll}/{totalWeight} → {lootTable[i].item.itemName} (weight={currentWeights[i]})");
                return lootTable[i].item;
            }
        }
        return null;
    }
}
