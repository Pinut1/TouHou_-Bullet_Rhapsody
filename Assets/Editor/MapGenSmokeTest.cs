using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 맵 생성 반복 점검 — StageScene의 MapGenerator 설정 그대로 Generate()를 여러 번 돌려
/// 목표 방 개수에 못 미치는 맵, 보스방이 가장 깊은 방이 아닌 맵, 보스방이 다른 방과 겹치는 맵을 센다. (플레이 모드 불필요)
/// 메뉴: Tools > Smoke Test > Map Generation / 배치: -executeMethod MapGenSmokeTest.Run
/// 결과: Docs/Artifacts/mapgen_smoke.txt
/// </summary>
public static class MapGenSmokeTest
{
    const int Runs = 500;

    [MenuItem("Tools/Smoke Test/Map Generation")]
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/StageScene.unity");
        var generator = Object.FindFirstObjectByType<MapGenerator>();
        int target = generator.normalRoomCount + generator.shopRoomCount + generator.gambleRoomCount + generator.secretRoomCount + 2;

        int shortMaps = 0, noNormal = 0, minRooms = int.MaxValue, bossNotDeepest = 0, bossOverlap = 0;
        Random.InitState(12345);
        for (int i = 0; i < Runs; i++)
        {
            var rooms = generator.Generate();
            if (rooms.Count < target) shortMaps++;
            if (!rooms.Any(r => r.RoomType == RoomType.Normal)) noNormal++;
            minRooms = Mathf.Min(minRooms, rooms.Count);

            var boss = rooms.Single(r => r.RoomType == RoomType.Boss);
            if (boss.depth < rooms.Max(r => r.depth)) bossNotDeepest++;
            if (rooms.Any(r => r != boss && r.Bounds.Overlaps(boss.Bounds))) bossOverlap++;
        }

        bool pass = shortMaps == 0 && bossNotDeepest == 0 && bossOverlap == 0;
        string report = $"맵 생성 {Runs}회 (목표 방 {target}개)\n" +
                        $"  목표 미달 맵: {shortMaps}회 ({shortMaps * 100f / Runs:0.0}%)\n" +
                        $"  일반 전투방 없는 맵: {noNormal}회\n" +
                        $"  가장 적은 방 수: {minRooms}개\n" +
                        $"  보스방이 가장 깊은 방이 아닌 맵: {bossNotDeepest}회\n" +
                        $"  보스방이 다른 방과 겹친 맵: {bossOverlap}회\n" +
                        (pass ? "결과: 통과" : "결과: 실패");
        Directory.CreateDirectory("Docs/Artifacts");
        File.WriteAllText("Docs/Artifacts/mapgen_smoke.txt", report);
        Debug.Log("[MapGenSmokeTest]\n" + report);
        if (Application.isBatchMode) EditorApplication.Exit(pass ? 0 : 1);
    }
}
