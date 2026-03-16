using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// BSP(Binary Space Partitioning) 알고리즘으로 방과 복도 좌표를 생성합니다.
/// 실제 Tilemap 페인팅은 TilemapPainter가 담당합니다.
///
/// 사용법:
///   var gen = GetComponent&lt;MapGenerator&gt;();
///   List&lt;RoomNode&gt; rooms = gen.Generate();
/// </summary>
public class MapGenerator : MonoBehaviour
{
    // ── 인스펙터 설정 ──────────────────────────────────────
    [Header("맵 전체 크기 (타일 단위)")]
    public int mapWidth  = 120;
    public int mapHeight = 90;

    [Header("방 크기 범위 (타일 단위, 벽 포함)")]
    public int roomMinWidth  = 16;
    public int roomMaxWidth  = 22;
    public int roomMinHeight = 12;
    public int roomMaxHeight = 18;

    [Header("복도 너비 (타일)")]
    public int corridorWidth = 3;

    [Header("방 개수")]
    public int normalRoomCount  = 6;
    public int shopRoomCount    = 1;
    public int gambleRoomCount  = 1;
    public int secretRoomCount  = 1;
    // Start방 1개, Boss방 1개는 자동 배치

    [Header("BSP 여백 (방-방 사이 최소 간격)")]
    public int padding = 2;

    // ── 내부 결과 ──────────────────────────────────────────
    /// <summary>생성된 모든 방 목록 (생성 후 읽기 전용)</summary>
    public List<RoomNode> Rooms  { get; private set; } = new();

    /// <summary>복도 영역 목록 (Floor로 칠할 RectInt)</summary>
    public List<RectInt>  Corridors { get; private set; } = new();

    // ─────────────────────────────────────────────────────
    /// <summary>맵을 새로 생성합니다. 기존 데이터는 초기화됩니다.</summary>
    public List<RoomNode> Generate()
    {
        Rooms.Clear();
        Corridors.Clear();

        // 1. BSP 분할
        BSPNode root  = new BSPNode(new RectInt(0, 0, mapWidth, mapHeight));
        SplitBSP(root, 0);

        // 2. 각 잎(leaf) 노드에 방 배치
        List<BSPNode> leaves = new();
        GetLeaves(root, leaves);

        foreach (var leaf in leaves)
            PlaceRoom(leaf);

        if (Rooms.Count < 2)
        {
            Debug.LogError("[MapGenerator] 방이 2개 미만 생성되었습니다. 파라미터를 확인하세요.");
            return Rooms;
        }

        // 3. 방 타입 배정 (시작방, 보스방, 특수방, 일반방)
        //AssignRoomTypes();

        // 4. 최소 신장 트리(MST)로 복도 연결
        ConnectRoomsMST();
        

        // 3. 방 타입 배정 (시작방, 보스방, 특수방, 일반방)
        AssignRoomTypes();

        // 5. 방 간 문 방향 설정
        AssignDoorDirections();

        Debug.Log($"[MapGenerator] 생성 완료: 방 {Rooms.Count}개, 복도 {Corridors.Count}개");
        return Rooms;
    }

    // ── BSP 분할 ───────────────────────────────────────────
    void SplitBSP(BSPNode node, int depth)
    {
        int totalRooms = normalRoomCount + shopRoomCount + gambleRoomCount + secretRoomCount + 2;
        int maxDepth   = Mathf.CeilToInt(Mathf.Log(totalRooms, 2)) + 1;

        if (depth >= maxDepth) return;

        bool canSplitH = node.Rect.height >= (roomMinHeight + padding) * 2;
        bool canSplitV = node.Rect.width  >= (roomMinWidth  + padding) * 2;

        if (!canSplitH && !canSplitV) return;

        bool splitHorizontal;
        if      (!canSplitH) splitHorizontal = false;
        else if (!canSplitV) splitHorizontal = true;
        else                 splitHorizontal = Random.value > 0.5f;

        if (splitHorizontal)
        {
            int splitY = Random.Range(
                node.Rect.y + roomMinHeight + padding,
                node.Rect.yMax - roomMinHeight - padding
            );
            node.Left  = new BSPNode(new RectInt(node.Rect.x, node.Rect.y,      node.Rect.width, splitY - node.Rect.y));
            node.Right = new BSPNode(new RectInt(node.Rect.x, splitY,            node.Rect.width, node.Rect.yMax - splitY));
        }
        else
        {
            int splitX = Random.Range(
                node.Rect.x + roomMinWidth + padding,
                node.Rect.xMax - roomMinWidth - padding
            );
            node.Left  = new BSPNode(new RectInt(node.Rect.x,  node.Rect.y, splitX - node.Rect.x,     node.Rect.height));
            node.Right = new BSPNode(new RectInt(splitX,        node.Rect.y, node.Rect.xMax - splitX,  node.Rect.height));
        }

        SplitBSP(node.Left,  depth + 1);
        SplitBSP(node.Right, depth + 1);
    }

