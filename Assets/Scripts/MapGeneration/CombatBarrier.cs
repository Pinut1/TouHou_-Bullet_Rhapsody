using UnityEngine;

/// <summary>
/// 전투 중 복도를 막는 투명 벽.
/// 스프라이트 없음 — BoxCollider2D만 켜고 끔.
///
/// [프리팹 구성]
///   CombatBarrier
///     ├─ BoxCollider2D  (둘레: 복도 너비에 맞게 조정, IsTrigger: OFF)
///     └─ CombatBarrier.cs
///
/// [배치 위치]
///   각 복도 중간 지점에 배치.
///   방 입구(문)보다 안쪽(복도 내부)에 두면 플레이어가 걸릴 일 없음.
///
/// [씬/프리팹 연결]
///   RoomInitializer 또는 TilemapPainter가 Instantiate 후
///   RoomController.AddBarrier()로 등록.
/// </summary>
public class CombatBarrier : MonoBehaviour
{
    private Collider2D _col;

    void Awake()
    {
        _col = GetComponent<Collider2D>();
        // 초기 상태: 비활성 (문 열림)
        if (_col != null) _col.enabled = false;
    }

    /// <summary>전투 시작 — 복도 차단</summary>
    public void Close()
    {
        if (_col != null) _col.enabled = true;
    }

    /// <summary>전투 종료 — 복도 개방</summary>
    public void Open()
    {
        if (_col != null) _col.enabled = false;
    }
}
