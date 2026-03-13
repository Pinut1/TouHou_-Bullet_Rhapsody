using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

/// <summary>
/// 방의 게임플레이 요소를 초기화합니다.
/// TilemapPainter가 방 오브젝트를 생성한 뒤, Initialize()를 호출받아 실행됩니다.
///
/// 담당:
///   - EnemySpawner 세팅 + 스폰 포인트 자동 생성
///   - LootTable 연결 (보상 드롭)
///   - DoorPrefab 배치 + RoomController 등록
///
/// 인스펙터 연결:
///   stageData      : 이 스테이지의 적 설정 (ScriptableObject)
///   defaultLootTable : 기본 보상 테이블 (ScriptableObject)
///   doorPrefab     : DoorController가 달린 문 프리팹
///   spawnPointsPerRoom : 방당 랜덤 스폰 포인트 수
/// </summary>
public class RoomInitializer : MonoBehaviour
{
    [Header("적 스폰")]
    public StageData stageData;
    public int spawnPointsPerRoom = 8;

    [Header("보상")]
    public LootTableData defaultLootTable;
    public int defaultRewardCount = 2;

    [Header("보스 (보스방 전용)")]
    public GameObject bossPrefab;   // 보스방에 스폰할 보스 프리팹
    public BossData   bossData;     // 보스 데이터 (SpellCard, BGM 등)

    [Header("문 프리팹 (DoorController 포함)")]
    public GameObject doorPrefab;

    // Tilemap 참조 — TilemapPainter에서 주입
    Tilemap _tilemap;

    public void SetTilemap(Tilemap tilemap) => _tilemap = tilemap;

    // ─────────────────────────────────────────────────────
    /// <summary>
    /// TilemapPainter.GenerateAndPaint() 완료 후 호출합니다.
    /// 각 방에 적/보상/문을 설정합니다.
    /// </summary>
    public void Initialize(List<RoomNode> rooms)
    {
        foreach (var room in rooms)
        {
            if (room.RoomType == RoomType.Boss)
                SetupBossRoom(room);
            else
                SetupCombat(room);

            SetupReward(room);
        }

        // 문은 모든 방 설정 후 배치 (Controller 참조 보장)
        SpawnDoors(rooms);
    }

    // ── 보스방 세팅 (Boss Room Only) ──────────────────────
    void SetupBossRoom(RoomNode room)
    {
        if (room.Controller == null) return;

        // 보스 프리팹 & 데이터 주입
        if (bossPrefab != null)
            room.Controller.bossPrefab = bossPrefab;

        if (bossData != null)
            room.Controller.bossData = bossData;
    }

    // ── 전투 세팅 (Normal / EliteBoss) ────────────────────
    void SetupCombat(RoomNode room)
    {
        if (_tilemap == null) return;

        bool isCombat = room.RoomType == RoomType.Normal ||
                        room.RoomType == RoomType.EliteBoss;

        if (!isCombat || stageData == null || room.Controller == null) return;

        var obj     = room.Controller.gameObject;
        var spawner = obj.AddComponent<EnemySpawner>();
        spawner.stageData   = stageData;
        spawner.spawnPoints = CreateSpawnPoints(obj.transform, room);
        room.Controller.enemySpawner = spawner;
    }

    // ── 보상 세팅 (전투방 전용) ────────────────────────────
    void SetupReward(RoomNode room)
    {
        if (room.Controller == null || defaultLootTable == null) return;

        bool isCombat = room.RoomType == RoomType.Normal   ||
                        room.RoomType == RoomType.EliteBoss ||
                        room.RoomType == RoomType.Boss;

        if (!isCombat) return;

        // RoomData가 없으면 런타임에 생성해서 lootTable 연결
        if (room.Controller.roomData == null)
        {
            var rd          = ScriptableObject.CreateInstance<RoomData>();
            rd.roomType     = room.RoomType;
            rd.lootTable    = defaultLootTable;
            rd.rewardCount  = defaultRewardCount;
            room.Controller.roomData = rd;
        }
    }

    // ── 문 배치 ────────────────────────────────────────────
    void SpawnDoors(List<RoomNode> rooms)
    {
        if (doorPrefab == null)
        {
            Debug.LogWarning("[RoomInitializer] doorPrefab이 설정되지 않았습니다.");
            return;
        }

        foreach (var room in rooms)
        {
            if (room.Controller == null) continue;

            foreach (var dir in room.OpenDoors)
            {
                Vector3    pos = GetDoorWorldPos(room, dir);
                Quaternion rot = GetDoorRotation(dir);

                GameObject doorObj = Instantiate(doorPrefab, pos, rot, transform);
                doorObj.name       = $"Door_{room.RoomType}_{dir}";

                if (doorObj.TryGetComponent<DoorController>(out var dc))
                {
                    dc.direction = dir;
                    room.Controller.AddDoor(dc);
                }
            }
        }
    }

    // ── 스폰 포인트 자동 생성 ──────────────────────────────
    Transform[] CreateSpawnPoints(Transform parent, RoomNode room)
    {
        Vector3 worldMin = _tilemap.CellToWorld(
            new Vector3Int(room.InnerBounds.xMin + 1, room.InnerBounds.yMin + 1, 0));
        Vector3 worldMax = _tilemap.CellToWorld(
            new Vector3Int(room.InnerBounds.xMax - 1, room.InnerBounds.yMax - 1, 0));

        Transform[] points = new Transform[spawnPointsPerRoom];
        for (int i = 0; i < spawnPointsPerRoom; i++)
        {
            var sp = new GameObject($"SpawnPoint_{i}");
            sp.transform.SetParent(parent);
            sp.transform.position = new Vector3(
                Random.Range(worldMin.x, worldMax.x),
                Random.Range(worldMin.y, worldMax.y),
                0f
            );
            points[i] = sp.transform;
        }
        return points;
    }

    // ── 문 위치/회전 계산 ──────────────────────────────────
    Vector3 GetDoorWorldPos(RoomNode room, Direction dir)
    {
        Vector2Int tilePos = dir switch
        {
            Direction.North => new Vector2Int(room.Center.x, room.Bounds.yMax),
            Direction.South => new Vector2Int(room.Center.x, room.Bounds.yMin),
            Direction.East  => new Vector2Int(room.Bounds.xMax, room.Center.y),
            Direction.West  => new Vector2Int(room.Bounds.xMin, room.Center.y),
            _               => room.Center
        };
        return _tilemap.CellToWorld(new Vector3Int(tilePos.x, tilePos.y, 0))
               + new Vector3(_tilemap.cellSize.x * 0.5f, _tilemap.cellSize.y * 0.5f, 0f);
    }

    Quaternion GetDoorRotation(Direction dir) =>
        (dir == Direction.East || dir == Direction.West)
            ? Quaternion.Euler(0f, 0f, 90f)
            : Quaternion.identity;
}
