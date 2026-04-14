using UnityEngine;
using System.Collections;

public class CameraFallow : MonoBehaviour
{
    public static CameraFallow Instance { get; private set; }

    public Transform target;
    public float smoothSpeed = 0.125f;
    public Vector3 offset;

    private Vector3 shakeOffset = Vector3.zero;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        // Inspector 연결이 없는 경우(프리팹 Instantiate 등) "Player" 태그로 자동 탐색
        // StageManager가 Start()에서 플레이어를 스폰하므로 여기서 못 찾을 수 있음
        // → SpawnPlayerAtStartRoom()에서 SetTarget()으로 명시 주입
        if (target == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
                SetTarget(player.transform);
        }
    }

    /// <summary>
    /// 타겟 설정 + 카메라를 플레이어 위치로 즉시 스냅
    /// 씬 전환 시 카메라가 엉뚱한 곳에서 lerp되는 현상 방지
    /// </summary>
    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        if (target == null) return;

        // xy는 플레이어 위치로 즉시 스냅, z는 카메라 z 그대로 유지
        transform.position = new Vector3(target.position.x, target.position.y, transform.position.z);
        offset = transform.position - target.position; // 결과: (0, 0, camZ)
    }

    void LateUpdate()
    {
        if (target == null) return;
        Vector3 desiredPosition = target.position + offset;
        Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed);
        transform.position = smoothedPosition + shakeOffset;
    }

    public void Shake(float duration = 0.1f, float magnitude = 0.15f)
    {
        StartCoroutine(ShakeCoroutine(duration, magnitude));
    }

    IEnumerator ShakeCoroutine(float duration, float magnitude)
    {
        float timer = 0;
        while (timer < duration)
        {
            float x = Random.Range(-1f, 1f) * magnitude;
            float y = Random.Range(-1f, 1f) * magnitude;
            shakeOffset = new Vector3(x, y, 0);
            timer += Time.unscaledDeltaTime;
            yield return null;
        }
        shakeOffset = Vector3.zero;
    }
}
