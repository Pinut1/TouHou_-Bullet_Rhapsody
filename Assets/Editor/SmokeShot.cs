using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// 배치 모드 점검용 화면 캡처 — 오버레이 UI는 카메라 렌더에 안 잡히므로 캔버스를 잠시 카메라 모드로 돌려 찍는다.
/// ToCamera() 후 한 프레임 이상 기다렸다가 Capture(), 끝나면 Restore().
/// </summary>
public static class SmokeShot
{
    public static List<Canvas> ToCamera()
    {
        var changed = new List<Canvas>();
        foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = Camera.main;
            canvas.planeDistance = 1f;
            canvas.sortingLayerName = SortingLayer.layers[SortingLayer.layers.Length - 1].name;
            changed.Add(canvas);
        }
        Canvas.ForceUpdateCanvases();
        return changed;
    }

    public static void Capture(string path)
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
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllBytes(path, tex.EncodeToPNG());
    }

    public static void Restore(List<Canvas> changed)
    {
        foreach (var canvas in changed) canvas.renderMode = RenderMode.ScreenSpaceOverlay;
    }
}
