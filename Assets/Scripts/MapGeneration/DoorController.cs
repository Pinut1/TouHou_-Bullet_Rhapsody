using UnityEngine;

/// <summary>
/// 동적 문(Door) 오브젝트.
/// RoomInitializer가 방 Bounds 테두리에 Instantiate 하고, RoomController에 등록한다.
/// </summary>
public class DoorController : MonoBehaviour
{
    [Header("스프라이트")]
    public Sprite openSprite;
    public Sprite closedSprite;

    private SpriteRenderer sr;
    private Collider2D col;

    void Awake()
    {
        sr  = GetComponent<SpriteRenderer>();
        col = GetComponent<Collider2D>();
        Open(); // 기본값: 열림
    }

    public void Open()
    {
        if (sr  != null && openSprite   != null) sr.sprite = openSprite;
        if (col != null) col.enabled = false;
    }

    public void Close()
    {
        if (sr  != null && closedSprite != null) sr.sprite = closedSprite;
        if (col != null) col.enabled = true;
    }

    public void SetLocked(bool locked)
    {
        if (locked) Close(); else Open();
    }
}
