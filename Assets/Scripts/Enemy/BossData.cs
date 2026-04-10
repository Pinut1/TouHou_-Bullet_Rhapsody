using UnityEngine;

/// <summary>
/// 보스 1마리의 연출/데이터를 담는 ScriptableObject.
/// 패턴 로직은 Boss_XXX.cs에, 데이터는 여기에 분리.
///
/// [변경사항]
/// - spellCardIllustration / spellCardName / spellCardDisplayTime 제거
///   → 스펠카드별 데이터는 Boss.SpellCardEntry[]에서 관리
///
/// 사용법:
///   - BossRegistry에 보스 프리팹과 함께 등록
///   - 보스 스폰 시 RoomController가 boss.bossData에 주입
///   - Boss_XXX.cs는 bossData에서 BGM/스프라이트/점수를 읽어옴
///   - 스펠카드 이름/일러스트/시간은 Inspector의 spellCards 배열에서 설정
/// </summary>
[CreateAssetMenu(fileName = "BossData_New", menuName = "Game/Boss Data")]
public class BossData : ScriptableObject
{
    [Header("기본 정보")]
    public string bossName  = "Unknown Boss";
    public Sprite bossSprite; // 보스 스프라이트 (SpriteRenderer에 적용)

    [Header("점수")]
    [Tooltip("처치 시 GameData에 누적되는 점수")]
    public int scoreValue = 50;

    [Header("BGM")]
    public AudioClip bossBGM;
}