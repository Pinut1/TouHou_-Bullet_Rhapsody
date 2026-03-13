using UnityEngine;
using System.Collections.Generic;

public enum RoomType
{
    Start,
    Normal,
    Boss,
    Shop,
    Gamble,
    Secret
}

public enum Direction
{
    North,
    South,
    East,
    West
}

/// <summary>
/// 방 1개의 데이터를 담는 순수 데이터 클래스 (MonoBehaviour 아님).
/// MapGenerator가 생성하고 TilemapPainter/RoomInitializer가 읽어간다.
/// </summary>
public class RoomNode
{
    // 방 전체 영역 (벽 포함), 타일 좌표 기준
    public RectInt Bounds { get; set; }

    // 순수 바닥 영역 (Bounds에서 1칸씩 안쪽)
    public RectInt InnerBounds => new RectInt(
        Bounds.x + 1, Bounds.y + 1,
        Bounds.width - 2, Bounds.height - 2
    );

    // 방 중심 타일 좌표
    public Vector2Int Center => new Vector2Int(
        Bounds.x + Bounds.width / 2,
        Bounds.y + Bounds.height / 2
    );

    // 방 타입
    public RoomType RoomType { get; set; } = RoomType.Normal;

    // MST로 연결된 이웃 방들
    public List<RoomNode> Neighbors { get; private set; } = new List<RoomNode>();

    // 열려있는 문 방향들 (AssignDoorDirections에서 세팅)
    public HashSet<Direction> OpenDoors { get; private set; } = new HashSet<Direction>();

    // 씬에 배치된 RoomController 참조 (RoomInitializer가 연결)
    public RoomController Controller { get; set; }

    public void AddNeighbor(RoomNode other)
    {
        if (!Neighbors.Contains(other))
            Neighbors.Add(other);
        if (!other.Neighbors.Contains(this))
            other.Neighbors.Add(this);
    }

    public void AddOpenDoor(Direction dir)
    {
        OpenDoors.Add(dir);
    }
}
