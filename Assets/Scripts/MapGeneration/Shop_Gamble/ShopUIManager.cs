using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// 상점 UI 싱글턴 — 씬에 배치, 씬 오브젝트(Panel 등) 참조 보관.
///
/// [씬 세팅]
/// 1. 빈 오브젝트 만들고 이 스크립트 추가 (ShopUIManager)
/// 2. Canvas 아래에 ShopPanel 배치 (기본 SetActive OFF)
/// 3. Inspector에서 각 필드 연결
///
/// [ShopPanel 구성]
///   ShopPanel
///     ├─ MystiaImage     (Image — 미스티아 캐릭터 스프라이트)
///     ├─ ItemSlotParent  (HorizontalLayoutGroup 권장)
///     ├─ DialogueText    (TextMeshProUGUI — 하단 베이지 영역)
///     └─ CloseButton     (Button)
/// </summary>
public class ShopUIManager : MonoBehaviour
{
    public static ShopUIManager Instance { get; private set; }

    // ── UI 참조 ────────────────────────────────────────────
    [Header("UI 참조 — 씬의 Canvas 오브젝트 연결")]
    public GameObject        shopPanel;
    public Transform         itemSlotParent;
    public GameObject        shopItemPrefab;
    public Button            closeButton;

    [Header("미스티아 캐릭터")]
    [SerializeField] private Image mystiaImage;  // 대화창 옆 스프라이트

    [Header("대화 텍스트 (하단 베이지 영역)")]
    [SerializeField] private TextMeshProUGUI dialogueText;

    // ── 상황별 스프라이트 ────────────────────────────────────
    [Header("미스티아 상황별 스프라이트")]
    [SerializeField] private Sprite spriteDefault;      // 기본 (웰컴)
    [SerializeField] private Sprite spriteHappy;        // 구매 성공
    [SerializeField] private Sprite spriteSad;          // 골드 부족

    // ── 상황별 대사 (Inspector에서 수정 가능) ─────────────────
    [Header("미스티아 대사 (Inspector에서 수정)")]
    [TextArea(1, 3)]
    [SerializeField] private string dialogueWelcome     = "어서 오세요~ 오늘 메뉴는 꼬치구이예요!";
    [TextArea(1, 3)]
    [SerializeField] private string dialoguePurchase    = "감사합니다~ 또 오세요!";
    [TextArea(1, 3)]
    [SerializeField] private string dialogueNoGold      = "골드가 부족한 것 같은데... 아쉽네요.";
    [TextArea(1, 3)]
    [SerializeField] private string dialogueSoldOut     = "그건 이미 팔렸어요~ 다른 건 어때요?";
    [TextArea(1, 3)]
    [SerializeField] private string dialogueAllSoldOut  = "오늘 준비한 건 다 팔렸네요~ 내일 또 오세요!";

    // ── 슬롯 캐시 ───────────────────────────────────────────
    private readonly List<ShopItem> _cachedSlots = new List<ShopItem>();

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        if (shopPanel != null) shopPanel.SetActive(false);
        closeButton?.onClick.AddListener(CloseShop);
    }

    // ─────────────────────────────────────────────
    //  상점 열기 — ShopRoom에서 호출
    // ─────────────────────────────────────────────
    public void OpenShop(List<ItemData> items, int[] prices, PlayerInventory inventory, bool isFirstOpen = true)
    {
        if (shopPanel == null)
        {
            Debug.LogError("[ShopUIManager] shopPanel이 null! Inspector에서 연결하세요.");
            return;
        }

        if (isFirstOpen)
        {
            ClearSlots();

            if (shopItemPrefab == null || itemSlotParent == null)
            {
                Debug.LogError("[ShopUIManager] shopItemPrefab 또는 itemSlotParent가 null입니다.");
                return;
            }

            for (int i = 0; i < items.Count; i++)
            {
                GameObject slotObj = Instantiate(shopItemPrefab, itemSlotParent);
                if (slotObj.TryGetComponent<ShopItem>(out var slot))
                {
                    slot.Setup(items[i], prices[i], inventory);
                    _cachedSlots.Add(slot);
                }
                else
                {
                    Debug.LogError("[ShopUIManager] shopItemPrefab에 ShopItem.cs가 없습니다!");
                }
            }
        }

        // 웰컴 대사 + 기본 스프라이트
        ShowDialogue(ShopDialogueType.Welcome);
        shopPanel.SetActive(true);
    }

    // ─────────────────────────────────────────────
    //  상점 닫기
    // ─────────────────────────────────────────────
    public void CloseShop()
    {
        if (shopPanel != null) shopPanel.SetActive(false);
        // 슬롯은 파괴하지 않음 — 재오픈 시 구매 상태 유지
    }

    // ─────────────────────────────────────────────
    //  상황별 대사 + 스프라이트 전환
    //  ShopItem.cs에서 구매 결과에 따라 호출
    // ─────────────────────────────────────────────
    public void ShowDialogue(ShopDialogueType type, string extra = "")
    {
        string text = type switch
        {
            ShopDialogueType.Welcome    => dialogueWelcome,
            ShopDialogueType.Purchase   => dialoguePurchase,
            ShopDialogueType.NoGold     => dialogueNoGold,
            ShopDialogueType.SoldOut    => dialogueSoldOut,
            ShopDialogueType.AllSoldOut => dialogueAllSoldOut,
            _                           => ""
        };

        // {0} 플레이스홀더 치환 (아이템 이름 등)
        if (!string.IsNullOrEmpty(extra))
            text = string.Format(text, extra);

        if (dialogueText != null)
            dialogueText.text = text;

        // 스프라이트 전환
        Sprite sprite = type switch
        {
            ShopDialogueType.Purchase => spriteHappy,
            ShopDialogueType.NoGold   => spriteSad,
            _                         => spriteDefault
        };

        if (mystiaImage != null && sprite != null)
            mystiaImage.sprite = sprite;
    }

    // ─────────────────────────────────────────────
    //  전체 판매 완료 체크 — ShopItem이 구매 시 호출
    // ─────────────────────────────────────────────
    public void OnItemPurchased()
    {
        bool allSold = _cachedSlots.TrueForAll(s => s.IsSold);
        ShowDialogue(allSold ? ShopDialogueType.AllSoldOut : ShopDialogueType.Purchase);
    }

    // ─────────────────────────────────────────────
    //  슬롯 초기화
    // ─────────────────────────────────────────────
    public void ResetShop()
    {
        CloseShop();
        ClearSlots();
    }

    private void ClearSlots()
    {
        if (itemSlotParent == null) return;
        foreach (Transform child in itemSlotParent)
            Destroy(child.gameObject);
        _cachedSlots.Clear();
    }
}

/// <summary>미스티아 대사 유형</summary>
public enum ShopDialogueType
{
    Welcome,
    Purchase,
    NoGold,
    SoldOut,
    AllSoldOut
}
