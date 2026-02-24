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
            int finalWeight = entry.weight;

            if (entry.item != null)
            {
                float luckMultiplier = 0f;
                
                switch (entry.item.rarity)
                {
                    case ItemData.ItemRarity.Common:
                        luckMultiplier = 0f; 
                        break;
                    case ItemData.ItemRarity.Rare:
                        luckMultiplier = 0.10f * playerLuck; 
                        break;
                    case ItemData.ItemRarity.SuperRare:
                        luckMultiplier = 0.20f * playerLuck; 
                        break;
                    case ItemData.ItemRarity.Unique:
                        luckMultiplier = 0.05f * playerLuck;
                        break;
                }
                
                finalWeight = Mathf.Max(1, Mathf.RoundToInt(entry.weight * (1f + luckMultiplier)));
            }

            currentWeights[i] = finalWeight;
            totalWeight += finalWeight;
        }

        int roll = Random.Range(0, totalWeight);
        int cumulative = 0;

        for (int i = 0; i < lootTable.Length; i++)
        {
            cumulative += currentWeights[i];
            if (roll < cumulative)
            {
                return lootTable[i].item;
            }
        }
        return null;
    }
}
