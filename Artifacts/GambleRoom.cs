using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 겜블방 — 테위 NPC에게 말 걸면 시작.
/// 
/// [씬 세팅]
/// 1. 겜블방 프리팹 안에 테위 NPC 스프라이트 오브젝트 배치
/// 2. 테위 오브젝트에 이 스크립트 + CircleCollider2D(IsTrigger) 추가
/// 3. GambleUI Canvas (기본 비활성화) 연결
///
/// [GambleUI 구성]
/// GamblePanel
///   ├─ DescText   (TextMeshProUGUI)
///   ├─ CostText   (TextMeshProUGUI)
///   ├─ TriesText  (TextMeshProUGUI — "남은 횟수: 3")
///   ├─ GambleButton (Button)
///   ├─ ResultText (TextMeshProUGUI)
///   └─ CloseButton (Button)
/// </summary>
public class GambleRoom : MonoBehaviour
{
    [Header("아이템 데이터")]
    public LootTableData lootTable;
    public int cost     = 25;   // 1회 비용
    public int maxTries = 3;    // 최대 도전 횟수

    [Header("UI")]
    public GameObject      gamblePanel;
    public TextMeshProUGUI descText;
    public TextMeshProUGUI costText;
    public TextMeshProUGUI triesText;
    public TextMeshProUGUI resultText;
    public Button          gambleButton;
    public Button          closeButton;

    [Header("인터랙션 프롬프트 (선택)")]
    public GameObject interactPrompt;  // "E: 말 걸기" 안내 UI

    private bool            _playerInRange = false;
    private bool            _uiOpen        = false;
    private int             _triesLeft;
    private PlayerInventory _inventory;
    private GameObject      _playerGO;

    // ─────────────────────────────────────────────
    void Start()
    {
        _triesLeft = maxTries;

        if (gamblePanel    != null) gamblePanel.SetActive(false);
        if (interactPrompt != null) interactPrompt.SetActive(false);

        gambleButton?.onClick.AddListener(TryGamble);
        closeButton?.onClick.AddListener(CloseUI);

        RefreshUI();
    }

    // ─────────────────────────────────────────────
    //  플레이어 감지
    // ─────────────────────────────────────────────
    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        _playerInRange = true;
        _inventory     = other.GetComponent<PlayerInventory>();
        _playerGO      = other.gameObject;
        if (interactPrompt != null) interactPrompt.SetActive(true);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        _playerInRange = false;
        if (interactPrompt != null) interactPrompt.SetActive(false);
        CloseUI();
    }

    // ─────────────────────────────────────────────
    //  E키 입력 감지
    // ─────────────────────────────────────────────
    void Update()
    {
        if (!_playerInRange) return;
        if (Input.GetKeyDown(KeyCode.E))
        {
            if (_uiOpen) CloseUI();
            else         OpenUI();
        }
    }

    // ─────────────────────────────────────────────
    //  UI 열기 / 닫기
    // ─────────────────────────────────────────────

    /// <summary>RoomController(패치)에서 호출 — 겜블방 입장 시 자동 오픈</summary>
    public void OpenGamble()
    {
        // 플레이어가 범위 밖일 때 RoomController가 호출하는 경우 대비
        if (_inventory == null)
            _inventory = FindFirstObjectByType<PlayerInventory>();
        if (_playerGO == null && _inventory != null)
            _playerGO = _inventory.gameObject;

        OpenUI();
    }

    void OpenUI()
    {
        _uiOpen = true;
        if (gamblePanel != null) gamblePanel.SetActive(true);
        if (resultText  != null) resultText.text = "";
        RefreshUI();
    }

    void CloseUI()
    {
        _uiOpen = false;
        if (gamblePanel != null) gamblePanel.SetActive(false);
    }

    // ─────────────────────────────────────────────
    //  겜블 도전
    // ─────────────────────────────────────────────
    void TryGamble()
    {
        if (_inventory == null || lootTable == null) return;
        if (_triesLeft <= 0)   { ShowResult("테위: 이제 그만~"); return; }
        if (_inventory.gold < cost) { ShowResult("테위: 골드가 없잖아~"); return; }

        _inventory.SpendGold(cost);
        _triesLeft--;

        ItemData item = lootTable.GetRandomItem();

        if (item == null)
        {
            ShowResult("테위: 꽝이야~ 운이 없네!");
        }
        else
        {
            ApplyItem(item);
            ShowResult($"테위: 당첨! {item.itemName}!");
            Debug.Log($"[GambleRoom] 겜블 결과: {item.itemName} (-{cost}G)");
        }

        RefreshUI();
    }

    // ─────────────────────────────────────────────
    //  아이템 효과 적용
    // ─────────────────────────────────────────────
    void ApplyItem(ItemData itemData)
    {
        // FindWithTag 대신 이미 캐싱된 참조 사용
        GameObject player = _playerGO != null ? _playerGO : GameObject.FindWithTag("Player");
        if (player == null) return;

        switch (itemData.itemType)
        {
            case ItemData.ItemType.Health:
                player.GetComponent<PlayerStats>()?.Heal(itemData.itemValue);
                break;
            case ItemData.ItemType.Armor:
                player.GetComponent<PlayerStats>()?.AddArmor(itemData.itemValue);
                break;
            case ItemData.ItemType.Bomb:
                player.GetComponent<PlayerInventory>()?.AddBomb(itemData.itemValue);
                break;
            case ItemData.ItemType.Key:
                player.GetComponent<PlayerInventory>()?.AddKey(itemData.itemValue);
                break;
            case ItemData.ItemType.Gold:
                player.GetComponent<PlayerInventory>()?.AddGold(itemData.itemValue);
                break;
            case ItemData.ItemType.Weapon:
                player.GetComponent<WeaponInventory>()?.AddWeapon(itemData.weaponData);
                break;
            default:
                if (itemData.worldPrefab != null)
                    Instantiate(itemData.worldPrefab, player.transform.position, Quaternion.identity);
                break;
        }
    }

    // ─────────────────────────────────────────────
    //  UI 갱신
    // ─────────────────────────────────────────────
    void RefreshUI()
    {
        if (descText  != null) descText.text  = "테위: 한번 해볼래~? 운이 좋으면 좋은 거 나올지도~";
        if (costText  != null) costText.text  = $"비용: {cost}G";
        if (triesText != null) triesText.text = $"남은 횟수: {_triesLeft}";

        if (gambleButton != null)
        {
            bool canGamble = _triesLeft > 0
                             && _inventory != null
                             && _inventory.gold >= cost;
            gambleButton.interactable = canGamble;
        }
    }

    void ShowResult(string msg)
    {
        if (resultText != null) resultText.text = msg;
    }
}
