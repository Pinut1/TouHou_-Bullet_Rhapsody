using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 퍽 시스템 자동 점검 (StageScene).
/// 1) 일반 전투방을 실제로 정리 → 선택창이 뜨고 시간이 멈추는지 → 고르면 퍽이 붙고 시간이 돌아오는지
/// 2) 퍽 10종을 모두 붙여 수치가 바뀌는지 (피해·연사·이속·최대 HP·관통·추가 탄)
/// 3) 실제로 쏴서 추가 탄·관통/분열/유도 값이 탄에 실리는지
/// 4) 다음 면으로 넘어가도 퍽이 유지되는지
/// 메뉴: Tools > Smoke Test > Perks / 배치: -executeMethod PerkSmokeTest.Run
/// 결과: Docs/Artifacts/perk_smoke.txt
/// </summary>
[InitializeOnLoad]
public static class PerkSmokeTest
{
    const string ScenePath  = "Assets/Scenes/StageScene.unity";
    const string ReportPath = "Docs/Artifacts/perk_smoke.txt";
    const string RunningKey = "PerkSmokeTest.Running";
    const string BatchKey   = "PerkSmokeTest.Batch";
    const BindingFlags Any  = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    static readonly List<string> log      = new List<string>();
    static readonly List<string> problems = new List<string>();
    static IEnumerator steps;
    static float waitUntil;
    static Func<bool> waitCond;
    static float condDeadline;
    static string condName;
    static bool isBatch;

