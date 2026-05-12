using UnityEngine;
using UnityEngine.UI;
using TMPro;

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

    private const int PAGE_SIZE = 3;

    [Header("패널")]
    [SerializeField] private GameObject panel;

    [Header("캐릭터 목록")]
    [SerializeField] private CharacterEntry[] characterEntries;

    [Header("UI")]
    [SerializeField] private TextMeshProUGUI selectedNameText;
    [SerializeField] private Button          startButton;
    [SerializeField] private Button          backButton;

    [Header("페이지 이동")]
    [SerializeField] private Button          prevButton;
    [SerializeField] private Button          nextButton;
    [SerializeField] private TextMeshProUGUI pageText; // 선택 사항: "1 / 2" 표시

    [Header("색상")]
    [SerializeField] private Color selectedColor = new Color(1f, 0.9f, 0.3f, 1f);
    [SerializeField] private Color normalColor   = Color.white;

    /// <summary>캐릭터 선택 확정 시 발행 — StagePortal 등에서 구독해 다음 패널을 열 것</summary>
    public event System.Action OnCharacterConfirmed;

    private GameData.CharacterType _currentSelected = GameData.CharacterType.Reisen;
    private bool _hasSelected = false;
    private int  _currentPage = 0;

    private int TotalPages => Mathf.CeilToInt((float)characterEntries.Length / PAGE_SIZE);

    // ── 공개 메서드 (HubManager에서 호출) ────────────────────
    public void Show()
    {
        if (panel != null) panel.SetActive(true);

        if (GameData.Instance != null)
        {
            _currentSelected = GameData.Instance.selectedCharacter;
            _hasSelected = true;
            // 선택된 캐릭터가 있는 페이지로 이동
            _currentPage = GetPageOf(_currentSelected);
        }
        else
        {
            _currentPage = 0;
        }

        RefreshPage();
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
            var type = entry.characterType;
            bool unlocked = entry.isUnlocked;

            if (entry.selectButton != null)
            {
                entry.selectButton.interactable = unlocked;
                if (unlocked)
                    entry.selectButton.onClick.AddListener(() => OnCharacterSelected(type));
            }

            // 잠긴 캐릭터: 초상화 실루엣 + 잠금 오버레이 표시
            if (entry.portraitImage != null)
                entry.portraitImage.color = unlocked ? normalColor : Color.black;

            if (entry.lockOverlay != null)
                entry.lockOverlay.SetActive(!unlocked);
        }

        if (prevButton  != null) prevButton.onClick.AddListener(OnPrevPage);
        if (nextButton  != null) nextButton.onClick.AddListener(OnNextPage);
        if (backButton  != null) backButton.onClick.AddListener(Hide);
        if (startButton != null) startButton.onClick.AddListener(OnStartClicked);
    }

    void OnStartClicked()
    {
        Hide();
        OnCharacterConfirmed?.Invoke();
    }

    // ── 페이지 이동 ──────────────────────────────────────────
    void OnPrevPage()
    {
        _currentPage = Mathf.Max(0, _currentPage - 1);
        RefreshPage();
        RefreshUI();
    }

    void OnNextPage()
    {
        _currentPage = Mathf.Min(TotalPages - 1, _currentPage + 1);
        RefreshPage();
        RefreshUI();
    }

    // 현재 페이지 범위 카드만 활성화
    void RefreshPage()
    {
        int start = _currentPage * PAGE_SIZE;

        for (int i = 0; i < characterEntries.Length; i++)
        {
            bool visible = (i >= start && i < start + PAGE_SIZE);
            var root = GetCardRoot(characterEntries[i]);
            if (root != null) root.SetActive(visible);
        }

        if (prevButton != null) prevButton.interactable = _currentPage > 0;
        if (nextButton != null) nextButton.interactable = _currentPage < TotalPages - 1;
        if (pageText   != null) pageText.text = $"{_currentPage + 1} / {TotalPages}";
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

    // ── UI 갱신 (선택 표시, 버튼 활성화) ────────────────────
    void RefreshUI()
    {
        if (selectedNameText != null)
            selectedNameText.text = _hasSelected
                ? $"선택됨: {CharacterDisplayName(_currentSelected)}"
                : "캐릭터를 선택하세요";

        if (startButton != null)
            startButton.interactable = _hasSelected;

        foreach (var entry in characterEntries)
        {
            if (entry.portraitImage == null) continue;
            if (!entry.isUnlocked) continue;
            bool isSelected = _hasSelected && entry.characterType == _currentSelected;
            entry.portraitImage.color = isSelected ? selectedColor : normalColor;
        }
    }

    // ── 유틸 ─────────────────────────────────────────────────
    // 카드의 루트 GameObject — selectButton의 부모를 카드 루트로 간주
    private GameObject GetCardRoot(CharacterEntry entry)
    {
        if (entry.selectButton != null)
            return entry.selectButton.transform.parent.gameObject;
        if (entry.portraitImage != null)
            return entry.portraitImage.transform.parent.gameObject;
        return null;
    }

    private int GetPageOf(GameData.CharacterType type)
    {
        for (int i = 0; i < characterEntries.Length; i++)
        {
            if (characterEntries[i].characterType == type)
                return i / PAGE_SIZE;
        }
        return 0;
    }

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
