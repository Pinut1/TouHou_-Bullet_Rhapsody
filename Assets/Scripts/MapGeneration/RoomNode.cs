using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 방 1개의 데이터를 담는 클래스.
/// MapGenerator가 생성하고 TilemapPainter / RoomController가 읽습니다.
/// </summary>
public class RoomNode
{
    // ── 위치·크기 (타일 단위) ──────────────────────────────
    /// <summary>타일 좌표계 기준 방의 영역 (벽 포함)</summary>
    public RectInt Bounds { get; set; }

    /// <summary>방 내부 영역 (벽 제외 Floor 영역)</summary>
    public RectInt InnerBounds => new RectInt(
        Bounds.x + 1,
        Bounds.y + 1,
        Bounds.width  - 2,
        Bounds.height - 2
    );

    /// <summary>방 중심 (타일 좌표)</summary>
    public Vector2Int Center => new Vector2Int(
        Bounds.x + Bounds.width  / 2,
        Bounds.y + Bounds.height / 2
    );

    // ── 방 종류 ────────────────────────────────────────────
    public RoomType RoomType { get; set; } = RoomType.Normal;

    // ── 연결 정보 ──────────────────────────────────────────
    /// <summary>이 방과 복도로 연결된 이웃 방들</summary>
    public List<RoomNode> Neighbors { get; } = new List<RoomNode>();

    /// <summary>열려 있어야 할 문 방향 (MapGenerator가 설정)</summary>
    public List<Direction> OpenDoors { get; } = new List<Direction>();

    // ── 런타임 참조 ────────────────────────────────────────
    /// <summary>씬에 인스턴스화된 RoomController (TilemapPainter가 설정)</summary>
    public RoomController Controller { get; set; }

    public int depth = 0;

    // ── 생성자 ─────────────────────────────────────────────
    public RoomNode(RectInt bounds, RoomType type = RoomType.Normal)
    {
        Bounds   = bounds;
        RoomType = type;
    }

    public override string ToString() =>
        $"[{RoomType}] ({Bounds.x},{Bounds.y}) {Bounds.width}x{Bounds.height}";
}

/// <summary>문 방향 열거형</summary>
public enum Direction { North, South, East, West }

/// <summary>방 종류 열거형</summary>
public enum RoomType { Normal, Start, Boss, EliteBoss, Shop, Gamble, Secret }
