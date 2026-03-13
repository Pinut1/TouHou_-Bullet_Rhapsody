using UnityEngine;

/// <summary>
/// 방 하나의 설정 데이터를 담는 ScriptableObject.
/// RoomController에 연결하여 방 타입에 따른 보상/전투 분기 처리에 활용한다.
/// </summary>
[CreateAssetMenu(fileName = "RoomData_New", menuName = "Game/Room Data")]
public class RoomData : ScriptableObject
{
    [Header("방 타입")]
    public RoomType roomType = RoomType.Normal;

    [Header("보상")]
    public LootTableData lootTable;
    public int rewardCount = 1;

    // 추후 웨이브 설정, BGM, 전용 이벤트 등 확장 가능
}
