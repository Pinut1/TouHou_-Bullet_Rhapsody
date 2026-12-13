using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 데모 전체 흐름 자동 점검 — StageScene 1면 루미아 → 2면 치르노 → 3면 메이링 → 런 클리어 결산 (면 사이는 포탈).
/// 플레이어를 무적으로 두고 보스방으로 옮긴 뒤, 보스 HP를 단계별로 깎아 실제 스테이지 전환 경로를 탄다.
/// 메뉴: Tools > Smoke Test > Stage Flow / 배치: -executeMethod StageFlowSmokeTest.Run
/// 결과: Docs/Artifacts/stage_flow_smoke.txt
/// </summary>
[InitializeOnLoad]
public static class StageFlowSmokeTest
{
    const string ScenePath  = "Assets/Scenes/StageScene.unity";
    const string ReportPath = "Docs/Artifacts/stage_flow_smoke.txt";
    const string RunningKey = "StageFlowSmokeTest.Running";
    const string BatchKey   = "StageFlowSmokeTest.Batch";

    static readonly List<string> log      = new List<string>();
    static readonly List<string> problems = new List<string>();
    static IEnumerator steps;
    static float waitUntil;
    static Func<bool> waitCond;
    static float condDeadline;
    static string condName;
    static bool isBatch;
    static int runClears;

    /// <summary>점검 시작·종료 시점 (화면 녹화 등 외부 도구가 붙는 자리)</summary>
    public static event Action Started;
    public static event Action Finishing;

    // -smokeSlow: 패턴을 눈으로 볼 수 있게 단계마다 더 오래 기다린다 / -smokeQuit: 창 모드에서도 끝나면 에디터 종료
    static bool HasArg(string arg) => Environment.GetCommandLineArgs().Contains(arg);
    static float PhaseSeconds => HasArg("-smokeSlow") ? 5f : 1.5f;

