using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 상점 NPC 프리팹에 붙는 컴포넌트.
///
/// [흐름]
/// 1. 플레이어 NPC 접근 → interactPrompt 표시
/// 2. E키 → 상점 패널 열기 (최초 1회 아이템 추첨)
/// 3. E키 또는 범위 이탈 → 패널 닫기
/// 4. 재접근 → E키 → 동일 아이템 목록으로 패널 재오픈
///
/// [NPC 프리팹 구성]
///   ShopNPC
///     ├─ SpriteRenderer
///     ├─ CircleCollider2D (Is Trigger: ON)
///     └─ ShopRoom.cs
///        → lootTable      (ScriptableObject — 프리팹 내 연결 OK)
///        → interactPrompt (NPC 자식 오브젝트 — 프리팹 내 연결 OK)
///
/// [씬에 필요]
///   ShopUIManager 싱글턴 오브젝트 (Panel, ItemSlotParent, Prefab 연결)
/// </summary>
public class ShopRoom : MonoBehaviour
{
    [Header("아이템 데이터")]
    public LootTableData lootTable;
    public int           itemCount = 3;

    [Header("인터랙션 프롬프트 (NPC 자식 오브젝트)")]
    public GameObject interactPrompt;

    // ── 상태 ──────────────────────────────────────────────
    private bool            _itemsSpawned  = false;
    private bool            _panelOpen     = false;
    private bool            _playerInRange = false;
    private PlayerInventory _inventory;

    // 아이템 캐싱 (재오픈 시 동일 목록 유지)
    private List<ItemData> _items  = new List<ItemData>();
    private int[]          _prices;

    // ─────────────────────────────────────────────
    void Start()
    {
        if (interactPrompt != null) interactPrompt.SetActive(false);
    }

    // ─────────────────────────────────────────────
    //  트리거 감지
    // ─────────────────────────────────────────────
    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        _playerInRange = true;
        _inventory     = other.GetComponent<PlayerInventory>();
        if (interactPrompt != null && !_panelOpen)
            interactPrompt.SetActive(true);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        _playerInRange = false;
        if (interactPrompt != null) interactPrompt.SetActive(false);
        CloseShop();
    }

    // ─────────────────────────────────────────────
    //  E키 — 패널 토글
    // ─────────────────────────────────────────────
    void Update()
    {
        if (!_playerInRange) return;
        if (!Input.GetKeyDown(KeyCode.E)) return;

        if (_panelOpen) CloseShop();
        else            OpenShop();
    }

    // ─────────────────────────────────────────────
    //  패널 열기 / 닫기
    // ─────────────────────────────────────────────
    void OpenShop()
    {
        if (ShopUIManager.Instance == null)
        {
            Debug.LogError("[ShopRoom] ShopUIManager가 씬에 없습니다!");
            return;
        }

        // 최초 진입 시만 아이템 추첨
        bool isFirstOpen = !_itemsSpawned;
        if (!_itemsSpawned)
        {
            PickItems();
            _itemsSpawned = true;
        }

        _panelOpen = true;
        if (interactPrompt != null) interactPrompt.SetActive(false);
        ShopUIManager.Instance.OpenShop(_items, _prices, _inventory, isFirstOpen);
    }

    void CloseShop()
    {
        if (!_panelOpen) return;
        _panelOpen = false;
        ShopUIManager.Instance?.CloseShop();
        if (_playerInRange && interactPrompt != null)
            interactPrompt.SetActive(true);
    }

    // ─────────────────────────────────────────────
    //  아이템 풀 구성 (최초 1회)
    // ─────────────────────────────────────────────
    void PickItems()
    {
        if (lootTable == null)
        {
            Debug.LogError("[ShopRoom] lootTable이 null입니다. Inspector에서 연결하세요.");
            return;
        }

        _items  = new List<ItemData>();
        _prices = new int[itemCount];

        int attempts = 0;
        while (_items.Count < itemCount && attempts < 30)
        {
            attempts++;
            ItemData item = lootTable.GetRandomItem(0,
                LootTableData.IsReisenPlayer(_inventory != null ? _inventory.gameObject : null));
            if (item != null && !_items.Contains(item))
                _items.Add(item);
        }

        for (int i = 0; i < _items.Count; i++)
            _prices[i] = _items[i].itemValue;

        Debug.Log($"[ShopRoom] 아이템 {_items.Count}개 구성 완료");
    }
}
