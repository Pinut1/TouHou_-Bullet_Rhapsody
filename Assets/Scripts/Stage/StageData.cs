using UnityEngine;

[CreateAssetMenu(fileName = "NewStage", menuName = "Stage Data")]
public class StageData : ScriptableObject
{
    public string stageName;

    [Header("적 풀")]
    public GameObject[] enemyPrefabs;  // 이 스테이지에 나올 적 프리팹들

    [Header("스폰 설정")]
    public int minEnemies = 3;         // 최소 스폰 수
    public int maxEnemies = 6;         // 최대 스폰 수

    [Header("난이도")]
    public float healthMultiplier = 1f;  // 1스테이지 = 1x, 2스테이지 = 1.5x

    [Header("보스")]
    [Tooltip("이 스테이지의 보스 데이터")]
    public BossData stageBoss;
}
