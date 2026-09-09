using UnityEngine;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

/// <summary>
/// 스테이지 흐름을 총괄합니다.
/// - 게임 시작/씬 로드 시 맵을 생성하고 플레이어를 시작방에 스폰합니다.
/// - 보스 클리어 이벤트를 받아 다음 스테이지로 진행합니다.
/// </summary>
public class StageManager : MonoBehaviour
{
    public static StageManager Instance { get; private set; }

    // 런 클리어 이벤트 — RunResultUI가 구독
    public static event System.Action OnRunCleared;

    [Header("참조")]
    public TilemapPainter tilemapPainter;

    [Header("플레이어 스폰")]
    [Tooltip("캐릭터 타입 → 프리팹 매핑. 연결 시 GameData.selectedCharacter 기준으로 자동 선택")]
    public CharacterRegistry characterRegistry;
    [Tooltip("CharacterRegistry 미연결 시 폴백으로 사용하는 프리팹")]
    public GameObject playerPrefab;
    public GameObject playerObject;   // 씬에 이미 있는 플레이어는 여기에 연결

    [Header("스테이지 설정")]
    public int currentStage = 1;

    [Header("보스 포탈")]
    [Tooltip("BossPortal.cs 포함 프리팹 — 보스 처치 후 보스방 중앙에 스폰")]
    public GameObject bossPortalPrefab;

    public List<RoomNode> CurrentRooms { get; private set; } = new();

    // OnBossCleared 중복 호출 방지 (여러 RoomController가 구독 시 대비)
    private bool stageCleared = false;

