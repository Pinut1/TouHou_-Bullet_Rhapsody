using System.Collections;
using UnityEngine;

/// <summary>
/// NPC 오브젝트에 부착. 플레이어가 범위 안에서 E키를 누르면 대사를 출력합니다.
/// - Collider2D (IsTrigger = true) 가 필요합니다.
/// - DialogueBubble 컴포넌트를 같은 오브젝트 또는 자식에 연결하세요.
/// </summary>
public class NPCInteraction : MonoBehaviour
{
    [Header("Dialogue")]
    [SerializeField] private DialogueBubble bubble;

    [Tooltip("순서대로 출력할 대사 목록 (E키 누를 때마다 순환)")]
    [TextArea(2, 4)]
    [SerializeField] private string[] dialogueLines;

    [Header("Prompt")]
    [Tooltip("범위 안에 들어왔을 때 표시할 'E키 안내' UI (선택)")]
    [SerializeField] private GameObject interactPrompt;
    
    [Header("연출 (Interaction Effects)")]
    [Tooltip("플레이어 감지 시 표시할 이모션 아이콘 (선택)")]
    [SerializeField] private GameObject emotionIcon;

    // ── Internals ──────────────────────────────────────────
    private bool _playerInRange = false;
    private int  _lineIndex     = 0;
    private SpriteRenderer spriteRenderer;
    private Coroutine _pulseCoroutine;
    private Vector3 _originalScale;

    // ─────────────────────────────────────────────────────

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        _originalScale = transform.localScale;

        if (bubble != null)
            bubble.Hide();

        if (interactPrompt != null)
            interactPrompt.SetActive(false);
            
        if (emotionIcon != null)
            emotionIcon.SetActive(false);
    }

    private void Update()
    {
        if (!_playerInRange) return;
        if (!Input.GetKeyDown(KeyCode.E)) return;

        // 타이핑 중이면 즉시 완성
        if (bubble != null && bubble.IsTyping)
        {
            bubble.Skip();
            if (_pulseCoroutine != null) StopCoroutine(_pulseCoroutine);
            transform.localScale = _originalScale;
            return;
        }

        // 다음 대사 or 종료
        if (bubble != null && bubble.IsDone)
        {
            _lineIndex++;
            if (_lineIndex >= dialogueLines.Length)
            {
                // 모든 대사 완료 → 말풍선 닫기 + 인덱스 리셋
                bubble.Hide();
                if (_pulseCoroutine != null) StopCoroutine(_pulseCoroutine);
                transform.localScale = _originalScale;
                _lineIndex = 0;
                return;
            }
        }

        // 대사 출력
        if (dialogueLines.Length > 0 && bubble != null)
        {
            bubble.Show(gameObject.name, dialogueLines[_lineIndex]);
            
            // 연출 시작
            if (emotionIcon != null) emotionIcon.SetActive(false);
            if (_pulseCoroutine != null) StopCoroutine(_pulseCoroutine);
            _pulseCoroutine = StartCoroutine(TalkPulse());
        }
    }

    // ── 트리거 감지 ────────────────────────────────────────

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        _playerInRange = true;
        
        // 연출: 플레이어 마주보기
        if (spriteRenderer != null)
            spriteRenderer.flipX = other.transform.position.x < transform.position.x;

        // 연출: 프롬프트 및 아이콘 표시
        if (interactPrompt != null)
            interactPrompt.SetActive(true);
        if (emotionIcon != null)
            emotionIcon.SetActive(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        _playerInRange = false;

        if (interactPrompt != null)
            interactPrompt.SetActive(false);
        if (emotionIcon != null)
            emotionIcon.SetActive(false);

        // 범위 벗어나면 말풍선 닫기 및 연출 중지
        if (bubble != null)
        {
            bubble.Hide();
            if (_pulseCoroutine != null) StopCoroutine(_pulseCoroutine);
            transform.localScale = _originalScale;
            _lineIndex = 0;
        }
    }
    
    // ── 연출 코루틴 ────────────────────────────────────────
    
    /// <summary>
    /// 대화 중일 때 NPC 스케일을 살짝 키웠다 줄였다 반복합니다.
    /// </summary>
    private IEnumerator TalkPulse()
    {
        float pulseSpeed = 4f;
        float pulseAmount = 0.06f;
        
        while (true)
        {
            float sine = Mathf.Sin(Time.time * pulseSpeed);
            transform.localScale = _originalScale + Vector3.one * (sine * 0.5f + 0.5f) * pulseAmount;
            yield return null;
        }
    }
}
