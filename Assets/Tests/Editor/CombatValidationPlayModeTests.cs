using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class CombatValidationPlayModeTests
{
    private const string CombatPath = "Assets/Scenes/CombatValidationScene.unity";
    private const string BackgroundValueKey = "CombatValidationTests.OriginalRunInBackground";
    private const string BackgroundOwnedKey = "CombatValidationTests.OwnsRunInBackground";

    [UnitySetUp]
    public IEnumerator EnterValidationPlayMode()
    {
        for (int index = 0; index < SceneManager.sceneCount; index++)
        {
            Scene scene = SceneManager.GetSceneAt(index);
            Assert.IsFalse(scene.isDirty, "Do not discard an unsaved editor scene.");
        }
        // Test Runner stores the user's scenes before creating this bootstrap scene.
        SessionState.SetBool(BackgroundValueKey, Application.runInBackground);
        SessionState.SetBool(BackgroundOwnedKey, true);
        EditorSceneManager.OpenScene(CombatPath, OpenSceneMode.Single);
        bool expectDomainReload = !EditorSettings.enterPlayModeOptionsEnabled ||
            (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableDomainReload) == 0;
        yield return new EnterPlayMode(expectDomainReload);
        // EditMode's EnterPlayMode path does not use PreparePlayModeRunTask.
        // Keep runtime frames moving while MCP/terminal owns desktop focus.
        Application.runInBackground = true;
        yield return WaitFor(() => FindFlow()?.Player != null &&
                                  FindFlow().State == CombatValidationFlow.FlowState.WorkshopIdle &&
                                  !ValidationRuntimeContext.HasLoadingRequest, 10f, "idle workshop");
        Assert.IsNull(FindFlow().ActiveBoss, "The workshop must not automatically summon a boss.");
        Assert.IsTrue(FindFlow().SpawnBoss(0, false));
    }

    [UnityTearDown]
    public IEnumerator ExitValidationPlayMode()
    {
        if (SessionState.GetBool(BackgroundOwnedKey, false))
        {
            Application.runInBackground = SessionState.GetBool(BackgroundValueKey, false);
            SessionState.EraseBool(BackgroundOwnedKey);
            SessionState.EraseBool(BackgroundValueKey);
        }
        if (UnityEditor.EditorApplication.isPlaying) yield return new ExitPlayMode();
        ValidationRuntimeContext.End();
        // Installed Test Runner's RestoreSceneSetupTask also runs on failure/cancel.
        // Let it restore the USER setup; do not capture/restore its bootstrap scene.
        UnityEditor.SessionState.EraseString("CombatValidationPlayModeTests.OriginalSceneSetup");
    }

    [UnityTest]
    public IEnumerator ActualRumiaDefeatLoadingSnapshotAndRestartRepeatThreeTimes()
    {
        for (int cycle = 0; cycle < 3; cycle++)
        {
            CombatValidationFlow flow = FindFlow();
            yield return FinishIntro(flow, cancel: false);

            PlayerRuntimeBootstrap player = flow.Player;
            PlayerStats stats = player.GetComponent<PlayerStats>();
            PlayerInventory inventory = player.GetComponent<PlayerInventory>();
            PlayerCombatKit kit = player.CombatKit;
            WeaponController weapon = player.GetComponentInChildren<WeaponController>(true);
            stats.SetPersistentImmunity(PlayerStats.ImmunitySource.Debug, true);
            stats.currentHP = Mathf.Max(1, stats.maxHP - 1);
            stats.AddArmor(2);
            stats.hasTakenDamage = true;
            inventory.AddGold(37 + cycle);
            while (inventory.Bombs > 0) Assert.IsTrue(inventory.TryUseBomb());
            weapon.currentAmmo = Mathf.Min(3 + cycle, kit.MaxAmmo);
            kit.UpdateAbility(true, 1f);
            int expectedHp = stats.currentHP;
            int expectedArmor = stats.currentArmor;
            int expectedGold = inventory.Gold;
            int expectedAmmo = weapon.currentAmmo;

            int deathEvents = 0;
            flow.ActiveBoss.OnBossDeath += () => deathEvents++;
            yield return DefeatRumiaThroughDamage(flow.ActiveBoss);
            yield return WaitFor(() => flow.State == CombatValidationFlow.FlowState.PortalReady, 8f,
                                 "Rumia death completion and portal");

            Assert.AreEqual(1, deathEvents, "OnBossDeath must be raised exactly once.");
            Assert.AreEqual(1, ValidationRuntimeContext.BossRewardCount, "Boss reward must be granted once.");
            Assert.AreEqual(1, flow.PortalSpawnCount, "Only one portal may be created.");
            yield return null;
            Assert.AreEqual(0, UnityEngine.Object.FindObjectsByType<EnemyBullet>(FindObjectsSortMode.None).Length,
                            "No active boss bullet may survive death.");

            int priorFlowId = flow.GetInstanceID();
            int loadRequestsBeforePortal = ValidationRuntimeContext.LoadRequestCount;
            flow.Player.transform.position = flow.ActivePortal.transform.position;
            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();
            yield return WaitFor(() => SceneManager.GetActiveScene().name == ValidationRuntimeContext.SafeSceneName,
                                 12f, "LoadingScene to safe room");
            float expectedGauge = GameData.Instance.savedGauge;
            CombatValidationFlow safeFlow = null;
            yield return WaitFor(() => (safeFlow = FindFlow()) != null && safeFlow.GetInstanceID() != priorFlowId &&
                                      safeFlow.Player != null && !ValidationRuntimeContext.HasLoadingRequest,
                                 12f, "safe-room flow initialization");
            Assert.AreEqual(loadRequestsBeforePortal + 1, ValidationRuntimeContext.LoadRequestCount,
                            "Multiple player colliders must still queue only one portal transition.");

            PlayerStats restoredStats = safeFlow.Player.GetComponent<PlayerStats>();
            PlayerInventory restoredInventory = safeFlow.Player.GetComponent<PlayerInventory>();
            PlayerCombatKit restoredKit = safeFlow.Player.CombatKit;
            WeaponController restoredWeapon = safeFlow.Player.GetComponentInChildren<WeaponController>(true);
            Assert.AreEqual(expectedHp, restoredStats.currentHP);
            Assert.AreEqual(expectedArmor, restoredStats.currentArmor);
            Assert.AreEqual(expectedGold, restoredInventory.Gold);
            Assert.AreEqual(expectedAmmo, restoredWeapon.currentAmmo);
            Assert.That(restoredKit.CurrentGauge, Is.EqualTo(expectedGauge).Within(0.01f));
            Assert.IsTrue(restoredStats.hasTakenDamage);
            Assert.IsFalse(restoredStats.IsImmune, "Transient immunity must not transfer.");
            Assert.AreEqual(restoredInventory.BombCapacity, restoredInventory.Bombs,
                            "Next-stage entry refills bombs once.");

            Assert.IsTrue(restoredInventory.TryUseBomb());
            int bombsBeforeReload = restoredInventory.Bombs;
            int safeFlowId = safeFlow.GetInstanceID();
            InvokeButton("ReloadButton");
            yield return WaitFor(() => SceneManager.GetActiveScene().name == ValidationRuntimeContext.SafeSceneName &&
                                      FindFlow() != null && FindFlow().GetInstanceID() != safeFlowId &&
                                      FindFlow().Player != null && !ValidationRuntimeContext.HasLoadingRequest,
                                 12f, "same-stage safe-room reload");
            CombatValidationFlow reloadedSafeFlow = FindFlow();
            yield return WaitFor(() => reloadedSafeFlow.Player != null &&
                                      !ValidationRuntimeContext.HasLoadingRequest,
                                 8f, "safe-room reload overlay completion");
            Assert.AreEqual(bombsBeforeReload, reloadedSafeFlow.Player.GetComponent<PlayerInventory>().Bombs,
                            "Same-stage reload must not refill bombs.");

            InvokeButton("RestartButton");
            yield return WaitFor(() => SceneManager.GetActiveScene().name == ValidationRuntimeContext.CombatSceneName &&
                                      FindFlow()?.Player != null && FindFlow().State == CombatValidationFlow.FlowState.WorkshopIdle &&
                                      !ValidationRuntimeContext.HasLoadingRequest,
                                 12f, "restart to first validation scene");
            CombatValidationFlow restarted = FindFlow();
            Assert.IsTrue(restarted.SpawnBoss(0, false));
            PlayerStats freshStats = restarted.Player.GetComponent<PlayerStats>();
            PlayerInventory freshInventory = restarted.Player.GetComponent<PlayerInventory>();
            Assert.AreEqual(freshStats.maxHP, freshStats.currentHP);
            Assert.AreEqual(0, freshStats.currentArmor);
            Assert.AreEqual(0, freshInventory.Gold);
            Assert.IsFalse(freshStats.hasTakenDamage);
        }
    }

    [UnityTest]
    public IEnumerator DialogueAndSpellCancellationReleaseOnlyTheirPause()
    {
        CombatValidationFlow flow = FindFlow();
        yield return FinishIntro(flow, cancel: false);
        DialogueLine fixtureLine = new DialogueLine
        {
            speakerName = "TEST",
            position = CharacterPosition.Left,
            text = "fixture cancellation line"
        };
        TimeManager.PauseHandle foreignPause = TimeManager.Instance.AcquirePause(new object());
        flow.StartCoroutine(DialogueSystem.Instance.PlayDialogue(new[] { fixtureLine }));
        yield return WaitFor(() => TimeManager.Instance.IsGameplayPaused, 2f, "fixture conversation pause");
        DialogueSystem.Instance.enabled = false;
        yield return null;
        Assert.IsTrue(TimeManager.Instance.IsGameplayPaused, "Dialogue disable must preserve a foreign pause.");
        DialogueSystem.Instance.enabled = true;
        foreignPause.Dispose();
        Assert.IsFalse(TimeManager.Instance.IsGameplayPaused);

        flow.StartCoroutine(DialogueSystem.Instance.PlayDialogue(new[] { fixtureLine }));
        yield return WaitFor(() => TimeManager.Instance.IsGameplayPaused, 2f, "replacement conversation pause");
        DialogueSystem.Instance.CancelCurrentConversation();
        yield return null;
        Assert.IsFalse(TimeManager.Instance.IsGameplayPaused);

        flow.ActiveBoss.TakeDamage(Mathf.Max(1, flow.ActiveBoss.CurrentHP));
        yield return WaitFor(() => flow.ActiveBoss.IsSpellActive && GameDirector.Instance != null &&
                                  GameDirector.Instance.IsCutscenePlaying,
                             5f, "spell declaration start");
        GameDirector.Instance.CancelCurrentCutscene();
        yield return WaitFor(() => !GameDirector.Instance.IsCutscenePlaying, 5f, "spell cancellation");
        Assert.IsFalse(TimeManager.Instance.IsGameplayPaused);

        flow.StartCoroutine(GameDirector.Instance.PlaySpellCardCutscene(null, "fixture disable", 2f));
        yield return WaitFor(() => GameDirector.Instance.IsCutscenePlaying, 2f, "fixture spell presentation");
        GameDirector.Instance.enabled = false;
        yield return null;
        Assert.IsFalse(TimeManager.Instance.IsGameplayPaused);
        GameDirector.Instance.enabled = true;
        flow.StartCoroutine(GameDirector.Instance.PlaySpellCardCutscene(null, "fixture replacement", 2f));
        yield return WaitFor(() => GameDirector.Instance.IsCutscenePlaying, 2f, "replacement spell presentation");
        GameDirector.Instance.RequestSkip();
        yield return WaitFor(() => !GameDirector.Instance.IsCutscenePlaying, 2f, "replacement spell skip");
        Assert.IsFalse(TimeManager.Instance.IsGameplayPaused);
    }

    [UnityTest]
    public IEnumerator PlayerDeathGameOverRestartUnlocksFreshRun()
    {
        CombatValidationFlow flow = FindFlow();
        yield return FinishIntro(flow, cancel: false);
        PlayerStats stats = flow.Player.GetComponent<PlayerStats>();
        stats.TakeDamage(stats.maxHP + stats.maxArmor + 1);
        yield return WaitFor(() => stats.isDead && flow.State == CombatValidationFlow.FlowState.GameOver,
                             5f, "actual player death and game over");
        Assert.IsTrue(TimeManager.Instance.IsGameplayPaused);

        int defeatedFlowId = flow.GetInstanceID();
        InvokeButton("RestartButton");
        yield return WaitFor(() => SceneManager.GetActiveScene().name == ValidationRuntimeContext.CombatSceneName &&
                                  !ValidationRuntimeContext.HasLoadingRequest &&
                                  FindFlow() != null && FindFlow().GetInstanceID() != defeatedFlowId &&
                                  FindFlow().State == CombatValidationFlow.FlowState.WorkshopIdle && FindFlow().Player != null,
                             12f, "game-over restart");
        CombatValidationFlow restarted = FindFlow();
        Assert.IsTrue(restarted.SpawnBoss(0, false));
        PlayerStats fresh = restarted.Player.GetComponent<PlayerStats>();
        Assert.IsFalse(fresh.isDead);
        Assert.AreEqual(fresh.maxHP, fresh.currentHP);
        yield return FinishIntro(restarted, cancel: false);
        Assert.IsFalse(TimeManager.Instance.IsGameplayPaused);
    }

    [UnityTest]
    public IEnumerator CirnoAndDaiyouseiUseCommonDamageDeathCompletion()
    {
        CombatValidationFlow flow = FindFlow();
        yield return FinishIntro(flow, cancel: false);
        UnityEngine.Object.Destroy(flow.ActiveBoss.gameObject);
        yield return null;

        string[] prefabPaths =
        {
            "Assets/Prefabs/Bullet/Enemy/Cirno_0.prefab",
            "Assets/Prefabs/Enemy/Daiyousei_0.prefab"
        };
        foreach (string path in prefabPaths)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, path);
            GameObject instance = UnityEngine.Object.Instantiate(prefab, new Vector3(0f, 3f, 0f), Quaternion.identity);
            Boss boss = instance.GetComponent<Boss>();
            Assert.IsNotNull(boss);
            boss.maxHP = 1;
            boss.spellCards = Array.Empty<Boss.SpellCardEntry>();
            int started = 0;
            int completed = 0;
            boss.OnBossDeathStarted += () => started++;
            boss.OnBossDeath += () => completed++;
            yield return null;

            boss.TakeDamage(1);
            float deadline = Time.realtimeSinceStartup + 8f;
            while (!boss.IsDeathCompleted && Time.realtimeSinceStartup < deadline)
            {
                DialogueSystem.Instance?.OnSkipClicked();
                yield return null;
            }
            Assert.IsTrue(boss.IsDeathCompleted, path);
            Assert.AreEqual(1, started, path);
            Assert.AreEqual(1, completed, path);
            yield return null;
        }
    }

    [UnityTest]
    public IEnumerator WorkshopResetCancelsEncountersAndAllowsEveryRegisteredBoss()
    {
        CombatValidationFlow flow = FindFlow();
        yield return null;
        Assert.IsFalse(flow.SpawnBoss(0, true), "Duplicate summon must be rejected.");
        Assert.IsTrue(flow.ResetCombat());
        Assert.IsFalse(flow.ResetCombat(), "Duplicate reset must be rejected.");
        yield return WaitFor(() => flow.CanSpawnBoss, 5f, "initial reset");
        for (int index = 0; index < flow.BossOptionCount; index++)
        {
            int previousPlayerId = flow.Player.GetInstanceID();
            Assert.IsTrue(flow.SpawnBoss(index, true), flow.GetBossName(index));
            Assert.IsFalse(flow.SpawnBoss(index, true));
            yield return WaitFor(() => flow.State == CombatValidationFlow.FlowState.Fighting, 15f, "natural entrance with dialogue skipped");
            flow.Player.GetComponent<PlayerStats>().SetPersistentImmunity(PlayerStats.ImmunitySource.Debug, true);
            flow.ActiveBoss.TakeDamage(Mathf.Max(1, flow.ActiveBoss.CurrentHP));
            yield return null;
            Assert.IsTrue(flow.ResetCombat());
            yield return WaitFor(() => flow.CanSpawnBoss, 5f, "reset during combat or spell");
            Assert.IsNull(flow.ActiveBoss);
            Assert.IsNull(flow.ActivePortal);
            Assert.AreEqual(0, flow.PortalSpawnCount);
            Assert.AreEqual(0, ValidationRuntimeContext.BossRewardCount);
            Assert.AreNotEqual(previousPlayerId, flow.Player.GetInstanceID());
            Assert.IsFalse(TimeManager.Instance.IsGameplayPaused);
            Assert.IsTrue(flow.Player.GetComponent<PlayerController>().enabled);
            Assert.AreEqual(0, UnityEngine.Object.FindObjectsByType<EnemyBullet>(FindObjectsSortMode.None).Length);
            var globalLight = UnityEngine.Object.FindObjectsByType<UnityEngine.Rendering.Universal.Light2D>(FindObjectsSortMode.None)
                .First(light => light.lightType == UnityEngine.Rendering.Universal.Light2D.LightType.Global);
            Assert.That(globalLight.intensity, Is.EqualTo(1f).Within(0.01f), "Reset must restore the bright room.");
        }
        PlayerStats stats = flow.Player.GetComponent<PlayerStats>();
        stats.TakeDamage(stats.maxHP + stats.maxArmor + 1);
        yield return WaitFor(() => flow.State == CombatValidationFlow.FlowState.GameOver, 5f, "idle player death");
        Assert.IsTrue(flow.ResetCombat());
        yield return WaitFor(() => flow.CanSpawnBoss, 5f, "game-over reset");
        Assert.IsFalse(TimeManager.Instance.IsGameplayPaused);
        Assert.IsFalse(flow.Player.GetComponent<PlayerStats>().isDead);
    }

    [UnityTest]
    public IEnumerator ForestCoversBlockBodiesAndEveryProjectileModeThenRestoreOnReset()
    {
        CombatValidationFlow flow = FindFlow();
        yield return null; // SpawnBoss guards mutations made in its own frame.
        Assert.IsTrue(flow.ResetCombat());
        yield return WaitFor(() => flow.CanSpawnBoss, 5f, "forest idle reset");

        CoverObstacle[] covers = UnityEngine.Object.FindObjectsByType<CoverObstacle>(FindObjectsInactive.Include,
            FindObjectsSortMode.None).Where(cover => cover.gameObject.scene == flow.gameObject.scene).ToArray();
        Assert.AreEqual(3, covers.Length);
        Assert.IsTrue(covers.All(cover => cover.gameObject.activeSelf));
        CoverObstacle target = covers.OrderBy(cover => cover.transform.position.x).First();
        BoxCollider2D targetCollider = target.GetComponent<BoxCollider2D>();

        flow.Player.transform.position = target.transform.position + new Vector3(0f, 0.25f, 0f);
        Physics2D.SyncTransforms();
        yield return null;
        Assert.IsTrue(target.IsFaded, "Only the cover visuals should fade while the player is behind it.");
        Assert.IsTrue(targetCollider.enabled, "Fading must never disable the solid collider.");
        flow.Player.transform.position = target.transform.position + new Vector3(3f, 1f, 0f);
        Physics2D.SyncTransforms();
        yield return null;
        Assert.IsFalse(target.IsFaded);

        foreach (string moverLayer in new[] { "Player", "Enemy" })
        {
            GameObject mover = new GameObject("ForestCoverMover_" + moverLayer);
            mover.layer = LayerMask.NameToLayer(moverLayer);
            CircleCollider2D moverCollider = mover.AddComponent<CircleCollider2D>();
            moverCollider.radius = 0.25f;
            Rigidbody2D moverBody = mover.AddComponent<Rigidbody2D>();
            moverBody.gravityScale = 0f;
            moverBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            mover.transform.position = target.transform.position + Vector3.left * 2.5f;
            moverBody.linearVelocity = Vector2.right * 6f;
            Physics2D.SyncTransforms();
            for (int frame = 0; frame < 45; frame++) yield return new WaitForFixedUpdate();
            Assert.Less(mover.transform.position.x, targetCollider.bounds.min.x - moverCollider.radius + 0.04f,
                moverLayer + " body passed through solid forest cover.");
            UnityEngine.Object.Destroy(mover);
            yield return null;
        }

        GameObject playerBulletObject = new GameObject("ForestCoverPlayerBullet");
        playerBulletObject.layer = LayerMask.NameToLayer("Player_Bullet");
        CircleCollider2D playerBulletCollider = playerBulletObject.AddComponent<CircleCollider2D>();
        playerBulletCollider.isTrigger = true;
        Rigidbody2D playerBulletBody = playerBulletObject.AddComponent<Rigidbody2D>();
        playerBulletBody.gravityScale = 0f;
        playerBulletBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        playerBulletObject.transform.position = target.transform.position + Vector3.left * 2.5f;
        playerBulletObject.transform.rotation = Quaternion.identity;
        BulletController playerBullet = playerBulletObject.AddComponent<BulletController>();
        playerBullet.Init(8f, 3f, 1);
        Physics2D.SyncTransforms();
        yield return WaitFor(() => playerBullet == null, 2f, "player bullet stopped by forest cover");

        GameObject enemyBulletObject = new GameObject("ForestCoverEnemyBullet");
        enemyBulletObject.layer = LayerMask.NameToLayer("Enemy_Bullet");
        CircleCollider2D enemyBulletCollider = enemyBulletObject.AddComponent<CircleCollider2D>();
        enemyBulletCollider.isTrigger = true;
        Rigidbody2D enemyBulletBody = enemyBulletObject.AddComponent<Rigidbody2D>();
        enemyBulletBody.gravityScale = 0f;
        enemyBulletBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        // A live fixture template outside the arena exercises the real production pool.
        enemyBulletObject.transform.position = new Vector3(100f, 100f, 0f);
        enemyBulletObject.AddComponent<EnemyBullet>();
        GameObject previousBullet = null;
        uint previousActivation = 0;
        for (int mode = 0; mode < 4; mode++)
        {
            GameObject shot = BulletPool.Instance.Get(enemyBulletObject,
                target.transform.position + Vector3.left * 2.5f, Quaternion.identity);
            EnemyBullet enemyBullet = shot.GetComponent<EnemyBullet>();
            if (previousBullet != null)
            {
                Assert.AreSame(previousBullet, shot, "Cover collision must return a reusable pooled bullet.");
                Assert.AreNotEqual(previousActivation, enemyBullet.ActivationId);
                Assert.IsFalse(enemyBullet.ignoreWalls);
                Assert.IsNull(enemyBullet.homingTarget);
                Assert.AreEqual(Vector2.zero, shot.GetComponent<Rigidbody2D>().linearVelocity);
            }
            enemyBullet.maxBounces = mode >= 2 ? 5 : 0;
            enemyBullet.Init(mode == 1 || mode == 3, 10f);
            enemyBullet.homingTarget = flow.Player.transform;
            shot.GetComponent<Rigidbody2D>().linearVelocity = Vector2.right * 8f;
            Physics2D.SyncTransforms();
            yield return WaitFor(() => shot != null && !shot.activeSelf, 2f,
                "pooled enemy bullet stopped by cover, mode " + mode);
            previousBullet = shot;
            previousActivation = enemyBullet.ActivationId;
        }
        UnityEngine.Object.Destroy(previousBullet);
        UnityEngine.Object.Destroy(enemyBulletObject);

        Assert.IsTrue(flow.SpawnBoss(0, true));
        Assert.IsTrue(covers.All(cover => !cover.gameObject.activeSelf),
            "Every cover must be disabled before the boss encounter starts.");
        yield return null; // Reset is intentionally rejected in the spawn mutation frame.
        Assert.IsTrue(flow.ResetCombat());
        yield return WaitFor(() => flow.CanSpawnBoss, 5f, "forest cover restoration");
        Assert.IsTrue(covers.All(cover => cover != null && cover.gameObject.activeSelf));
    }

    private static IEnumerator FinishIntro(CombatValidationFlow flow, bool cancel)
    {
        float deadline = Time.realtimeSinceStartup + 15f;
        while (flow.ActiveBoss != null && !flow.ActiveBoss.IsEntranceComplete && Time.realtimeSinceStartup < deadline)
        {
            if (DialogueSystem.Instance != null && DialogueSystem.Instance.IsConversationActive)
            {
                if (cancel) DialogueSystem.Instance.CancelCurrentConversation();
                else DialogueSystem.Instance.OnSkipClicked();
            }
            yield return null;
        }
        Boss boss = flow != null ? flow.ActiveBoss : null;
        Assert.IsTrue(boss != null && boss.IsEntranceComplete,
            $"Rumia entrance did not finish. scene={SceneManager.GetActiveScene().name}, " +
            $"flow={(flow == null ? "null" : flow.State.ToString())}, boss={(boss == null ? "null" : boss.name)}, " +
            $"bossEnabled={(boss != null && boss.enabled)}, dialogue={DialogueSystem.Instance}, " +
            $"dialogueActive={(DialogueSystem.Instance != null && DialogueSystem.Instance.IsConversationActive)}, " +
            $"director={GameDirector.Instance}, time={TimeManager.Instance}, " +
            $"paused={(TimeManager.Instance != null && TimeManager.Instance.IsGameplayPaused)}, " +
            $"validation={ValidationRuntimeContext.IsActive}, loading={ValidationRuntimeContext.HasLoadingRequest}");
        yield return WaitFor(() => flow.State == CombatValidationFlow.FlowState.Fighting, 2f, "fighting state");
        Assert.IsTrue(flow.Player != null && PlayerLightController.Instance != null &&
                      PlayerLightController.Instance.transform.IsChildOf(flow.Player.transform),
                      "Rumia entry must bind the current player's light, not a previous scene's singleton.");
    }

    private static IEnumerator DefeatRumiaThroughDamage(Boss boss)
    {
        for (int spellIndex = 0; spellIndex < 2; spellIndex++)
        {
            boss.TakeDamage(Mathf.Max(1, boss.CurrentHP));
            yield return WaitFor(() => boss.IsSpellActive, 5f, $"spell {spellIndex} activation");
            while (GameDirector.Instance != null && GameDirector.Instance.IsCutscenePlaying)
            {
                GameDirector.Instance.RequestSkip();
                yield return null;
            }
            boss.TakeDamage(Mathf.Max(1, boss.CurrentSpellHP));
            if (spellIndex == 0)
                yield return WaitFor(() => !boss.IsSpellActive && !boss.IsDead, 5f, "normal phase two");
        }

        float deadline = Time.realtimeSinceStartup + 8f;
        while (!boss.IsDeathCompleted && Time.realtimeSinceStartup < deadline)
        {
            DialogueSystem.Instance?.OnSkipClicked();
            yield return null;
        }
        Assert.IsTrue(boss.IsDeathCompleted, "Actual damage path did not complete Rumia death.");
    }

    private static IEnumerator WaitFor(Func<bool> predicate, float timeout, string label)
    {
        float deadline = Time.realtimeSinceStartup + timeout;
        while (!predicate() && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.IsTrue(predicate(), $"Timed out waiting for {label}.");
    }

    private static CombatValidationFlow FindFlow()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        return UnityEngine.Object.FindObjectsByType<CombatValidationFlow>(FindObjectsSortMode.None)
            .FirstOrDefault(flow => flow != null && flow.gameObject.scene == activeScene);
    }

    private static void InvokeButton(string name)
    {
        GameObject buttonObject = GameObject.Find(name);
        Assert.IsNotNull(buttonObject, $"Missing navigation button: {name}");
        Button button = buttonObject.GetComponent<Button>();
        Assert.IsNotNull(button);
        button.onClick.Invoke();
    }
}
