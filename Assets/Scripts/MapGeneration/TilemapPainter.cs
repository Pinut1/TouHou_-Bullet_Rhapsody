using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

/// <summary>
/// MapGenerator가 생성한 방/복도 좌표를 실제 Tilemap에 페인팅합니다.
///
/// [수정사항]
/// 1. BattleTrigger — Start/Shop/Gamble/Secret 방에는 추가하지 않음
/// 2. 문 위치 — 복도가 벽에 닿는 실제 교차점 기준으로 계산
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

    [Header("상점 / 겜블방")]
    [Tooltip("상점 NPC 프리팩 (ShopRoom 컴포넌트 포함)")]
    public GameObject    shopNpcPrefab;
    [Tooltip("겜블 NPC 프리팩 (GambleRoom 컴폴넌트 포함)")]
    public GameObject    gambleNpcPrefab;
    [Tooltip("상점방 아이템 풀 ScriptableObject")]
    public LootTableData shopLootTable;
    [Tooltip("겜블방 아이템 풀 ScriptableObject")]
    public LootTableData gambleLootTable;

    MapGenerator    _gen;
    RoomInitializer _initializer;

    void Awake()
    {
        _gen         = GetComponent<MapGenerator>();
        _initializer = GetComponent<RoomInitializer>();
        _initializer.SetTilemap(tilemap);
    }

    public static event System.Action OnMapReady;

    public List<RoomNode> GenerateAndPaint()
    {
        tilemap.ClearAllTiles();
        foreach (Transform child in transform)
            Destroy(child.gameObject);

        List<RoomNode> rooms = _gen.Generate();

        PaintAll(rooms);
        SpawnRoomControllers(rooms);
        _initializer.Initialize(rooms);

        if (tilemap.TryGetComponent<CompositeCollider2D>(out var comp))
            comp.GenerateGeometry();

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

            // ── 수정 1: 전투가 있는 방에만 BattleTrigger 추가 ──
            // Start / Shop / Gamble 방은 전투 없음
            bool hasBattle = room.RoomType == RoomType.Normal   ||
                             room.RoomType == RoomType.Boss      ||
                             room.RoomType == RoomType.EliteBoss ||
                             room.RoomType == RoomType.Secret;

            if (hasBattle)
                obj.AddComponent<BattleTrigger>();

            var controller = obj.AddComponent<RoomController>();

            if (room.RoomType == RoomType.Boss && bossRegistry != null)
            {
                controller.bossRegistry = bossRegistry;
                Debug.Log($"[TilemapPainter] 보스방 RoomController에 BossRegistry 주입 완료");
            }
            // ── Shop / Gamble : NPC 프리팩 스폰 + 참조 RoomController에 주입 ──
            if (room.RoomType == RoomType.Shop && shopNpcPrefab != null)
            {
                GameObject npcObj = Instantiate(shopNpcPrefab, worldPos, Quaternion.identity, transform);
                ShopRoom shopRoom = npcObj.GetComponent<ShopRoom>();
                if (shopRoom != null)
                {
                    shopRoom.lootTable  = shopLootTable;
                    controller.shopRoom = shopRoom;
                }
            }

            if (room.RoomType == RoomType.Gamble && gambleNpcPrefab != null)
            {
                GameObject npcObj    = Instantiate(gambleNpcPrefab, worldPos, Quaternion.identity, transform);
                GambleRoom gambleRoom = npcObj.GetComponent<GambleRoom>();
                if (gambleRoom != null)
                {
                    gambleRoom.lootTable    = gambleLootTable;
                    controller.gambleRoom   = gambleRoom;
                }
            }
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