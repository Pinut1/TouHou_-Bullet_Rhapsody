using UnityEngine;

/// <summary>
/// 보스 1마리의 연출 관련 데이터를 담는 ScriptableObject.
/// RoomController가 보스 스폰 직후 이 데이터를 참조해 BGM / 스펠카드 컷씬을 처리한다.
/// </summary>
[CreateAssetMenu(fileName = "BossData_New", menuName = "Game/Boss Data")]
public class BossData : ScriptableObject
{
    [Header("기본 정보")]
    public string bossName = "Unknown Boss";

    [Header("BGM")]
    public AudioClip bossBGM;

    [Header("스펠카드 컷씬 (2페이즈 진입 시)")]
    public Sprite    spellCardIllustration;
    public string    spellCardName;
    public float     spellCardDisplayTime = 3f;
}
