using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 세이브 슬롯 선택 패널 UI
///
/// [씬 구성 — MainMenuScene]
/// Canvas
///   └── SlotSelectPanel (이 컴포넌트)
///         ├── SlotButton_0
///         │     ├── SlotNameText   ("슬롯 1" / "새 게임")
///         │     ├── ShardsText     ("조각 : 120")
///         │     ├── CharacterText  ("레이센")
///         │     ├── DateText       ("2026/04/14")
///         │     └── DeleteButton
///         ├── SlotButton_1
///         ├── SlotButton_2
///         └── BackButton
///
/// [연결 방법]
/// - slotButtons[0~2] : 각 슬롯 버튼 루트 오브젝트
/// - slotNameTexts    : 슬롯 이름 텍스트
/// - shardsTexts      : 조각 수 텍스트
/// - characterTexts   : 마지막 캐릭터 텍스트
/// - dateTexts        : 마지막 플레이 날짜 텍스트
/// - deleteButtons    : 삭제 버튼
/// </summary>
public class SaveSlotUI : MonoBehaviour
{
    [Header("패널")]
    [SerializeField] private GameObject panel;

    [Header("슬롯 버튼 (0~2)")]
    [SerializeField] private Button[]          slotButtons    = new Button[3];
    [SerializeField] private TextMeshProUGUI[] slotNameTexts  = new TextMeshProUGUI[3];
    [SerializeField] private TextMeshProUGUI[] shardsTexts    = new TextMeshProUGUI[3];
    [SerializeField] private TextMeshProUGUI[] characterTexts = new TextMeshProUGUI[3];
    [SerializeField] private TextMeshProUGUI[] dateTexts      = new TextMeshProUGUI[3];
    [SerializeField] private Button[]          deleteButtons  = new Button[3];

    [Header("뒤로 버튼")]
    [SerializeField] private Button backButton;

    // ── 공개 메서드 (TitleManager에서 호출) ──────────────────
    public void Show()
    {
        if (panel != null) panel.SetActive(true);
        RefreshSlots();
    }

    public void Hide()
    {
        if (panel != null) panel.SetActive(false);
    }

    // ── 초기화 ───────────────────────────────────────────────
    void Awake()
    {
        if (panel != null) panel.SetActive(false);

        for (int i = 0; i < 3; i++)
        {
            int idx = i; // 클로저 캡처용
            if (slotButtons[i]  != null) slotButtons[i].onClick.AddListener(() => OnSlotClicked(idx));
            if (deleteButtons[i] != null) deleteButtons[i].onClick.AddListener(() => OnDeleteClicked(idx));
        }

        if (backButton != null) backButton.onClick.AddListener(Hide);
    }

    // ── 슬롯 정보 갱신 ───────────────────────────────────────
    void RefreshSlots()
    {
        for (int i = 0; i < 3; i++)
        {
            if (SaveSlotManager.Instance == null) break;

            var info = SaveSlotManager.Instance.GetSlotInfo(i);

            if (slotNameTexts[i] != null)
                slotNameTexts[i].text = info.isEmpty ? "새 게임" : $"슬롯 {i + 1}";

            if (shardsTexts[i] != null)
                shardsTexts[i].text = info.isEmpty ? "" : $"조각  {info.shards}";

            if (characterTexts[i] != null)
                characterTexts[i].text = info.isEmpty ? "" : CharacterDisplayName(info.lastCharacter);

            if (dateTexts[i] != null)
                dateTexts[i].text = info.isEmpty ? "" : info.lastPlayed;

            // 삭제 버튼은 데이터가 있을 때만 표시
            if (deleteButtons[i] != null)
                deleteButtons[i].gameObject.SetActive(!info.isEmpty);
        }
    }

    // ── 슬롯 클릭 ────────────────────────────────────────────
    void OnSlotClicked(int slotIndex)
    {
        SaveSlotManager.Instance?.SelectSlot(slotIndex);
        Hide();
        SceneLoader.Load("EternalScene");
    }

    // ── 슬롯 삭제 ────────────────────────────────────────────
    void OnDeleteClicked(int slotIndex)
    {
        SaveSlotManager.Instance?.DeleteSlot(slotIndex);
        RefreshSlots();
    }

    // ── 캐릭터 표시 이름 ─────────────────────────────────────
    private string CharacterDisplayName(GameData.CharacterType type) => type switch
    {
        GameData.CharacterType.Reisen => "레이센",
        GameData.CharacterType.Reimu  => "레이무",
        GameData.CharacterType.Marisa => "마리사",
        GameData.CharacterType.Sakuya => "사쿠야",
        GameData.CharacterType.Youmu  => "요우무",
        GameData.CharacterType.Sanae  => "사나에",
        _                             => "???"
    };
}
