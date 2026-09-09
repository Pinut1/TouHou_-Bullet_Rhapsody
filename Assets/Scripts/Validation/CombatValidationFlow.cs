using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

[DefaultExecutionOrder(-10000)]
public class CombatValidationFlow : MonoBehaviour
{
    public enum FlowState
    {
        Initializing, Intro, Fighting, ResolvingDefeat, PortalReady, Transitioning,
        GameOver, Rejected, WorkshopIdle, Resetting
    }

    [Header("Scene role")]
    [SerializeField] private bool safeRoom;
    [SerializeField] private int rumiaRegistryStage = 1;
    [Header("Variants and registered data")]
    [SerializeField] private GameObject playerVariant;
    [SerializeField] private GameObject rumiaVariant;
    [SerializeField] private GameObject portalPrefab;
    [SerializeField] private BossRegistry bossRegistry;
    [SerializeField] private CombatValidationHUD hud;
    [Header("Arena anchors")]
    [SerializeField] private Transform playerSpawn;
    [SerializeField] private Transform bossSpawn;
    [SerializeField] private Transform portalSpawn;
    [SerializeField] private CoverObstacle[] covers;

    public FlowState State { get; private set; } = FlowState.Initializing;
    public PlayerRuntimeBootstrap Player { get; private set; }
    public Boss ActiveBoss { get; private set; }
    public BossPortal ActivePortal { get; private set; }
    public int PortalSpawnCount { get; private set; }
    public int TransitionCount { get; private set; }
    public CoverObstacle[] Covers => covers;
    public bool SkipDialogue { get; set; } = true;
    public int SelectedBossIndex { get; set; }
    public int BossOptionCount => bossRegistry != null && bossRegistry.storyBosses != null ? bossRegistry.storyBosses.Count : 0;
    public bool CanSpawnBoss => _launchAllowed && !safeRoom && State == FlowState.WorkshopIdle &&
                                !ValidationRuntimeContext.HasLoadingRequest && _mutationFrame != Time.frameCount;

