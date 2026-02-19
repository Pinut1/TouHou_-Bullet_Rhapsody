using UnityEngine;

[CreateAssetMenu(fileName = "New Item", menuName = "Item")]

public class ItemData : ScriptableObject
{
    [Header("무기 전용 (Weapon Only)")]
    public WeaponData weaponData;  // 무기 아이템일 때만 사용

    public GameObject worldPrefab;
    public string itemName;
    public string itemDescription;
    public Sprite itemIcon;
    public ItemType itemType;
    public int itemValue;
    public enum ItemType
    {
        Health,
        Key,
        Bomb,
        Stamina,
        Speed,
        Attack,
        Defense,
        Critical,
        Luck,
        Gold,
        Exp,
        Weapon,
    }

}
