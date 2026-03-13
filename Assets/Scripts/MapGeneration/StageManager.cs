using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 스테이지 흐름 총괄 싱글톤.
/// 씬 로드 시 맵 생성을 시작하고, 보스 클리어 시 다음 씬으로 넘긴다.
/// </summary>
public class StageManager : MonoBehaviour
{
    public static StageManager Instance { get; private set; }

    [Header("씬 설정")]
    public string nextSceneName = "";  // 비워두면 현재 씬 재로드 (무한 던전)

    [Header("컴포넌트 연결")]
    public TilemapPainter  tilemapPainter;
    public RoomInitializer roomInitializer;

    [Header("플레이어")]
    public GameObject playerPrefab;
    public GameObject playerInstance; // 씬에 이미 있는 경우 연결

    private List<RoomNode> rooms = new List<RoomNode>();

    // ─────────────────────────────────────────
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        GenerateStage();
    }

    // ─────────────────────────────────────────
    // 스테이지 생성
    // ─────────────────────────────────────────
    public void GenerateStage()
    {
        rooms = tilemapPainter.GenerateAndPaint();
        roomInitializer.InitializeAll(rooms, tilemapPainter);
        SpawnPlayerAtStartRoom();
    }

    // ─────────────────────────────────────────
    // 플레이어 스폰
    // ─────────────────────────────────────────
    void SpawnPlayerAtStartRoom()
    {
        RoomNode startRoom = GetRoomByType(RoomType.Start);
        if (startRoom == null) { Debug.LogWarning("[StageManager] Start 방을 찾을 수 없음!"); return; }

        Vector3 spawnPos = tilemapPainter.TileToWorld(startRoom.Center);

        if (playerInstance != null)
        {
            playerInstance.transform.position = spawnPos;
        }
        else if (playerPrefab != null)
        {
            playerInstance = Instantiate(playerPrefab, spawnPos, Quaternion.identity);
        }
    }

    // ─────────────────────────────────────────
    // 보스 클리어 → 다음 스테이지
    // ─────────────────────────────────────────
    public void OnBossCleared()
    {
        Debug.Log("[StageManager] 보스 클리어! 다음 스테이지로...");
        if (string.IsNullOrEmpty(nextSceneName))
        {
            // 현재 씬 재로드
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(nextSceneName);
        }
    }

    // ─────────────────────────────────────────
    // 유틸
    // ─────────────────────────────────────────
    public RoomNode GetRoomByType(RoomType type)
    {
        foreach (var room in rooms)
            if (room.RoomType == type) return room;
        return null;
    }

    public List<RoomNode> GetAllRooms() => rooms;
}
