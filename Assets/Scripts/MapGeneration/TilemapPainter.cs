using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

/// <summary>
/// MapGenerator의 결과(RoomNode 목록 + 복도 목록)를 받아 Tilemap에 Rule Tile로 페인팅하고,
/// 각 방에 RoomController 오브젝트를 동적으로 생성한다.
/// </summary>
[RequireComponent(typeof(MapGenerator))]
public class TilemapPainter : MonoBehaviour
{
    [Header("Tilemap 연결")]
    public Tilemap tilemap;
    public TileBase ruleTile;   // 단일 Rule Tile — 바닥/벽 자동 구분

    [Header("프리팹")]
    public GameObject doorPrefab;  // DoorController가 붙은 문 프리팹

    // 실제 타일 1칸의 월드 크기 (Tilemap Transform 스케일 포함)
    // — Awake()에서 CellToWorld 차이로 계산되므로 Inspector에서 맞출 필요 없음
    public float tileSize { get; private set; }

    private MapGenerator generator;
    private List<RoomNode> rooms;
    private List<RectInt> corridors;

    void Awake()
    {
        generator = GetComponent<MapGenerator>();

        // CellToWorld 두 점 차이 → 실제 월드 tileSize
        // (Grid cellSize × Tilemap localScale 모두 반영됨)
        if (tilemap != null)
        {
            Vector3 p0 = tilemap.CellToWorld(new Vector3Int(0, 0, 0));
            Vector3 p1 = tilemap.CellToWorld(new Vector3Int(1, 0, 0));
            tileSize = Mathf.Abs(p1.x - p0.x);
        }
        else
        {
            tileSize = 1f;
        }
        Debug.Log($"[TilemapPainter] tileSize = {tileSize} (auto from CellToWorld)");
    }

    /// <summary>StageManager가 호출하는 진입점.</summary>
    public List<RoomNode> GenerateAndPaint()
    {
        tilemap.ClearAllTiles();

        (rooms, corridors) = generator.Generate();

        PaintAll();
        SpawnRoomControllers();

        return rooms;
    }

    // ─────────────────────────────────────────
    // 타일 페인팅
    // ─────────────────────────────────────────
    void PaintAll()
    {
        foreach (var room in rooms)
            PaintRect(room.Bounds);

        foreach (var corridor in corridors)
            PaintRect(corridor);
    }

    void PaintRect(RectInt rect)
    {
        for (int x = rect.x; x < rect.xMax; x++)
            for (int y = rect.y; y < rect.yMax; y++)
                tilemap.SetTile(new Vector3Int(x, y, 0), ruleTile);
    }

    // ─────────────────────────────────────────
    // RoomController 동적 생성
    // ─────────────────────────────────────────
    void SpawnRoomControllers()
    {
        foreach (var room in rooms)
        {
            // 방 중심 월드 좌표 — 타일 (Center) 의 중앙을 CellToWorld로 계산
            // CellToWorld는 타일 좌하단 꼭짓점을 반환하므로 반 타일 더함
            Vector3 cellOrigin = tilemap.CellToWorld(new Vector3Int(room.Center.x, room.Center.y, 0));
            Vector3 cellEnd    = tilemap.CellToWorld(new Vector3Int(room.Center.x + 1, room.Center.y + 1, 0));
            Vector3 worldCenter = (cellOrigin + cellEnd) * 0.5f;

            // MapSystem(this)의 자식으로 생성
            GameObject roomObj = new GameObject($"Room_{room.RoomType}_{room.Center}");
            roomObj.transform.SetParent(transform);
            roomObj.transform.position = worldCenter;

            // RoomController 동적 추가
            RoomController rc = roomObj.AddComponent<RoomController>();
            room.Controller = rc;
        }
    }

    // ─────────────────────────────────────────
    // 공개 유틸
    // ─────────────────────────────────────────
    /// <summary>타일 좌표 → 월드 중심 좌표 변환 (CellToWorld 기반 — 스케일 자동 반영)</summary>
    public Vector3 TileToWorld(Vector2Int tilePos)
    {
        Vector3 origin = tilemap.CellToWorld(new Vector3Int(tilePos.x,     tilePos.y,     0));
        Vector3 end    = tilemap.CellToWorld(new Vector3Int(tilePos.x + 1, tilePos.y + 1, 0));
        return (origin + end) * 0.5f;
    }

    /// <summary>타일 좌표 두 점 사이의 월드 크기 반환 (스케일 자동 반영)</summary>
    public Vector2 TileToWorldSize(int widthTiles, int heightTiles)
    {
        Vector3 p0 = tilemap.CellToWorld(Vector3Int.zero);
        Vector3 p1 = tilemap.CellToWorld(new Vector3Int(widthTiles, heightTiles, 0));
        return new Vector2(Mathf.Abs(p1.x - p0.x), Mathf.Abs(p1.y - p0.y));
    }
}
