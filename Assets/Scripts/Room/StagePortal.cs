using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// EternalScene 포털 트리거.
/// 플레이어 접근 → 캐릭터 선택 → 스테이지 선택 → 씬 로드 순서로 진행.
/// </summary>
public class StagePortal : MonoBehaviour
{
    [Header("UI")]
    [Tooltip("캐릭터 선택 UI (CharacterSelectUI 컴포넌트)")]
    [SerializeField] private CharacterSelectUI characterSelectUI;

    [Tooltip("스테이지 선택 UI 패널 — 캐릭터 선택 확정 후 표시")]
    [SerializeField] private GameObject stageSelectPanel;

    [Header("Scene Names")]
    [SerializeField] private string stage1SceneName = "SampleScene";

    // ─────────────────────────────────────────────────────

    private void Awake()
    {
        if (stageSelectPanel != null)
            stageSelectPanel.SetActive(false);

        if (characterSelectUI != null)
            characterSelectUI.OnCharacterConfirmed += OpenStageSelect;
    }

    private void OnDestroy()
    {
        if (characterSelectUI != null)
            characterSelectUI.OnCharacterConfirmed -= OpenStageSelect;
    }

    // ── 트리거 감지 ────────────────────────────────────────

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        if (characterSelectUI != null)
            characterSelectUI.Show();
        else if (stageSelectPanel != null)
            stageSelectPanel.SetActive(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        characterSelectUI?.Hide();

        if (stageSelectPanel != null)
            stageSelectPanel.SetActive(false);
    }

    // ── 스테이지 선택 패널 열기 ───────────────────────────

    private void OpenStageSelect()
    {
        if (stageSelectPanel != null)
            stageSelectPanel.SetActive(true);
    }

    // ── 버튼 연결 메서드 ──────────────────────────────────

    /// <summary>스테이지 1 버튼 OnClick에 연결하세요.</summary>
    public void GoToStage1()
    {
        if (GameData.Instance != null)
        {
            GameData.Instance.ResetRunData();
            GameData.Instance.currentStage = 1;
        }

        SceneLoader.Load(stage1SceneName);
    }
}
