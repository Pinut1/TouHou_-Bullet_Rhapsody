using UnityEngine;
using Unity.Cinemachine;

/// <summary>
/// Cinemachine Camera의 Follow 타겟을 런타임에 업데이트합니다.
///
/// [사용법]
/// - SampleScene의 CinemachineCamera 오브젝트에 이 컴포넌트를 추가하세요.
/// - StageManager.SpawnPlayerAtStartRoom()에서 플레이어 스폰 후 자동 호출됩니다.
/// </summary>
public class CinemachineTargetUpdater : MonoBehaviour
{
    public static CinemachineTargetUpdater Instance { get; private set; }

    private CinemachineCamera _vcam;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        _vcam = GetComponent<CinemachineCamera>();
        if (_vcam == null)
            _vcam = FindFirstObjectByType<CinemachineCamera>();

        if (_vcam == null)
            Debug.LogWarning("[CinemachineTargetUpdater] CinemachineCamera를 찾을 수 없습니다.");
    }

    /// <summary>
    /// Follow 타겟 설정 — StageManager.SpawnPlayerAtStartRoom()에서 호출됩니다.
    /// </summary>
    public void SetTarget(Transform target)
    {
        if (_vcam == null || target == null) return;
        _vcam.Follow = target;
        Debug.Log($"[CinemachineTargetUpdater] Follow 타겟 설정: {target.name}");
    }
}
