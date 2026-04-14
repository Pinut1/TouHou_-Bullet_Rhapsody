using UnityEngine;

/// <summary>
/// EternalScene (영원정 HUB) 을 관리합니다.
/// - 허브 진입 시 캐릭터 선택 패널 자동 표시
/// - 스테이지 출발 버튼
/// - 사망 후 복귀 시 에이린 대사 표시 (선택)
/// </summary>
public class HubManager : MonoBehaviour
{
    [Header("씬 이름")]
    [SerializeField] private string stageSceneName = "SampleScene";

    [Header("캐릭터 선택 UI")]
    [SerializeField] private CharacterSelectUI characterSelectUI;

    [Header("Death Return Dialogue (선택)")]
    [SerializeField] private DialogueBubble eirinBubble;
    [TextArea(2, 4)]
    [SerializeField] private string deathReturnDialogue = "또 다쳤네. 이번엔 어디까지 갔어?";

    // ─────────────────────────────────────────────────────

    private void Start()
    {
        // 사망 후 복귀 시 에이린 대사
        bool isDeathReturn = PlayerPrefs.GetInt("DeathReturn", 0) == 1;
        if (isDeathReturn && eirinBubble != null)
        {
            PlayerPrefs.SetInt("DeathReturn", 0);
            eirinBubble.Show("에이린", deathReturnDialogue);
        }

        // 허브 진입 시 캐릭터 선택 패널 자동 표시
        if (characterSelectUI != null)
            characterSelectUI.Show();
    }

    // ── 버튼 연결 메서드 ──────────────────────────────────

    /// <summary>"스테이지 출발" 버튼 OnClick에 연결 (CharacterSelectUI의 startButton에서도 호출 가능)</summary>
    public void GoToStage()
    {
        SaveSlotManager.Instance?.SaveCurrentMeta();
        SceneLoader.Load(stageSceneName);
    }

    public void GoToTitle()
    {
        SceneLoader.Load("MainMenuScene");
    }

    /// <summary>캐릭터 선택 버튼 OnClick에 연결 (캐릭터 선택 패널 열기)</summary>
    public void OpenCharacterSelect()
    {
        characterSelectUI?.Show();
    }
}
