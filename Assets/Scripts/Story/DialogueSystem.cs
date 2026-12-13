using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

/// <summary>
/// 비주얼노벨 방식 대화 시스템 (싱글턴)
///
/// ── Canvas 구성 ──────────────────────────────────────
/// Canvas (Screen Space - Overlay)
///   └─ DialoguePanel          (기본 비활성화)
///        ├─ CharacterLeft     (Image – 좌측 스탠딩, 레이센)
///        ├─ CharacterRight    (Image – 우측 스탠딩, 보스)
///        ├─ NameBox           (Image 배경)
///        │   └─ NameText      (TextMeshProUGUI)
///        ├─ DialogueBox       (Image 배경)
///        │   └─ DialogueText  (TextMeshProUGUI)
///        └─ SkipButton        (Button – OnClick: OnSkipClicked)
/// ──────────────────────────────────────────────────────
/// </summary>
public class DialogueSystem : MonoBehaviour
{
    public static DialogueSystem Instance { get; private set; }

    /// <summary>대사 재생 중 — InputGate가 플레이어 조작을 막는 데 쓴다</summary>
    public static bool IsPlaying { get; private set; }

    [Header("UI 참조")]
    [SerializeField] private GameObject     dialoguePanel;
    [SerializeField] private Image          characterLeft;   // 레이센 (플레이어)
    [SerializeField] private Image          characterRight;  // 보스
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI dialogueText;
    [SerializeField] private Button         skipButton;

    [Header("타자기 설정")]
    [SerializeField] private float charsPerSecond = 30f;

    [Header("스프라이트 레지스트리")]
    [SerializeField] private CharacterSpriteRegistry spriteRegistry;

    [Header("비활성 캐릭터 어둡기")]
    [SerializeField] private Color activeColor   = Color.white;
    [SerializeField] private Color inactiveColor = new Color(0.45f, 0.45f, 0.45f, 1f);

    // ── 내부 상태 ───────────────────────────────────────
    private bool   _isTyping      = false;
    private bool   _skipRequested = false;
    private string _fullText      = "";

    // ── 입력 감지용 플래그 (Update에서 세팅) ──────────────
    // timeScale=0 이어도 Update는 실행되므로 여기서 감지
    private bool _advanceRequested = false;

    // ──────────────────────────────────────────────────────
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        dialoguePanel?.SetActive(false);
        skipButton?.onClick.AddListener(OnSkipClicked);
        IsPlaying = false;
    }

    // 대사 도중 씬이 바뀌어 파괴되면 멈춤과 조작 차단을 풀어 둔다
    void OnDestroy()
    {
        if (Instance != this) return;
        if (IsPlaying && TimeManager.Instance != null) TimeManager.Instance.ResumeFromCutscene();
        IsPlaying = false;
        Instance = null;
    }

    void Update()
    {
        // 스킵 버튼 외에 스페이스바 / Z키 / 마우스 클릭으로도 진행 가능
        if (dialoguePanel != null && dialoguePanel.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.Space) ||
                Input.GetKeyDown(KeyCode.Z)     ||
                Input.GetMouseButtonDown(0))
            {
                _advanceRequested = true;
            }
        }
    }

    // ──────────────────────────────────────────────────────
    //  Public API
    // ──────────────────────────────────────────────────────

    /// <summary>
    /// 대화 라인 배열을 순서대로 재생합니다.
    /// Boss.cs의 EntranceAndDialogue() 에서 yield return으로 호출하세요.
    /// </summary>
    public IEnumerator PlayDialogue(DialogueLine[] lines)
    {
        if (lines == null || lines.Length == 0) yield break;

        IsPlaying = true;
        dialoguePanel?.SetActive(true);
        // TimeManager를 통해 일시정지 — BulletTime 상태 보존
        if (TimeManager.Instance != null)
            TimeManager.Instance.PauseForCutscene();
        else
            Time.timeScale = 0f;

        foreach (var line in lines)
        {
            yield return StartCoroutine(ShowLine(line));
        }

        if (TimeManager.Instance != null)
            TimeManager.Instance.ResumeFromCutscene();
        else
            Time.timeScale = 1f;
        dialoguePanel?.SetActive(false);
        IsPlaying = false;

        // 스탠딩 초기화
        SetSprite(characterLeft,  null);
        SetSprite(characterRight, null);
    }

    /// <summary>
    /// JSON 파일 키와 선택 캐릭터를 받아 대화를 재생합니다.
    /// Boss.EntranceAndDialogue() 에서 호출됩니다.
    /// </summary>
    public IEnumerator PlayDialogueFromJson(string dialogueKey, string characterKey)
    {
        DialogueLine[] lines = DialogueParser.Load(dialogueKey, characterKey, spriteRegistry);
        if (lines == null || lines.Length == 0) yield break;
        yield return StartCoroutine(PlayDialogue(lines));
    }

    // ── 스킵 버튼 OnClick ─────────────────────────────────
    public void OnSkipClicked()
    {
        _advanceRequested = true;
    }

    // ──────────────────────────────────────────────────────
    //  내부 – 한 줄 처리
    // ──────────────────────────────────────────────────────
    private IEnumerator ShowLine(DialogueLine line)
    {
        _advanceRequested = false;
        _skipRequested    = false;

        // 스탠딩 교체 (현재 화자만 업데이트, 반대쪽은 유지)
        if (line.position == CharacterPosition.Left)
            SetSprite(characterLeft, line.characterSprite);
        else
            SetSprite(characterRight, line.characterSprite);

        // 활성/비활성 밝기
        UpdateBrightness(line.position);

        // 이름 표시
        if (nameText != null)
            nameText.text = line.speakerName;

        // 타자기 효과
        yield return StartCoroutine(TypeText(line.text));

        // 타자기 완료 후 → 다음 입력 대기
        // WaitForSecondsRealtime으로 timeScale=0에서도 동작
        _advanceRequested = false;
        while (!_advanceRequested)
            yield return new WaitForSecondsRealtime(0.05f);
    }

    // ──────────────────────────────────────────────────────
    //  타자기 효과
    // ──────────────────────────────────────────────────────
    private IEnumerator TypeText(string text)
    {
        _isTyping = true;
        _fullText = text;

        if (dialogueText != null)
            dialogueText.text = "";

        float interval = 1f / charsPerSecond;

        foreach (char c in text)
        {
            // 타자기 중 스킵: 전체 텍스트 즉시 표시
            if (_advanceRequested)
            {
                if (dialogueText != null)
                    dialogueText.text = _fullText;
                _advanceRequested = false;
                break;
            }

            if (dialogueText != null)
                dialogueText.text += c;

            yield return new WaitForSecondsRealtime(interval); // timeScale=0에서도 동작
        }

        _isTyping = false;
    }

    // ──────────────────────────────────────────────────────
    //  유틸
    // ──────────────────────────────────────────────────────
    private void SetSprite(Image image, Sprite sprite)
    {
        if (image == null) return;
        image.sprite  = sprite;
        image.enabled = sprite != null;
    }

    private void UpdateBrightness(CharacterPosition active)
    {
        if (characterLeft  != null)
            characterLeft.color  = (active == CharacterPosition.Left)  ? activeColor : inactiveColor;
        if (characterRight != null)
            characterRight.color = (active == CharacterPosition.Right) ? activeColor : inactiveColor;
    }
}
