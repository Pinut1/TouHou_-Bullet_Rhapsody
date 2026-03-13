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

    [Header("참조")]
    public TilemapPainter tilemapPainter;

    [Header("플레이어 스폰")]
    [Tooltip("플레이어 프리팹 또는 씬에 이미 있는 플레이어 오브젝트")]
    public GameObject playerPrefab;   // 프리팹으로 스폰할 경우 연결
    public GameObject playerObject;   // 씬에 이미 있는 플레이어는 여기에 연결

    [Header("스테이지 설정")]
    public int currentStage = 1;

    [Header("스테이지별 데이터 (StageData)")]
    [Tooltip("인덱스 0 = 1스테이지, 인덱스 1 = 2스테이지...")]
    public StageData[] stageDatas;

    public List<RoomNode> CurrentRooms { get; private set; } = new();

    // ── 초기화 ────────────────────────────────────────────
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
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

        // ── 현재 스테이지에 맞는 StageData를 RoomInitializer에 세팅 ──
        if (stageDatas != null && stageDatas.Length > 0)
        {
            int idx = Mathf.Clamp(currentStage - 1, 0, stageDatas.Length - 1);
            StageData currentData = stageDatas[idx];

            if (tilemapPainter.TryGetComponent<RoomInitializer>(out var initializer))
            {
                initializer.stageData = currentData;
                initializer.bossData = currentData.stageBoss;
            }
        }
        else
        {
            Debug.LogWarning("[StageManager] stageDatas 배열이 비어있습니다. 에디터에서 StageData를 연결해주세요.");
        }

        Debug.Log($"[StageManager] Stage {currentStage} 맵 생성 시작");
        CurrentRooms = tilemapPainter.GenerateAndPaint();
        Debug.Log($"[StageManager] Stage {currentStage} 맵 생성 완료 ({CurrentRooms.Count}개 방)");

        SpawnPlayerAtStartRoom();
    }

    // ── 플레이어 시작방 스폰 ───────────────────────────────
    void SpawnPlayerAtStartRoom()
    {
        RoomNode startRoom = GetRoomByType(RoomType.Start);
        if (startRoom == null)
        {
            Debug.LogWarning("[StageManager] Start 방을 찾을 수 없습니다.");
            return;
        }

        Vector3 spawnPos = tilemapPainter.TileToWorld(startRoom.Center);

        if (playerPrefab != null)
        {
            // 프리팹 방식: 플레이어를 새로 Instantiate
            Instantiate(playerPrefab, spawnPos, Quaternion.identity);
            Debug.Log($"[StageManager] 플레이어 스폰: {spawnPos}");
        }
        else if (playerObject != null)
        {
            // 씬에 이미 있는 플레이어 이동
            playerObject.transform.position = spawnPos;
            Debug.Log($"[StageManager] 플레이어 이동: {spawnPos}");
        }
        else
        {
            Debug.LogWarning("[StageManager] playerPrefab 또는 playerObject를 Inspector에 연결해주세요.");
        }
    }

    // ── 보스 클리어 → 다음 스테이지 ───────────────────────
    public void OnBossCleared()
    {
        Debug.Log($"[StageManager] Stage {currentStage} 클리어!");
        currentStage++;
        LoadNextStage();
    }

    void LoadNextStage()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // ── 유틸 ───────────────────────────────────────────────
    public RoomNode GetRoomByType(RoomType type)
        => CurrentRooms.Find(r => r.RoomType == type);

    public List<RoomNode> GetRoomsByType(RoomType type)
        => CurrentRooms.FindAll(r => r.RoomType == type);
}
