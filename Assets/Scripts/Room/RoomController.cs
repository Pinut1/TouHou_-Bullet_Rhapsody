using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 방 전투 흐름 총괄.
///
/// [변경사항]
/// - bossSpawnPoint 제거 → 보스는 transform.position(방 중앙)에 스폰
/// - enemySpawner를 public → internal 변경 (RoomInitializer가 AddComponent로 주입)
/// - Inspector 연결 필요한 것: bossRegistry 하나만
/// </summary>
public class RoomController : MonoBehaviour
{
    // ─── 외부 주입 의존성 ────────────────────────────────────
    [Header("전투 세팅")]
    [HideInInspector] public EnemySpawner enemySpawner; // RoomInitializer가 런타임 주입

    [Header("보상 세팅")]
    public RoomData roomData;

    [Header("보스 세팅")]
    public BossRegistry bossRegistry;   // TilemapPainter가 런타임 주입

    [Header("상점 / 겜블방 — TilemapPainter가 런타임 주입")]
    [HideInInspector] public ShopRoom   shopRoom;
    [HideInInspector] public GambleRoom gambleRoom;
    // ────────────────────────────────────────────────────────

    private List<DoorController>   doors    = new List<DoorController>();
    private List<CombatBarrier>     barriers = new List<CombatBarrier>();
    private List<Enemy>             enemies  = new List<Enemy>();
    private Boss                    boss;

    private bool isActive  = false;
    private bool isCleared = false;
    private bool hadEnemies = false;   // 적이 있던 전투방만 퍽 보상 (시작방 등 빈 방 제외)

    // ─────────────────────────────────────────────
    //  초기화
    // ─────────────────────────────────────────────
    public void AddDoor(DoorController door)
    {
        if (door != null && !doors.Contains(door))
            doors.Add(door);
    }

    public void AddBarrier(CombatBarrier barrier)
    {
        if (barrier != null && !barriers.Contains(barrier))
            barriers.Add(barrier);
    }

    // ─────────────────────────────────────────────
    //  Update — 일반방 적 전멸 체크
    // ─────────────────────────────────────────────
    void Update()
    {
        if (!isActive || isCleared) return;
        if (boss != null) return;

        bool allDead = true;
        foreach (Enemy e in enemies)
            if (e != null) { allDead = false; break; }

        if (allDead) EndBattle();
    }

    // ─────────────────────────────────────────────
    //  전투 시작 (BattleTrigger가 호출)
    // ─────────────────────────────────────────────
    public void StartBattle()
    {
        if (isCleared || isActive) return;

        isActive = true;

        // ── 상점방 / 겜블방 → 전투 없이 NPC 방식으로 운영 (문 열린 상태 유지) ──
        RoomNode node = GetRoomNode();

        if (node != null && node.RoomType == RoomType.Shop)
            return;  // 상점방: 문 닫지 않음, ShopRoom NPC가 직접 처리

        if (node != null && node.RoomType == RoomType.Gamble)
            return;  // 겜블방: 문 닫지 않음, GambleRoom NPC가 직접 처리
        // ─────────────────────────────────────────

        CloseDoors();

        if (enemySpawner != null)
            enemies = enemySpawner.SpawnEnemies();
        hadEnemies = enemies.Count > 0;

        TrySpawnBoss();
    }


    // ─────────────────────────────────────────────
    //  현재 방 RoomNode 탐색
    // ─────────────────────────────────────────────
    private RoomNode _cachedNode = null;

    private RoomNode GetRoomNode()
    {
        if (_cachedNode != null) return _cachedNode;
        if (StageManager.Instance == null) return null;

        foreach (var room in StageManager.Instance.CurrentRooms)
        {
            if (room.Controller == this)
            {
                _cachedNode = room;
                return _cachedNode;
            }
        }
        return null;
    }

