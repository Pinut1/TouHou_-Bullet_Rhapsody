using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// BSP(Binary Space Partitioning) 알고리즘으로 방과 복도 좌표를 생성합니다.
///
/// [수정사항]
/// 1. 방 개수 제어: SplitBSP maxDepth 방식 → while 루프로 교체
///    가장 큰 잎 노드를 targetRooms개가 될 때까지 반복 분할
///    → normalRoomCount 등 Inspector 값이 실제 방 개수를 제어함
///
/// 2. 방 겹침 방지: PlaceRoom에서 방을 노드 중앙에 고정 배치
///    랜덤 위치 배치 시 인접 노드 경계 바로 옆에 붙어 복도가 짧아지는 문제 해소
/// </summary>
public class MapGenerator : MonoBehaviour
{
    [Header("맵 전체 크기 (타일 단위)")]
    public int mapWidth  = 120;
    public int mapHeight = 90;

    [Header("방 크기 범위 (타일 단위, 벽 포함)")]
    public int roomMinWidth  = 20;
    public int roomMaxWidth  = 26;
    public int roomMinHeight = 16;
    public int roomMaxHeight = 22;

    [Header("보스방 고정 크기")]
    public int bossRoomWidth  = 32;
    public int bossRoomHeight = 26;

    [Header("복도 너비 (타일)")]
    public int corridorWidth = 3;

    [Header("방 개수 — Inspector 값이 실제 생성 수를 제어함")]
    public int normalRoomCount  = 6;
    public int shopRoomCount    = 1;
    public int gambleRoomCount  = 1;
    public int secretRoomCount  = 1;
    // Start 1 + Boss 1 자동 포함

    [Header("BSP 여백 (방-방 사이 최소 간격)")]
    public int padding = 4;

    public List<RoomNode> Rooms     { get; private set; } = new();
    public List<RectInt>  Corridors { get; private set; } = new();

    public List<RoomNode> Generate()
    {
        Rooms.Clear();
        Corridors.Clear();

        // 목표 방 개수
        int targetRooms = normalRoomCount + shopRoomCount + gambleRoomCount + secretRoomCount + 2;

        // ── 1. while 루프 기반 BSP 분할 ───────────────────────
        // 큰 잎부터 targetRooms개가 될 때까지 반복 분할
        // → Inspector 값이 실제 방 개수를 정확히 제어함
        // 가장 큰 잎이 가늘어서 못 나누면 다음으로 큰 잎을 나눈다 (예전에는 여기서 멈춰
        // 맵의 절반이 목표보다 방이 적었음). 그래도 모자라면 처음부터 다시 나눈다.
        List<BSPNode> leaves = null;
        for (int attempt = 0; attempt < 20; attempt++)
        {
            leaves = SplitLeaves(targetRooms);
            if (leaves.Count >= targetRooms) break;
        }
        if (leaves.Count < targetRooms)
            Debug.LogWarning($"[MapGenerator] 목표 {targetRooms}개 중 {leaves.Count}개만 분할 — 맵 크기 또는 방 크기 파라미터 확인");

        if (leaves.Count < 2)
        {
            Debug.LogError("[MapGenerator] 방이 2개 미만 생성되었습니다.");
            return Rooms;
        }

        // ── 2. 방 배치 (노드 중앙 고정) ───────────────────────
        foreach (var leaf in leaves)
            PlaceRoom(leaf);

        if (Rooms.Count < 2)
        {
            Debug.LogError("[MapGenerator] 방 배치 실패. 파라미터를 확인하세요.");
            return Rooms;
        }

        // ── 3. MST 복도 연결 (depth 계산) ─────────────────────
        ConnectRoomsMST();

        // ── 4. 타입 배정 + 보스방 크기 확장 ───────────────────
        AssignRoomTypes();

        // ── 5. 문 방향 설정 ───────────────────────────────────
        AssignDoorDirections();

        Debug.Log($"[MapGenerator] 생성 완료: 방 {Rooms.Count}개 (목표 {targetRooms}), 복도 {Corridors.Count}개");
        return Rooms;
    }

    List<BSPNode> SplitLeaves(int targetRooms)
    {
        var leaves = new List<BSPNode>
        {
            new BSPNode(new RectInt(0, 0, mapWidth, mapHeight))
        };

        while (leaves.Count < targetRooms)
        {
            bool split = false;
            foreach (var leaf in leaves.OrderByDescending(l => l.Rect.width * l.Rect.height).ToList())
            {
                if (!TrySplit(leaf, out var left, out var right)) continue;
                leaves.Remove(leaf);
                leaves.Add(left);
                leaves.Add(right);
                split = true;
                break;
            }
            if (!split) break;
        }
        return leaves;
    }

