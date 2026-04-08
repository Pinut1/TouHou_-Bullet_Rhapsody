using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 상점 아이템 슬롯 하나.
/// ShopRoom이 Instantiate해서 데이터를 주입합니다.
///
/// [프리팹 구성]
/// ShopItemSlot
///   ├─ ItemIcon      (Image)
///   ├─ ItemNameText  (TextMeshProUGUI)
///   ├─ PriceText     (TextMeshProUGUI)
///   └─ BuyButton     (Button)
/// </summary>
public class ShopItem : MonoBehaviour
{
    [Header("UI 참조")]
    [SerializeField] private Image            itemIcon;
    [SerializeField] private TextMeshProUGUI  itemNameText;
    [SerializeField] private TextMeshProUGUI  priceText;
    [SerializeField] private Button           buyButton;

    private ItemData         _itemData;
    private int              _price;
    private PlayerInventory  _inventory;
    private GameObject       _playerGO;
    private bool             _sold = false;

    // ─────────────────────────────────────────────
    //  초기화
    // ─────────────────────────────────────────────
    public void Setup(ItemData itemData, int price, PlayerInventory inventory)
    {
        _itemData  = itemData;
        _price     = price;
        _inventory = inventory;
        _playerGO  = inventory != null ? inventory.gameObject : null;

        // UI 세팅
        if (itemIcon     != null && itemData.itemIcon != null) itemIcon.sprite = itemData.itemIcon;
        if (itemNameText != null) itemNameText.text = itemData.itemName;
        if (priceText    != null) priceText.text    = $"{price} G";

        buyButton?.onClick.AddListener(TryBuy);
        RefreshButton();
    }

    // ─────────────────────────────────────────────
    //  구매 시도
    // ─────────────────────────────────────────────
    void TryBuy()
    {
        if (_sold || _inventory == null || _itemData == null) return;
        if (_inventory.gold < _price)
        {
            Debug.Log("[ShopItem] 골드 부족!");
            return;
        }

        _inventory.SpendGold(_price);
        ApplyItem();

        _sold = true;
        RefreshButton();

        // 슬롯 비활성화 (팔린 아이템 표시)
        if (itemIcon     != null) itemIcon.color = new Color(0.3f, 0.3f, 0.3f, 0.5f);
        if (itemNameText != null) itemNameText.text = "SOLD";
        if (priceText    != null) priceText.text = "";

        Debug.Log($"[ShopItem] {_itemData.itemName} 구매 완료 (-{_price}G)");
    }

    // ─────────────────────────────────────────────
    //  아이템 효과 적용
    //  ItemPickup과 동일한 로직
    // ─────────────────────────────────────────────
    void ApplyItem()
    {
        GameObject player = _playerGO != null ? _playerGO : GameObject.FindWithTag("Player");
        if (player == null) return;

        switch (_itemData.itemType)
        {
            case ItemData.ItemType.Health:
                player.GetComponent<PlayerStats>()?.Heal(_itemData.itemValue);
                break;

            case ItemData.ItemType.Armor:
                player.GetComponent<PlayerStats>()?.AddArmor(_itemData.itemValue);
                break;

            case ItemData.ItemType.Bomb:
                player.GetComponent<PlayerInventory>()?.AddBomb(_itemData.itemValue);
                break;

            case ItemData.ItemType.Key:
                player.GetComponent<PlayerInventory>()?.AddKey(_itemData.itemValue);
                break;

            case ItemData.ItemType.Gold:
                player.GetComponent<PlayerInventory>()?.AddGold(_itemData.itemValue);
                break;

            case ItemData.ItemType.Weapon:
                player.GetComponent<WeaponInventory>()?.AddWeapon(_itemData.weaponData);
                break;

            default:
                // 월드 아이템으로 드롭 (아직 구현 안 된 타입)
                if (_itemData.worldPrefab != null)
                    Instantiate(_itemData.worldPrefab, player.transform.position, Quaternion.identity);
                break;
        }
    }

    // ─────────────────────────────────────────────
    //  버튼 상태 갱신
    // ─────────────────────────────────────────────
    void RefreshButton()
    {
        if (buyButton != null)
            buyButton.interactable = !_sold;
    }
}
