using UnityEngine;
using System.Collections;

public class ItemPickup : MonoBehaviour
{
    public ItemData itemData;
    public WeaponData weaponData;

    private bool canPickup = true;  // 픽업 가능 여부

    /// <summary>
    /// 드랍된 아이템은 일정 시간 동안 픽업 불가
    /// </summary>
    public void DisablePickup(float delay)
    {
        canPickup = false;
        StartCoroutine(EnablePickupAfter(delay));
    }

    IEnumerator EnablePickupAfter(float delay)
    {
        yield return new WaitForSeconds(delay);
        canPickup = true;
    }

    void OnTriggerEnter2D(Collider2D triggerInfo)
    {
        if (!canPickup) return;  // 딜레이 중이면 무시

        if(triggerInfo.CompareTag("Player"))    
        {
            if (itemData == null || !LootTableData.IsEligible(itemData, LootTableData.IsReisenPlayer(triggerInfo.gameObject)))
                return;
            bool consumed = true;
            if(itemData.itemType == ItemData.ItemType.Weapon)
            {
                WeaponInventory inventory = triggerInfo.GetComponent<WeaponInventory>();
                consumed = inventory != null && inventory.AddWeapon(itemData.weaponData);
            }
            else if (itemData.itemType == ItemData.ItemType.Health)
            {
                PlayerStats playerStats = triggerInfo.GetComponent<PlayerStats>();
                if(playerStats != null) playerStats.Heal(itemData.itemValue);
            }
            else if (itemData.itemType == ItemData.ItemType.Armor)
            {
                PlayerStats playerStats = triggerInfo.GetComponent<PlayerStats>();
                if(playerStats != null) playerStats.AddArmor(itemData.itemValue);
            }
            else if (itemData.itemType == ItemData.ItemType.Speed)
            {
                // 속도 증가 로직
            }
            else if (itemData.itemType == ItemData.ItemType.Bomb)
            {
                PlayerInventory inventory = triggerInfo.GetComponent<PlayerInventory>();
                inventory.AddBomb(itemData.itemValue);
            }
            else if (itemData.itemType == ItemData.ItemType.Key)
            {
                PlayerInventory inventory = triggerInfo.GetComponent<PlayerInventory>();
                inventory.AddKey(itemData.itemValue);
            }
            else if (itemData.itemType == ItemData.ItemType.Gold)
            {
                PlayerInventory inventory = triggerInfo.GetComponent<PlayerInventory>();
                inventory.AddGold(itemData.itemValue);
            }
            if (consumed) Destroy(gameObject);
        }
    }
}