    // ── 방 배치 ────────────────────────────────────────────
    void PlaceRoom(BSPNode leaf)
    {
        int w = Random.Range(roomMinWidth,  Mathf.Min(roomMaxWidth,  leaf.Rect.width  - padding));
        int h = Random.Range(roomMinHeight, Mathf.Min(roomMaxHeight, leaf.Rect.height - padding));

        if (w < roomMinWidth || h < roomMinHeight) return;

        int x = Random.Range(leaf.Rect.x, leaf.Rect.xMax - w);
        int y = Random.Range(leaf.Rect.y, leaf.Rect.yMax - h);

        Rooms.Add(new RoomNode(new RectInt(x, y, w, h)));
    }

    // ── 방 타입 배정 ───────────────────────────────────────
    void AssignRoomTypes()
    {
        // 시작방: 가장 왼쪽 아래
        //var startRoom = Rooms.OrderBy(r => r.Center.x + r.Center.y).First();
        //startRoom.RoomType = RoomType.Start;
        //var startRoom = Rooms[0];
        var startRoom = Rooms.OrderBy(r => r.depth).First();
        startRoom.RoomType = RoomType.Start;
        // 보스방: 가장 오른쪽 위
        //var bossRoom = Rooms.OrderByDescending(r => r.Center.x + r.Center.y).First();
        var bossRoom = Rooms.OrderBy(r => r.depth).Last();
        bossRoom.RoomType = RoomType.Boss;

        // 나머지 방에 특수 타입 배정
        var remaining = Rooms.Where(r => r.RoomType == RoomType.Normal).ToList();
        Shuffle(remaining);

        int idx = 0;
        for (int i = 0; i < shopRoomCount   && idx < remaining.Count; i++, idx++) remaining[idx].RoomType = RoomType.Shop;
        for (int i = 0; i < gambleRoomCount  && idx < remaining.Count; i++, idx++) remaining[idx].RoomType = RoomType.Gamble;
        for (int i = 0; i < secretRoomCount  && idx < remaining.Count; i++, idx++) remaining[idx].RoomType = RoomType.Secret;
        // 나머지는 모두 Normal 유지
    }

    RoomNode GetBossRoom()
    {
        return null;
    }

    // ── MST 복도 연결 ──────────────────────────────────────
    void ConnectRoomsMST()
    {
        // Prim's algorithm으로 최소 신장 트리 구성
        List<RoomNode> inTree  = new() { Rooms[0] };
        List<RoomNode> outTree = new(Rooms.Skip(1));

        while (outTree.Count > 0)
        {
            RoomNode bestA = null, bestB = null;
            float bestDist = float.MaxValue;

            foreach (var a in inTree)
            foreach (var b in outTree)
            {
                float d = Vector2Int.Distance(a.Center, b.Center);
                if (d < bestDist) { bestDist = d; bestA = a; bestB = b; }
            }

            ConnectTwoRooms(bestA, bestB);
            bestA.Neighbors.Add(bestB);
            bestB.Neighbors.Add(bestA);
            inTree.Add(bestB);
            bestB.depth = bestA.depth+1;
            outTree.Remove(bestB);
        }
    }

    void ConnectTwoRooms(RoomNode a, RoomNode b)
    {
        Vector2Int ca = a.Center;
        Vector2Int cb = b.Center;

        // L자 복도: 수평 → 수직
        int half = corridorWidth / 2;

        // 수평 구간
        int hx1 = Mathf.Min(ca.x, cb.x) - half;
        int hx2 = Mathf.Max(ca.x, cb.x) + half;
        Corridors.Add(new RectInt(hx1, ca.y - half, hx2 - hx1 + 1, corridorWidth));

        // 수직 구간
        int vy1 = Mathf.Min(ca.y, cb.y) - half;
        int vy2 = Mathf.Max(ca.y, cb.y) + half;
        Corridors.Add(new RectInt(cb.x - half, vy1, corridorWidth, vy2 - vy1 + 1));
    }

    // ── 문 방향 설정 ───────────────────────────────────────
    void AssignDoorDirections()
    {
        foreach (var room in Rooms)
        {
            foreach (var neighbor in room.Neighbors)
            {
                Vector2Int diff = neighbor.Center - room.Center;

                if (Mathf.Abs(diff.x) >= Mathf.Abs(diff.y))
                    room.OpenDoors.Add(diff.x > 0 ? Direction.East : Direction.West);
                else
                    room.OpenDoors.Add(diff.y > 0 ? Direction.North : Direction.South);
            }
        }
    }

    // ── BSP 내부 클래스 ────────────────────────────────────
    class BSPNode
    {
        public RectInt  Rect;
        public BSPNode  Left, Right;
        public BSPNode(RectInt rect) => Rect = rect;
        public bool IsLeaf => Left == null && Right == null;
    }

    static void GetLeaves(BSPNode node, List<BSPNode> result)
    {
        if (node == null) return;
        if (node.IsLeaf) { result.Add(node); return; }
        GetLeaves(node.Left,  result);
        GetLeaves(node.Right, result);
    }

    static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