    // ── 초기화 ────────────────────────────────────────────
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        if (GameData.Instance == null)
            new GameObject("GameData_Runtime").AddComponent<GameData>();
    }

    void Start()
    {
        // 씬 재로드 후에도 스테이지 유지 — GameData(DontDestroyOnLoad)에서 동기화
        if (GameData.Instance != null)
        {
            currentStage = GameData.Instance.currentStage;
            Debug.Log($"[StageManager] Start — GameData 동기화 완료. currentStage={currentStage}");
        }
        else
        {
            Debug.LogError("[StageManager] Start — GameData.Instance가 null! " +
                           "StageScene에 GameData 오브젝트가 배치되어 있는지 확인하세요.");
        }

        GenerateStage();
    }

    // ── 맵 생성 + 플레이어 스폰 ─────────────────────────────
    void GenerateStage()
    {
        if (tilemapPainter == null)
        {
            Debug.LogError("[StageManager] TilemapPainter가 연결되지 않았습니다!");
            return;
        }

        Debug.Log($"[StageManager] Stage {currentStage} 맵 생성 시작");
        CurrentRooms = tilemapPainter.GenerateAndPaint();
        Debug.Log($"[StageManager] Stage {currentStage} 맵 생성 완료 ({CurrentRooms.Count}개 방)");

        SpawnPlayerAtStartRoom();

        // 필드 BGM 재생
        FieldBGMController.Instance?.PlayForStage(currentStage);
    }

    // ── 플레이어 시작방 스폰 ───────────────────────────────
    // 플레이어는 씬 로컬 오브젝트 — 런 상태는 GameData가 보관/복원
    void SpawnPlayerAtStartRoom()
    {
        RoomNode startRoom = GetRoomByType(RoomType.Start);
        if (startRoom == null)
        {
            Debug.LogWarning("[StageManager] Start 방을 찾을 수 없습니다.");
            return;
        }

        Vector3 spawnPos = tilemapPainter.TileToWorld(startRoom.Center);
        GameObject spawnedPlayer = null;

        // CharacterRegistry가 있으면 선택된 캐릭터 프리팹 우선 사용
        // GameData 없으면 Registry 첫 번째 엔트리(기본 캐릭터)로 폴백
        GameObject prefabToSpawn = playerPrefab;
        if (characterRegistry != null && characterRegistry.entries.Length > 0)
        {
            var type = GameData.Instance != null
                ? GameData.Instance.selectedCharacter
                : characterRegistry.entries[0].characterType;

            GameObject registryPrefab = characterRegistry.GetPrefab(type);
            if (registryPrefab != null) prefabToSpawn = registryPrefab;
        }

        if (prefabToSpawn != null)
        {
            spawnedPlayer = Instantiate(prefabToSpawn, spawnPos, Quaternion.identity);
            Debug.Log($"[StageManager] 플레이어 스폰: {spawnPos}");
        }
        else if (playerObject != null)
        {
            playerObject.transform.position = spawnPos;
            spawnedPlayer = playerObject;
            Debug.Log($"[StageManager] 플레이어 이동: {spawnPos}");
        }
        else
        {
            Debug.LogWarning("[StageManager] playerPrefab 또는 playerObject를 Inspector에 연결해주세요.");
            return;
        }

        CinemachineTargetUpdater.Instance?.SetTarget(spawnedPlayer.transform);
        PlayerRuntimeBootstrap.EnsureAndInitialize(spawnedPlayer, currentStage);
    }

    // ── 씬 전환 전 플레이어 상태 저장 ─────────────────────
    public void SavePlayerState()
    {
        if (GameData.Instance == null) return;

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj == null) return;

        PlayerRuntimeBootstrap bootstrap = playerObj.GetComponent<PlayerRuntimeBootstrap>();
        if (bootstrap != null)
        {
            bootstrap.SaveTo(GameData.Instance);
            Debug.Log($"[StageManager] Player state saved by runtime bootstrap. HP:{GameData.Instance.savedHP} Gold:{GameData.Instance.savedGold}");
            return;
        }

        var stats = playerObj.GetComponent<PlayerStats>();
        var inv   = playerObj.GetComponent<PlayerInventory>();
        var wInv  = playerObj.GetComponent<WeaponInventory>();
        var wCtrl = playerObj.GetComponentInChildren<WeaponController>();

        if (stats != null)
            GameData.Instance.savedHP = stats.currentHP;

        if (inv != null)
        {
            GameData.Instance.savedGold  = inv.gold;
            GameData.Instance.savedKeys  = inv.keys;
            GameData.Instance.savedBombs = inv.bombs;
        }

        if (wInv != null)
        {
            for (int i = 0; i < 3; i++)
                GameData.Instance.savedWeaponSlots[i] = wInv.weaponInventory[i];
            GameData.Instance.savedWeaponIndex = wInv.currentWeaponIndex;
        }

        if (wCtrl != null && wInv != null)
        {
            // 현재 장착 무기의 잔탄을 savedAmmo에 먼저 반영
            wCtrl.savedAmmo[wInv.currentWeaponIndex] = wCtrl.currentAmmo;
            for (int i = 0; i < 3; i++)
                GameData.Instance.savedAmmoSlots[i] = wCtrl.savedAmmo[i];
        }

        GameData.Instance.hasRunPlayerData = true;
        Debug.Log($"[StageManager] 플레이어 상태 저장 완료 — HP:{GameData.Instance.savedHP} Gold:{GameData.Instance.savedGold}");
    }

    // ── 보스 클리어 → 다음 스테이지 ───────────────────────
    public void OnBossCleared()
    {
        if (stageCleared) return;   // 이미 처리됐으면 무시
        stageCleared = true;

        Debug.Log($"[StageManager] Stage {currentStage} 클리어!");

        // GameData에 스테이지 증가 저장 (씬 재로드 후에도 유지)
        if (GameData.Instance != null)
            GameData.Instance.currentStage++;

        currentStage = GameData.Instance != null ? GameData.Instance.currentStage : currentStage + 1;

        // 즉시 이동 대신 포탈 스폰
        SpawnBossPortal();
    }

    void SpawnBossPortal()
    {
        if (bossPortalPrefab == null)
        {
            Debug.LogWarning("[StageManager] bossPortalPrefab이 null 입니다. 즉시 이동으로 대체합니다.");
            LoadNextStage();
            return;
        }

        // 보스방 중앙에 포탈 스폰
        RoomNode bossRoom = GetRoomByType(RoomType.Boss);
        Vector3 spawnPos = bossRoom != null
            ? tilemapPainter.TileToWorld(bossRoom.Center)
            : Vector3.zero;

        Instantiate(bossPortalPrefab, spawnPos, Quaternion.identity);
        Debug.Log($"[StageManager] 보스 포탈 스폰 완료: {spawnPos}");
    }

    public void LoadNextStage()
    {
        // 씬 전환 전에 플레이어 상태를 GameData에 저장
        SavePlayerState();

        // 데모 기준: 스테이지 2(치르노) 클리어 후 → EternalScene 복귀 (엔딩 대체)
        if (currentStage > 2)
        {
            Debug.Log("[StageManager] 데모 클리어! 결산 화면 표시");
            OnRunCleared?.Invoke();
            return;
        }

        // 같은 씬 재로드 (로딩 화면 경유)
        SceneLoader.Load(SceneManager.GetActiveScene().name);
    }

    // ── 유틸 ───────────────────────────────────────────────
    public RoomNode GetRoomByType(RoomType type)
        => CurrentRooms.Find(r => r.RoomType == type);

    public List<RoomNode> GetRoomsByType(RoomType type)
        => CurrentRooms.FindAll(r => r.RoomType == type);
}
