using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// EternalScene 하단 트리거 영역에 부착.
/// 플레이어가 영역 안에 들어오면 스테이지 선택 UI를 표시합니다.
/// </summary>
public class StagePortal : MonoBehaviour
{
    [Header("UI")]
    [Tooltip("스테이지 선택 UI 패널 (Canvas 안의 Panel)")]
    [SerializeField] private GameObject stageSelectPanel;

    [Header("Scene Names")]
    [SerializeField] private string stage1SceneName = "SampleScene";

    // ─────────────────────────────────────────────────────

    private void Awake()
    {
        if (stageSelectPanel != null)
            stageSelectPanel.SetActive(false);
    }

    // ── 트리거 감지 ────────────────────────────────────────

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        if (stageSelectPanel != null)
            stageSelectPanel.SetActive(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        if (stageSelectPanel != null)
            stageSelectPanel.SetActive(false);
    }

    // ── 버튼 연결 메서드 ──────────────────────────────────

    /// <summary>
    /// 스테이지 1 버튼 OnClick에 연결하세요.
    /// </summary>
    public void GoToStage1()
    {
        if (GameData.Instance != null)
        {
            GameData.Instance.ResetRunData(); // 런 집계 초기화 (shards는 이월)
            GameData.Instance.currentStage = 1;
        }

        SceneLoader.Load(stage1SceneName);
    }
}