    static PerkSmokeTest()
    {
        if (!SessionState.GetBool(RunningKey, false)) return;
        isBatch = SessionState.GetBool(BatchKey, false) || Environment.GetCommandLineArgs().Contains("-smokeQuit");
        Application.logMessageReceived += OnLog;
        if (EditorApplication.isPlaying) StartSteps();
        else EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    [MenuItem("Tools/Smoke Test/Perks")]
    public static void RunFromMenu() => Begin(false);

    public static void Run() => Begin(true);

    static void Begin(bool batch)
    {
        EditorSceneManager.OpenScene(ScenePath);
        new GameObject("GameData_SmokeTest").AddComponent<GameData>();
        SessionState.SetBool(RunningKey, true);
        SessionState.SetBool(BatchKey, batch);
        EditorApplication.EnterPlaymode();
    }

    static void OnLog(string message, string stackTrace, LogType type)
    {
        if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
        if (stackTrace != null && stackTrace.Contains("UnityEditor.Search")) return;
        problems.Add($"[{type}] {message}");
    }

    static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode) StartSteps();
    }

    static void StartSteps()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        log.Clear();
        problems.Clear();
        steps = Steps();
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        var player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
        if (player != null) player.isInvincible = true;
        if (DialogueSystem.Instance != null) DialogueSystem.Instance.OnSkipClicked();

        if (waitCond != null)
        {
            if (waitCond()) { log.Add($"  통과  {condName}"); waitCond = null; }
            else if (Time.realtimeSinceStartup > condDeadline)
            {
                problems.Add($"[시간 초과] {condName} (timeScale={Time.timeScale})");
                waitCond = null;
                Finish();
                return;
            }
            else return;
        }
        if (Time.realtimeSinceStartup < waitUntil) return;
        if (!steps.MoveNext()) Finish();
    }

    static object Wait(float s) { waitUntil = Time.realtimeSinceStartup + s; return null; }
    static object Until(string name, Func<bool> c, float t) { condName = name; waitCond = c; condDeadline = Time.realtimeSinceStartup + t; return null; }

    static void Check(string name, bool ok, string detail = "")
    {
        log.Add($"  {(ok ? "통과" : "실패")}  {name}{(detail.Length > 0 ? $"  ({detail})" : "")}");
        if (!ok) problems.Add($"[퍽] {name} {detail}");
    }

    static IEnumerator Steps()
    {
        log.Add("퍽 시스템 자동 점검");
        Check("퍽 에셋 20종 로드", PlayerPerks.All.Length == 20, $"{PlayerPerks.All.Length}종");

        yield return Until("1면 맵 생성", () => StageManager.Instance != null && StageManager.Instance.CurrentRooms.Count > 0
            && UnityEngine.Object.FindFirstObjectByType<PlayerController>() != null && PlayerPerks.Instance != null, 60f);
        yield return Wait(1f);

        // 1) 일반 전투방 하나를 실제로 정리
        var room = StageManager.Instance.CurrentRooms.FirstOrDefault(r => r.RoomType == RoomType.Normal && r.Controller != null);
        log.Add("  방 구성: " + string.Join(", ", StageManager.Instance.CurrentRooms.GroupBy(r => r.RoomType).Select(g => $"{g.Key} {g.Count()}")));
        if (room == null) { problems.Add("[퍽] 일반 전투방 없음"); yield break; }
        var playerGo = UnityEngine.Object.FindFirstObjectByType<PlayerController>().gameObject;
        playerGo.transform.position = room.Controller.transform.position;
        yield return Until("전투방 진입 → 적 등장", () => Enemies(room.Controller).Count > 0, 15f);
        foreach (var enemy in Enemies(room.Controller)) if (enemy != null) UnityEngine.Object.Destroy(enemy.gameObject);
        yield return Until("방 정리 → 퍽 선택창 표시", () => PerkChoiceUI.IsOpen, 10f);
        Check("선택창이 떠 있는 동안 시간 정지", Time.timeScale == 0f, $"timeScale={Time.timeScale}");
        if (Environment.GetCommandLineArgs().Contains("-perkShot"))
        {
            // 창 모드에서는 Game View를 그대로 캡처 (오버레이 UI 포함), 배치 모드에서는 카메라 렌더로 대체
            if (Application.isBatchMode)
            {
                var changed = ToCameraCanvases();
                yield return Wait(0.5f);   // 캔버스가 새 모드로 다시 그려질 시간
                Screenshot("Docs/Artifacts/perk_choice.png");
                foreach (var canvas in changed) canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }
            else ScreenCapture.CaptureScreenshot("Docs/Artifacts/perk_choice.png");
            yield return Wait(1.5f);
        }
        Check("선택지 3장, 서로 다름", PerkChoiceUI.CurrentChoices.Count == 3 && PerkChoiceUI.CurrentChoices.Distinct().Count() == 3,
            string.Join(", ", PerkChoiceUI.CurrentChoices.Select(p => p.displayName)));
        var picked = PerkChoiceUI.CurrentChoices[0];
        PerkChoiceUI.ChooseForTest(0);
        yield return Wait(0.5f);
        Check("고른 퍽 보유", PlayerPerks.Instance.StacksOf(picked) == 1, picked.displayName);
        Check("고른 뒤 시간 복귀", !PerkChoiceUI.IsOpen && Time.timeScale > 0f, $"timeScale={Time.timeScale}");
        Check("런 데이터에 기록", GameData.Instance.ownedPerkIds.Contains(picked.name));

        // 2) 나머지 퍽을 모두 붙여 수치 확인
        var perks = PlayerPerks.Instance;
        var stats = playerGo.GetComponent<PlayerStats>();
        var pc = playerGo.GetComponent<PlayerController>();
        int hpBefore = stats.maxHP;
        foreach (var perk in PlayerPerks.All) if (perks.StacksOf(perk) == 0) perks.Add(perk);
        // 여분의 하트를 처음에 골랐다면 이미 반영돼 있다
        // 20종을 1개씩 가진 상태의 기대값 (태그 수: 화력 6, 탄막 6, 기동 4, 생존 4, 사냥 4 → 모든 태그 2·4 시너지 발동)
        Check("태그 수 (화력 6·탄막 6·기동 4·생존 4·사냥 4)", perks.TagCount(PerkTag.Firepower) == 6 && perks.TagCount(PerkTag.Barrage) == 6
            && perks.TagCount(PerkTag.Mobility) == 4 && perks.TagCount(PerkTag.Survival) == 4 && perks.TagCount(PerkTag.Hunt) == 4);
        Check("최대 체력 +2 (퍽 1 + 생존 시너지 1)", stats.maxHP == 5 + PermanentData.GetMaxHPBonus() + 2, $"{hpBefore} → {stats.maxHP}");
        // 강화 +20%, 확산 -10%, 저격 +35%, 화력 시너지 +10% +15% → +70%
        Check("피해 배율 +70%", Mathf.Approximately(PlayerPerks.Scale(10f, StatType.DamagePercent), 17f), $"10 → {PlayerPerks.Scale(10f, StatType.DamagePercent):0.##}");
        Check("이동 속도 +20% (퍽 10% + 기동 시너지 10%)", Mathf.Approximately(PlayerPerks.Scale(pc.moveSpeed, StatType.MoveSpeedPercent), pc.moveSpeed * 1.2f));
        Check("관통 2 (퍽 1 + 탄막 시너지 1) · 추가 탄 2 · 분열 2", PlayerPerks.Count(StatType.Pierce) == 2 && PlayerPerks.Count(StatType.ExtraShots) == 2 && PlayerPerks.Count(StatType.Split) == 2);

        // 트리거형
        var time = TimeManager.Instance;
        if (time != null)
        {
            time.currentGauge = 0f;
            RunEvents.RaiseEnemyKilled(playerGo.transform.position + new Vector3(50f, 50f));
            Check("처치 → 게이지 +13 (호흡 8 + 사냥 시너지 5)", Mathf.Approximately(time.currentGauge, 13f), $"{time.currentGauge}");
        }
        var inventoryGold = playerGo.GetComponent<PlayerInventory>();
        int goldBefore = inventoryGold.gold;
        stats.currentHP = 1;
        RunEvents.RaiseRoomCleared();
        Check("방 정리 → 골드 +5, 체력 +1", inventoryGold.gold == goldBefore + 5 && stats.currentHP == 2, $"골드 {goldBefore}→{inventoryGold.gold}, 체력 {stats.currentHP}");
        float dmgBefore = perks.Get(StatType.DamagePercent);
        RunEvents.RaiseRolled();
        Check("구르기 → 1.5초간 피해 +40%", Mathf.Approximately(perks.Get(StatType.DamagePercent), dmgBefore + 0.4f));
        Check("피격 탄 소거 반경 4.5 (결계 2.5 + 생존 시너지 2)", Mathf.Approximately(perks.Get(StatType.HitClearRadius), 4.5f));

        // 3) 실제 사격: 추가 탄 수와 탄에 실린 퍽 값
        var weapon = playerGo.GetComponentInChildren<WeaponController>();
        var inventory = playerGo.GetComponentInChildren<WeaponInventory>();
        var before = new HashSet<BulletController>(UnityEngine.Object.FindObjectsByType<BulletController>(FindObjectsSortMode.None));
        typeof(WeaponController).GetMethod("FireBullet", Any).Invoke(weapon, new object[] { inventory.currentWeapon, 0f });
        var shot = UnityEngine.Object.FindObjectsByType<BulletController>(FindObjectsSortMode.None).Where(b => !before.Contains(b)).ToList();
        Check("한 번에 3발 (기본 1 + 확산 2)", shot.Count == 3, $"{shot.Count}발");
        if (shot.Count > 0)
        {
            var b = shot[0];
            Check("탄에 관통·분열·유도 적용", Get<int>(b, "pierceLeft") == 2 && Get<int>(b, "splitCount") == 2 && Get<float>(b, "homing") > 0f);
        }

        Check("장탄 +50%", WeaponController.MaxAmmo(inventory.currentWeapon) == Mathf.RoundToInt(inventory.currentWeapon.maxAmmo * 1.5f),
            $"{inventory.currentWeapon.maxAmmo} → {WeaponController.MaxAmmo(inventory.currentWeapon)}");

        // 4) 다음 면으로 넘어가도 유지
        int owned = perks.Stacks.Values.Sum();
        // 보스 격파와 같은 경로로 면 번호를 올린 뒤 다음 면으로
        StageManager.Instance.OnBossCleared();
        StageManager.Instance.LoadNextStage();
        yield return Until("2면 로드", () => StageManager.Instance != null && StageManager.Instance.currentStage == 2
            && PlayerPerks.Instance != null && PlayerPerks.Instance != perks, 60f);
        yield return Wait(1f);
        Check("다음 면에서도 퍽 유지", PlayerPerks.Instance.Stacks.Values.Sum() == owned, $"{owned}개");
        var stats2 = UnityEngine.Object.FindFirstObjectByType<PlayerStats>();
        Check("다음 면 최대 체력에 퍽 반영", stats2.maxHP == stats.maxHP, $"{stats2.maxHP}");
    }

    // 오버레이 UI까지 담으려고 캔버스를 잠시 카메라 모드로 돌려 한 장 찍는다 (배치 모드용)
    static List<Canvas> ToCameraCanvases()
    {
        var changed = new List<Canvas>();
        foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = Camera.main;
            canvas.planeDistance = 1f;
            canvas.sortingLayerName = SortingLayer.layers[SortingLayer.layers.Length - 1].name; // 맨 위 레이어
            changed.Add(canvas);
        }
        Canvas.ForceUpdateCanvases();
        return changed;
    }

    static void Screenshot(string path)
    {
        var cam = Camera.main;
        Canvas.ForceUpdateCanvases();
        var rt = new RenderTexture(1280, 720, 24);
        cam.targetTexture = rt;
        cam.Render();
        cam.targetTexture = null;
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        RenderTexture.active = null;
        File.WriteAllBytes(path, tex.EncodeToPNG());
    }

    static List<Enemy> Enemies(RoomController room) => (List<Enemy>)typeof(RoomController).GetField("enemies", Any).GetValue(room);

    static T Get<T>(object target, string field) => (T)target.GetType().GetField(field, Any).GetValue(target);

    static void Finish()
    {
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= OnLog;
        SessionState.EraseBool(RunningKey);
        log.Add(problems.Count == 0 ? "결과: 통과 (오류·예외 0건)" : $"결과: 문제 {problems.Count}건");
        log.AddRange(problems.Distinct().Select(p => "  " + p));
        Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
        File.WriteAllLines(ReportPath, log);
        Debug.Log("[PerkSmokeTest]\n" + string.Join("\n", log));
        if (isBatch) EditorApplication.Exit(problems.Count == 0 ? 0 : 1);
        else EditorApplication.ExitPlaymode();
    }
}
