using UnityEngine;

/// <summary>
/// 에디터 전용 로그 래퍼 — 빌드에서는 [Conditional]로 호출 자체가 제거됨.
/// 피격/명중처럼 매 프레임·매 히트 수준으로 찍히는 핫패스 로그에 사용.
/// (오류 알림용 LogError/LogWarning은 빌드에서도 남겨야 하므로 Debug를 그대로 쓸 것)
/// </summary>
public static class DevLog
{
    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    public static void Log(string message) => Debug.Log(message);

    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    public static void LogWarning(string message) => Debug.LogWarning(message);
}
