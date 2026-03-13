using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 방의 공통 뼈대 스크립트.
/// - RoomData(SO)로 방 타입·보상을 외부에서 정의
/// - 전투방(Normal/EliteBoss/Boss): BattleTrigger → StartBattle() → 적 전멸 → EndBattle()
/// - 비전투방(Shop/Gamble/Secret/Start): 진입 시 문이 이미 열려 있음
/// - 문(DoorController)은 TilemapPainter가 런타임에 AddDoor()로 등록합니다.
/// </summary>
public class RoomController : MonoBehaviour
{
    [Header("방 데이터")]
    public RoomData roomData;           // RoomType, 보상 테이블 등

    [Header("스폰")]
    public EnemySpawner enemySpawner;   // 잡몹 스폰 (Normal 방)
    public BossData     bossData;       // 보스 데이터 (Boss/EliteBoss 방)
    public Transform    bossSpawnPoint; // 보스 스폰 위치

    [Header("방 중앙")]
    public Transform roomCenter;        // 보스 패턴(FreezeNova 등)에서 사용

    // ── 문 목록 (TilemapPainter가 런타임에 등록) ──────────
    private List<DoorController> _doors = new List<DoorController>();

    // ── 내부 상태 ──────────────────────────────────────────
    private List<ITrackableEnemy> trackedEnemies = new List<ITrackableEnemy>();
    private bool isActive  = false;
    private bool isCleared = false;

    // ── RoomType 단축 프로퍼티 ─────────────────────────────
    private RoomType RoomType => roomData != null ? roomData.roomType : RoomType.Normal;
    private bool IsCombatRoom =>
        RoomType == RoomType.Normal    ||
        RoomType == RoomType.EliteBoss ||
        RoomType == RoomType.Boss;

    // ──────────────────────────────────────────────────────
    void Start()
    {
        // 초기 상태: 모든 문 열림 (전투 진입 시 DoorController가 닫힘 처리)
        OpenDoors();
    }

    // ── 문 등록 API (TilemapPainter 호출) ─────────────────
    /// <summary>TilemapPainter가 문 오브젝트를 Instantiate 후 여기에 등록합니다.</summary>
    public void AddDoor(DoorController door)
    {
        if (door != null && !_doors.Contains(door))
            _doors.Add(door);
    }

    // ── 전투 시작 (BattleTrigger → 호출) ───────────────────
    public void StartBattle()
    {
        if (!IsCombatRoom || isCleared || isActive) return;

        isActive = true;

        // 잡몹 스폰
        if (enemySpawner != null)
        {
            List<Enemy> spawned = enemySpawner.SpawnEnemies();
            foreach (var e in spawned) RegisterEnemy(e);
            Debug.Log($"[RoomController] 적 {spawned.Count}마리 스폰 ({RoomType})");
        }

        // 보스 스폰
        if (bossData != null && bossData.bossPrefab != null)
        {
            Vector3 spawnPos = bossSpawnPoint != null
                ? bossSpawnPoint.position
                : transform.position;

            GameObject bossObj = Instantiate(bossData.bossPrefab, spawnPos, Quaternion.identity);
            // 2. ITrackableEnemy 등록
            ITrackableEnemy trackable = bossObj.GetComponent<ITrackableEnemy>();
            if (trackable != null) RegisterEnemy(trackable);
            
            // 3. Boss 시스템 이벤트 연동 (BGM 및 컷씬)
            if (bossObj.TryGetComponent<Boss>(out Boss boss))
            {
                boss.OnPhaseChanged += HandleBossPhaseChange;
                boss.OnBossDeath += HandleBossDeath;
            }

            // 4. 보스 스폰 직후 BGM 재생
            if (BossBGMController.Instance != null && bossData != null && bossData.bossBGM != null)
            {
                BossBGMController.Instance.Play(bossData.bossBGM);
            }
        }

        // 적이 하나도 없으면 즉시 클리어
        if (trackedEnemies.Count == 0)
        {
            Debug.LogWarning($"[RoomController] 적이 없어 즉시 클리어됩니다. ({RoomType})");
            EndBattle();
            return;
        }

        CloseDoors();
    }

    // ── 전투 종료 ───────────────────────────────────────────
    void EndBattle()
    {
        isActive  = false;
        isCleared = true;

        Debug.Log($"[RoomController] 방 클리어! ({RoomType})");
        OpenDoors();
        SpawnRewards();

        // 보스방 클리어 시 스테이지 전환
        if (RoomType == RoomType.Boss && StageManager.Instance != null)
            StageManager.Instance.OnBossCleared();
    }

    // ── 보스 이벤트 핸들러 ──────────────────────────────────
    private void HandleBossPhaseChange(int phase)
    {
        // 2페이즈에 진입 & 보스 데이터에 컷씬 일러스트가 있다면
        if (phase == 2 && bossData != null && bossData.spellCardIllustration != null)
        {
            if (GameDirector.Instance != null)
            {
                StartCoroutine(GameDirector.Instance.PlaySpellCardCutscene(
                    bossData.spellCardIllustration,
                    bossData.spellCardName,
                    bossData.spellCardDisplayTime));
            }
        }
    }

    private void HandleBossDeath()
    {
        // 사망 시 BGM 페이드 아웃
        if (BossBGMController.Instance != null)
            BossBGMController.Instance.FadeOut();
    }

    // ── 적 전멸 체크 ────────────────────────────────────────
    void Update()
    {
        if (!isActive || isCleared) return;

        foreach (var enemy in trackedEnemies)
        {
            MonoBehaviour mb = enemy as MonoBehaviour;
            if (mb != null && !enemy.IsDead) return; // 살아있는 적 존재
        }

        EndBattle();
    }

    void SpawnRewards()
    {
        Debug.Log($"[Reward] SpawnRewards 호출 — roomData: {(roomData != null ? "OK" : "NULL")}");

        if (roomData == null)
        {
            Debug.LogWarning("[Reward] roomData가 null입니다. RoomInitializer의 SetupReward가 호출되었는지 확인하세요.");
            return;
        }
        if (roomData.lootTable == null)
        {
            Debug.LogWarning($"[Reward] lootTable이 null입니다. RoomInitializer의 defaultLootTable을 연결해주세요.");
            return;
        }
        if (RewardManager.Instance == null)
        {
            Debug.LogWarning("[Reward] RewardManager가 씨에 없습니다.");
            return;
        }

        Vector3 basePos = roomCenter != null ? roomCenter.position : transform.position;
        Debug.Log($"[Reward] {roomData.rewardCount}개 보상 스폰 위치: {basePos}");

        for (int i = 0; i < roomData.rewardCount; i++)
        {
            Vector3 offset = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f);
            RewardManager.Instance.SpawnReward(roomData.lootTable, basePos + offset);
        }
    }

    // ── 문 열기/닫기 ────────────────────────────────────────
    void OpenDoors()
    {
        foreach (var door in _doors)
            door?.Open();
    }

    void CloseDoors()
    {
        foreach (var door in _doors)
            door?.Close();
    }

    // ── 적 등록 ─────────────────────────────────────────────
    public void RegisterEnemy(ITrackableEnemy enemy)
    {
        if (enemy != null && !trackedEnemies.Contains(enemy))
            trackedEnemies.Add(enemy);
    }
}
