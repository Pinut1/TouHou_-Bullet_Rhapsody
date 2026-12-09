using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// 데모 흐름 점검 중 카메라 화면(UI 포함)을 0.2초마다 JPG로 저장한다. 녹화용 워크트리에만 둠, 커밋하지 않음.
// 배치 실행: Unity.exe -batchmode -projectPath <wt> -executeMethod StageFlowSmokeTest.Run -smokeSlow -smokeCapture
// 이후 ffmpeg로 Docs/Artifacts/frames/*.jpg를 영상으로 묶는다.
[InitializeOnLoad]
public static class StageFlowFrameCapture
{
    const string FrameDir = "Docs/Artifacts/frames";
    const float Interval = 0.2f;
    static float next;
    static int index;
    static RenderTexture target;
    static Texture2D readback;

    static StageFlowFrameCapture()
    {
        if (!Environment.GetCommandLineArgs().Contains("-smokeCapture")) return;
        StageFlowSmokeTest.Started   += Begin;
        StageFlowSmokeTest.Finishing += End;
    }

    static void Begin()
    {
        if (Directory.Exists(FrameDir)) Directory.Delete(FrameDir, true);
        Directory.CreateDirectory(FrameDir);
        target = new RenderTexture(1280, 720, 24);
        readback = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        index = 0;
        next = 0f;
        EditorApplication.update += Capture;
    }

    static void Capture()
    {
        if (Time.realtimeSinceStartup < next) return;
        next = Time.realtimeSinceStartup + Interval;
        var cam = Camera.main;
        if (cam == null) return;

        // 오버레이 캔버스는 카메라 렌더에 안 잡히므로 카메라 모드로 돌려 UI까지 찍는다
        foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
        }

        var previous = cam.targetTexture;
        cam.targetTexture = target;
        cam.Render();
        cam.targetTexture = previous;

        var active = RenderTexture.active;
        RenderTexture.active = target;
        readback.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        readback.Apply();
        RenderTexture.active = active;
        File.WriteAllBytes($"{FrameDir}/{index++:D5}.jpg", readback.EncodeToJPG(82));
    }

    static void End()
    {
        EditorApplication.update -= Capture;
        if (target != null) target.Release();
    }
}