    private static CombatValidationFlow _workshop;
    public static bool BlocksPointerInput => _workshop != null &&
        _workshop.gameObject.activeInHierarchy && (_workshop._panelOpen ? _workshop.PanelRect : _workshop.OpenButtonRect).Contains(
            new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y));
    private Rect PanelRect => new Rect(Mathf.Max(8f, Screen.width - 280f),
        Mathf.Clamp(Screen.height * 0.25f, 8f, Mathf.Max(8f, Screen.height - 225f)), 268f, 212f);
    private Rect OpenButtonRect => new Rect(Mathf.Max(8f, Screen.width - 152f), 160f, 140f, 28f);

    private bool _launchAllowed;
    private bool _panelOpen = true;
    private int _generation;
    private int _mutationFrame = -1;
    private PlayerController _playerController;
    private WeaponController _weaponController;
    private Rigidbody2D _playerBody;
    private TimeManager.PauseHandle _gameOverPause;
    private Light2D _globalLight;
    private float _idleLightIntensity = 1f;
    private System.Action _deathStarted;
    private System.Action _deathCompleted;

    private void Awake()
    {
        _launchAllowed = ValidationRuntimeContext.TryBegin(out string reason);
        if (!_launchAllowed) { State = FlowState.Rejected; Debug.LogWarning(reason); return; }
        if (!safeRoom) _workshop = this;
        foreach (Light2D light in FindObjectsByType<Light2D>(FindObjectsSortMode.None))
            if (light.gameObject.scene == gameObject.scene && light.lightType == Light2D.LightType.Global)
            { _globalLight = light; _idleLightIntensity = light.intensity; break; }
    }

    private IEnumerator Start()
    {
        if (!_launchAllowed)
        {
            hud?.ShowBlockingMessage(ValidationRuntimeContext.RejectionReason);
            ValidationRuntimeContext.SignalSceneReady(gameObject.scene.name);
            yield break;
        }
        GameData data = ValidationRuntimeContext.EnsureMemoryGameData();
        if (data == null || !SpawnPlayer(ValidationRuntimeContext.CurrentStage))
        { Reject("검증 플레이어 또는 메모리 데이터가 없습니다."); yield break; }
        data.currentStage = ValidationRuntimeContext.CurrentStage;
        if (safeRoom)
        {
            State = FlowState.PortalReady;
            hud?.ConfigureNavigation(RestartFirstScene, ReloadSafeRoom, true);
            hud?.ShowPrompt("안전 방 — 첫 검증 방으로 돌아가거나 현재 방을 다시 불러오세요.");
        }
        else EnterWorkshopIdle();
        ValidationRuntimeContext.SignalSceneReady(gameObject.scene.name);
        StartCoroutine(UnlockAfterLoadingOverlay());
    }

    private void OnEnable() => PlayerStats.OnPlayerDeath += HandlePlayerDeath;
    private void OnDisable()
    {
        PlayerStats.OnPlayerDeath -= HandlePlayerDeath;
        UnsubscribeBoss();
        ReleaseGameOverPause();
    }
    private void OnDestroy() { if (_workshop == this) _workshop = null; }

    private void Update()
    {
        if (!_launchAllowed) return;
        if (!safeRoom && Input.GetKeyDown(KeyCode.F2)) _panelOpen = !_panelOpen;
        if (ActiveBoss != null && ActiveBoss.DidDeathPresentationFail && State == FlowState.ResolvingDefeat)
            hud?.ShowPrompt("격파 연출 오류: 클리어 처리하지 않았습니다. 콘솔을 확인하세요.");
    }

    private void OnGUI()
    {
        if (!_launchAllowed || safeRoom) return;
        if (!_panelOpen)
        {
            if (GUI.Button(OpenButtonRect, "F2  보스 도구 열기")) _panelOpen = true;
            return;
        }
        GUILayout.BeginArea(PanelRect, "보스 작업실 · F2 접기", GUI.skin.window);
        GUILayout.Space(8f);
        bool previousEnabled = GUI.enabled;
        GUI.enabled = CanSpawnBoss;
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("<", GUILayout.Width(32f)) && BossOptionCount > 0)
            SelectedBossIndex = (SelectedBossIndex - 1 + BossOptionCount) % BossOptionCount;
        GUILayout.Label(GetBossName(SelectedBossIndex), GUILayout.Height(24f));
        if (GUILayout.Button(">", GUILayout.Width(32f)) && BossOptionCount > 0)
            SelectedBossIndex = (SelectedBossIndex + 1) % BossOptionCount;
        GUILayout.EndHorizontal();
        SkipDialogue = GUILayout.Toggle(SkipDialogue, "입장·격파 대화 생략");
        if (GUILayout.Button("선택한 보스 소환", GUILayout.Height(30f))) SpawnSelectedBoss();
        GUI.enabled = _launchAllowed && State != FlowState.Initializing && State != FlowState.Resetting &&
                      State != FlowState.Transitioning && State != FlowState.Rejected &&
                      !ValidationRuntimeContext.HasLoadingRequest;
        if (GUILayout.Button("전투 초기화 · 밝은 방으로", GUILayout.Height(30f))) ResetCombat();
        GUI.enabled = previousEnabled;
        GUILayout.Label(State == FlowState.WorkshopIdle ? "자유 이동 · 소환 전에는 암전 없음" : State.ToString());
        GUILayout.EndArea();
    }

    public string GetBossName(int index)
    {
        BossRegistry.BossEntry entry = GetBossEntry(index);
        return entry == null ? "등록된 보스 없음" : entry.bossData != null ? entry.bossData.bossName :
            entry.bossPrefab != null ? entry.bossPrefab.name : "프리팹 없음";
    }
    private BossRegistry.BossEntry GetBossEntry(int index) => bossRegistry != null &&
        index >= 0 && index < BossOptionCount ? bossRegistry.storyBosses[index] : null;

    public bool SpawnSelectedBoss() => SpawnBoss(SelectedBossIndex, SkipDialogue);
    public bool SpawnBoss(int index, bool skipDialogue = false)
    {
        if (!CanSpawnBoss) return false;
        BossRegistry.BossEntry entry = GetBossEntry(index);
        if (entry == null || entry.bossData == null) return false;
        GameObject prefab = entry.stage == rumiaRegistryStage && rumiaVariant != null ? rumiaVariant : entry.bossPrefab;
        if (prefab == null || prefab.GetComponent<Boss>() == null) return false;
        _mutationFrame = Time.frameCount;
        int generation = ++_generation;
        State = FlowState.Intro;
        SelectedBossIndex = index;
        SetCoversActive(false);
        GameObject obj = Instantiate(prefab, bossSpawn != null ? bossSpawn.position : new Vector3(0, 3, 0), Quaternion.identity);
        ActiveBoss = obj.GetComponent<Boss>();
        ActiveBoss.bossData = entry.bossData;
        ActiveBoss.SetDialogueLines(entry.dialogueByCharacter, entry.defaultDialogue);
        ActiveBoss.SetDefeatDialogueLines(entry.defeatDialogueByCharacter, entry.defaultDefeatDialogue);
        ActiveBoss.SetDialogueKey(entry.dialogueKey);
        ActiveBoss.SetValidationDialogueSkipped(skipDialogue);
        Boss boss = ActiveBoss;
        _deathStarted = () => { if (generation == _generation && boss == ActiveBoss) HandleBossDeathStarted(); };
        _deathCompleted = () => { if (generation == _generation && boss == ActiveBoss) HandleBossDeathCompleted(); };
        boss.OnBossDeathStarted += _deathStarted;
        boss.OnBossDeath += _deathCompleted;
        hud?.ClearWorkshopMessages();
        hud?.BindBoss(boss, entry.bossData.bossName);
        StartCoroutine(WaitForEntrance(boss, generation));
        return true;
    }

    private IEnumerator WaitForEntrance(Boss boss, int generation)
    {
        while (boss != null && generation == _generation && !boss.IsEntranceComplete && !boss.IsDead) yield return null;
        if (generation == _generation && State == FlowState.Intro) State = FlowState.Fighting;
    }

    public bool ResetCombat()
    {
        if (!_launchAllowed || safeRoom || State == FlowState.Initializing || State == FlowState.Resetting ||
            State == FlowState.Transitioning || State == FlowState.Rejected ||
            ValidationRuntimeContext.HasLoadingRequest || _mutationFrame == Time.frameCount) return false;
        _mutationFrame = Time.frameCount;
        ++_generation;
        State = FlowState.Resetting;
        StopAllCoroutines();
        StartCoroutine(ResetCombatRoutine());
        return true;
    }

    private IEnumerator ResetCombatRoutine()
    {
        LockPlayerInput();
        UnsubscribeBoss();
        DialogueSystem.Instance?.CancelCurrentConversation();
        GameDirector.Instance?.CancelCurrentCutscene();
        ReleaseGameOverPause();
        if (ActiveBoss != null)
        {
            ActiveBoss.CancelValidationEncounter();
            ActiveBoss.gameObject.SetActive(false);
            Destroy(ActiveBoss.gameObject);
        }
        ActiveBoss = null;
        if (ActivePortal != null) { ActivePortal.gameObject.SetActive(false); Destroy(ActivePortal.gameObject); }
        ActivePortal = null;
        foreach (EnemyBullet bullet in FindObjectsByType<EnemyBullet>(FindObjectsSortMode.None))
            if (bullet.gameObject.scene == gameObject.scene) bullet.ReturnToPool();
        foreach (BulletController bullet in FindObjectsByType<BulletController>(FindObjectsSortMode.None))
            if (bullet.gameObject.scene == gameObject.scene) { bullet.gameObject.SetActive(false); Destroy(bullet.gameObject); }
        TimeManager.Instance?.ClearTransientOwners();
        if (Player != null) { Player.gameObject.SetActive(false); Destroy(Player.gameObject); }
        Player = null;
        hud?.BindBoss(null, string.Empty);
        hud?.ClearWorkshopMessages();
        RestoreIdleLight();
        yield return null; // Complete deferred destruction before same-scene singleton creation.
        ValidationRuntimeContext.ResetRun();
        PortalSpawnCount = 0;
        TransitionCount = 0;
        if (!SpawnPlayer(1)) { Reject("검증 플레이어 재생성 실패"); yield break; }
        EnterWorkshopIdle();
    }

    private void EnterWorkshopIdle()
    {
        State = FlowState.WorkshopIdle;
        SetCoversActive(true);
        RestoreIdleLight();
        hud?.BindBoss(null, string.Empty);
        hud?.ClearWorkshopMessages();
    }
    private void RestoreIdleLight()
    {
        if (_globalLight != null) _globalLight.intensity = _idleLightIntensity;
        PlayerLightController.Instance?.DisableImmediate();
    }

    private void SetCoversActive(bool active)
    {
        if (covers == null) return;
        foreach (CoverObstacle cover in covers)
            if (cover != null && cover.gameObject.activeSelf != active) cover.gameObject.SetActive(active);
    }
    private bool SpawnPlayer(int stage)
    {
        if (playerVariant == null) return false;
        GameObject obj = Instantiate(playerVariant, playerSpawn != null ? playerSpawn.position : Vector3.zero, Quaternion.identity);
        Player = PlayerRuntimeBootstrap.EnsureAndInitialize(obj, stage);
        if (Player == null) return false;
        _playerController = Player.GetComponent<PlayerController>();
        _weaponController = Player.GetComponentInChildren<WeaponController>(true);
        _playerBody = Player.GetComponent<Rigidbody2D>();
        hud?.BindPlayer(Player);
        if (ValidationRuntimeContext.HasLoadingRequest) LockPlayerInput();
        return true;
    }

    private void HandleBossDeathStarted()
    {
        if (State != FlowState.Intro && State != FlowState.Fighting) return;
        State = FlowState.ResolvingDefeat;
        hud?.HideBoss();
        hud?.ShowPrompt("격파 연출 진행 중 — SKIP: 대화 전체 건너뛰기");
    }
    private void HandleBossDeathCompleted()
    {
        if (State != FlowState.ResolvingDefeat) return;
        State = FlowState.PortalReady;
        if (ActivePortal != null || PortalSpawnCount > 0) return;
        if (portalPrefab == null) { hud?.ShowPrompt("포탈 prefab 누락"); return; }
        GameObject obj = Instantiate(portalPrefab, portalSpawn != null ? portalSpawn.position : Vector3.zero, Quaternion.identity);
        ActivePortal = obj.GetComponent<BossPortal>();
        if (ActivePortal == null) { Destroy(obj); hud?.ShowPrompt("BossPortal 컴포넌트 누락"); return; }
        PortalSpawnCount++;
        ActivePortal.ConfigureTransition(TransitionToSafeRoom);
        hud?.ShowPrompt("격파 완료 — 중앙 포탈로 이동하거나 전투 초기화를 누르세요.");
    }

    public void TransitionToSafeRoom()
    {
        if (State != FlowState.PortalReady || safeRoom) return;
        BeginTransition();
        if (!SceneLoader.LoadValidation(ValidationRuntimeContext.SafeSceneName, Mathf.Max(2, ValidationRuntimeContext.CurrentStage + 1)))
            Reject("검증용 안전 방 전환 요청이 거부되었습니다.");
    }
    public void RestartFirstScene()
    {
        if (State == FlowState.Transitioning || State == FlowState.Resetting) return;
        BeginTransition();
        if (!SceneLoader.LoadValidation(ValidationRuntimeContext.CombatSceneName, 1, restartRun: true))
            Reject("검증 전투 재시작 요청이 거부되었습니다.");
    }
    public void ReloadSafeRoom()
    {
        if (!safeRoom || State == FlowState.Transitioning) return;
        BeginTransition();
        if (!SceneLoader.LoadValidation(ValidationRuntimeContext.SafeSceneName, ValidationRuntimeContext.CurrentStage))
            Reject("현재 안전 방 다시 불러오기 요청이 거부되었습니다.");
    }
    private void BeginTransition()
    {
        State = FlowState.Transitioning;
        ++_generation;
        ReleaseGameOverPause();
        TransitionCount++;
        LockPlayerInput();
    }
    private void HandlePlayerDeath()
    {
        if (!_launchAllowed || State == FlowState.Transitioning || State == FlowState.Resetting ||
            State == FlowState.Rejected || Player == null) return;
        State = FlowState.GameOver;
        LockPlayerInput();
        if (TimeManager.Instance != null && _gameOverPause == null) _gameOverPause = TimeManager.Instance.AcquirePause(this);
        hud?.ConfigureNavigation(RestartFirstScene, null, false);
        hud?.ShowGameOver("전투 불능 — 재시작 또는 보스 작업실의 전투 초기화를 누르세요.");
    }
    private void LockPlayerInput()
    {
        if (_playerController != null) _playerController.enabled = false;
        if (_playerBody != null) _playerBody.linearVelocity = Vector2.zero;
        if (_weaponController != null) { _weaponController.CancelReload(); _weaponController.enabled = false; }
    }
    private IEnumerator UnlockAfterLoadingOverlay()
    {
        while (ValidationRuntimeContext.HasLoadingRequest) yield return null;
        if (State == FlowState.GameOver || State == FlowState.Transitioning || State == FlowState.Rejected) yield break;
        if (_playerController != null) _playerController.enabled = true;
        if (_weaponController != null) _weaponController.enabled = true;
    }
    private void ReleaseGameOverPause() { _gameOverPause?.Dispose(); _gameOverPause = null; }
    private void Reject(string reason)
    {
        State = FlowState.Rejected;
        LockPlayerInput();
        hud?.ShowBlockingMessage(reason);
        Debug.LogError("[CombatValidation] " + reason);
        ValidationRuntimeContext.SignalSceneReady(gameObject.scene.name);
    }
    private void UnsubscribeBoss()
    {
        if (ActiveBoss != null) { ActiveBoss.OnBossDeathStarted -= _deathStarted; ActiveBoss.OnBossDeath -= _deathCompleted; }
        _deathStarted = _deathCompleted = null;
    }
    private void OnApplicationQuit() => ValidationRuntimeContext.End();
}
