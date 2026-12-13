using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 전투방을 정리하면 퍽 3장을 보여 주고 1장을 고르게 한다 (클릭 또는 1·2·3).
/// 씬에 배치하지 않고 처음 필요할 때 Canvas를 코드로 만든다. 고르는 동안 시간은 멈춘다.
/// 화면 왼쪽에 지금까지 고른 퍽 목록도 표시한다.
/// </summary>
public class PerkChoiceUI : MonoBehaviour
{
    public static bool IsOpen { get; private set; }
    static PerkChoiceUI instance;

    TMP_FontAsset font;
    GameObject panel;
    readonly List<Button> cards = new List<Button>();
    TextMeshProUGUI ownedText;
    TextMeshProUGUI rerollText;
    List<PerkData> current = new List<PerkData>();

    /// <summary>전투방 클리어 시 호출. 더 받을 수 있는 퍽이 없으면 아무것도 하지 않는다.</summary>
    public static void Offer()
    {
        if (PlayerPerks.Instance == null) return;
        var choices = PlayerPerks.Instance.RollChoices(PermanentData.GetChoiceCount());
        if (choices.Count == 0) return;
        Ensure().Show(choices);
    }

    /// <summary>다시 뽑기 (영구 강화로 얻은 횟수 소모). 성공하면 true</summary>
    public static bool Reroll() => instance != null && instance.DoReroll();

    /// <summary>점검·디버그용: 보이는 카드 중 index번째를 고른다.</summary>
    public static void ChooseForTest(int index) => instance?.Choose(index);
    public static IReadOnlyList<PerkData> CurrentChoices => instance != null ? instance.current : new List<PerkData>();

    static PerkChoiceUI Ensure()
    {
        if (instance != null) return instance;
        var go = new GameObject("PerkChoiceUI");
        instance = go.AddComponent<PerkChoiceUI>();
        instance.Build();
        return instance;
    }

    void OnDestroy()
    {
        if (instance != this) return;
        instance = null;
        if (IsOpen) Resume();
        IsOpen = false;
    }

    void Update()
    {
        if (ownedText != null) RefreshOwned();
        if (!IsOpen) return;
        for (int i = 0; i < current.Count; i++)
            if (Input.GetKeyDown(KeyCode.Alpha1 + i)) { Choose(i); return; }
        if (Input.GetKeyDown(KeyCode.R)) DoReroll();
    }

    void Show(List<PerkData> choices)
    {
        Fill(choices);
        // 이미 열려 있으면 카드만 바꾼다 — 멈춤을 두 번 걸면 고른 뒤에도 한 겹이 남아 시간이 멈춘다
        if (IsOpen) return;
        panel.SetActive(true);
        IsOpen = true;
        if (TimeManager.Instance != null) TimeManager.Instance.PauseForCutscene();
        else Time.timeScale = 0f;
    }

    bool DoReroll()
    {
        var data = GameData.Instance;
        if (!IsOpen || data == null || data.RerollsLeft <= 0) return false;
        data.RerollsLeft--;
        Fill(PlayerPerks.Instance.RollChoices(PermanentData.GetChoiceCount()));
        return true;
    }

    void Fill(List<PerkData> choices)
    {
        current = choices;
        // 장수에 맞춰 가운데 정렬
        float spacing = choices.Count >= 4 ? 430f : 460f;
        int rerolls = GameData.Instance != null ? GameData.Instance.RerollsLeft : 0;
        rerollText.gameObject.SetActive(rerolls > 0 || PermanentData.GetRerollsPerRun() > 0);
        rerollText.text = $"[R] 다시 뽑기 — 남은 {rerolls}회";
        for (int i = 0; i < cards.Count; i++)
        {
            bool visible = i < choices.Count;
            cards[i].gameObject.SetActive(visible);
            if (!visible) continue;
            ((RectTransform)cards[i].transform).anchoredPosition = new Vector2((i - (choices.Count - 1) / 2f) * spacing, -40);
            var perk = choices[i];
            var texts = cards[i].GetComponentsInChildren<TextMeshProUGUI>();
            texts[0].text = perk.displayName;
            string rarity = perk.rarity == PerkRarity.Rare ? "<color=#FFD15A>희귀</color>" : "일반";
            string tags = perk.tags == null ? "" : string.Join(" · ", perk.tags.Select(PerkData.TagName));
            texts[1].text = tags.Length > 0 ? $"{rarity}  ·  {tags}" : rarity;
            texts[1].color = new Color(0.8f, 0.8f, 0.8f);
            texts[2].text = perk.description + SynergyHint(perk);
            int owned = PlayerPerks.Instance.StacksOf(perk);
            texts[3].text = $"[{i + 1}]   보유 {owned} / {perk.maxStacks}";
            cards[i].transform.Find("Bar").GetComponent<Image>().color = perk.color;
        }
    }

