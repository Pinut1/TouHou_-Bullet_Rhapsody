using UnityEngine;

public class RewardManager : MonoBehaviour
{
    public ItemData[] possibleItems; // 보상 아이템
    public ItemPickup pickup;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void SpawnReward(Vector3 position)
    {
     Debug.Log("possibleItems 개수: " + possibleItems.Length);
    
    int randomIndex = Random.Range(0, possibleItems.Length);
    ItemData selectedItem = possibleItems[randomIndex];
    
    Debug.Log("선택된 아이템: " + selectedItem.itemName);
    Debug.Log("프리팹: " + selectedItem.worldPrefab);

    GameObject pickup = Instantiate(selectedItem.worldPrefab, position, Quaternion.identity);

        pickup.GetComponent<ItemPickup>().itemData = selectedItem;
    }
}
