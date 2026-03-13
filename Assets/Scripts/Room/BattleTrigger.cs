using UnityEngine;

/// <summary>
/// 플레이어가 방에 진입하면 전투를 시작시키는 트리거.
/// RoomController와 같은 GameObject에 붙어 있어야 합니다.
/// BoxCollider2D 크기는 TilemapPainter가 방 생성 시 자동 설정합니다.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class BattleTrigger : MonoBehaviour
{
    RoomController _room;

    void Start()
    {
        // GetComponentInParent: 같은 오브젝트 + 부모 오브젝트 모두 탐색
        // → 씬 배치 방식(자식 오브젝트)과 절차적 생성 방식(같은 오브젝트) 모두 호환
        _room = GetComponentInParent<RoomController>();

        if (_room == null)
            Debug.LogWarning($"[BattleTrigger] RoomController를 찾을 수 없습니다: {gameObject.name}");

        // isTrigger 보장
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            _room?.StartBattle();
    }
}
