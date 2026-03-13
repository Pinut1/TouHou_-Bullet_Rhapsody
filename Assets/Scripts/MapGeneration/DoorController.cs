using UnityEngine;

/// <summary>
/// 문 하나의 동작을 담당합니다.
/// - TilemapPainter가 런타임에 Instantiate하여 RoomController에 등록합니다.
/// - 열림/닫힘 스프라이트 전환 + Collider 활성화/비활성화
///
/// DoorPrefab 구성:
///   SpriteRenderer  ← openSprite / closedSprite 연결
///   Collider2D      ← 닫혔을 때 이동 차단
///   DoorController  ← 이 스크립트
/// </summary>
public class DoorController : MonoBehaviour
{
    [Header("스프라이트")]
    public Sprite openSprite;    // 열린 문 스프라이트
    public Sprite closedSprite;  // 닫힌 문 스프라이트

    [Header("방향 (MapGenerator가 설정)")]
    public Direction direction;

    // ── 컴포넌트 참조 ──────────────────────────────────
    SpriteRenderer _sr;
    Collider2D     _col;

    void Awake()
    {
        _sr  = GetComponent<SpriteRenderer>();
        _col = GetComponent<Collider2D>();
    }

    void Start()
    {
        // 초기 상태: 열림
        Open();
    }

    // ── 공개 API ───────────────────────────────────────
    /// <summary>문을 엽니다 — 스프라이트 전환, Collider 비활성화</summary>
    public void Open()
    {
        if (_sr != null && openSprite != null)
            _sr.sprite = openSprite;

        if (_col != null)
            _col.enabled = false;
    }

    /// <summary>문을 닫습니다 — 스프라이트 전환, Collider 활성화</summary>
    public void Close()
    {
        if (_sr != null && closedSprite != null)
            _sr.sprite = closedSprite;

        if (_col != null)
            _col.enabled = true;
    }
}
