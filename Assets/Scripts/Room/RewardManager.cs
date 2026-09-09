using UnityEngine;

public class RewardManager : MonoBehaviour
{
    public static RewardManager Instance { get; private set; }

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void SpawnReward(LootTableData lootTableData, Vector3 position)
    {
        if (lootTableData == null)
        {
            Debug.LogWarning("보상 테이블 데이터가 설정되지 않았습니다.");
            return;
        }

        ItemData droppedItem = lootTableData.GetRandomItem(0,
            GameData.Instance == null || GameData.Instance.selectedCharacter == GameData.CharacterType.Reisen);


        if (droppedItem != null && droppedItem.worldPrefab != null)
        {
            Debug.Log("보상 스폰됨: " + droppedItem.itemName);

            GameObject pickup = Instantiate(droppedItem.worldPrefab, position, Quaternion.identity);
            
            ItemPickup itemPickup = pickup.GetComponent<ItemPickup>();
            if (itemPickup != null)
            {
                itemPickup.itemData = droppedItem;
            }
        }
        else
        {
            Debug.LogWarning("드롭될 아이템이 없거나 프리팹이 연결되지 않았습니다.");
        }
    }
}
