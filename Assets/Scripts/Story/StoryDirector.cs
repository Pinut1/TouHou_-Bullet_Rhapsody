using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// StoryScene 전체 흐름을 제어합니다.
/// - StoryScriptData의 대사를 순서대로 재생
/// - 클릭 / Space / Enter : 타이핑 완성 또는 다음 대사
/// - 마지막 대사 완료 후 nextSceneName 씬으로 전환
/// </summary>
public class StoryDirector : MonoBehaviour
{
    // ── Inspector ─────────────────────────────────────────

    [Header("Script")]
    [SerializeField] private StoryScriptData storyScript;

    [Header("Characters")]
    [Tooltip("화자 이름과 DialogueBubble을 연결합니다.")]
    [SerializeField] private CharacterEntry[] characters;

    [Header("Transition")]
    [SerializeField] private string nextSceneName = "EternalScene";
    [Tooltip("마지막 대사 완료 후 씬 전환까지 대기 시간(초)")]
    [SerializeField] private float endDelay = 1.5f;

    // ── Internals ─────────────────────────────────────────

    private int _lineIndex = 0;
    private bool _isFinished = false;
    private DialogueBubble _currentBubble = null;

    /// <summary>화자 이름 → DialogueBubble 빠른 조회용 딕셔너리</summary>
    private Dictionary<string, DialogueBubble> _bubbleMap;

    // ─────────────────────────────────────────────────────

    private void Start()
    {
        // 딕셔너리 구성
        _bubbleMap = new Dictionary<string, DialogueBubble>();
        foreach (var entry in characters)
        {
            if (entry.bubble != null)
                _bubbleMap[entry.speakerName] = entry.bubble;
        }

        // 모든 말풍선 숨기기
        foreach (var b in _bubbleMap.Values)
            b.Hide();

        ShowLine(_lineIndex);
    }

    private void Update()
    {
        if (_isFinished) return;

        // 입력 감지: 마우스 클릭 또는 Space / Enter
        bool input = Input.GetMouseButtonDown(0)
                  || Input.GetKeyDown(KeyCode.Space)
                  || Input.GetKeyDown(KeyCode.Return);

        if (!input) return;

        if (_currentBubble != null && _currentBubble.IsTyping)
        {
            // 타이핑 중 → 즉시 완성
            _currentBubble.Skip();
        }
        else
        {
            // 완성 상태 → 다음 대사
            _lineIndex++;

            if (_lineIndex >= storyScript.lines.Length)
            {
                // 스토리 종료
                _isFinished = true;
                StartCoroutine(EndStory());
            }
            else
            {
                ShowLine(_lineIndex);
            }
        }
    }

    // ── 대사 표시 ─────────────────────────────────────────

    private void ShowLine(int index)
    {
        DialogueLine line = storyScript.lines[index];

        // 이전 말풍선 숨기기
        if (_currentBubble != null)
            _currentBubble.Hide();

        // 화자 말풍선 가져오기
        if (_bubbleMap.TryGetValue(line.speakerName, out DialogueBubble bubble))
        {
            _currentBubble = bubble;
            bubble.Show(line.speakerName, line.text);
        }
        else
        {
            Debug.LogWarning($"[StoryDirector] '{line.speakerName}' 화자를 Characters 배열에서 찾지 못했습니다.");
        }
    }

    // ── 씬 전환 ───────────────────────────────────────────

    private IEnumerator EndStory()
    {
        if (_currentBubble != null)
            _currentBubble.Hide();

        yield return new WaitForSeconds(endDelay);
        SceneLoader.Load(nextSceneName);
    }
}

// ── 헬퍼 구조체 ───────────────────────────────────────────

[System.Serializable]
public class CharacterEntry
{
    [Tooltip("StoryScriptData의 speakerName과 정확히 일치해야 합니다.")]
    public string speakerName;
    public DialogueBubble bubble;
}
