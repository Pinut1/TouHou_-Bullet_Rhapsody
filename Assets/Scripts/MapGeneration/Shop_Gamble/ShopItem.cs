using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 상점 아이템 슬롯 하나.
/// ShopUIManager가 Instantiate해서 Setup()으로 데이터를 주입합니다.
///
/// [프리팹 구성]
/// ShopItemSlot
///   ├─ ItemIcon        (Image)
///   ├─ SoldOutOverlay  (Image — SOLD OUT 스프라이트, 기본 비활성)
///   ├─ ItemNameText    (TextMeshProUGUI)
///   ├─ PriceText       (TextMeshProUGUI)
///   └─ BuyButton       (Button)
/// </summary>
public class ShopItem : MonoBehaviour
{
    [Header("UI 참조")]
    [SerializeField] private Image            itemIcon;
    [SerializeField] private Image            soldOutOverlay; // SOLD OUT 스프라이트 오버레이
    [SerializeField] private TextMeshProUGUI  itemNameText;
    [SerializeField] private TextMeshProUGUI  priceText;
    [SerializeField] private Button           buyButton;

    private ItemData        _itemData;
    private int             _price;
    private PlayerInventory _inventory;
    private GameObject      _playerGO;
    private bool            _sold = false;

    /// <summary>ShopUIManager의 전체 판매 완료 체크용</summary>
    public bool IsSold => _sold;

    // ─────────────────────────────────────────────
    //  초기화
    // ─────────────────────────────────────────────
    public void Setup(ItemData itemData, int price, PlayerInventory inventory)
    {
        _itemData  = itemData;
        _price     = price;
        _inventory = inventory;
        _playerGO  = inventory != null ? inventory.gameObject : null;

        if (itemIcon     != null && itemData.itemIcon != null) itemIcon.sprite = itemData.itemIcon;
        if (itemNameText != null) itemNameText.text = itemData.itemName;
        if (priceText    != null) priceText.text    = $"{price} G";

        if (soldOutOverlay != null) soldOutOverlay.gameObject.SetActive(false);

        buyButton?.onClick.AddListener(TryBuy);
        RefreshButton();
    }

    // ─────────────────────────────────────────────
    //  구매 시도
    // ─────────────────────────────────────────────
    void TryBuy()
    {
        if (_sold)
        {
            ShopUIManager.Instance?.ShowDialogue(ShopDialogueType.SoldOut);
            return;
        }
        if (_inventory == null || _itemData == null) return;

        if (!LootTableData.IsEligible(_itemData, LootTableData.IsReisenPlayer(_playerGO)))
            return;

        if (!_inventory.TrySpendGold(_price))
        {
            ShopUIManager.Instance?.ShowDialogue(ShopDialogueType.NoGold);
            Debug.Log("[ShopItem] 골드 부족!");
            return;
        }

        ItemApplier.Apply(_itemData, _playerGO);

        _sold = true;
        MarkAsSold();

        // 구매 성공 대사 (전체 판매 완료 여부 포함)
        ShopUIManager.Instance?.OnItemPurchased();

        Debug.Log($"[ShopItem] {_itemData.itemName} 구매 완료 (-{_price}G)");
    }

    // ─────────────────────────────────────────────
    //  SOLD OUT 처리
    // ─────────────────────────────────────────────
    void MarkAsSold()
    {
        RefreshButton();

        // SOLD OUT 오버레이 이미지 우선 사용, 없으면 텍스트로 대체
        if (soldOutOverlay != null)
        {
            soldOutOverlay.gameObject.SetActive(true);
            if (itemIcon != null) itemIcon.color = new Color(1f, 1f, 1f, 0.4f);
        }
        else
        {
            if (itemIcon     != null) itemIcon.color     = new Color(0.3f, 0.3f, 0.3f, 0.5f);
            if (itemNameText != null) itemNameText.text  = "SOLD OUT";
        }

        if (priceText != null) priceText.text = "";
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
