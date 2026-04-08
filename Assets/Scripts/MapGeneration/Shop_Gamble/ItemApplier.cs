using UnityEngine;

/// <summary>
/// ItemData를 플레이어에게 적용하는 공통 유틸 클래스.
/// ShopItem, GambleRoom 양쪽에서 중복으로 작성하던 switch 블록을 여기서 관리합니다.
/// </summary>
public static class ItemApplier
{
    /// <summary>
    /// ItemData 효과를 플레이어에게 즉시 적용합니다.
    /// </summary>
    /// <param name="itemData">적용할 아이템 데이터</param>
    /// <param name="player">플레이어 GameObject (null이면 태그로 자동 탐색)</param>
    public static void Apply(ItemData itemData, GameObject player = null)
    {
        if (itemData == null) return;

        if (player == null)
            player = GameObject.FindWithTag("Player");
        if (player == null)
        {
            Debug.LogWarning("[ItemApplier] 'Player' 태그 오브젝트를 찾을 수 없습니다.");
            return;
        }

        switch (itemData.itemType)
        {
            case ItemData.ItemType.Health:
                player.GetComponent<PlayerStats>()?.Heal(itemData.itemValue);
                break;

            case ItemData.ItemType.Armor:
                player.GetComponent<PlayerStats>()?.AddArmor(itemData.itemValue);
                break;

            case ItemData.ItemType.Bomb:
                player.GetComponent<PlayerInventory>()?.AddBomb(itemData.itemValue);
                break;

            case ItemData.ItemType.Key:
                player.GetComponent<PlayerInventory>()?.AddKey(itemData.itemValue);
                break;

            case ItemData.ItemType.Gold:
                player.GetComponent<PlayerInventory>()?.AddGold(itemData.itemValue);
                break;

            case ItemData.ItemType.Weapon:
                player.GetComponent<WeaponInventory>()?.AddWeapon(itemData.weaponData);
                break;

            default:
                // 미구현 타입 → 월드에 프리팹 드롭
                if (itemData.worldPrefab != null)
                    Object.Instantiate(itemData.worldPrefab, player.transform.position, Quaternion.identity);
                break;
        }

        Debug.Log($"[ItemApplier] {itemData.itemName} 효과 적용 완료");
    }
}
