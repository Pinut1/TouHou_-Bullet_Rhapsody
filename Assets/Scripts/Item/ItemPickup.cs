using UnityEngine;

public class ItemPickup : MonoBehaviour
{
    public ItemData itemData;
    public WeaponData weaponData;   
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    void OnTriggerEnter2D(Collider2D triggerInfo)
    {
        if(triggerInfo.CompareTag("Player"))    
        {
            // 무기 아이템인 경우   
            if(itemData.itemType == ItemData.ItemType.Weapon)
            {
                WeaponInventory inventory = triggerInfo.GetComponent<WeaponInventory>();
                inventory.AddWeapon(itemData.weaponData);  // 무기 데이터 전달!
            }
            else if (itemData.itemType == ItemData.ItemType.Health)
            {
                // 체력 회복 로직
                PlayerHealth playerHealth = triggerInfo.GetComponent<PlayerHealth>();
                playerHealth.Heal(itemData.itemValue);

            }
            else if (itemData.itemType == ItemData.ItemType.Speed)
            {
                // 속도 증가 로직
            }
            Destroy(gameObject);
        }
    }
}
