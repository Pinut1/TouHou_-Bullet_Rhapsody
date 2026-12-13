using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 영원정(허브) 씬 정적 점검 — 플레이 모드 없이 씬 구성만 본다.
/// 레이센이 씬에 있고 보이는지, 영구 강화 트리거(에이린)가 있는지 확인한다.
/// 메뉴: Tools > Smoke Test > Hub Scene / 배치: -executeMethod HubSceneCheck.Run
/// 결과: Docs/Artifacts/hub_scene_check.txt
/// </summary>
public static class HubSceneCheck
{
    const string ScenePath  = "Assets/Scenes/EternalScene.unity";
    const string ReportPath = "Docs/Artifacts/hub_scene_check.txt";

    [MenuItem("Tools/Smoke Test/Hub Scene")]
    public static void RunFromMenu() => Check(false);

    public static void Run() => Check(true);

    static void Check(bool batch)
    {
        EditorSceneManager.OpenScene(ScenePath);
        var log = new System.Collections.Generic.List<string> { "영원정 씬 점검" };
        int problems = 0;
        void Expect(string name, bool ok, string detail = "")
        {
            log.Add($"  {(ok ? "통과" : "실패")}  {name}{(detail.Length > 0 ? $"  ({detail})" : "")}");
            if (!ok) problems++;
        }

        var players = Object.FindObjectsByType<PlayerController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Expect("플레이어 1명", players.Length == 1, $"{players.Length}명");
        var player = players.FirstOrDefault();
        if (player != null)
        {
            Expect("플레이어 활성", player.gameObject.activeInHierarchy);
            var renderers = player.GetComponentsInChildren<SpriteRenderer>(true);
            Expect("플레이어 스프라이트 표시", renderers.Any(r => r.enabled && r.gameObject.activeInHierarchy && r.sprite != null && r.color.a > 0.1f),
                $"SpriteRenderer {renderers.Length}개");
        }
        Expect("영구 강화 트리거", Object.FindObjectsByType<UpgradeTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length > 0);

        log.Add(problems == 0 ? "결과: 통과" : $"결과: 문제 {problems}건");
        Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
        File.WriteAllLines(ReportPath, log);
        Debug.Log("[HubSceneCheck]\n" + string.Join("\n", log));
        if (batch) EditorApplication.Exit(problems == 0 ? 0 : 1);
    }
}
