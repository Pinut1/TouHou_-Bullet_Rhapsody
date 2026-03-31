using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 영원정(EternalScene) 업그레이드 구매 UI.
/// PermanentData의 업그레이드 구매 로직을 버튼에 연결한다.
///
/// [씬 구성]
/// Canvas
///   └── UpgradePanel (이 스크립트 부착, 기본 비활성화)
///       ├── ShardsText       (TextMeshProUGUI — 현재 조각 수)
///       ├── MaxHPSlot
///       │   ├── LevelText    (TextMeshProUGUI — "Lv.1 / 3")
///       │   ├── CostText     (TextMeshProUGUI — "10 조각")
///       │   └── BuyButton    (Button)
///       ├── GaugeSlot
///       │   ├── LevelText
///       │   ├── CostText
///       │   └── BuyButton
///       └── StartGoldSlot
///           ├── LevelText
///           ├── CostText
///           └── BuyButton
/// </summary>
public class UpgradeUI : MonoBehaviour
{
    [Header("전체 UI")]
    [SerializeField] private TextMeshProUGUI shardsText;

    [Header("MaxHP 슬롯")]
    [SerializeField] private TextMeshProUGUI maxHPLevelText;
    [SerializeField] private TextMeshProUGUI maxHPCostText;
    [SerializeField] private Button          maxHPBuyButton;

    [Header("게이지 슬롯")]
    [SerializeField] private TextMeshProUGUI gaugeLevelText;
    [SerializeField] private TextMeshProUGUI gaugeCostText;
    [SerializeField] private Button          gaugeBuyButton;

    [Header("시작 골드 슬롯")]
    [SerializeField] private TextMeshProUGUI startGoldLevelText;
    [SerializeField] private TextMeshProUGUI startGoldCostText;
    [SerializeField] private Button          startGoldBuyButton;

    // ─────────────────────────────────────────────

    private void OnEnable()
    {
        // 패널이 열릴 때마다 UI 갱신
        Refresh();

        // 버튼 이벤트 등록
        maxHPBuyButton?    .onClick.AddListener(() => OnBuy(PermanentData.UpgradeType.MaxHP));
        gaugeBuyButton?    .onClick.AddListener(() => OnBuy(PermanentData.UpgradeType.Gauge));
        startGoldBuyButton?.onClick.AddListener(() => OnBuy(PermanentData.UpgradeType.StartGold));
    }

    private void OnDisable()
    {
        // 패널 닫힐 때 이벤트 해제 (중복 방지)
        maxHPBuyButton?    .onClick.RemoveAllListeners();
        gaugeBuyButton?    .onClick.RemoveAllListeners();
        startGoldBuyButton?.onClick.RemoveAllListeners();
    }

    // ─────────────────────────────────────────────
    //  구매 처리
    // ─────────────────────────────────────────────

    private void OnBuy(PermanentData.UpgradeType type)
    {
        bool success = PermanentData.PurchaseUpgrade(type);
        if (success)
        {
            Debug.Log($"[UpgradeUI] {type} 구매 성공");
            Refresh(); // 구매 후 UI 즉시 갱신
        }
        else
        {
            Debug.Log($"[UpgradeUI] {type} 구매 실패 (조각 부족 or 최대 레벨)");
        }
    }

    // ─────────────────────────────────────────────
    //  UI 갱신
    // ─────────────────────────────────────────────

    public void Refresh()
    {
        // 현재 보유 조각
        int shards = GameData.Instance != null ? GameData.Instance.shards : 0;
        if (shardsText != null)
            shardsText.text = $"보유 조각: {shards}개";

        RefreshSlot(
            PermanentData.UpgradeType.MaxHP,
            maxHPLevelText, maxHPCostText, maxHPBuyButton,
            shards
        );
        RefreshSlot(
            PermanentData.UpgradeType.Gauge,
            gaugeLevelText, gaugeCostText, gaugeBuyButton,
            shards
        );
        RefreshSlot(
            PermanentData.UpgradeType.StartGold,
            startGoldLevelText, startGoldCostText, startGoldBuyButton,
            shards
        );
    }

    private void RefreshSlot(
        PermanentData.UpgradeType type,
        TextMeshProUGUI levelText,
        TextMeshProUGUI costText,
        Button buyButton,
        int currentShards)
    {
        int level    = PermanentData.GetUpgrade(type);
        int maxLevel = PermanentData.MaxUpgradeLevel;
        bool isMax   = level >= maxLevel;

        // 레벨 텍스트
        if (levelText != null)
            levelText.text = $"Lv.{level} / {maxLevel}";

        // 비용 텍스트 & 버튼 활성화
        if (costText != null)
        {
            if (isMax)
            {
                costText.text = "MAX";
            }
            else
            {
                int cost = GetCost(type, level);
                costText.text = $"{cost} 조각";

                if (buyButton != null)
                    buyButton.interactable = (currentShards >= cost);
            }
        }

        // 최대 레벨이면 버튼 비활성화
        if (buyButton != null && isMax)
            buyButton.interactable = false;
    }

    // ─────────────────────────────────────────────
    //  비용 조회 (PermanentData 배열 접근 래퍼)
    // ─────────────────────────────────────────────

    private int GetCost(PermanentData.UpgradeType type, int level)
    {
        if (level >= PermanentData.MaxUpgradeLevel) return 0;

        return type switch
        {
            PermanentData.UpgradeType.MaxHP     => PermanentData.MaxHPCost[level],
            PermanentData.UpgradeType.Gauge     => PermanentData.GaugeCost[level],
            PermanentData.UpgradeType.StartGold => PermanentData.StartGoldCost[level],
            _                                   => 9999
        };
    }
}
