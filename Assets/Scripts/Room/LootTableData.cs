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

    public ItemData GetRandomItem(int playerLuck = 0, bool reisenRestrictions = false)
    {
        if (lootTable == null || lootTable.Length == 0) return null;

        int totalWeight = 0;
        int[] currentWeights = new int[lootTable.Length];
        
        for (int i = 0; i < lootTable.Length; i++)
        {
            var entry = lootTable[i];
            
            // 아이템이 비어있으면 가중치 0 처리하여 뽑히지 않게 함
            if (entry == null || !IsEligible(entry.item, reisenRestrictions))
            {
                currentWeights[i] = 0;
                continue;
            }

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
            
            int finalWeight = Mathf.Max(1, Mathf.RoundToInt(entry.weight * (1f + luckMultiplier)));

            currentWeights[i] = finalWeight;
            totalWeight += finalWeight;
        }

        if (totalWeight <= 0) return null;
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

    public bool HasEligibleItems(bool reisenRestrictions)
    {
        if (lootTable == null) return false;
        foreach (LootItem entry in lootTable)
            if (entry != null && IsEligible(entry.item, reisenRestrictions)) return true;
        return false;
    }

    public static bool IsEligible(ItemData item, bool reisenRestrictions)
    {
        if (item == null) return false;
        if (!reisenRestrictions) return true;
        return item.itemType != ItemData.ItemType.Weapon &&
               item.itemType != ItemData.ItemType.Key &&
               item.itemType != ItemData.ItemType.Exp;
    }

    public static bool IsReisenPlayer(GameObject player)
    {
        PlayerRuntimeBootstrap bootstrap = player != null ? player.GetComponent<PlayerRuntimeBootstrap>() : null;
        if (bootstrap != null && bootstrap.IsInitialized) return bootstrap.IsReisen;
        return GameData.Instance == null || GameData.Instance.selectedCharacter == GameData.CharacterType.Reisen;
    }
}