    // ─────────────────────────────────────────────
    //  보스 스폰
    //  BossRegistry에서 currentStage 기준 BossEntry를 꺼내 방 중앙에 스폰.
    //  bossSpawnPoint 제거 → transform.position (방 중앙) 사용
    // ─────────────────────────────────────────────
    private void TrySpawnBoss()
    {
        if (bossRegistry == null) return;

        int stage = GameData.Instance != null ? GameData.Instance.currentStage : 1;
        BossRegistry.BossEntry entry = bossRegistry.GetStoryBoss(stage);

        if (entry == null || entry.bossPrefab == null) return;

        // 방 중앙에 스폰 (bossSpawnPoint 불필요)
        GameObject bossObj = Instantiate(entry.bossPrefab, transform.position, Quaternion.identity);

        boss = bossObj.GetComponent<Boss>();
        if (boss == null) return;

        // BossData 및 대화 키 주입
        boss.bossData = entry.bossData;
        boss.SetDialogueLines(entry.dialogueByCharacter, entry.defaultDialogue);
        boss.SetDefeatDialogueLines(entry.defeatDialogueByCharacter, entry.defaultDefeatDialogue);
        boss.SetDialogueKey(entry.dialogueKey);

        // 이벤트 구독
        boss.OnPhaseChanged += OnBossPhaseChanged;
        boss.OnBossDeath    += OnBossDefeated;

        // 보스 스폰 성공 → 필드 BGM 페이드아웃
        FieldBGMController.Instance?.FadeOut();

        // HP바 연결
        BossHPBar hpBar = FindFirstObjectByType<BossHPBar>();
        if (hpBar != null && entry.bossData != null)
            hpBar.SetBoss(boss, entry.bossData.bossName);
    }

    // ─────────────────────────────────────────────
    //  보스 이벤트 콜백
    // ─────────────────────────────────────────────
    void OnBossPhaseChanged(int newPhase)
    {
        Debug.Log($"[RoomController] 보스 {newPhase}페이즈 진입");
    }

    void OnBossDefeated()
    {
        // isCleared 가드 — OnBossDeath 이벤트가 다중 구독으로 여러 번 호출돼도
        // StageManager.OnBossCleared()는 정확히 1번만 실행되도록 방어
        if (isCleared) return;

        EndBattle();
        if (StageManager.Instance != null)
            StageManager.Instance.OnBossCleared();
    }

    // ─────────────────────────────────────────────
    //  전투 종료
    // ─────────────────────────────────────────────
    void EndBattle()
    {
        if (isCleared) return;
        isActive  = false;
        isCleared = true;

        GameData.Instance?.AddRoomClear();

        OpenDoors();
        SpawnRewards();
        Debug.Log("[RoomController] 방 클리어!");

        // 일반 전투방을 정리하면 퍽 3택1
        if (hadEnemies && GetRoomNode()?.RoomType == RoomType.Normal)
        {
            RunEvents.RaiseRoomCleared();
            PerkChoiceUI.Offer();
        }
    }

    void SpawnRewards()
    {
        if (RewardManager.Instance == null || roomData == null || roomData.lootTable == null) return;
        for (int i = 0; i < roomData.rewardCount; i++)
        {
            Vector3 pos = transform.position + new Vector3(
                Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f);
            RewardManager.Instance.SpawnReward(roomData.lootTable, pos);
        }
    }

    // ─────────────────────────────────────────────
    //  문 제어
    // ─────────────────────────────────────────────
    void OpenDoors()
    {
        foreach (var d in doors)    d?.Open();
        foreach (var b in barriers) b?.Open();
    }

    void CloseDoors()
    {
        foreach (var d in doors)    d?.Close();
        foreach (var b in barriers) b?.Close();
    }

    // ─────────────────────────────────────────────
    //  하위 호환 — Boss_Cirno.Start()에서 직접 등록하는 경우 대비
    // ─────────────────────────────────────────────
    public void RegisterBoss(Boss b)
    {
        if (b == null || boss == b) return;
        boss = b;
        boss.OnPhaseChanged += OnBossPhaseChanged;
        boss.OnBossDeath    += OnBossDefeated;
        Debug.Log("[RoomController] 보스 등록: " + b.name);
    }
}
