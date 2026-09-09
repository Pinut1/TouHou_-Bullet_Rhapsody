using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class CombatHudEditModeTests
{
    private readonly List<Object> _owned = new();
    private GameData _originalGameData;
    private TimeManager _originalTimeManager;
    private float _originalTimeScale;
    private float _originalFixedDeltaTime;

    [SetUp]
    public void SetUp()
    {
        _originalGameData = GameData.Instance;
        _originalTimeManager = TimeManager.Instance;
        _originalTimeScale = Time.timeScale;
        _originalFixedDeltaTime = Time.fixedDeltaTime;
    }

    [TearDown]
    public void TearDown()
    {
        try
        {
            for (int i = _owned.Count - 1; i >= 0; i--)
                if (_owned[i] != null) Object.DestroyImmediate(_owned[i]);
            _owned.Clear();
        }
        finally
        {
            SetSingleton(typeof(GameData), _originalGameData);
            SetSingleton(typeof(TimeManager), _originalTimeManager);
            Time.timeScale = _originalTimeScale;
            Time.fixedDeltaTime = _originalFixedDeltaTime;
        }
    }

    [Test]
    public void DamageWindow_CommitsAfterPointThreeButNotBefore()
    {
        PlayerStats stats = CreateStats();
        Assert.True(stats.TryQueueDamage(1));
        stats.AdvanceDamageWindowForTests(0.29f);
        Assert.AreEqual(5, stats.currentHP);
        stats.AdvanceDamageWindowForTests(0.02f);
        Assert.AreEqual(4, stats.currentHP);
        Assert.False(stats.HasPendingDamage);
    }

    [Test]
    public void DamageWindow_IgnoresAdditionalHitsAndCommitsArmorOnce()
    {
        PlayerStats stats = CreateStats();
        stats.currentArmor = 2;
        Assert.True(stats.TryQueueDamage(3));
        Assert.False(stats.TryQueueDamage(4));
        stats.AdvanceDamageWindowForTests(0.31f);
        Assert.AreEqual(0, stats.currentArmor);
        Assert.AreEqual(4, stats.currentHP);
    }

    [Test]
    public void IndependentImmunitySourcesExpireIndependently()
    {
        PlayerStats stats = CreateStats();
        stats.SetPersistentImmunity(PlayerStats.ImmunitySource.Roll, true);
        stats.GrantImmunity(PlayerStats.ImmunitySource.Bomb, 0.1f);
        stats.AdvanceDamageWindowForTests(0.2f);
        Assert.True(stats.HasImmunity(PlayerStats.ImmunitySource.Roll));
        Assert.False(stats.HasImmunity(PlayerStats.ImmunitySource.Bomb));
    }

    [Test]
    public void BombTransaction_CancelsLethalSpendsOneGrantsImmunityAndClearsBullet()
    {
        GameObject player = Own(new GameObject("bomb-player"));
        PlayerStats stats = player.AddComponent<PlayerStats>();
        stats.InitializeFromSnapshot(null, false);
        stats.currentHP = 1;
        PlayerInventory inventory = player.AddComponent<PlayerInventory>();
        inventory.bombs = 1;
        inventory.InitializeFromSnapshot(null, false, true);
        PlayerBombController bombs = player.AddComponent<PlayerBombController>();
        bombs.Initialize(true, 1);
        GameObject bulletObject = Own(new GameObject("owned-test-bullet"));
        EnemyBullet bullet = bulletObject.AddComponent<EnemyBullet>();
        InvokePrivate(bullet, "OnEnable");

        Assert.True(stats.TryQueueDamage(5));
        LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Destroy may not be called from edit mode"));
        Assert.True(bombs.TryActivate());
        Assert.AreEqual(0, inventory.Bombs);
        Assert.False(stats.HasPendingDamage);
        Assert.True(stats.HasImmunity(PlayerStats.ImmunitySource.Bomb));
        Assert.True((bool)GetPrivate(bullet, "_isPooled"));
        stats.AdvanceDamageWindowForTests(0.31f);
        Assert.AreEqual(1, stats.currentHP);
        Assert.False(stats.isDead);
    }

    [Test]
    public void BombTransaction_ZeroStockAndFullPauseNeverChargeOrCancel()
    {
        GameObject player = Own(new GameObject("blocked-bomb-player"));
        PlayerStats stats = player.AddComponent<PlayerStats>();
        stats.InitializeFromSnapshot(null, false);
        PlayerInventory inventory = player.AddComponent<PlayerInventory>();
        inventory.InitializeFromSnapshot(null, false, true);
        PlayerBombController bombs = player.AddComponent<PlayerBombController>();
        bombs.Initialize(true, 1);

        Assert.True(stats.TryQueueDamage(1));
        Assert.False(bombs.TryActivate());
        Assert.True(stats.HasPendingDamage);
        inventory.AddBomb();
        TimeManager manager = CreateTimeManager();
        manager.PauseForCutscene();
        Assert.False(bombs.TryActivate());
        Assert.AreEqual(1, inventory.Bombs);
        Assert.True(stats.HasPendingDamage);
        manager.ResumeFromCutscene();
    }

    [Test]
    public void GrazeUsesCapturedPoolActivationAndDefersActualHit()
    {
        GameObject player = Own(new GameObject("graze-player"));
        PlayerStats stats = player.AddComponent<PlayerStats>();
        stats.InitializeFromSnapshot(null, false);
        PlayerCombatKit kit = player.AddComponent<PlayerCombatKit>();
        kit.Initialize(true, 0f, true);
        GameObject bulletObject = Own(new GameObject("graze-bullet"));
        EnemyBullet bullet = bulletObject.AddComponent<EnemyBullet>();
        InvokePrivate(bullet, "OnEnable");
        uint first = bullet.ActivationId;
        kit.QueueGrazeCandidate(bullet);
        bulletObject.SetActive(false);
        bulletObject.SetActive(true);
        InvokePrivate(bullet, "OnEnable");
        Assert.AreNotEqual(first, bullet.ActivationId);
        InvokePrivate(kit, "LateUpdate");
        Assert.AreEqual(0f, kit.CurrentGauge);
        kit.QueueGrazeCandidate(bullet);
        kit.NotifyActualHitThisFrame();
        InvokePrivate(kit, "LateUpdate");
        Assert.AreEqual(0f, kit.CurrentGauge);
        kit.QueueGrazeCandidate(bullet);
        InvokePrivate(kit, "LateUpdate");
        Assert.AreEqual(3f, kit.CurrentGauge);
    }

    [Test]
    public void BulletTimeEligibilitySurvivesZeroDeltaResumeEvaluation()
    {
        GameObject player = Own(new GameObject("ability-player"));
        PlayerStats stats = player.AddComponent<PlayerStats>();
        stats.InitializeFromSnapshot(null, false);
        PlayerCombatKit kit = player.AddComponent<PlayerCombatKit>();
        kit.Initialize(true, 50f, true);
        Assert.True(kit.UpdateAbility(true, 0f));
        Assert.True(kit.IsUsingAbility);
        Assert.AreEqual(50f, kit.CurrentGauge);
    }

    [Test]
    public void WeaponControllerRejectsPublicFireWhileDeadOrPaused()
    {
        WeaponData pistol = Own(ScriptableObject.CreateInstance<WeaponData>());
        pistol.maxAmmo = 8;
        GameObject player = CreateRuntimePlayer(pistol);
        PlayerRuntimeBootstrap.EnsureAndInitialize(player, 1);
        WeaponController controller = player.GetComponentInChildren<WeaponController>();
        controller.currentAmmo = 3;
        player.GetComponent<PlayerStats>().isDead = true;
        Assert.False(controller.TryFire());
        Assert.AreEqual(3, controller.currentAmmo);
        player.GetComponent<PlayerStats>().isDead = false;
        TimeManager manager = CreateTimeManager();
        manager.PauseForCutscene();
        Assert.False(controller.TryFire());
        Assert.AreEqual(3, controller.currentAmmo);
        manager.ResumeFromCutscene();
    }

    [Test]
    public void LegacyBombsRestoreAboveThreeAndAddWithoutReisenCap()
    {
        GameData data = CreateGameData();
        data.savedBombs = 5;
        data.savedBombCapacity = 1;
        PlayerInventory inventory = Own(new GameObject("legacy-inventory")).AddComponent<PlayerInventory>();
        inventory.InitializeFromSnapshot(data, true, false);
        PlayerBombController controller = inventory.gameObject.AddComponent<PlayerBombController>();
        controller.Initialize(false, data.savedBombCapacity);
        Assert.AreEqual(5, inventory.Bombs);
        Assert.AreEqual(5, controller.Capacity);
        inventory.AddBomb(2);
        Assert.AreEqual(7, inventory.Bombs);
        Assert.GreaterOrEqual(inventory.BombCapacity, 7);
    }

    [Test]
    public void DynamicBootstrapRefreshesControllerAndHitboxCachesBeforeBombInput()
    {
        GameData data = CreateGameData();
        data.selectedCharacter = GameData.CharacterType.Reisen;
        GameObject player = Own(new GameObject("dynamic-bootstrap-player"));
        player.AddComponent<PlayerStats>();
        PlayerInventory inventory = player.AddComponent<PlayerInventory>();
        PlayerController controller = player.AddComponent<PlayerController>();
        GameObject hitboxObject = new("hitbox");
        hitboxObject.transform.SetParent(player.transform);
        PlayerHitbox hitbox = hitboxObject.AddComponent<PlayerHitbox>();

        PlayerRuntimeBootstrap bootstrap = PlayerRuntimeBootstrap.EnsureAndInitialize(player, 1);

        Assert.AreSame(bootstrap.CombatKit, GetPrivate(hitbox, "_kit"));
        Assert.AreEqual(1, inventory.Bombs);
        InvokePrivate(controller, "HandleBomb");
        Assert.AreEqual(0, inventory.Bombs);
        Assert.True(player.GetComponent<PlayerBombController>().WasActivatedThisFrame);
    }

    [Test]
    public void BombCapacityUsesConfiguredDefaultForFreshRunAndSavedValueForValidSnapshot()
    {
        GameData data = CreateGameData();
        data.selectedCharacter = GameData.CharacterType.Reisen;
        data.savedBombCapacity = 1;
        GameObject fresh = Own(new GameObject("fresh-capacity-player"));
        fresh.AddComponent<PlayerStats>();
        PlayerInventory freshInventory = fresh.AddComponent<PlayerInventory>();
        fresh.AddComponent<PlayerController>();
        PlayerBombController freshBombs = fresh.AddComponent<PlayerBombController>();
        SetPrivate(freshBombs, "defaultCapacity", 3);

        PlayerRuntimeBootstrap.EnsureAndInitialize(fresh, 1);

        Assert.AreEqual(3, freshBombs.Capacity);
        Assert.AreEqual(3, freshInventory.Bombs);
        Object.DestroyImmediate(fresh);

        data.hasRunPlayerData = true;
        data.hasReisenCombatSnapshot = true;
        data.savedBombCapacity = 2;
        data.savedBombs = 1;
        data.lastBombRefillStage = 1;
        GameObject restored = Own(new GameObject("restored-capacity-player"));
        restored.AddComponent<PlayerStats>();
        PlayerInventory restoredInventory = restored.AddComponent<PlayerInventory>();
        restored.AddComponent<PlayerController>();
        PlayerBombController restoredBombs = restored.AddComponent<PlayerBombController>();
        SetPrivate(restoredBombs, "defaultCapacity", 3);

        PlayerRuntimeBootstrap.EnsureAndInitialize(restored, 1);

        Assert.AreEqual(2, restoredBombs.Capacity);
        Assert.AreEqual(1, restoredInventory.Bombs);
    }

    [Test]
    public void SnapshotTransfer_RestoresStateWithoutSameStageRefillThenRefillsNextStage()
    {
        GameData data = CreateGameData();
        data.selectedCharacter = GameData.CharacterType.Reisen;
        data.currentStage = 1;
        WeaponData pistol = Own(ScriptableObject.CreateInstance<WeaponData>());
        pistol.maxAmmo = 10;
        GameObject first = CreateRuntimePlayer(pistol);
        PlayerRuntimeBootstrap firstBootstrap = PlayerRuntimeBootstrap.EnsureAndInitialize(
            first.GetComponentInChildren<WeaponController>().gameObject, 1);
        Assert.AreSame(first, firstBootstrap.gameObject);
        PlayerStats firstStats = first.GetComponent<PlayerStats>();
        PlayerInventory firstInventory = first.GetComponent<PlayerInventory>();
        firstStats.currentHP = 3;
        firstStats.currentArmor = 2;
        firstStats.hasTakenDamage = true;
        firstInventory.AddGold(77);
        firstInventory.SetBombCapacity(2);
        firstInventory.RefillBombs();
        Assert.True(firstInventory.TryUseBomb());
        firstBootstrap.CombatKit.Initialize(true, 41f, true);
        first.GetComponentInChildren<WeaponController>().currentAmmo = 4;
        Assert.True(SceneLoader.CaptureActivePlayerSnapshotForTransfer("StageScene", "StageScene", firstBootstrap));
        Assert.AreEqual(1, data.savedBombs);
        Assert.AreEqual(1, data.lastBombRefillStage);
        Object.DestroyImmediate(first);

        GameObject sameStage = CreateRuntimePlayer(pistol);
        PlayerRuntimeBootstrap sameBootstrap = PlayerRuntimeBootstrap.EnsureAndInitialize(sameStage, 1);
        Assert.AreEqual(3, sameStage.GetComponent<PlayerStats>().currentHP);
        Assert.AreEqual(2, sameStage.GetComponent<PlayerStats>().currentArmor);
        Assert.True(sameStage.GetComponent<PlayerStats>().hasTakenDamage);
        Assert.AreEqual(77, sameStage.GetComponent<PlayerInventory>().Gold);
        Assert.AreEqual(1, sameStage.GetComponent<PlayerInventory>().Bombs);
        Assert.AreEqual(4, sameStage.GetComponentInChildren<WeaponController>().currentAmmo);
        Assert.AreEqual(41f, sameBootstrap.CombatKit.CurrentGauge);
        sameBootstrap.SaveTo(data);
        Object.DestroyImmediate(sameStage);

        GameObject nextStage = CreateRuntimePlayer(pistol);
        PlayerRuntimeBootstrap.EnsureAndInitialize(nextStage, 2);
        Assert.AreEqual(2, nextStage.GetComponent<PlayerInventory>().Bombs);
        Assert.AreEqual(2, data.lastBombRefillStage);
    }

    [Test]
    public void RestrictedGambleAndShopDoNotCharge()
    {
        GameData data = CreateGameData();
        data.selectedCharacter = GameData.CharacterType.Reisen;
        GameObject player = Own(new GameObject("shop-player"));
        PlayerInventory inventory = player.AddComponent<PlayerInventory>();
        inventory.gold = 100;
        inventory.InitializeFromSnapshot(null, false, true);
        ItemData weapon = Own(ScriptableObject.CreateInstance<ItemData>());
        weapon.itemType = ItemData.ItemType.Weapon;
        LootTableData table = Own(ScriptableObject.CreateInstance<LootTableData>());
        table.lootTable = new LootItem[] { null, new LootItem { item = weapon, weight = 10 } };

        GambleRoom gamble = Own(new GameObject("gamble")).AddComponent<GambleRoom>();
        gamble.lootTable = table;
        gamble.cost = 25;
        SetPrivate(gamble, "_inventory", inventory);
        SetPrivate(gamble, "_playerGO", player);
        SetPrivate(gamble, "_triesLeft", 3);
        gamble.TryGamble();
        Assert.AreEqual(100, inventory.Gold);
        Assert.AreEqual(3, GetPrivate(gamble, "_triesLeft"));

        ShopItem shop = Own(new GameObject("shop-item")).AddComponent<ShopItem>();
        shop.Setup(weapon, 40, inventory);
        InvokePrivate(shop, "TryBuy");
        Assert.AreEqual(100, inventory.Gold);
        Assert.False(shop.IsSold);
    }

    [Test]
    public void FixedReisenInventoryRejectsWeaponsWhileLegacyAcceptsThem()
    {
        WeaponData pistol = Own(ScriptableObject.CreateInstance<WeaponData>());
        WeaponData other = Own(ScriptableObject.CreateInstance<WeaponData>());
        GameObject player = Own(new GameObject("inventory-player"));
        WeaponInventory inventory = player.AddComponent<WeaponInventory>();
        SetPrivate(inventory, "defaultPistol", pistol);
        inventory.InitializeFromSnapshot(null, false, true);
        Assert.AreSame(pistol, inventory.currentWeapon);
        Assert.False(inventory.AddWeapon(other));
        inventory.InitializeFromSnapshot(null, false, false);
        Assert.True(inventory.AddWeapon(other));
    }

    [Test]
    public void HudBindersStayActiveAcrossReisenHideAndLegacyRebind()
    {
        GameData data = CreateGameData();
        WeaponData pistol = Own(ScriptableObject.CreateInstance<WeaponData>());
        pistol.maxAmmo = 8;
        data.selectedCharacter = GameData.CharacterType.Reisen;
        GameObject reisen = CreateRuntimePlayer(pistol);
        PlayerRuntimeBootstrap reisenBootstrap = PlayerRuntimeBootstrap.EnsureAndInitialize(reisen, 1);

        GameObject weaponHudObject = Own(new GameObject("weapon-hud"));
        weaponHudObject.AddComponent<CanvasGroup>();
        WeaponSlotUI weaponHud = weaponHudObject.AddComponent<WeaponSlotUI>();
        InvokePrivate(weaponHud, "Awake");
        InvokePrivate(weaponHud, "Bind", reisenBootstrap);
        Assert.True(weaponHudObject.activeSelf);
        Assert.AreEqual(0f, weaponHudObject.GetComponent<CanvasGroup>().alpha);

        GameObject rollHudObject = Own(new GameObject("roll-hud"));
        rollHudObject.AddComponent<CanvasGroup>();
        RollCooldownDisplay rollHud = rollHudObject.AddComponent<RollCooldownDisplay>();
        InvokePrivate(rollHud, "Awake");
        InvokePrivate(rollHud, "Bind", reisenBootstrap);
        Assert.True(rollHudObject.activeSelf);
        Assert.AreEqual(1f, rollHudObject.GetComponent<CanvasGroup>().alpha);
        InvokePrivate(weaponHud, "Unbind", reisenBootstrap);
        InvokePrivate(rollHud, "Unbind", reisenBootstrap);

        data.selectedCharacter = GameData.CharacterType.Reimu;
        data.hasRunPlayerData = false;
        GameObject legacy = CreateRuntimePlayer(pistol);
        PlayerRuntimeBootstrap legacyBootstrap = PlayerRuntimeBootstrap.EnsureAndInitialize(legacy, 1);
        InvokePrivate(weaponHud, "Bind", legacyBootstrap);
        InvokePrivate(rollHud, "Bind", legacyBootstrap);
        Assert.True(weaponHudObject.activeSelf);
        Assert.AreEqual(1f, weaponHudObject.GetComponent<CanvasGroup>().alpha);
        Assert.True(rollHudObject.activeSelf);
        Assert.AreEqual(0f, rollHudObject.GetComponent<CanvasGroup>().alpha);
    }

    private PlayerStats CreateStats()
    {
        GameObject player = Own(new GameObject("stats-player"));
        PlayerStats stats = player.AddComponent<PlayerStats>();
        stats.InitializeFromSnapshot(null, false);
        return stats;
    }

    private GameObject CreateRuntimePlayer(WeaponData pistol)
    {
        GameObject player = Own(new GameObject("runtime-player"));
        player.AddComponent<PlayerStats>();
        player.AddComponent<PlayerInventory>();
        WeaponInventory inventory = player.AddComponent<WeaponInventory>();
        SetPrivate(inventory, "defaultPistol", pistol);
        player.AddComponent<PlayerController>();
        GameObject weaponObject = new("weapon-controller");
        weaponObject.transform.SetParent(player.transform);
        weaponObject.AddComponent<WeaponController>();
        return player;
    }

    private GameData CreateGameData()
    {
        SetSingleton(typeof(GameData), null);
        GameData data = Own(new GameObject("test-game-data")).AddComponent<GameData>();
        SetSingleton(typeof(GameData), data);
        return data;
    }

    private TimeManager CreateTimeManager()
    {
        SetSingleton(typeof(TimeManager), null);
        TimeManager manager = Own(new GameObject("test-time-manager")).AddComponent<TimeManager>();
        InvokePrivate(manager, "Awake");
        return manager;
    }

    private T Own<T>(T value) where T : Object { _owned.Add(value); return value; }
    private static object GetPrivate(object target, string field) => target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
    private static void SetPrivate(object target, string field, object value) => target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    private static void InvokePrivate(object target, string method) => target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
    private static void InvokePrivate(object target, string method, object argument) => target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, new[] { argument });
    private static void SetSingleton(System.Type type, object value) => type.GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, value);
}