    // 이 퍽을 고르면 다음 시너지에 얼마나 가까워지는지
    static string SynergyHint(PerkData perk)
    {
        if (perk.tags == null || PlayerPerks.Instance == null) return "";
        var lines = new List<string>();
        foreach (var tag in perk.tags)
        {
            int after = PlayerPerks.Instance.TagCount(tag) + 1;
            var next = PlayerPerks.Synergies[tag].FirstOrDefault(t => t.need >= after);
            if (next.need == 0) continue;
            string state = after >= next.need ? "<color=#9CFF8A>달성</color>" : $"{after}/{next.need}";
            lines.Add($"{PerkData.TagName(tag)} {state} → {PlayerPerks.SynergyText(next.bonus)}");
        }
        return lines.Count == 0 ? "" : "\n\n<size=22><color=#B8B8B8>" + string.Join("\n", lines) + "</color></size>";
    }

    void Choose(int index)
    {
        if (!IsOpen || index < 0 || index >= current.Count) return;
        PlayerPerks.Instance?.Add(current[index]);
        panel.SetActive(false);
        IsOpen = false;
        Resume();
    }

    static void Resume()
    {
        if (TimeManager.Instance != null) TimeManager.Instance.ResumeFromCutscene();
        else Time.timeScale = 1f;
    }

    void RefreshOwned()
    {
        var perks = PlayerPerks.Instance;
        string text = "";
        if (perks != null && perks.Stacks.Count > 0)
        {
            text = "퍽\n" + string.Join("\n", perks.Stacks.Select(p => p.Value > 1 ? $"{p.Key.displayName} ×{p.Value}" : p.Key.displayName));
            // 발동 중인 시너지
            var active = PlayerPerks.Synergies
                .SelectMany(pair => pair.Value.Where(t => perks.TagCount(pair.Key) >= t.need)
                    .Select(t => $"{PerkData.TagName(pair.Key)} {t.need}: {PlayerPerks.SynergyText(t.bonus)}"))
                .ToList();
            if (active.Count > 0) text += "\n\n<color=#9CFF8A>시너지</color>\n" + string.Join("\n", active);
        }
        if (ownedText.text != text) ownedText.text = text;
    }

    // ── UI 구성 (1920×1080 기준) ─────────────────────────
    void Build()
    {
        var config = Resources.Load<PerkConfig>("PerkConfig");
        font = config != null ? config.font : TMP_Settings.defaultFontAsset;

        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        ownedText = Text(transform, "Owned", "", 22, TextAlignmentOptions.TopLeft);
        Place(ownedText.rectTransform, new Vector2(0, 1f), new Vector2(24, -290), new Vector2(380, 640)); // 왼쪽 위 HUD(하트·열쇠·골드) 아래
        ownedText.color = new Color(1f, 1f, 1f, 0.8f);

        panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(transform, false);
        var dim = (RectTransform)panel.transform;
        dim.anchorMin = Vector2.zero; dim.anchorMax = Vector2.one; dim.offsetMin = dim.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);

        var title = Text(panel.transform, "Title", "방을 정리했습니다. 퍽을 하나 고르세요", 46, TextAlignmentOptions.Center);
        Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 250), new Vector2(1400, 80));

        for (int i = 0; i < 4; i++)
            cards.Add(Card(panel.transform, i));
        rerollText = Text(panel.transform, "Reroll", "", 28, TextAlignmentOptions.Center);
        Place(rerollText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -300), new Vector2(800, 50));
        rerollText.color = new Color(1f, 1f, 1f, 0.75f);
        panel.SetActive(false);
    }

    Button Card(Transform parent, int index)
    {
        var go = new GameObject($"Card{index}", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        Place((RectTransform)go.transform, new Vector2(0.5f, 0.5f), new Vector2((index - 1) * 460, -40), new Vector2(420, 400));
        go.GetComponent<Image>().color = new Color(0.12f, 0.12f, 0.14f, 0.96f);
        var button = go.GetComponent<Button>();
        var colors = button.colors;
        colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        button.colors = colors;
        int captured = index;
        button.onClick.AddListener(() => Choose(captured));

        var bar = new GameObject("Bar", typeof(RectTransform), typeof(Image));
        bar.transform.SetParent(go.transform, false);
        var barRect = (RectTransform)bar.transform;
        barRect.anchorMin = new Vector2(0, 1); barRect.anchorMax = Vector2.one;
        barRect.pivot = new Vector2(0.5f, 1); barRect.sizeDelta = new Vector2(0, 10); barRect.anchoredPosition = Vector2.zero;

        var name = Text(go.transform, "Name", "", 40, TextAlignmentOptions.Center);
        Place(name.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(380, 60));
        var rarity = Text(go.transform, "Rarity", "", 24, TextAlignmentOptions.Center);
        Place(rarity.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -100), new Vector2(380, 36));
        var desc = Text(go.transform, "Desc", "", 28, TextAlignmentOptions.Top);
        Place(desc.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -150), new Vector2(370, 170));
        var hint = Text(go.transform, "Hint", "", 24, TextAlignmentOptions.Center);
        Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 28), new Vector2(380, 36));
        hint.color = new Color(1f, 1f, 1f, 0.6f);
        return button;
    }

    TextMeshProUGUI Text(Transform parent, string name, string value, float size, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = value;
        tmp.fontSize = size;
        tmp.alignment = align;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.Normal;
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
