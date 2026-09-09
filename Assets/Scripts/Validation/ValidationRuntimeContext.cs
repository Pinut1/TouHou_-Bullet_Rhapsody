using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Process-local state for the development combat slice. It deliberately has no
/// PlayerPrefs or save-slot dependency and is reset when validation play ends.
/// </summary>
public static class ValidationRuntimeContext
{
    public const string CombatSceneName = "CombatValidationScene";
    public const string SafeSceneName = "CombatValidationNextScene";
    public const string LoadingSceneName = "LoadingScene";

    public readonly struct LoadingRequest
    {
        public readonly string TargetScene;
        public readonly int StageNumber;
        public readonly int LoadingImageIndex;
        public readonly int Sequence;

        public LoadingRequest(string targetScene, int stageNumber, int loadingImageIndex, int sequence)
        {
            TargetScene = targetScene;
            StageNumber = stageNumber;
            LoadingImageIndex = loadingImageIndex;
            Sequence = sequence;
        }
    }

    public static bool IsActive { get; private set; }
    public static bool LaunchRejected { get; private set; }
    public static string RejectionReason { get; private set; }
    public static bool HasLoadingRequest { get; private set; }
    public static int CurrentStage { get; private set; } = 1;
    public static int BossRewardCount { get; private set; }
    public static int LoadRequestCount { get; private set; }

    private static LoadingRequest _loadingRequest;
    private static GameData _ownedGameData;
    private static int _requestSequence;
    private static string _readyScene;
    private static int _readySequence;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneUnloaded -= HandleSceneUnloaded;
        IsActive = false;
        LaunchRejected = false;
        RejectionReason = string.Empty;
        HasLoadingRequest = false;
        CurrentStage = 1;
        BossRewardCount = 0;
        LoadRequestCount = 0;
        _loadingRequest = default;
        _ownedGameData = null;
        _requestSequence = 0;
        _readyScene = string.Empty;
        _readySequence = 0;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        SceneManager.sceneUnloaded += HandleSceneUnloaded;
    }

#if UNITY_EDITOR
    [UnityEditor.InitializeOnEnterPlayMode]
    private static void ResetBeforeEditorPlay(UnityEditor.EnterPlayModeOptions options) => ResetStatics();
#endif

    public static bool TryBegin(out string rejectionReason)
    {
        if (IsActive)
        {
            rejectionReason = string.Empty;
            return true;
        }

        if (GameData.Instance != null)
        {
            LaunchRejected = true;
            RejectionReason = "기존 게임 런 데이터가 남아 있어 검증 모드를 시작하지 않았습니다. 메인 런을 종료한 뒤 다시 실행해 주세요.";
            rejectionReason = RejectionReason;
            return false;
        }

        IsActive = true;
        LaunchRejected = false;
        RejectionReason = string.Empty;
        CurrentStage = 1;
        BossRewardCount = 0;
        LoadRequestCount = 0;
        EnsureMemoryGameData();
        rejectionReason = string.Empty;
        return true;
    }

    public static GameData EnsureMemoryGameData()
    {
        if (!IsActive) return null;
        if (GameData.Instance != null) return GameData.Instance;

        GameObject owner = new GameObject("ValidationGameData_Runtime");
        _ownedGameData = owner.AddComponent<GameData>();
        _ownedGameData.ResetValidationData(CurrentStage);
        return _ownedGameData;
    }

    public static void RecordBossReward()
    {
        if (IsActive) BossRewardCount++;
    }

    public static LoadingRequest QueueLoad(string targetScene, int stageNumber, int loadingImageIndex = -1)
    {
        if (!IsActive) throw new InvalidOperationException("Validation load requested outside validation mode.");
        CurrentStage = Mathf.Max(1, stageNumber);
        _requestSequence++;
        LoadRequestCount++;
        _loadingRequest = new LoadingRequest(targetScene, CurrentStage, loadingImageIndex, _requestSequence);
        HasLoadingRequest = true;
        _readyScene = string.Empty;
        _readySequence = 0;
        return _loadingRequest;
    }

    public static bool TryGetLoadingRequest(out LoadingRequest request)
    {
        request = _loadingRequest;
        return IsActive && HasLoadingRequest;
    }

    public static void SignalSceneReady(string sceneName)
    {
        if (!TryGetLoadingRequest(out LoadingRequest request) || request.TargetScene != sceneName) return;
        _readyScene = sceneName;
        _readySequence = request.Sequence;
    }

    public static bool IsSceneReady(LoadingRequest request)
        => _readySequence == request.Sequence && _readyScene == request.TargetScene;

    public static void CompleteLoadingRequest(LoadingRequest request)
    {
        if (!HasLoadingRequest || request.Sequence != _loadingRequest.Sequence) return;
        HasLoadingRequest = false;
        _loadingRequest = default;
        _readyScene = string.Empty;
        _readySequence = 0;
    }

    public static void ResetRun()
    {
        if (!IsActive) return;
        CurrentStage = 1;
        BossRewardCount = 0;
        LoadRequestCount = 0;
        EnsureMemoryGameData()?.ResetValidationData(CurrentStage);
    }

    public static void End()
    {
        if (!IsActive && !LaunchRejected) return;
        IsActive = false;
        LaunchRejected = false;
        RejectionReason = string.Empty;
        HasLoadingRequest = false;
        _loadingRequest = default;
        _readyScene = string.Empty;
        _readySequence = 0;
        CurrentStage = 1;
        BossRewardCount = 0;
        LoadRequestCount = 0;

        if (_ownedGameData != null)
        {
            GameObject owner = _ownedGameData.gameObject;
            GameData.ReleaseValidationInstance(_ownedGameData);
            _ownedGameData = null;
            if (Application.isPlaying) UnityEngine.Object.Destroy(owner);
            else UnityEngine.Object.DestroyImmediate(owner);
        }
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!IsActive) return;
        bool validationScene = scene.name == CombatSceneName || scene.name == SafeSceneName;
        bool expectedLoading = scene.name == LoadingSceneName && HasLoadingRequest;
        if (!validationScene && !expectedLoading) End();
    }

    private static void HandleSceneUnloaded(Scene scene)
    {
        if (!IsActive || HasLoadingRequest) return;
        if (scene.name != CombatSceneName && scene.name != SafeSceneName) return;

        // Single-scene async loads may raise the old validation scene's unload event
        // after the destination has already signalled ready and cleared the request.
        // Keep the memory context when the currently active scene is still on the
        // validation route; explicit real-scene routing ends it before that scene loads.
        string activeName = SceneManager.GetActiveScene().name;
        if (activeName == CombatSceneName || activeName == SafeSceneName || activeName == LoadingSceneName)
            return;
        End();
    }
}
