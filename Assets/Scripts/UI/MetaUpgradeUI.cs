using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 영원정 영구 강화 창 — 런에서 모은 조각으로 7종 강화를 산다.
/// 기존 3칸 고정 패널(UpgradeUI) 대신, 퍽 선택창처럼 처음 열 때 Canvas를 코드로 만든다.
/// UpgradeTrigger(에이린 근처 E키)가 Toggle/Close를 부른다.
/// </summary>
public class MetaUpgradeUI : MonoBehaviour
{
    public static bool IsOpen { get; private set; }
    static MetaUpgradeUI instance;

    static readonly (PermanentData.UpgradeType type, string name, string desc)[] Entries =
    {
        (PermanentData.UpgradeType.MaxHP,       "튼튼한 몸",     "최대 체력 +1 / 레벨"),
        (PermanentData.UpgradeType.Gauge,       "시간 감각",     "불릿 타임 게이지 +10 / 레벨"),
        (PermanentData.UpgradeType.StartGold,   "비상금",        "시작 골드 +20 / 레벨"),
        (PermanentData.UpgradeType.StartPerk,   "준비된 출발",    "런 시작 시 무작위 일반 퍽 +1 / 레벨"),
        (PermanentData.UpgradeType.Reroll,      "다시 생각하기",  "런마다 퍽 다시 뽑기 +1회 / 레벨"),
        (PermanentData.UpgradeType.ExtraChoice, "넓은 시야",     "퍽 선택지 3장 → 4장"),
        (PermanentData.UpgradeType.RareChance,  "행운",          "희귀 퍽이 더 자주 나옴"),
    };

    TMP_FontAsset font;
    GameObject panel;
    TextMeshProUGUI shardsText;
    readonly List<(TextMeshProUGUI level, TextMeshProUGUI cost, Button buy)> rows = new List<(TextMeshProUGUI, TextMeshProUGUI, Button)>();

    public static void Toggle()
    {
        if (IsOpen) Close();
        else Ensure().Open();
    }

    public static void Close()
    {
        if (instance == null || !IsOpen) return;
        instance.panel.SetActive(false);
        IsOpen = false;
    }

    /// <summary>점검용: index번째 강화를 산다.</summary>
    public static bool BuyForTest(int index) => Ensure().Buy(index);

    static MetaUpgradeUI Ensure()
    {
        if (instance != null) return instance;
        var go = new GameObject("MetaUpgradeUI");
        instance = go.AddComponent<MetaUpgradeUI>();
        instance.Build();
        return instance;
    }

    void OnDestroy()
    {
        if (instance == this) { instance = null; IsOpen = false; }
    }

    void Update()
    {
        if (IsOpen && Input.GetKeyDown(KeyCode.Escape)) Close();
    }

    void Open()
    {
        Refresh();
        panel.SetActive(true);
        IsOpen = true;
    }

    bool Buy(int index)
    {
        bool ok = PermanentData.PurchaseUpgrade(Entries[index].type);
        Refresh();
        return ok;
    }

    void Refresh()
    {
        int shards = GameData.Instance != null ? GameData.Instance.shards : 0;
        shardsText.text = $"보유 조각  {shards}";
        for (int i = 0; i < Entries.Length; i++)
        {
            var type = Entries[i].type;
            int level = PermanentData.GetUpgrade(type);
            int max = PermanentData.MaxLevel(type);
            int cost = PermanentData.NextCost(type);
            var (levelText, costText, buy) = rows[i];
            levelText.text = $"Lv.{level} / {max}";
            costText.text = level >= max ? "MAX" : $"{cost} 조각";
            buy.interactable = level < max && shards >= cost;
        }
    }

    // ── UI 구성 (1920×1080 기준) ─────────────────────────
    void Build()
    {
        var config = Resources.Load<PerkConfig>("PerkConfig");
        font = config != null ? config.font : TMP_Settings.defaultFontAsset;

        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 450;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(transform, false);
        Place((RectTransform)panel.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1040, 820));
        panel.GetComponent<Image>().color = new Color(0.08f, 0.08f, 0.1f, 0.95f);

        var title = Text(panel.transform, "영구 강화", 46, TextAlignmentOptions.Left);
        Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(50, -40), new Vector2(600, 60));
        shardsText = Text(panel.transform, "", 32, TextAlignmentOptions.Right);
        Place(shardsText.rectTransform, new Vector2(1f, 1f), new Vector2(-50, -48), new Vector2(400, 50));
        shardsText.color = new Color(1f, 0.85f, 0.35f);

        for (int i = 0; i < Entries.Length; i++)
            rows.Add(Row(panel.transform, i));

        var hint = Text(panel.transform, "E 또는 Esc로 닫기", 24, TextAlignmentOptions.Center);
        Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 24), new Vector2(600, 36));
        hint.color = new Color(1f, 1f, 1f, 0.5f);
        panel.SetActive(false);
    }

    (TextMeshProUGUI, TextMeshProUGUI, Button) Row(Transform parent, int index)
    {
        float y = -130 - index * 86;
        var name = Text(parent, Entries[index].name, 32, TextAlignmentOptions.Left);
        Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(50, y), new Vector2(280, 44));
        var desc = Text(parent, Entries[index].desc, 24, TextAlignmentOptions.Left);
        Place(desc.rectTransform, new Vector2(0f, 1f), new Vector2(50, y - 40), new Vector2(560, 34));
        desc.color = new Color(0.75f, 0.75f, 0.75f);
        var level = Text(parent, "", 28, TextAlignmentOptions.Center);
        Place(level.rectTransform, new Vector2(0f, 1f), new Vector2(620, y - 14), new Vector2(140, 44));

        var go = new GameObject($"Buy{index}", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        Place((RectTransform)go.transform, new Vector2(1f, 1f), new Vector2(-50, y - 6), new Vector2(200, 60));
        go.GetComponent<Image>().color = new Color(0.62f, 0.09f, 0.14f, 1f);
        var button = go.GetComponent<Button>();
        int captured = index;
        button.onClick.AddListener(() => Buy(captured));
        var cost = Text(go.transform, "", 26, TextAlignmentOptions.Center);
        var costRect = cost.rectTransform;
        costRect.anchorMin = Vector2.zero; costRect.anchorMax = Vector2.one; costRect.offsetMin = costRect.offsetMax = Vector2.zero;
        return (level, cost, button);
    }

    TextMeshProUGUI Text(Transform parent, string value, float size, TextAlignmentOptions align)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = value;
        tmp.fontSize = size;
        tmp.alignment = align;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return tmp;
    }

    static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
