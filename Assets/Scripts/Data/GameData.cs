using UnityEngine;

/// <summary>
/// 씬 간 유지되는 런타임 데이터 싱글턴.
/// 선택한 캐릭터, 현재 스테이지, 런 중 조각(Shards) 집계를 담당한다.
///
/// [수정 사항 - 2026-03-27]
/// - totalScore -> shards (영구 재화) 로 변경
/// - shardsEarnedThisRun 추가 (결과 화면용)
/// - CalculateFinalCoins() 삭제 (런 종료 시 자동 합산 방식으로 변경)
/// - AddRoomClear, AddBossDefeat 에서 직접 조각 추가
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
    //  세이브 슬롯
    // ─────────────────────────────────────────────
    public int currentSlot = 0;

    // ─────────────────────────────────────────────
    //  스테이지 진행
    // ─────────────────────────────────────────────
    public int currentStage = 1;

    // ─────────────────────────────────────────────
    //  런 중 집계 및 재화
    // ─────────────────────────────────────────────
    public int enemiesKilled      = 0;
    public int roomsCleared       = 0;
    public int bossesDefeated     = 0;
    
    [Header("재화 (Shards)")]
    public int shards             = 0;  // 영구 재화 (이월됨)
    public int shardsEarnedThisRun = 0;  // 이번 런에서 획득한 양 (결과창용)

    // ─────────────────────────────────────────────
    //  플레이어 런 상태 (스테이지 간 이월)
    //  씬 전환 직전 StageManager.SavePlayerState()에서 저장
    //  스폰 직후 각 컴포넌트 Start()에서 복원
    // ─────────────────────────────────────────────
    [Header("플레이어 런 상태 (씬 간 이월)")]
    public bool         hasRunPlayerData  = false;
    public int          savedHP           = -1;
    public int          savedGold         = 0;
    public int          savedKeys         = 0;
    public int          savedBombs        = 0;
    public WeaponData[] savedWeaponSlots  = new WeaponData[3];
    public int[]        savedAmmoSlots    = new int[3];
    public int          savedWeaponIndex  = 0;
    public System.Collections.Generic.List<string> ownedPerkIds = new System.Collections.Generic.List<string>(); // 이번 런에서 고른 퍽 (에셋 이름)
    public int  rerollsLeft     = -1;    // 퍽 다시 뽑기 남은 횟수 (-1 = 아직 영구 강화에서 안 읽음)
    public bool startPerksGiven = false; // 영구 강화 '시작 퍽'을 이번 런에 지급했는지

    /// <summary>이번 런의 다시 뽑기 남은 횟수 (처음 읽을 때 영구 강화 레벨로 채운다)</summary>
    public int RerollsLeft
    {
        get { if (rerollsLeft < 0) rerollsLeft = PermanentData.GetRerollsPerRun(); return rerollsLeft; }
        set => rerollsLeft = value;
    }

    // ─────────────────────────────────────────────
    //  초기화
    // ─────────────────────────────────────────────
    void Awake()
    {
        Debug.Log($"GameData Awake: shards={shards}, enemiesKilled={enemiesKilled}, currentStage={currentStage}");
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadShards();
    }

    // ─────────────────────────────────────────────
    //  데이터 저장/로드 (PermanentData 활용)
    // ─────────────────────────────────────────────
    public void SaveShards()
    {
        PermanentData.SaveShards(shards);
    }

    public void LoadShards()
    {
        shards = PermanentData.LoadShards();
    }

    // ─────────────────────────────────────────────
    //  런 시작 시 집계 초기화
    // ─────────────────────────────────────────────
    public void ResetRunData()
    {
        enemiesKilled       = 0;
        roomsCleared        = 0;
        bossesDefeated      = 0;
        shardsEarnedThisRun = 0; // shards는 초기화하지 않음 (이월)
        currentStage        = 1;

        // 플레이어 런 상태 초기화
        hasRunPlayerData  = false;
        savedHP           = -1;
        savedGold         = 0;
        savedKeys         = 0;
        savedBombs        = 0;
        savedWeaponSlots  = new WeaponData[3];
        savedAmmoSlots    = new int[3];
        savedWeaponIndex  = 0;
        ownedPerkIds.Clear();
        rerollsLeft     = -1;
        startPerksGiven = false;
    }

    // ─────────────────────────────────────────────
    //  집계 메서드 (shards에 즉시 반영)
    // ─────────────────────────────────────────────

    /// <summary>적 처치 시 호출. EnemyData.scoreValue 만큼 조각 획득.</summary>
    public void AddEnemyKill(int score = 1)
    {
        enemiesKilled++;
        shards += score;
        shardsEarnedThisRun += score;
        SaveShards();
    }

    /// <summary>방 클리어 시 호출. 조각 3개 고정 획득.</summary>
    public void AddRoomClear()
    {
        roomsCleared++;
        shards += 3;
        shardsEarnedThisRun += 3;
        SaveShards();
    }

    /// <summary>보스 처치 시 호출. 조각 15개 고정 획득.</summary>
    public void AddBossDefeat()
    {
        bossesDefeated++;
        shards += 15;
        shardsEarnedThisRun += 15;
        SaveShards();
    }
}
