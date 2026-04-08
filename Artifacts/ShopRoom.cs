using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 상점방 — 입장 시 아이템 1회 진열, NPC에게 E키로 패널 재오픈 가능.
///
/// [흐름]
/// 1. BattleTrigger → RoomController.StartBattle() → ShopRoom.InitShop()
///    : 아이템 스폰(1회) + 패널 오픈
/// 2. 플레이어가 상점을 닫고 이동 후 다시 NPC에 접근 → E키 → 패널 재오픈
///
/// [씬 세팅]
/// - 상점 NPC 오브젝트에 CircleCollider2D(IsTrigger) 추가
/// - 이 스크립트(ShopRoom)를 NPC 오브젝트에 추가
///   (또는 RoomController가 AddComponent로 주입)
///
/// [ShopUI 구성]
/// ShopPanel
///   ├─ ShopItemSlot x3 (ShopItem.cs 포함 프리팹)
///   │   ├─ ItemIcon     (Image)
///   │   ├─ ItemNameText (TMP)
///   │   ├─ PriceText    (TMP)
///   │   └─ BuyButton    (Button)
///   └─ CloseButton (Button)
/// </summary>
public class ShopRoom : MonoBehaviour
{
    [Header("아이템 데이터")]
    public LootTableData lootTable;
    public int           itemCount = 3;
    public int           priceMin  = 15;
    public int           priceMax  = 40;

    [Header("UI")]
    public GameObject                shopPanel;      // 상점 패널 (기본 비활성화)
    public Transform                 itemSlotParent; // 슬롯들이 들어갈 부모 Transform
    public GameObject                shopItemPrefab; // ShopItem.cs 포함 프리팹
    public UnityEngine.UI.Button     closeButton;

    [Header("인터랙션 프롬프트 (선택)")]
    public GameObject interactPrompt;  // "E: 상점 열기" 안내 UI

    // ── 상태 ──────────────────────────────────────────────
    private bool            _itemsSpawned  = false;  // 아이템 스폰 여부 (1회만)
    private bool            _panelOpen     = false;
    private bool            _playerInRange = false;
    private PlayerInventory _inventory;

    // ─────────────────────────────────────────────
    void Start()
    {
        if (shopPanel    != null) shopPanel.SetActive(false);
        if (interactPrompt != null) interactPrompt.SetActive(false);

        closeButton?.onClick.AddListener(CloseShop);
    }

    // ─────────────────────────────────────────────
    //  플레이어 감지 (NPC CircleCollider2D IsTrigger)
    // ─────────────────────────────────────────────
    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        _playerInRange = true;
        _inventory     = other.GetComponent<PlayerInventory>();
        if (interactPrompt != null) interactPrompt.SetActive(true);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        _playerInRange = false;
        if (interactPrompt != null) interactPrompt.SetActive(false);
        CloseShop();
    }

    // ─────────────────────────────────────────────
    //  E키 입력 — 범위 내에서만 토글
    // ─────────────────────────────────────────────
    void Update()
    {
        if (!_playerInRange) return;
        if (Input.GetKeyDown(KeyCode.E))
        {
            if (_panelOpen) CloseShop();
            else            OpenShop();
        }
    }

    // ─────────────────────────────────────────────
    //  외부 호출 — RoomController.StartBattle()에서 호출
    //  방 첫 입장 시 아이템 스폰 + 패널 오픈
    // ─────────────────────────────────────────────
    public void InitShop()
    {
        if (_inventory == null)
            _inventory = FindFirstObjectByType<PlayerInventory>();

        // 아이템 스폰은 딱 1회
        if (!_itemsSpawned)
        {
            SpawnItems();
            _itemsSpawned = true;
        }

        OpenShop();
    }

    // ─────────────────────────────────────────────
    //  패널 열기 / 닫기
    // ─────────────────────────────────────────────
    public void OpenShop()
    {
        _panelOpen = true;
        if (interactPrompt != null) interactPrompt.SetActive(false);
        if (shopPanel      != null) shopPanel.SetActive(true);
    }

    public void CloseShop()
    {
        _panelOpen = false;
        if (shopPanel != null) shopPanel.SetActive(false);
        // 범위 안에 있으면 프롬프트 복귀
        if (_playerInRange && interactPrompt != null)
            interactPrompt.SetActive(true);
    }

    // ─────────────────────────────────────────────
    //  아이템 진열 (1회)
    // ─────────────────────────────────────────────
    void SpawnItems()
    {
        if (lootTable == null || shopItemPrefab == null || itemSlotParent == null)
        {
            Debug.LogWarning("[ShopRoom] Inspector 연결 필요 (lootTable / shopItemPrefab / itemSlotParent)");
            return;
        }

        // 중복 없이 뽑기
        List<ItemData> picked = new List<ItemData>();
        int attempts = 0;
        while (picked.Count < itemCount && attempts < 30)
        {
            attempts++;
            ItemData item = lootTable.GetRandomItem();
            if (item != null && !picked.Contains(item))
                picked.Add(item);
        }

        foreach (var item in picked)
        {
            int        price   = Random.Range(priceMin, priceMax + 1);
            GameObject slotObj = Instantiate(shopItemPrefab, itemSlotParent);
            if (slotObj.TryGetComponent<ShopItem>(out var shopItem))
                shopItem.Setup(item, price, _inventory);
        }

        Debug.Log($"[ShopRoom] 아이템 {picked.Count}개 진열 완료");
    }
}
