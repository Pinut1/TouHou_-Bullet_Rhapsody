using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 방 1개의 데이터를 담는 클래스.
/// MapGenerator가 생성하고 TilemapPainter / RoomController가 읽습니다.
/// </summary>
public class RoomNode
{
    public RectInt Bounds { get; set; }

    public RectInt InnerBounds => new RectInt(
        Bounds.x + 1,
        Bounds.y + 1,
        Bounds.width  - 2,
        Bounds.height - 2
    );

    public Vector2Int Center => new Vector2Int(
        Bounds.x + Bounds.width  / 2,
        Bounds.y + Bounds.height / 2
    );

    public RoomType RoomType { get; set; } = RoomType.Normal;

    public List<RoomNode> Neighbors { get; } = new List<RoomNode>();
    public List<Direction> OpenDoors { get; } = new List<Direction>();

    public RoomController Controller { get; set; }

    public int depth = 0;

    public RoomNode(RectInt bounds, RoomType type = RoomType.Normal)
    {
        Bounds   = bounds;
        RoomType = type;
    }

    public override string ToString() =>
        $"[{RoomType}] ({Bounds.x},{Bounds.y}) {Bounds.width}x{Bounds.height}";
}

public enum Direction { North, South, East, West }
public enum RoomType { Normal, Start, Boss, EliteBoss, Shop, Gamble, Secret }
