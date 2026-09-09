using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 씬 전환 창구 — 모든 씬 전환은 이 클래스를 통해 요청합니다.
/// LoadingManager가 로딩 씬에서 실제 전환을 처리합니다.
///
/// 사용법:
///   SceneLoader.Load("StageScene");
///   SceneLoader.Load("EternalScene", loadingImageIndex: 1);
/// </summary>
public static class SceneLoader
{
    // 로딩 씬에 넘길 정보를 PlayerPrefs로 전달
    private const string KEY_TARGET   = "LoadingTarget";
    private const string KEY_IMG_IDX  = "LoadingImageIndex";
    private const string LOADING_SCENE = "LoadingScene";

    /// <summary>
    /// 씬 전환 요청. 로딩 씬을 거쳐 targetScene으로 이동합니다.
    /// </summary>
    /// <param name="targetScene">이동할 씬 이름</param>
    /// <param name="loadingImageIndex">표시할 이미지 인덱스 (-1 = 랜덤)</param>
    public static void Load(string targetScene, int loadingImageIndex = -1)
    {
        if (ValidationRuntimeContext.IsActive)
        {
            if (targetScene == ValidationRuntimeContext.CombatSceneName ||
                targetScene == ValidationRuntimeContext.SafeSceneName)
            {
                LoadValidation(targetScene, ValidationRuntimeContext.CurrentStage,
                               loadingImageIndex: loadingImageIndex);
                return;
            }
            ValidationRuntimeContext.End();
        }
        CaptureActivePlayerSnapshotForTransfer(SceneManager.GetActiveScene().name, targetScene);
        PlayerPrefs.SetString(KEY_TARGET, targetScene);
        PlayerPrefs.SetInt(KEY_IMG_IDX, loadingImageIndex);
        PlayerPrefs.Save();

        SceneManager.LoadScene(LOADING_SCENE);
    }

    /// <summary>Development-only, memory-backed validation transition.</summary>
    public static bool LoadValidation(string targetScene, int stageNumber, bool restartRun = false,
                                      int loadingImageIndex = -1)
    {
        if (!ValidationRuntimeContext.IsActive) return false;

        GameData data = ValidationRuntimeContext.EnsureMemoryGameData();
        if (restartRun)
        {
            ValidationRuntimeContext.ResetRun();
            data = ValidationRuntimeContext.EnsureMemoryGameData();
        }
        else
        {
            PlayerRuntimeBootstrap bootstrap = Object.FindFirstObjectByType<PlayerRuntimeBootstrap>();
            if (bootstrap != null && bootstrap.IsInitialized) bootstrap.SaveTo(data);
        }

        if (data != null) data.currentStage = Mathf.Max(1, stageNumber);
        ValidationRuntimeContext.QueueLoad(targetScene, stageNumber, loadingImageIndex);
        TimeManager.Instance?.ClearTransientOwners();
        SceneManager.LoadScene(LOADING_SCENE);
        return true;
    }

    public static bool CaptureActivePlayerSnapshotForTransfer(
        string sourceScene, string targetScene, PlayerRuntimeBootstrap bootstrap = null)
    {
        if (sourceScene != "StageScene" || targetScene != "StageScene" || GameData.Instance == null)
            return false;

        if (bootstrap == null) bootstrap = Object.FindFirstObjectByType<PlayerRuntimeBootstrap>();
        if (bootstrap == null || !bootstrap.IsInitialized) return false;
        bootstrap.SaveTo(GameData.Instance);
        return true;
    }
}
