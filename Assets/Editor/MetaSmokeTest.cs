using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 메타 성장 자동 점검 (StageScene). 세이브 슬롯 2번의 값을 백업 → 점검용 레벨로 바꿔 점검 → 원래 값으로 되돌린다.
/// 시작 퍽 2개 · 선택지 4장 · 다시 뽑기 2회 · 희귀 가중치 · 조각으로 강화 구매를 확인한다.
/// 메뉴: Tools > Smoke Test > Meta Progression / 배치: -executeMethod MetaSmokeTest.Run
/// 결과: Docs/Artifacts/meta_smoke.txt
/// </summary>
[InitializeOnLoad]
public static class MetaSmokeTest
{
    const string ScenePath  = "Assets/Scenes/StageScene.unity";
    const string ReportPath = "Docs/Artifacts/meta_smoke.txt";
    const string RunningKey = "MetaSmokeTest.Running";
    const string BatchKey   = "MetaSmokeTest.Batch";
    const string BackupKey  = "MetaSmokeTest.Backup";
    const int TestSlot = 2;

    static readonly PermanentData.UpgradeType[] Types = (PermanentData.UpgradeType[])Enum.GetValues(typeof(PermanentData.UpgradeType));
    static readonly List<string> log      = new List<string>();
    static readonly List<string> problems = new List<string>();
    static IEnumerator steps;
    static float waitUntil;
    static Func<bool> waitCond;
    static float condDeadline;
    static string condName;
    static bool isBatch;

