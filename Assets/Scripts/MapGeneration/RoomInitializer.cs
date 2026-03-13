using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// TilemapPainter가 방의 뼈대(RoomController)를 만든 직후,
/// 방 타입에 따라 적절한 컴포넌트를 동적으로 주입(Initialize)한다.
/// 
/// 파이프라인:
///   MapGenerator → TilemapPainter → RoomInitializer → StageManager.SpawnPlayer
/// </summary>
public class RoomInitializer : MonoBehaviour
{
    [Header("문 프리팹")]
    public GameObject doorPrefab;  // DoorController가 붙은 문 프리팹

    [Header("스테이지 데이터")]
    public StageData stageData;    // EnemySpawner에 넘겨줄 적/스폰 정보

    [Header("보상 테이블")]
    public LootTableData normalLootTable;
    public LootTableData bossLootTable;


    /// <summary>
    /// StageManager가 TilemapPainter.GenerateAndPaint() 직후 호출.
    /// </summary>
    public void InitializeAll(List<RoomNode> rooms, TilemapPainter painter)
    {
        // painter에서 tileSize를 읽어옴 (Grid cellSize와 자동 동기화)
        float tileSize = painter.tileSize;

        foreach (var room in rooms)
        {
            RoomController rc = room.Controller;
            if (rc == null) continue;

            AttachCollider(room, rc, painter);
            AttachBattleTrigger(room, rc, painter);

            if (room.RoomType == RoomType.Normal || room.RoomType == RoomType.Boss)
                AttachEnemySpawner(room, rc, painter);

            AttachLootTable(room, rc);
            SpawnDoors(room, rc, painter, tileSize);
        }
    }

    // ─────────────────────────────────────────
    // 콜라이더 (방 바닥 크기 기반)
    // ─────────────────────────────────────────
    void AttachCollider(RoomNode room, RoomController rc, TilemapPainter painter)
    {
        BoxCollider2D col = rc.gameObject.AddComponent<BoxCollider2D>();
        col.isTrigger = false;

        // CellToWorld로 실제 월드 크기 계산 (스케일 자동 반영)
        RectInt inner = room.InnerBounds;
        col.size = painter.TileToWorldSize(inner.width, inner.height);

        // rc 위치(Center)와 InnerBounds 중심 간의 월드 오프셋
        Vector3 rcWorld     = painter.TileToWorld(new Vector2Int(room.Center.x,          room.Center.y));
        Vector3 innerCenter = painter.TileToWorld(new Vector2Int(inner.x + inner.width/2, inner.y + inner.height/2));
        col.offset = (Vector2)(innerCenter - rcWorld);
    }

    // ─────────────────────────────────────────
    // BattleTrigger
    // ─────────────────────────────────────────
    void AttachBattleTrigger(RoomNode room, RoomController rc, TilemapPainter painter)
    {
        BattleTrigger bt      = rc.gameObject.AddComponent<BattleTrigger>();
        BoxCollider2D trigCol = rc.gameObject.AddComponent<BoxCollider2D>();
        trigCol.isTrigger = true;

        // BattleTrigger는 Bounds 전체(벽 포함)로  복도에서 진입해도 감지
        RectInt bounds = room.Bounds;
        trigCol.size = painter.TileToWorldSize(bounds.width, bounds.height);

        // rc 위치(Center)와 Bounds 중심 간의 월드 오프셋
        Vector3 rcWorld      = painter.TileToWorld(new Vector2Int(room.Center.x,            room.Center.y));
        Vector3 boundsCenter = painter.TileToWorld(new Vector2Int(bounds.x + bounds.width/2, bounds.y + bounds.height/2));
        trigCol.offset = (Vector2)(boundsCenter - rcWorld);
    }

    // ─────────────────────────────────────────
    // EnemySpawner + 스폰 포인트 자동 생성
    // ─────────────────────────────────────────
    void AttachEnemySpawner(RoomNode room, RoomController rc, TilemapPainter painter)
    {
        EnemySpawner spawner = rc.gameObject.AddComponent<EnemySpawner>();
        spawner.stageData = stageData;

        // InnerBounds 안에 격자 스폰 포인트 생성 (3x3~5x5)
        RectInt inner = room.InnerBounds;
        List<Transform> points = new List<Transform>();
        int stepX = Mathf.Max(1, inner.width  / 4);
        int stepY = Mathf.Max(1, inner.height / 4);

        for (int ix = inner.x + stepX; ix < inner.xMax - stepX; ix += stepX)
        {
            for (int iy = inner.y + stepY; iy < inner.yMax - stepY; iy += stepY)
            {
                GameObject pt = new GameObject("SpawnPoint");
                pt.transform.SetParent(rc.transform);
                pt.transform.position = painter.TileToWorld(new Vector2Int(ix, iy));
                points.Add(pt.transform);
            }
        }
        spawner.spawnPoints = points.ToArray();
        rc.enemySpawner = spawner;
    }

    // ─────────────────────────────────────────
    // 보상 테이블
    // ─────────────────────────────────────────
    void AttachLootTable(RoomNode room, RoomController rc)
    {
        rc.roomLootTable = room.RoomType == RoomType.Boss ? bossLootTable : normalLootTable;
        rc.rewardCount   = room.RoomType == RoomType.Boss ? 3 : 1;
    }

    // ─────────────────────────────────────────
    // 동적 문 생성
    // ─────────────────────────────────────────
    void SpawnDoors(RoomNode room, RoomController rc, TilemapPainter painter, float tileSize)
    {
        if (doorPrefab == null) return;

        RectInt    bounds = room.Bounds;
        Vector2Int center = room.Center;

        foreach (Direction dir in room.OpenDoors)
        {
            Vector3 doorPos;
            float   angle;

            switch (dir)
            {
                case Direction.North:
                    doorPos = painter.TileToWorld(new Vector2Int(center.x, bounds.yMax));
                    angle   = 0f;   break;
                case Direction.South:
                    doorPos = painter.TileToWorld(new Vector2Int(center.x, bounds.y - 1));
                    angle   = 0f;   break;
                case Direction.East:
                    doorPos = painter.TileToWorld(new Vector2Int(bounds.xMax, center.y));
                    angle   = 90f;  break;
                default: // West
                    doorPos = painter.TileToWorld(new Vector2Int(bounds.x - 1, center.y));
                    angle   = 90f;  break;
            }

            GameObject doorObj = Instantiate(doorPrefab, doorPos, Quaternion.Euler(0, 0, angle), rc.transform);
            DoorController dc  = doorObj.GetComponent<DoorController>();
            if (dc != null) rc.AddDoor(dc);
        }
    }
}
