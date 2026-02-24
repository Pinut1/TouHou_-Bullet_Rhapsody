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

    public ItemRarity rarity;  // 희귀도 추가

    public enum ItemRarity
    {
        Common,
        Rare,
        SuperRare,
        Unique
    }

    public enum ItemType
    {
        Health,
        Armor,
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