    // 플레이 모드 진입 시 도메인 리로드로 정적 상태가 사라지므로, 리로드 뒤에 다시 이어 붙인다
    static StageFlowSmokeTest()
    {
        if (!SessionState.GetBool(RunningKey, false)) return;
        isBatch = SessionState.GetBool(BatchKey, false) || HasArg("-smokeQuit");
        Application.logMessageReceived += OnLog;
        if (EditorApplication.isPlaying) StartSteps();
        else EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    [MenuItem("Tools/Smoke Test/Stage Flow")]
    public static void RunFromMenu() => Begin(false);

    public static void Run() => Begin(true);

    static void Begin(bool batch)
    {
        EditorSceneManager.OpenScene(ScenePath);
        // MainMenu를 거치지 않으므로 런 데이터를 씬에 임시로 넣는다 (씬은 저장하지 않음)
        new GameObject("GameData_SmokeTest").AddComponent<GameData>();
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
        runClears = 0;
        StageManager.OnRunCleared += CountRunClear;
        steps = Steps();
        EditorApplication.update += Tick;
        Started?.Invoke();
    }

    static void CountRunClear() => runClears++;

    static void Tick()
    {
        // 점검 중에는 플레이어 무적, 대사는 스킵 버튼과 같은 경로로 넘긴다
        var player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
        if (player != null) player.isInvincible = true;
        if (DialogueSystem.Instance != null) DialogueSystem.Instance.OnSkipClicked();

        if (waitCond != null)
        {
            if (waitCond())
            {
                log.Add($"  통과  {condName}  (실시간 {Time.realtimeSinceStartup:0}s)");
                waitCond = null;
            }
            else if (Time.realtimeSinceStartup > condDeadline)
            {
                problems.Add($"[시간 초과] {condName} (timeScale={Time.timeScale}, fixedDeltaTime={Time.fixedDeltaTime})");
                waitCond = null;
                Finish();
                return;
            }
            else return;
        }
        if (Time.realtimeSinceStartup < waitUntil) return;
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
        log.Add("데모 흐름 자동 점검 (1면 → 2면 → 3면 → 결산)");
        for (int stage = 1; stage <= 3; stage++)
        {
            int expected = stage;
            yield return Until($"{stage}면 맵 생성", () => StageManager.Instance != null && StageManager.Instance.currentStage == expected
                && StageManager.Instance.CurrentRooms.Count > 0 && UnityEngine.Object.FindFirstObjectByType<PlayerController>() != null, 60f);
            yield return Wait(1f);

            var bossRoom = StageManager.Instance.GetRoomByType(RoomType.Boss);
            if (bossRoom == null || bossRoom.Controller == null) { problems.Add($"[{stage}면] 보스방 없음"); yield break; }
            UnityEngine.Object.FindFirstObjectByType<PlayerController>().transform.position = bossRoom.Controller.transform.position;

            Boss boss = null;
            yield return Until($"{stage}면 보스 등장", () => (boss = UnityEngine.Object.FindFirstObjectByType<Boss>()) != null, 20f);
            if (boss == null) yield break;
            log.Add($"  {stage}면 보스: {boss.GetType().Name}");
            if (stage == 2 && !(boss is Boss_Cirno)) problems.Add($"[2면] 치르노가 아닌 {boss.GetType().Name} 등장");
            if (stage == 3 && !(boss is Boss_Meiling)) problems.Add($"[3면] 메이링이 아닌 {boss.GetType().Name} 등장");

            // 노멀 → 스펠카드 → … 순서대로 HP를 깎아 격파까지
            // 컷신 도중이 아니라 패턴이 실제로 돌고 있을 때만 깎는다 (플레이어가 실제로 맞힐 수 있는 순간)
            var executing = typeof(Boss).GetField("isExecutingPattern", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            for (int hit = 0; hit < 12 && !boss.IsDead; hit++)
            {
                Boss b = boss;
                yield return Until($"{stage}면 패턴 진행 ({hit + 1})", () => b == null || b.IsDead || Running(b, executing), 30f);
                yield return Wait(PhaseSeconds);
                if (boss == null || boss.IsDead) break;
                boss.TakeDamage(boss.IsSpellActive ? boss.CurrentSpellHP : boss.CurrentHP);
            }
            yield return Until($"{stage}면 보스 격파", () => boss == null || boss.IsDead, 30f);

            BossPortal portal = null;
            yield return Until($"{stage}면 포탈 생성", () => (portal = UnityEngine.Object.FindFirstObjectByType<BossPortal>()) != null, 30f);
            if (portal == null) yield break;
            yield return Wait(1.5f);
            // 포탈이 플레이어 위치에 생기면 이미 진입해 다음 면으로 넘어갔을 수 있다
            if (portal != null)
                UnityEngine.Object.FindFirstObjectByType<PlayerController>().transform.position = portal.transform.position;
        }

        yield return Until("런 클리어 결산 (OnRunCleared)", () => runClears > 0, 20f);
        yield return Wait(3f);
        log.Add($"  OnRunCleared 호출 {runClears}회");
        if (runClears != 1) problems.Add($"[결산] OnRunCleared가 {runClears}회 호출됨 (1회여야 함)");
    }

    // 노멀은 isExecutingPattern, 스펠카드는 "활성 + 선언 컷신 종료"로 패턴 진행을 판단
    static bool Running(Boss boss, System.Reflection.FieldInfo executing)
    {
        bool cutscene = GameDirector.Instance != null && GameDirector.Instance.IsCutscenePlaying;
        return !cutscene && (boss.IsSpellActive || (bool)executing.GetValue(boss));
    }

    static void Finish()
    {
        Finishing?.Invoke();
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= OnLog;
        StageManager.OnRunCleared -= CountRunClear;
        SessionState.EraseBool(RunningKey);

        log.Add(problems.Count == 0 ? "결과: 통과 (오류·예외 0건)" : $"결과: 문제 {problems.Count}건");
        log.AddRange(problems.Distinct().Select(p => "  " + p));
        Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
        File.WriteAllLines(ReportPath, log);
        Debug.Log("[StageFlowSmokeTest]\n" + string.Join("\n", log));

        if (isBatch) EditorApplication.Exit(problems.Count == 0 ? 0 : 1);
        else EditorApplication.ExitPlaymode();
    }
}
