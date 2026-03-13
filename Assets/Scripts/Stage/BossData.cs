using UnityEngine;

[CreateAssetMenu(fileName = "New Boss Data", menuName = "Stage Data/Boss Data")]
public class BossData : ScriptableObject
{
    [Header("보스 기본 정보")]
    public string bossName;
    
    [Tooltip("에디터에서 연결할 보스 프리팹 (예: 루미아, 치르노 등)")]
    public GameObject bossPrefab;

    [Header("보스 연출 (BGM)")]
    [Tooltip("보스전 진입 시 재생할 전용 BGM")]
    public AudioClip bossBGM;
    
    [Header("보스 연출 (스펠카드 컷씬)")]
    [Tooltip("2페이즈 진입 시 띄울 일러스트")]
    public Sprite spellCardIllustration;
    [Tooltip("2페이즈 스펠카드 이름")]
    public string spellCardName = "스펠카드 이름";
    [Tooltip("컷씬 표시 시간 (초)")]
    public float spellCardDisplayTime = 2.5f;
    
    [Header("보스 보상 (확장용)")]
    [Tooltip("전용 보스 보상 테이블을 지정할 때 사용")]
    public LootTableData bossClearReward;
}