    static MetaSmokeTest()
    {
        if (!SessionState.GetBool(RunningKey, false)) return;
        // 도메인 리로드로 슬롯 선택이 0으로 돌아가므로, 씬 오브젝트가 깨어나기 전에 다시 지정
        PermanentData.SetSlot(TestSlot);
        isBatch = SessionState.GetBool(BatchKey, false);
        Application.logMessageReceived += OnLog;
        if (EditorApplication.isPlaying) StartSteps();
        else EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    [MenuItem("Tools/Smoke Test/Meta Progression")]
    public static void RunFromMenu() => Begin(false);

    public static void Run() => Begin(true);

    static void Begin(bool batch)
    {
        EditorSceneManager.OpenScene(ScenePath);
        PermanentData.SetSlot(TestSlot);
        // 원래 값 백업 (레벨 7종 + 조각)
        SessionState.SetString(BackupKey, string.Join(",", Types.Select(t => PermanentData.GetUpgrade(t))) + "," + PermanentData.LoadShards());
        PermanentData.SetUpgradeLevelForTest(PermanentData.UpgradeType.StartPerk, 2);
        PermanentData.SetUpgradeLevelForTest(PermanentData.UpgradeType.ExtraChoice, 1);
        PermanentData.SetUpgradeLevelForTest(PermanentData.UpgradeType.Reroll, 2);
        PermanentData.SetUpgradeLevelForTest(PermanentData.UpgradeType.RareChance, 3);
        PlayerPrefs.Save();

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
                problems.Add($"[시간 초과] {condName}");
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
        if (!ok) problems.Add($"[메타] {name} {detail}");
    }

    static IEnumerator Steps()
    {
        log.Add($"메타 성장 자동 점검 (슬롯 {TestSlot}, 점검 후 원래 값 복원)");
        yield return Until("1면 맵 생성", () => StageManager.Instance != null && StageManager.Instance.CurrentRooms.Count > 0
            && UnityEngine.Object.FindFirstObjectByType<PlayerController>() != null && PlayerPerks.Instance != null, 60f);
        yield return Wait(1f);

        var perks = PlayerPerks.Instance;
        Check("시작 퍽 2개 지급", perks.Stacks.Values.Sum() == 2, string.Join(", ", perks.Stacks.Keys.Select(p => p.displayName)));
        Check("시작 퍽은 일반·체력 무관", perks.Stacks.Keys.All(p => p.rarity == PerkRarity.Common && p.modifiers.All(m => m.stat != StatType.MaxHP)));
        Check("희귀 가중치 1.0 (기본 0.4 + 레벨 3 × 0.2)", Mathf.Approximately(PermanentData.GetRareWeight(), 1f));

        // 일반 전투방 정리 → 4장 → 다시 뽑기
        var room = StageManager.Instance.CurrentRooms.FirstOrDefault(r => r.RoomType == RoomType.Normal && r.Controller != null);
        UnityEngine.Object.FindFirstObjectByType<PlayerController>().transform.position = room.Controller.transform.position;
        var enemiesField = typeof(RoomController).GetField("enemies", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        yield return Until("전투방 진입 → 적 등장", () => ((List<Enemy>)enemiesField.GetValue(room.Controller)).Count > 0, 15f);
        foreach (var enemy in (List<Enemy>)enemiesField.GetValue(room.Controller)) if (enemy != null) UnityEngine.Object.Destroy(enemy.gameObject);
        yield return Until("방 정리 → 선택창", () => PerkChoiceUI.IsOpen, 10f);
        Check("선택지 4장", PerkChoiceUI.CurrentChoices.Count == 4, string.Join(", ", PerkChoiceUI.CurrentChoices.Select(p => p.displayName)));
        bool shots = Environment.GetCommandLineArgs().Contains("-perkShot");
        if (shots)
        {
            var changed = SmokeShot.ToCamera();
            yield return Wait(0.5f);
            SmokeShot.Capture("Docs/Artifacts/perk_choice_4.png");
            SmokeShot.Restore(changed);
        }
        Check("다시 뽑기 2회", GameData.Instance.RerollsLeft == 2);
        Check("다시 뽑기 성공 → 1회 남음, 여전히 4장", PerkChoiceUI.Reroll() && GameData.Instance.RerollsLeft == 1 && PerkChoiceUI.CurrentChoices.Count == 4);
        PerkChoiceUI.ChooseForTest(0);
        yield return Wait(0.3f);
        Check("고른 뒤 퍽 3개 · 시간 복귀", perks.Stacks.Values.Sum() == 3 && Time.timeScale > 0f);

        // 조각으로 강화 구매 (다시 뽑기 2→3, 비용 40) · 최대 레벨은 구매 불가
        GameData.Instance.shards = 100;
        bool bought = MetaUpgradeUI.BuyForTest(4);
        Check("다시 뽑기 Lv.3 구매 (조각 100 → 60)", bought && PermanentData.GetUpgrade(PermanentData.UpgradeType.Reroll) == 3 && GameData.Instance.shards == 60,
            $"조각 {GameData.Instance.shards}");
        bool boughtMax = MetaUpgradeUI.BuyForTest(5);
        Check("최대 레벨(선택지 4장)은 구매 불가", !boughtMax && GameData.Instance.shards == 60);
        if (shots)
        {
            MetaUpgradeUI.Toggle();
            var changed = SmokeShot.ToCamera();
            yield return Wait(0.5f);
            SmokeShot.Capture("Docs/Artifacts/meta_upgrade.png");
            SmokeShot.Restore(changed);
            MetaUpgradeUI.Close();
        }
    }

    static void Finish()
    {
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= OnLog;
        SessionState.EraseBool(RunningKey);

        // 슬롯 2 원래 값 복원
        var backup = SessionState.GetString(BackupKey, "").Split(',');
        if (backup.Length == Types.Length + 1)
        {
            for (int i = 0; i < Types.Length; i++) PermanentData.SetUpgradeLevelForTest(Types[i], int.Parse(backup[i]));
            PermanentData.SaveShards(int.Parse(backup[Types.Length]));
            PlayerPrefs.Save();
            log.Add("  슬롯 2 값 복원 완료");
        }
        PermanentData.SetSlot(0);

        log.Add(problems.Count == 0 ? "결과: 통과 (오류·예외 0건)" : $"결과: 문제 {problems.Count}건");
        log.AddRange(problems.Distinct().Select(p => "  " + p));
        Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
        File.WriteAllLines(ReportPath, log);
        Debug.Log("[MetaSmokeTest]\n" + string.Join("\n", log));
        if (isBatch) EditorApplication.Exit(problems.Count == 0 ? 0 : 1);
        else EditorApplication.ExitPlaymode();
    }
}
