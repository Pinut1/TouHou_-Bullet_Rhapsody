using UnityEngine;

/// <summary>
/// 방 하나의 데이터 정의 — ScriptableObject.
/// 각 방 프리팹의 RoomController에 드래그 연결합니다.
/// 
/// 생성 방법: Project 창 우클릭 → Create → Room → RoomData
/// </summary>
[CreateAssetMenu(fileName = "New RoomData", menuName = "Room/RoomData")]
public class RoomData : ScriptableObject
{
    [Header("방 기본 설정")]
    public RoomType roomType = RoomType.Normal;

    [Header("보상 설정 (전투방 전용)")]
    public LootTableData lootTable;
    public int rewardCount = 1;

    // 추후 확장 예정:
    // public AudioClip bgm;
    // public WaveData[] waves;  // 잡몹 웨이브 데이터
}
