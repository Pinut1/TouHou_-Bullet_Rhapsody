using System;
using UnityEngine;

/// <summary>
/// 런 중에 일어나는 일 — 트리거형 퍽이 구독한다. 발생 쪽은 Raise만 부른다.
/// </summary>
public static class RunEvents
{
    public static event Action<Vector3> EnemyKilled;
    public static event Action PlayerHit;
    public static event Action RoomCleared;
    public static event Action Rolled;

    public static void RaiseEnemyKilled(Vector3 position) => EnemyKilled?.Invoke(position);
    public static void RaisePlayerHit() => PlayerHit?.Invoke();
    public static void RaiseRoomCleared() => RoomCleared?.Invoke();
    public static void RaiseRolled() => Rolled?.Invoke();
}
