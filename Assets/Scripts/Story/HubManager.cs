using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// EternalScene (영원정 HUB) 을 관리합니다.
/// - 스테이지 출발 버튼
/// - 사망 후 복귀 시 에이린 대사 표시 (선택)
/// </summary>
public class HubManager : MonoBehaviour
{
    [Header("Scene Names")]
    [Tooltip("스테이지 출발 시 로드할 씬 이름")]
    [SerializeField] private string stageSceneName = "SampleScene";

    [Header("Death Return Dialogue (선택)")]
    [Tooltip("사망 후 복귀 시 보여줄 말풍선 (EirinBubble 연결)")]
    [SerializeField] private DialogueBubble eirinBubble;

    [Tooltip("사망 복귀 대사 내용")]
    [TextArea(2, 4)]
    [SerializeField] private string deathReturnDialogue = "또 다쳤네. 이번엔 어디까지 갔어?";

    // ─────────────────────────────────────────────────────

    private void Start()
    {
        // 사망 후 복귀 여부 확인 (PlayerPrefs로 간단하게 체크)
        bool isDeathReturn = PlayerPrefs.GetInt("DeathReturn", 0) == 1;

        if (isDeathReturn && eirinBubble != null)
        {
            PlayerPrefs.SetInt("DeathReturn", 0); // 한 번만 표시
            eirinBubble.Show("에이린", deathReturnDialogue);
        }
    }

    // ── 버튼 연결 메서드 ──────────────────────────────────

    /// <summary>
    /// "스테이지 출발" 버튼의 OnClick()에 연결하세요.
    /// </summary>
    public void GoToStage()
    {
        SceneLoader.Load(stageSceneName);
    }

    /// <summary>
    /// Unity Editor에서 GameManager.QuitGame()을 쓰거나
    /// 타이틀로 돌아갈 때 이 메서드를 버튼에 연결하세요.
    /// </summary>
    public void GoToTitle()
    {
        SceneLoader.Load("MainMenuScene");
    }
}
