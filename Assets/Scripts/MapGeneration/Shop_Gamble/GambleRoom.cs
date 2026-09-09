using UnityEngine;

/// <summary>
/// 겜블 NPC 프리팹에 붙는 컴포넌트.
///
/// [흐름]
/// 1. 플레이어 NPC 접근 → interactPrompt 표시
/// 2. E키 → 겜블 패널 열기
/// 3. E키 또는 범위 이탈 → 패널 닫기
///
/// [NPC 프리팹 구성]
///   GambleNPC
///     ├─ SpriteRenderer
///     ├─ CircleCollider2D (Is Trigger: ON)
///     └─ GambleRoom.cs
///        → lootTable      (ScriptableObject — 프리팹 내 연결 OK)
///        → interactPrompt (NPC 자식 — 프리팹 내 연결 OK)
///
/// [씬에 필요]
///   GambleUIManager 싱글턴 오브젝트
/// </summary>
public class GambleRoom : MonoBehaviour
{
    [Header("아이템 데이터")]
    public LootTableData lootTable;
    public int cost     = 25;
    public int maxTries = 3;

    [Header("인터랙션 프롬프트 (NPC 자식 오브젝트)")]
    public GameObject interactPrompt;

    // ── 상태 ──────────────────────────────────────────────
    private bool            _uiOpen        = false;
    private bool            _playerInRange = false;
    private int             _triesLeft;
    private PlayerInventory _inventory;
    private GameObject      _playerGO;

    // ─────────────────────────────────────────────
    void Start()
    {
        _triesLeft = maxTries;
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
        _playerGO      = other.gameObject;
        if (interactPrompt != null && !_uiOpen)
            interactPrompt.SetActive(true);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        _playerInRange = false;
        if (interactPrompt != null) interactPrompt.SetActive(false);
        CloseUI();
    }

    // ─────────────────────────────────────────────
    //  E키 — 패널 토글
    // ─────────────────────────────────────────────
    void Update()
    {
        if (!_playerInRange) return;
        if (!Input.GetKeyDown(KeyCode.E)) return;

        if (_uiOpen) CloseUI();
        else         OpenGamble();
    }

    // ─────────────────────────────────────────────
    //  겜블 열기 / 닫기
    // ─────────────────────────────────────────────
    public void OpenGamble()
    {
        if (_inventory == null)
            _inventory = FindFirstObjectByType<PlayerInventory>();
        if (_playerGO == null && _inventory != null)
            _playerGO = _inventory.gameObject;

        if (GambleUIManager.Instance == null)
        {
            Debug.LogError("[GambleRoom] GambleUIManager가 씬에 없습니다!");
            return;
        }

        _uiOpen = true;
        if (interactPrompt != null) interactPrompt.SetActive(false);
        GambleUIManager.Instance.OpenGamble(this, cost, _triesLeft);
    }

    void CloseUI()
    {
        if (!_uiOpen) return;
        _uiOpen = false;
        GambleUIManager.Instance?.CloseGamble();
        if (_playerInRange && interactPrompt != null)
            interactPrompt.SetActive(true);
    }

    /// <summary>GambleUIManager CloseButton 콜백</summary>
    public void OnUIClose()
    {
        _uiOpen = false;
        if (_playerInRange && interactPrompt != null)
            interactPrompt.SetActive(true);
    }

    // ─────────────────────────────────────────────
    //  겜블 도전 — GambleUIManager.gambleButton이 호출
    // ─────────────────────────────────────────────
    public void TryGamble()
    {
        if (_inventory == null || lootTable == null) return;

        ItemData item = lootTable.GetRandomItem(0, LootTableData.IsReisenPlayer(_playerGO));
        if (item == null)
        {
            GambleUIManager.Instance?.SetGambleButtonInteractable(false);
            return;
        }

        if (_triesLeft <= 0)
        {
            GambleUIManager.Instance?.ShowResult("테위: 이제 그만~");
            return;
        }
        if (!_inventory.TrySpendGold(cost))
        {
            GambleUIManager.Instance?.ShowResult("테위: 골드가 없잖아~");
            return;
        }

        _triesLeft--;

        if (item == null)
        {
            GambleUIManager.Instance?.ShowResult("테위: 꽝이야~ 운이 없네!");
        }
        else
        {
            ItemApplier.Apply(item, _playerGO); // ← 공통 유틸 사용
            GambleUIManager.Instance?.ShowResult($"테위: 당첨! {item.itemName}!");
            Debug.Log($"[GambleRoom] 결과: {item.itemName} (-{cost}G)");
        }

        bool canGamble = _triesLeft > 0 && _inventory.gold >= cost;
        GambleUIManager.Instance?.RefreshUI(cost, _triesLeft);
        GambleUIManager.Instance?.SetGambleButtonInteractable(canGamble);
    }
}
