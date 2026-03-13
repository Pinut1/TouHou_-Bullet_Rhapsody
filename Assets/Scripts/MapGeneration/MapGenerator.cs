using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// BSP 알고리즘으로 방 좌표와 복도를 계산하는 순수 데이터 생성기.
/// 실제 타일을 그리거나 GameObject를 만들지 않음 — 데이터만 반환.
/// </summary>
public class MapGenerator : MonoBehaviour
{
    [Header("맵 전체 크기 (타일 단위)")]
    public int mapWidth  = 120;
    public int mapHeight = 90;

    [Header("방 크기 범위")]
    public int roomMinWidth  = 16;
    public int roomMaxWidth  = 22;
    public int roomMinHeight = 12;
    public int roomMaxHeight = 18;

    [Header("복도 너비")]
    public int corridorWidth = 3;

    [Header("방 개수")]
    public int normalRoomCount = 6;
    public int shopRoomCount   = 1;
    public int gambleRoomCount = 1;
    public int secretRoomCount = 1;

    [Header("BSP 여백 (방과 노드 가장자리 사이)")]
    public int padding = 2;

    // ─────────────────────────────────────────
    // 내부 BSP 노드
    // ─────────────────────────────────────────
    private class BSPNode
    {
        public RectInt Area;
        public BSPNode Left, Right;
        public RoomNode Room; // Leaf 노드만 보유

        public BSPNode(RectInt area) { Area = area; }
        public bool IsLeaf => Left == null && Right == null;
    }

    private List<RoomNode> rooms = new List<RoomNode>();
    private List<RectInt> corridors = new List<RectInt>();

    // ─────────────────────────────────────────
    // 공개 API
    // ─────────────────────────────────────────
    public (List<RoomNode> rooms, List<RectInt> corridors) Generate()
    {
        rooms.Clear();
        corridors.Clear();

        BSPNode root = new BSPNode(new RectInt(0, 0, mapWidth, mapHeight));
        SplitBSP(root, 0);
        PlaceRooms(root);

        if (rooms.Count < 2)
        {
            Debug.LogError("[MapGenerator] 방이 너무 적게 생성됨. 파라미터를 확인하세요.");
            return (rooms, corridors);
        }

        AssignRoomTypes();
        ConnectRoomsMST();
        AssignDoorDirections();

        return (rooms, corridors);
    }

    public List<RoomNode> GetRooms() => rooms;
    public List<RectInt> GetCorridors() => corridors;

    // ─────────────────────────────────────────
    // 1. BSP 분할
    // ─────────────────────────────────────────
    int TotalRooms => 1 + normalRoomCount + shopRoomCount + gambleRoomCount + secretRoomCount;

    void SplitBSP(BSPNode node, int depth)
    {
        int targetLeaves = TotalRooms;
        if (depth >= Mathf.CeilToInt(Mathf.Log(targetLeaves, 2)) + 1) return;

        bool canSplitH = node.Area.height >= (roomMinHeight + padding) * 2;
        bool canSplitV = node.Area.width  >= (roomMinWidth  + padding) * 2;

        if (!canSplitH && !canSplitV) return;

        bool splitHorizontal;
        if (canSplitH && canSplitV) splitHorizontal = Random.value > 0.5f;
        else splitHorizontal = canSplitH;

        if (splitHorizontal)
        {
            int splitY = Random.Range(
                node.Area.y + roomMinHeight + padding,
                node.Area.yMax - roomMinHeight - padding);
            node.Left  = new BSPNode(new RectInt(node.Area.x, node.Area.y, node.Area.width, splitY - node.Area.y));
            node.Right = new BSPNode(new RectInt(node.Area.x, splitY, node.Area.width, node.Area.yMax - splitY));
        }
        else
        {
            int splitX = Random.Range(
                node.Area.x + roomMinWidth + padding,
                node.Area.xMax - roomMinWidth - padding);
            node.Left  = new BSPNode(new RectInt(node.Area.x, node.Area.y, splitX - node.Area.x, node.Area.height));
            node.Right = new BSPNode(new RectInt(splitX, node.Area.y, node.Area.xMax - splitX, node.Area.height));
        }

        SplitBSP(node.Left,  depth + 1);
        SplitBSP(node.Right, depth + 1);
    }