    // ── BSP 분할 시도 ──────────────────────────────────────────
    // 성공 시 left/right 반환 + true, 분할 불가 시 false
    bool TrySplit(BSPNode node, out BSPNode left, out BSPNode right)
    {
        left = right = null;

        bool canSplitH = node.Rect.height >= (roomMinHeight + padding) * 2;
        bool canSplitV = node.Rect.width  >= (roomMinWidth  + padding) * 2;

        if (!canSplitH && !canSplitV) return false;

        bool splitHorizontal;
        if      (!canSplitH) splitHorizontal = false;
        else if (!canSplitV) splitHorizontal = true;
        else                 splitHorizontal = Random.value > 0.5f;

        if (splitHorizontal)
        {
            int min = node.Rect.y    + roomMinHeight + padding;
            int max = node.Rect.yMax - roomMinHeight - padding;
            if (min >= max) return false;

            int splitY = Random.Range(min, max + 1);
            left  = new BSPNode(new RectInt(node.Rect.x, node.Rect.y, node.Rect.width, splitY - node.Rect.y));
            right = new BSPNode(new RectInt(node.Rect.x, splitY,      node.Rect.width, node.Rect.yMax - splitY));
        }
        else
        {
            int min = node.Rect.x    + roomMinWidth + padding;
            int max = node.Rect.xMax - roomMinWidth - padding;
            if (min >= max) return false;

            int splitX = Random.Range(min, max + 1);
            left  = new BSPNode(new RectInt(node.Rect.x, node.Rect.y, splitX - node.Rect.x,    node.Rect.height));
            right = new BSPNode(new RectInt(splitX,       node.Rect.y, node.Rect.xMax - splitX, node.Rect.height));
        }

        return true;
    }

    // ── 방 배치 ────────────────────────────────────────────────
    // 노드 중앙에 방을 고정 배치 — 랜덤 위치 배치 시 인접 방과 거리가
    // 너무 가까워져서 복도가 짧아지고 방끼리 겹치는 문제를 해소함
    void PlaceRoom(BSPNode leaf)
    {
        int w = Random.Range(roomMinWidth,  Mathf.Min(roomMaxWidth,  leaf.Rect.width  - padding) + 1);
        int h = Random.Range(roomMinHeight, Mathf.Min(roomMaxHeight, leaf.Rect.height - padding) + 1);

        if (w < roomMinWidth || h < roomMinHeight) return;

        // 노드 중앙 고정 배치
        int x = leaf.Rect.x + (leaf.Rect.width  - w) / 2;
        int y = leaf.Rect.y + (leaf.Rect.height - h) / 2;

        Rooms.Add(new RoomNode(new RectInt(x, y, w, h)));
    }

    // ── 방 타입 배정 + 보스방 크기 확장 ───────────────────────
    void AssignRoomTypes()
    {
        // 시작방: depth 가장 얕은 방
        var startRoom = Rooms.OrderBy(r => r.depth).First();
        startRoom.RoomType = RoomType.Start;

        // 보스방: 시작방에서 복도를 가장 많이 거쳐야 닿는 방 (depth가 가장 큰 방)
        // 직선거리로 고르면 화면에서는 멀어도 복도 몇 개 만에 닿는 맵이 나온다. 깊이가 같으면 더 먼 방
        var bossRoom = Rooms
            .Where(r => r.RoomType == RoomType.Normal)
            .OrderByDescending(r => r.depth)
            .ThenByDescending(r => Vector2Int.Distance(r.Center, startRoom.Center))
            .First();
        bossRoom.RoomType = RoomType.Boss;

        // 보스방 Bounds 고정 크기로 확장 (Center 기준 대칭)
        // PaintAll()이 Generate() 이후에 실행되므로 여기서 바꾸면 페인팅에 반영됨
        bossRoom.Bounds = new RectInt(
            bossRoom.Center.x - bossRoomWidth  / 2,
            bossRoom.Center.y - bossRoomHeight / 2,
            bossRoomWidth,
            bossRoomHeight
        );

        // 나머지 방 섞어서 특수 타입 배정
        var remaining = Rooms.Where(r => r.RoomType == RoomType.Normal).ToList();
        Shuffle(remaining);

        int idx = 0;
        for (int i = 0; i < shopRoomCount   && idx < remaining.Count; i++, idx++) remaining[idx].RoomType = RoomType.Shop;
        for (int i = 0; i < gambleRoomCount  && idx < remaining.Count; i++, idx++) remaining[idx].RoomType = RoomType.Gamble;
        for (int i = 0; i < secretRoomCount  && idx < remaining.Count; i++, idx++) remaining[idx].RoomType = RoomType.Secret;
        // 나머지는 Normal 유지
    }

    // ── MST 복도 연결 ──────────────────────────────────────────
    void ConnectRoomsMST()
    {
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
            bestB.depth = bestA.depth + 1;
            outTree.Remove(bestB);
        }
    }

    void ConnectTwoRooms(RoomNode a, RoomNode b)
    {
        Vector2Int ca = a.Center;
        Vector2Int cb = b.Center;
        int half = corridorWidth / 2;

        int hx1 = Mathf.Min(ca.x, cb.x) - half;
        int hx2 = Mathf.Max(ca.x, cb.x) + half;
        Corridors.Add(new RectInt(hx1, ca.y - half, hx2 - hx1 + 1, corridorWidth));

        int vy1 = Mathf.Min(ca.y, cb.y) - half;
        int vy2 = Mathf.Max(ca.y, cb.y) + half;
        Corridors.Add(new RectInt(cb.x - half, vy1, corridorWidth, vy2 - vy1 + 1));
    }

    // ── 문 방향 설정 ───────────────────────────────────────────
    void AssignDoorDirections()
    {
        foreach (var room in Rooms)
        foreach (var neighbor in room.Neighbors)
        {
            Vector2Int diff = neighbor.Center - room.Center;
            if (Mathf.Abs(diff.x) >= Mathf.Abs(diff.y))
                room.OpenDoors.Add(diff.x > 0 ? Direction.East : Direction.West);
            else
                room.OpenDoors.Add(diff.y > 0 ? Direction.North : Direction.South);
        }
    }

    // ── BSP 내부 클래스 ────────────────────────────────────────
    class BSPNode
    {
        public RectInt  Rect;
        public BSPNode  Left, Right;
        public BSPNode(RectInt rect) => Rect = rect;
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