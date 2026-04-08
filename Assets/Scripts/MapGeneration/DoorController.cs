using UnityEngine;

/// <summary>
/// 문 장식 전용 컴포넌트 — 스프라이트 전환만 담당.
/// 물리 차단은 CombatBarrier가 담당하므로 Collider 없음.
///
/// DoorPrefab 구성:
///   SpriteRenderer  ← openSprite / closedSprite 연결
///   DoorController  ← 이 스크립트 (Collider2D 불필요)
/// </summary>
public class DoorController : MonoBehaviour
{
    [Header("스프라이트")]
    public Sprite openSprite;
    public Sprite closedSprite;

    [Header("방향 (MapGenerator가 설정)")]
    public Direction direction;

    SpriteRenderer _sr;

    void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        Open();
    }

    /// <summary>열린 모습으로 전환 (스프라이트만)</summary>
    public void Open()
    {
        if (_sr != null && openSprite != null)
            _sr.sprite = openSprite;
    }

    /// <summary>닫힌 모습으로 전환 (스프라이트만)</summary>
    public void Close()
    {
        if (_sr != null && closedSprite != null)
            _sr.sprite = closedSprite;
    }
}
