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
/// 치르노 보스전 자동 점검 — Docs/TEST_PLAN_M0.md의 T1(스펠 전환 중첩)·T2(탄 풀 오염)·T3(DebugScene NRE) 대응.
/// DebugScene에서 치르노를 소환해 노멀 패턴 도중 HP를 깎고, 스펠카드 2장을 깬 뒤 격파까지 진행한다.
/// 같은 흐름으로 메이링(3면)도 점검한다.
/// 메뉴: Tools > Smoke Test > Cirno · Meiling / 배치: -executeMethod CirnoSmokeTest.Run · CirnoSmokeTest.RunMeiling
/// 결과: Docs/Artifacts/cirno_smoke.txt · meiling_smoke.txt
/// </summary>
[InitializeOnLoad]
public static class CirnoSmokeTest
{
    const string RunningKey = "CirnoSmokeTest.Running";
    const string BatchKey   = "CirnoSmokeTest.Batch";
    const string BossKey    = "CirnoSmokeTest.Boss";

    // 플레이 모드 진입 시 도메인 리로드로 정적 상태가 사라지므로, 리로드 뒤에 다시 이어 붙인다
    static CirnoSmokeTest()
    {
        if (!SessionState.GetBool(RunningKey, false)) return;
        isBatch = SessionState.GetBool(BatchKey, false);
        Application.logMessageReceived += OnLog;
        if (EditorApplication.isPlaying) StartSteps();
        else EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    const string ScenePath  = "Assets/Scenes/DebugScene.unity";
    // BossRegistry.storyBosses 순서: 0 루미아, 1 치르노, 2 메이링
    static readonly (string name, string report)[] Bosses = { ("", ""), ("치르노", "Docs/Artifacts/cirno_smoke.txt"), ("메이링", "Docs/Artifacts/meiling_smoke.txt") };
    static int BossIndex => SessionState.GetInt(BossKey, 1);
    static string ReportPath => Bosses[BossIndex].report;
    const BindingFlags Any  = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    static readonly List<string> log      = new List<string>();
    static readonly List<string> problems = new List<string>();
    static IEnumerator steps;
    static float waitUntil;
    static Func<bool> waitCond;
    static float condDeadline;
    static string condName;
    static bool isBatch;

    [MenuItem("Tools/Smoke Test/Cirno")]
    public static void RunFromMenu() => Begin(false, 1);

    [MenuItem("Tools/Smoke Test/Meiling")]
    public static void RunMeilingFromMenu() => Begin(false, 2);

    public static void Run() => Begin(true, 1);
    public static void RunMeiling() => Begin(true, 2);

    static void Begin(bool batch, int bossIndex)
    {
        SessionState.SetInt(BossKey, bossIndex);
        isBatch = batch;
        log.Clear();
        problems.Clear();
        EditorSceneManager.OpenScene(ScenePath);
        SessionState.SetBool(RunningKey, true);
        SessionState.SetBool(BatchKey, batch);
        EditorApplication.EnterPlaymode();
    }

    static void OnLog(string message, string stackTrace, LogType type)
    {
        if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
        if (stackTrace != null && stackTrace.Contains("UnityEditor.Search")) return; // 에디터 검색 인덱싱 오류는 게임과 무관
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
        if (waitCond != null)
        {
            if (waitCond())
            {
                log.Add($"  통과  {condName}  (게임 시간 {Time.time:0.0}s)");
                waitCond = null;
            }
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

        // 대사는 스킵 버튼과 같은 경로로 넘긴다
        if (DialogueSystem.Instance != null) DialogueSystem.Instance.OnSkipClicked();

        if (!steps.MoveNext()) Finish();
    }

    static object Wait(float seconds)
    {
        waitUntil = Time.realtimeSinceStartup + seconds;
        return null;
    }

    static object Until(string name, Func<bool> condition, float timeout)
    {
        condName = name;
        waitCond = condition;
        condDeadline = Time.realtimeSinceStartup + timeout;
        return null;
    }

    static IEnumerator Steps()
    {
        string bossName = Bosses[BossIndex].name;
        log.Add($"{bossName} 보스전 자동 점검");
        var spawner = UnityEngine.Object.FindFirstObjectByType<DebugBossSpawner>();
        if (spawner == null) { problems.Add("DebugBossSpawner 없음"); yield break; }
        yield return Wait(2f);

        Set(spawner, "_bossIndex", BossIndex);
        Call(spawner, "SpawnBoss");
        Boss boss = null;
        Func<Boss> find = BossIndex == 2 ? () => UnityEngine.Object.FindFirstObjectByType<Boss_Meiling>() : () => UnityEngine.Object.FindFirstObjectByType<Boss_Cirno>();
        yield return Until($"{bossName} 소환", () => (boss = find()) != null, 10f);
        if (boss == null) yield break;

        int deaths = 0;
        boss.OnBossDeath += () => deaths++;

        yield return Until("등장·대사 후 노멀 패턴 시작", () => Get<bool>(boss, "isExecutingPattern"), 40f);

        // T1: 노멀 패턴이 한창일 때 노멀 HP를 0으로
        yield return Wait(0.4f);
        boss.TakeDamage(boss.CurrentHP);
        yield return Until("T1 스펠카드 0 시작 (멈추지 않음)", () => boss.IsSpellActive && Get<int>(boss, "currentSpellIndex") == 0, 15f);
        yield return Until("T1 스펠카드 0 선언 컷신 종료", () => GameDirector.Instance == null || !GameDirector.Instance.IsCutscenePlaying, 15f);
        yield return Wait(3f);
        CheckPool("스펠카드 0 진행 중");

        boss.TakeDamage(boss.CurrentSpellHP);
        yield return Until("스펠카드 0 격파 → 노멀 2구간", () => !boss.IsSpellActive && Get<bool>(boss, "isExecutingPattern"), 20f);
        yield return Wait(2f);
        CheckPool("노멀 2구간");

        boss.TakeDamage(boss.CurrentHP);
        yield return Until("T1 스펠카드 1 시작 (멈추지 않음)", () => boss.IsSpellActive && Get<int>(boss, "currentSpellIndex") == 1, 15f);
        yield return Until("T1 스펠카드 1 선언 컷신 종료", () => GameDirector.Instance == null || !GameDirector.Instance.IsCutscenePlaying, 15f);
        // 치르노 스펠 1은 고리(약 3.6초) 뒤 레이저 경고 0.9초 → 레이저까지 보도록 6초 기다린다
        yield return Wait(6f);
        CheckPool("스펠카드 1 진행 중");

        boss.TakeDamage(boss.CurrentSpellHP);
        yield return Until("격파", () => boss == null || boss.IsDead, 20f);
        yield return Wait(6f);
        log.Add($"  OnBossDeath 호출 {deaths}회");
        if (deaths != 1) problems.Add($"[격파] OnBossDeath가 {deaths}회 호출됨 (1회여야 함)");
        CheckPool("격파 후");
    }

    // T2: 반환된 탄이 화면에 남아 있거나, 같은 탄이 풀 큐에 두 번 들어가면 풀 오염
    static void CheckPool(string when)
    {
        var bullets = Resources.FindObjectsOfTypeAll<EnemyBullet>().Where(b => b.gameObject.scene.IsValid()).ToList();
        int active = bullets.Count(b => b.gameObject.activeInHierarchy);
        int returnedButActive = bullets.Count(b => b.gameObject.activeInHierarchy && Get<bool>(b, "_isPooled"));

        int duplicates = 0;
        var pool = BulletPool.Instance;
        var queues = pool.GetType().GetField("_pools", Any)?.GetValue(pool) as Dictionary<GameObject, Queue<GameObject>>;
        if (queues != null)
            foreach (var queue in queues.Values)
                duplicates += queue.Count - queue.Distinct().Count();

        log.Add($"  풀 점검 [{when}] 활성 탄 {active} · 반환됐는데 활성 {returnedButActive} · 큐 중복 {duplicates}");
        if (returnedButActive > 0 || duplicates > 0)
            problems.Add($"[T2] {when}: 풀 오염 (반환됐는데 활성 {returnedButActive}, 큐 중복 {duplicates})");
    }

    static void Finish()
    {
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= OnLog;
        SessionState.EraseBool(RunningKey);

        log.Add(problems.Count == 0 ? "결과: 통과 (오류·예외 0건)" : $"결과: 문제 {problems.Count}건");
        log.AddRange(problems.Select(p => "  " + p));
        Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
        File.WriteAllLines(ReportPath, log);
        Debug.Log("[CirnoSmokeTest]\n" + string.Join("\n", log));

        if (isBatch) EditorApplication.Exit(problems.Count == 0 ? 0 : 1);
        else EditorApplication.ExitPlaymode();
    }

    static T Get<T>(object target, string field) => (T)target.GetType().GetField(field, Any | BindingFlags.FlattenHierarchy).GetValue(target);

    static void Set(object target, string field, object value) => target.GetType().GetField(field, Any).SetValue(target, value);

    static void Call(object target, string method) => target.GetType().GetMethod(method, Any).Invoke(target, null);
}
