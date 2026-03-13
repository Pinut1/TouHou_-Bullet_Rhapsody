using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

/// <summary>
/// MapGenerator가 생성한 방/복도 좌표를 실제 Tilemap에 페인팅합니다.
///
/// 담당:
///   - Tilemap에 Rule Tile 칠하기
///   - 각 방에 RoomController(+BoxCollider2D, BattleTrigger) 오브젝트 생성
///
/// 게임플레이 세팅(적/보상/문)은 RoomInitializer가 담당합니다.
///
/// 인스펙터 연결:
///   tilemap   : 숲 배경 Tilemap (단일)
///   ruleTile  : Rule Tile 에셋 (단일)
/// </summary>
[RequireComponent(typeof(MapGenerator))]
[RequireComponent(typeof(RoomInitializer))]
public class TilemapPainter : MonoBehaviour
{
    [Header("타일맵 (단일)")]
    public Tilemap tilemap;

    [Header("Rule Tile 에셋 (하나)")]
    public TileBase ruleTile;

    MapGenerator    _gen;
    RoomInitializer _initializer;

    void Awake()
    {
        _gen         = GetComponent<MapGenerator>();
        _initializer = GetComponent<RoomInitializer>();
        _initializer.SetTilemap(tilemap);
    }

    // ─────────────────────────────────────────────────────
    /// <summary>맵을 새로 생성하고 Tilemap에 페인팅합니다.</summary>
    public List<RoomNode> GenerateAndPaint()
    {
        // 기존 타일·방 오브젝트 초기화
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

            // BoxCollider2D: InnerBounds 타일 좌표 → World 크기로 정확하게 계산
            Vector3 worldMin = tilemap.CellToWorld(
                new Vector3Int(room.InnerBounds.xMin, room.InnerBounds.yMin, 0));
            Vector3 worldMax = tilemap.CellToWorld(
                new Vector3Int(room.InnerBounds.xMax, room.InnerBounds.yMax, 0));

            var col       = obj.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size      = new Vector2(worldMax.x - worldMin.x, worldMax.y - worldMin.y);

            obj.AddComponent<BattleTrigger>();
            room.Controller = obj.AddComponent<RoomController>();
        }
    }

    // ── 유틸 ───────────────────────────────────────────────
    public Vector3 TileToWorld(Vector2Int tilePos)
    {
        return tilemap.CellToWorld(new Vector3Int(tilePos.x, tilePos.y, 0))
               + new Vector3(tilemap.cellSize.x * 0.5f, tilemap.cellSize.y * 0.5f, 0f);
    }
}
