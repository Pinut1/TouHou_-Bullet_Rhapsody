using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 방 전투 흐름 총괄.
/// TilemapPainter가 동적으로 생성하고, RoomInitializer가 문/스포너/보상 테이블을 주입한다. 
/// 보스방에서는 보스 이벤트(OnPhaseChanged, OnBossDeath)를 구독해 BGM/컷씬/클리어를 처리한다.
/// </summary>
public class RoomController : MonoBehaviour
{
    // ─── 외부에서 주입되는 의존성 ───────────────────────────────
    [Header("전투 세팅")]
    public EnemySpawner enemySpawner;

    [Header("보상 세팅")]
    public LootTableData roomLootTable;
    public int rewardCount = 1;

    [Header("보스 세팅 (보스방 전용)")]
    public BossData bossData;   // RoomInitializer 또는 Inspector에서 연결
    public GameObject bossPrefab;
    public Transform  bossSpawnPoint;
    // ────────────────────────────────────────────────────────────

    private List<DoorController> doors    = new List<DoorController>();
    private List<Enemy>          enemies  = new List<Enemy>();
    private Boss                 boss;

    private bool isActive  = false;
    private bool isCleared = false;

    // ─────────────────────────────────────────
    // 초기화 (RoomInitializer가 호출)
    // ─────────────────────────────────────────
    public void AddDoor(DoorController door)
    {
        if (door != null && !doors.Contains(door))
            doors.Add(door);
    }

    // ─────────────────────────────────────────
    // Update
    // ─────────────────────────────────────────
    void Update()
    {
        if (!isActive || isCleared) return;

        // 보스방 — 보스 이벤트에 맡기므로 Update 불필요
        if (boss != null) return;

        // 일반방 — 적 전멸 체크
        bool allDead = true;
        foreach (Enemy e in enemies)
            if (e != null) { allDead = false; break; }

        if (allDead) EndBattle();
    }

    // ─────────────────────────────────────────
    // 전투 시작 (BattleTrigger가 호출)
    // ─────────────────────────────────────────
    public void StartBattle()
    {
        if (isCleared || isActive) return;

        isActive = true;
        CloseDoors();

        // 잡몹 스폰
        if (enemySpawner != null)
            enemies = enemySpawner.SpawnEnemies();

        // 보스 스폰
        if (bossPrefab != null)
        {
            Vector3 spawnPos = bossSpawnPoint != null ? bossSpawnPoint.position : transform.position;
            GameObject bossObj = Instantiate(bossPrefab, spawnPos, Quaternion.identity);

            boss = bossObj.GetComponent<Boss>();
            if (boss != null)
            {
                // 이벤트 구독
                boss.OnPhaseChanged += OnBossPhaseChanged;
                boss.OnBossDeath    += OnBossDefeated;

                // BossData가 보스에도 없으면 RoomController 것을 넣어줌
                if (boss.bossData == null && bossData != null)
                    boss.bossData = bossData;
            }

            // BGM 재생
            PlayBossBGM();
        }
    }

    // ─────────────────────────────────────────
    // 보스 이벤트 콜백
    // ─────────────────────────────────────────
    void OnBossPhaseChanged(int newPhase)
    {
        Debug.Log($"[RoomController] 보스 {newPhase}페이즈 진입");
        if (newPhase == 2 && bossData != null)
            StartCoroutine(PlaySpellCardCutscene());
    }

    void OnBossDefeated()
    {
        EndBattle();
        // 스테이지 클리어 알림
        if (StageManager.Instance != null)
            StageManager.Instance.OnBossCleared();
    }

    IEnumerator PlaySpellCardCutscene()
    {
        // TODO: GameDirector에 컷씬 재생 위임
        // GameDirector.Instance.PlaySpellCardCutscene(bossData);
        Debug.Log($"[RoomController] 스펠카드 컷씬: {bossData?.spellCardName}");
        yield return new WaitForSeconds(bossData != null ? bossData.spellCardDisplayTime : 2f);
    }

    void PlayBossBGM()
    {
        if (bossData?.bossBGM == null) return;
        // BossBGMController를 찾아서 재생
        BossBGMController bgmCtrl = FindFirstObjectByType<BossBGMController>();
        if (bgmCtrl != null) bgmCtrl.PlayBGM(bossData.bossBGM);
    }

    // ─────────────────────────────────────────
    // 전투 종료
    // ─────────────────────────────────────────
    void EndBattle()
    {
        if (isCleared) return;
        isActive  = false;
        isCleared = true;

        OpenDoors();
        SpawnRewards();
        Debug.Log("[RoomController] 방 클리어!");
    }

    void SpawnRewards()
    {
        if (RewardManager.Instance == null || roomLootTable == null) return;
        for (int i = 0; i < rewardCount; i++)
        {
            Vector3 pos = transform.position + new Vector3(
                Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f);
            RewardManager.Instance.SpawnReward(roomLootTable, pos);
        }
    }

    // ─────────────────────────────────────────
    // 문 제어
    // ─────────────────────────────────────────
    void OpenDoors()
    {
        foreach (var door in doors) door?.Open();
    }

    void CloseDoors()
    {
        foreach (var door in doors) door?.Close();
    }

    // ─────────────────────────────────────────
    // (구) 보스 직접 등록 — 하위 호환용 (필요 없으면 제거 가능)
    // ─────────────────────────────────────────
    public void RegisterBoss(Boss b)
    {
        if (b == null || boss == b) return;
        boss = b;
        boss.OnPhaseChanged += OnBossPhaseChanged;
        boss.OnBossDeath    += OnBossDefeated;
        Debug.Log("[RoomController] 보스 등록: " + b.name);
    }
}
