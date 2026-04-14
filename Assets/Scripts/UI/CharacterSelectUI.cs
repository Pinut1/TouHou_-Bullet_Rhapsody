using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 영원정 허브 캐릭터 선택 UI
///
/// [씬 구성 — EternalScene]
/// Canvas
///   └── CharacterSelectPanel (이 컴포넌트)
///         ├── CharacterCard_0 (레이센)
///         │     ├── PortraitImage
///         │     ├── NameText
///         │     ├── DescText
///         │     └── SelectButton
///         ├── CharacterCard_1 (레이무) ...
///         ├── SelectedNameText  ("선택: 레이센")
///         ├── StartButton       (캐릭터 선택 후 활성화)
///         └── BackButton
///
/// [연결 방법]
/// - characterEntries : 각 캐릭터 엔트리 배열 (Inspector에서 설정)
/// - selectedNameText : 현재 선택된 캐릭터 이름 표시
/// - startButton      : HubManager.GoToStage()에 연결됨
/// </summary>
public class CharacterSelectUI : MonoBehaviour
{
    [System.Serializable]
    public class CharacterEntry
    {
        public GameData.CharacterType characterType;
        public Button                 selectButton;
        public Image                  portraitImage;
        public TextMeshProUGUI        nameText;
        public TextMeshProUGUI        descText;
        [Tooltip("잠금 오버레이 오브젝트 (잠긴 캐릭터에 표시)")]
        public GameObject             lockOverlay;
        public bool                   isUnlocked = true;
    }

    [Header("패널")]
    [SerializeField] private GameObject panel;

    [Header("캐릭터 목록")]
    [SerializeField] private CharacterEntry[] characterEntries;

    [Header("UI")]
    [SerializeField] private TextMeshProUGUI selectedNameText;
    [SerializeField] private Button          startButton;
    [SerializeField] private Button          backButton;

    [Header("색상")]
    [SerializeField] private Color selectedColor = new Color(1f, 0.9f, 0.3f, 1f);
    [SerializeField] private Color normalColor   = Color.white;

    private GameData.CharacterType _currentSelected = GameData.CharacterType.Reisen;
    private bool _hasSelected = false;

    // ── 공개 메서드 (HubManager에서 호출) ────────────────────
    public void Show()
    {
        if (panel != null) panel.SetActive(true);

        // 이전에 선택된 캐릭터 복원
        if (GameData.Instance != null)
        {
            _currentSelected = GameData.Instance.selectedCharacter;
            _hasSelected = true;
        }

        RefreshUI();
    }

    public void Hide()
    {
        if (panel != null) panel.SetActive(false);
    }

    // ── 초기화 ───────────────────────────────────────────────
    void Awake()
    {
        if (panel != null) panel.SetActive(false);
        if (startButton != null) startButton.interactable = false;

        for (int i = 0; i < characterEntries.Length; i++)
        {
            var entry = characterEntries[i];
            if (entry.selectButton == null) continue;

            var type = entry.characterType;
            bool unlocked = entry.isUnlocked;

            entry.selectButton.interactable = unlocked;
            if (entry.lockOverlay != null) entry.lockOverlay.SetActive(!unlocked);

            if (unlocked)
                entry.selectButton.onClick.AddListener(() => OnCharacterSelected(type));
        }

        if (backButton != null)
            backButton.onClick.AddListener(Hide);
    }

    // ── 캐릭터 선택 ──────────────────────────────────────────
    void OnCharacterSelected(GameData.CharacterType type)
    {
        _currentSelected = type;
        _hasSelected = true;

        if (GameData.Instance != null)
            GameData.Instance.selectedCharacter = type;

        SaveSlotManager.Instance?.SaveCurrentMeta();

        RefreshUI();
    }

    // ── UI 갱신 ──────────────────────────────────────────────
    void RefreshUI()
    {
        // 선택된 캐릭터 이름 표시
        if (selectedNameText != null)
            selectedNameText.text = _hasSelected
                ? $"선택됨: {CharacterDisplayName(_currentSelected)}"
                : "캐릭터를 선택하세요";

        // 출발 버튼 활성화
        if (startButton != null)
            startButton.interactable = _hasSelected;

        // 선택된 카드 하이라이트
        foreach (var entry in characterEntries)
        {
            if (entry.portraitImage == null) continue;
            bool isSelected = (entry.characterType == _currentSelected) && _hasSelected;
            entry.portraitImage.color = isSelected ? selectedColor : normalColor;
        }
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
