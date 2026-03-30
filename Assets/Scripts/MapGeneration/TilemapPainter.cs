using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

/// <summary>
/// MapGenerator가 생성한 방/복도 좌표를 실제 Tilemap에 페인팅합니다.
///
/// [변경사항]
/// - bossRegistry 필드 추가 (Inspector에 한 번만 연결)
/// - SpawnRoomControllers()에서 보스방 RoomController 생성 시 bossRegistry 자동 주입
/// - 보스 추가 시 씬 수정 불필요 → BossRegistry ScriptableObject만 수정하면 됨
/// </summary>
[RequireComponent(typeof(MapGenerator))]
[RequireComponent(typeof(RoomInitializer))]
public class TilemapPainter : MonoBehaviour
{
    [Header("타일맵 (단일)")]
    public Tilemap tilemap;

    [Header("Rule Tile 에셋 (하나)")]
    public TileBase ruleTile;

    [Header("보스 등록")]
    [Tooltip("BossRegistry ScriptableObject 연결 — 보스방 RoomController에 자동 주입됨")]
    public BossRegistry bossRegistry;

    MapGenerator    _gen;
    RoomInitializer _initializer;

    void Awake()
    {
        _gen         = GetComponent<MapGenerator>();
        _initializer = GetComponent<RoomInitializer>();
        _initializer.SetTilemap(tilemap);
    }

    // 맵 생성 완료 이벤트 — LoadingManager가 구독해 페이드아웃 타이밍을 잡습니다.
    public static event System.Action OnMapReady;

    // ─────────────────────────────────────────────────────
    /// <summary>맵을 새로 생성하고 Tilemap에 페인팅합니다.</summary>
    public List<RoomNode> GenerateAndPaint()
    {
        tilemap.ClearAllTiles();
        foreach (Transform child in transform)
            Destroy(child.gameObject);

        // 1. 방/복도 좌표 생성
        List<RoomNode> rooms = _gen.Generate();

        // 2. Tilemap 페인팅
        PaintAll(rooms);

        // 3. 방 오브젝트(RoomController + BoxCollider2D + BattleTrigger) 생성
        SpawnRoomControllers(rooms);

        // 4. 게임플레이 세팅 (적/보상/문) — RoomInitializer에 위임
        _initializer.Initialize(rooms);

        // 5. Composite Collider 재계산
        if (tilemap.TryGetComponent<CompositeCollider2D>(out var comp))
            comp.GenerateGeometry();

        // 6. 맵 완성 알림
        OnMapReady?.Invoke();

        return rooms;
    }

    // ── 타일 페인팅 ────────────────────────────────────────
    void PaintAll(List<RoomNode> rooms)
    {
        foreach (var room in rooms)
            FillRect(room.Bounds);

        foreach (var corridor in _gen.Corridors)
        {
            FillRect(new RectInt(
                corridor.x - 1, corridor.y - 1,
                corridor.width + 2, corridor.height + 2
            ));
        }
    }

    void FillRect(RectInt rect)
    {
        for (int x = rect.x; x < rect.xMax; x++)
        for (int y = rect.y; y < rect.yMax; y++)
            tilemap.SetTile(new Vector3Int(x, y, 0), ruleTile);
    }

    // ── 방 오브젝트 생성 ───────────────────────────────────
    void SpawnRoomControllers(List<RoomNode> rooms)
    {
        foreach (var room in rooms)
        {
            Vector3    worldPos = TileToWorld(room.Center);
            GameObject obj      = new GameObject($"Room_{room.RoomType}_{room.Center}");
            obj.transform.SetParent(transform);
            obj.transform.position = worldPos;

            Vector3 worldMin = tilemap.CellToWorld(
                new Vector3Int(room.InnerBounds.xMin, room.InnerBounds.yMin, 0));
            Vector3 worldMax = tilemap.CellToWorld(
                new Vector3Int(room.InnerBounds.xMax, room.InnerBounds.yMax, 0));

            var col       = obj.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size      = new Vector2(worldMax.x - worldMin.x, worldMax.y - worldMin.y);

            obj.AddComponent<BattleTrigger>();
            var controller = obj.AddComponent<RoomController>();

            // ── 보스방이면 BossRegistry 자동 주입 ──────────
            if (room.RoomType == RoomType.Boss && bossRegistry != null)
            {
                controller.bossRegistry = bossRegistry;
                Debug.Log($"[TilemapPainter] 보스방 RoomController에 BossRegistry 주입 완료");
            }
            // ──────────────────────────────────────────────

            room.Controller = controller;
        }
    }

    // ── 유틸 ───────────────────────────────────────────────
    public Vector3 TileToWorld(Vector2Int tilePos)
    {
        return tilemap.CellToWorld(new Vector3Int(tilePos.x, tilePos.y, 0))
               + new Vector3(tilemap.cellSize.x * 0.5f, tilemap.cellSize.y * 0.5f, 0f);
    }
}