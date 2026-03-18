using UnityEngine;

/// <summary>
/// 씬 간 유지되는 런타임 데이터 싱글턴.
/// 선택한 캐릭터, 현재 스테이지, 런 중 점수 집계를 담당한다.
///
/// 사용법:
///   - TitleScene에서 캐릭터 선택 시 GameData.Instance.selectedCharacter 설정
///   - Enemy.Die()에서 GameData.Instance.AddEnemyKill(data.scoreValue) 호출
///   - RoomController.EndBattle()에서 GameData.Instance.AddRoomClear() 호출
///   - Boss.Die()에서 GameData.Instance.AddBossDefeat() 호출
///   - 런 종료 시 GameData.Instance.CalculateFinalCoins() → PermanentData.AddCoins()
/// </summary>
public class GameData : MonoBehaviour
{
    public static GameData Instance { get; private set; }

    // ─────────────────────────────────────────────
    //  캐릭터 선택
    // ─────────────────────────────────────────────
    public enum CharacterType { Reisen, Reimu, Marisa, Sakuya, Youmu, Sanae }

    public CharacterType selectedCharacter = CharacterType.Reisen;

    // ─────────────────────────────────────────────
    //  스테이지 진행
    // ─────────────────────────────────────────────
    public int currentStage = 1;

    // ─────────────────────────────────────────────
    //  런 중 점수 집계
    // ─────────────────────────────────────────────
    public int enemiesKilled  = 0;
    public int roomsCleared   = 0;
    public int bossesDefeated = 0;
    public int totalScore     = 0;  // 적 처치 점수 누적 (EnemyData.scoreValue 기준)

    // ─────────────────────────────────────────────
    //  점수 환산 가중치 (런 종료 시 영구 재화 계산)
    // ─────────────────────────────────────────────
    [Header("점수 → 영구 재화 환산 가중치")]
    public int roomClearReward  = 3;
    public int bossClearReward  = 20;
    public int stageClearReward = 10;

    // ─────────────────────────────────────────────
    //  초기화
    // ─────────────────────────────────────────────
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // ─────────────────────────────────────────────
    //  런 시작 시 집계 초기화
    // ─────────────────────────────────────────────
    public void ResetRunData()
    {
        enemiesKilled  = 0;
        roomsCleared   = 0;
        bossesDefeated = 0;
        totalScore     = 0;
        currentStage   = 1;
    }

    // ─────────────────────────────────────────────
    //  집계 메서드
    // ─────────────────────────────────────────────

    /// <summary>
    /// 적 처치 시 호출. EnemyData.scoreValue를 인자로 넘긴다.
    /// 보스처럼 EnemyData가 없는 경우 기본값 1 사용.
    /// </summary>
    public void AddEnemyKill(int score = 1)
    {
        enemiesKilled++;
        totalScore += score;
    }

    /// <summary>방 클리어 시 RoomController에서 호출.</summary>
    public void AddRoomClear()
    {
        roomsCleared++;
    }

    /// <summary>보스 처치 시 Boss.Die()에서 호출.</summary>
    public void AddBossDefeat()
    {
        bossesDefeated++;
    }

    // ─────────────────────────────────────────────
    //  최종 영구 재화 계산
    //  런 종료(사망 or 클리어) 시 호출 후 PermanentData.AddCoins()에 넘긴다.
    // ─────────────────────────────────────────────
    public int CalculateFinalCoins()
    {
        int coins = 0;
        coins += totalScore;                          // 적 처치 점수 누적값
        coins += roomsCleared   * roomClearReward;
        coins += bossesDefeated * bossClearReward;
        coins += currentStage   * stageClearReward;

        Debug.Log($"[GameData] 런 종료 — 적점수:{totalScore} 방:{roomsCleared} 보스:{bossesDefeated} 스테이지:{currentStage} → 영구 재화 {coins}");
        return coins;
    }
}