    // ─────────────────────────────────────────
    // 2. 방 배치
    // ─────────────────────────────────────────
    void PlaceRooms(BSPNode node)
    {
        if (node == null) return;
        if (node.IsLeaf)
        {
            int w = Random.Range(roomMinWidth,  Mathf.Min(roomMaxWidth,  node.Area.width  - padding * 2));
            int h = Random.Range(roomMinHeight, Mathf.Min(roomMaxHeight, node.Area.height - padding * 2));
            int x = Random.Range(node.Area.x + padding, node.Area.xMax - w - padding);
            int y = Random.Range(node.Area.y + padding, node.Area.yMax - h - padding);

            RoomNode room = new RoomNode { Bounds = new RectInt(x, y, w, h) };
            node.Room = room;
            rooms.Add(room);
            return;
        }
        PlaceRooms(node.Left);
        PlaceRooms(node.Right);
    }

    // ─────────────────────────────────────────
    // 3. 방 타입 배정
    // ─────────────────────────────────────────
    void AssignRoomTypes()
    {
        // 시작방: 좌하단 (x+y 최소)
        RoomNode startRoom = rooms[0];
        foreach (var r in rooms)
            if (r.Center.x + r.Center.y < startRoom.Center.x + startRoom.Center.y)
                startRoom = r;
        startRoom.RoomType = RoomType.Start;

        // 보스방: 우상단 (x+y 최대)
        RoomNode bossRoom = rooms[0];
        foreach (var r in rooms)
            if (r != startRoom && r.Center.x + r.Center.y > bossRoom.Center.x + bossRoom.Center.y)
                bossRoom = r;
        bossRoom.RoomType = RoomType.Boss;

        // 나머지 방 셔플 후 특수방 배정
        List<RoomNode> rest = new List<RoomNode>();
        foreach (var r in rooms)
            if (r != startRoom && r != bossRoom) rest.Add(r);

        Shuffle(rest);
        int idx = 0;
        for (int i = 0; i < shopRoomCount   && idx < rest.Count; i++, idx++) rest[idx].RoomType = RoomType.Shop;
        for (int i = 0; i < gambleRoomCount && idx < rest.Count; i++, idx++) rest[idx].RoomType = RoomType.Gamble;
        for (int i = 0; i < secretRoomCount && idx < rest.Count; i++, idx++) rest[idx].RoomType = RoomType.Secret;
        // 나머지는 이미 Normal (기본값)
    }

    // ─────────────────────────────────────────
    // 4. MST 복도 연결 (Prim's Algorithm)
    // ─────────────────────────────────────────
    void ConnectRoomsMST()
    {
        List<RoomNode> connected    = new List<RoomNode> { rooms[0] };
        List<RoomNode> unconnected  = new List<RoomNode>(rooms);
        unconnected.Remove(rooms[0]);

        while (unconnected.Count > 0)
        {
            RoomNode bestA = null, bestB = null;
            float bestDist = float.MaxValue;

            foreach (var a in connected)
            {
                foreach (var b in unconnected)
                {
                    // Secret 방은 MST 연결 제외
                    if (b.RoomType == RoomType.Secret) continue;

                    float d = Vector2Int.Distance(a.Center, b.Center);
                    if (d < bestDist) { bestDist = d; bestA = a; bestB = b; }
                }
            }

            if (bestB == null)
            {
                // Secret 방만 남은 경우 — 건너뜀
                unconnected.RemoveAll(r => r.RoomType == RoomType.Secret);
                break;
            }

            bestA.AddNeighbor(bestB);
            CreateCorridor(bestA, bestB);
            connected.Add(bestB);
            unconnected.Remove(bestB);
        }
    }

    void CreateCorridor(RoomNode a, RoomNode b)
    {
        Vector2Int start = a.Center;
        Vector2Int end   = b.Center;
        int half = corridorWidth / 2;

        // L자 복도 (수평 -> 수직)
        RectInt horizontal = new RectInt(
            Mathf.Min(start.x, end.x),
            start.y - half,
            Mathf.Abs(end.x - start.x) + 1,
            corridorWidth
        );
        RectInt vertical = new RectInt(
            end.x - half,
            Mathf.Min(start.y, end.y),
            corridorWidth,
            Mathf.Abs(end.y - start.y) + 1
        );
        corridors.Add(horizontal);
        corridors.Add(vertical);
    }

    // ─────────────────────────────────────────
    // 5. 문 방향 설정
    // ─────────────────────────────────────────
    void AssignDoorDirections()
    {
        foreach (var room in rooms)
        {
            foreach (var neighbor in room.Neighbors)
            {
                Vector2Int diff = neighbor.Center - room.Center;
                if (Mathf.Abs(diff.x) >= Mathf.Abs(diff.y))
                    room.AddOpenDoor(diff.x > 0 ? Direction.East : Direction.West);
                else
                    room.AddOpenDoor(diff.y > 0 ? Direction.North : Direction.South);
            }
        }
    }

    // ─────────────────────────────────────────
    // 유틸
    // ─────────────────────────────────────────
    void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
