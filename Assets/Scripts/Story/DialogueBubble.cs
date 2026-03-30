using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 캐릭터 머리 위에 붙는 말풍선 컴포넌트.
/// - 타자기 효과로 텍스트를 한 글자씩 출력
/// - 타이핑 중 Skip() 호출 시 즉시 전체 표시
/// </summary>
public class DialogueBubble : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TextMeshProUGUI speakerNameText;
    [SerializeField] private TextMeshProUGUI dialogueText;
    [SerializeField] private GameObject bubbleRoot; // 말풍선 전체 루트 오브젝트

    [Header("Typewriter")]
    [Tooltip("초당 출력할 글자 수")]
    [SerializeField] private float charsPerSecond = 30f;

    // ── 상태 ──────────────────────────────────────────────
    public bool IsTyping { get; private set; } = false;
    public bool IsDone   { get; private set; } = false;

    private Coroutine _typeCoroutine;
    private string    _fullText;

    // ─────────────────────────────────────────────────────

    private void Awake()
    {
        Hide();
    }

    /// <summary>
    /// 말풍선을 표시하고 타자기 효과로 텍스트를 출력합니다.
    /// </summary>
    public void Show(string speakerName, string text)
    {
        bubbleRoot.SetActive(true);

        if (speakerNameText != null)
            speakerNameText.text = speakerName;

        _fullText = text;
        IsDone = false;

        if (_typeCoroutine != null)
            StopCoroutine(_typeCoroutine);

        _typeCoroutine = StartCoroutine(TypeText(text));
    }

    /// <summary>
    /// 타이핑 중이면 즉시 완성, 이미 완성이면 아무것도 안 함.
    /// StoryDirector가 입력을 받아 이 메서드를 호출합니다.
    /// </summary>
    /// <returns>true = 즉시 완성으로 처리됨 / false = 이미 완성 상태</returns>
    public bool Skip()
    {
        if (!IsTyping) return false;

        StopCoroutine(_typeCoroutine);
        dialogueText.text = _fullText;
        IsTyping = false;
        IsDone   = true;
        return true;
    }

    /// <summary>
    /// 말풍선 숨기기
    /// </summary>
    public void Hide()
    {
        bubbleRoot.SetActive(false);
        IsTyping = false;
        IsDone   = false;

        if (dialogueText != null)
            dialogueText.text = "";
    }

    // ── 코루틴 ─────────────────────────────────────────────

    private IEnumerator TypeText(string text)
    {
        IsTyping = true;
        dialogueText.text = "";

        float interval = 1f / charsPerSecond;

        foreach (char c in text)
        {
            dialogueText.text += c;
            yield return new WaitForSeconds(interval);
        }

        IsTyping = false;
        IsDone   = true;
    }
}
