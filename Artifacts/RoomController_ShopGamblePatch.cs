// ══════════════════════════════════════════════════════════════
// RoomController.cs 패치 가이드
// 아래 내용을 기존 RoomController.cs에 적용하세요.
// ══════════════════════════════════════════════════════════════

// ── 1. 필드 추가 (기존 필드들 아래에) ──────────────────────────

[Header("상점 / 겜블방 세팅")]
public LootTableData shopLootTable;    // 상점 아이템 풀 (Inspector 연결)
public LootTableData gambleLootTable;  // 겜블 아이템 풀 (Inspector 연결)

// ── 2. StartBattle() 수정 ──────────────────────────────────────
// 기존 StartBattle()을 아래로 교체하세요.

public void StartBattle()
{
    if (isCleared || isActive) return;

    isActive = true;

    // ── 상점방 / 겜블방 → 전투 없이 바로 오픈 ──────────────
    RoomNode node = GetRoomNode();

    if (node != null && node.RoomType == RoomType.Shop)
    {
        var shop = GetComponent<ShopRoom>();
        if (shop != null) shop.InitShop();
        // 상점방은 클리어 조건 없음 (문 항상 열려 있음)
        return;
    }

    if (node != null && node.RoomType == RoomType.Gamble)
    {
        var gamble = GetComponent<GambleRoom>();
        if (gamble != null) gamble.OpenGamble();
        // 겜블방도 클리어 조건 없음
        return;
    }
    // ─────────────────────────────────────────────────────────

    CloseDoors();

    if (enemySpawner != null)
        enemies = enemySpawner.SpawnEnemies();

    TrySpawnBoss();
}

// ── 3. RoomNode 참조 메서드 추가 (클래스 안 어디든) ───────────

private RoomNode _cachedNode = null;

private RoomNode GetRoomNode()
{
    if (_cachedNode != null) return _cachedNode;

    // StageManager에서 현재 방 찾기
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


// ── 4. TilemapPainter.SpawnRoomControllers() 수정 ───────────────
// 상점/겜블방에 ShopRoom/GambleRoom 컴포넌트 붙이기
// 기존 SpawnRoomControllers() 안의 room.Controller = controller; 바로 위에 추가:

/*
// ── Shop/Gamble 컴포넌트 추가 ───────────────────────────────
if (room.RoomType == RoomType.Shop)
{
    var shop           = obj.AddComponent<ShopRoom>();
    shop.lootTable     = shopLootTable;    // TilemapPainter Inspector에서 연결
    shop.shopPanel     = shopUIPrefab != null
                             ? Instantiate(shopUIPrefab, canvas.transform)
                             : null;
    // shopItemPrefab, itemSlotParent는 shopPanel 안에서 자동 탐색하거나
    // 아래처럼 직접 연결 (UI 구성에 따라 조정)
}

if (room.RoomType == RoomType.Gamble)
{
    var gamble         = obj.AddComponent<GambleRoom>();
    gamble.lootTable   = gambleLootTable;
    gamble.gamblePanel = gambleUIPrefab != null
                             ? Instantiate(gambleUIPrefab, canvas.transform)
                             : null;
}
*/

// ── 5. BattleTrigger — 상점/겜블방 문 열기 ─────────────────────
// BattleTrigger.cs의 OnTriggerEnter2D는 그대로 두면 됩니다.
// StartBattle() 안에서 Shop/Gamble은 CloseDoors() 호출하지 않으니
// 문이 닫히지 않아 자유롭게 드나들 수 있습니다.
