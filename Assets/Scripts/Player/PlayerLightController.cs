using UnityEngine;
using UnityEngine.Rendering.Universal;
using System.Collections;

/// <summary>
/// 플레이어 자식 오브젝트의 Light2D intensity를 외부에서 제어합니다.
/// enabled/SetActive 대신 intensity만 조절해서 켜고 끕니다.
///
/// [Unity 세팅]
///   - Player 오브젝트(본체)에 이 컴포넌트를 추가
///   - Inspector의 playerLight 슬롯에 자식 Light2D 컴포넌트를 직접 드래그 연결
///   - 자식 Light2D 오브젝트와 컴포넌트는 항상 enabled 상태로 유지
///     (이 스크립트는 intensity만 조절합니다)
///
/// [사용법]
///   PlayerLightController.Instance?.Enable();
///   PlayerLightController.Instance?.Disable();
/// </summary>
public class PlayerLightController : MonoBehaviour
{
    public static PlayerLightController Instance { get; private set; }

    [Header("플레이어 주변 Light2D")]
    [Tooltip("자식 오브젝트의 Light2D 컴포넌트를 Inspector에서 직접 연결하세요")]
    [SerializeField] private Light2D playerLight;

    [Header("밝기 설정")]
    [SerializeField] private float maxIntensity = 1f;   // 켜졌을 때 intensity
    [SerializeField] private float fadeTime     = 0.5f; // 페이드 시간

    private Coroutine fadeCoroutine;

    // ─────────────────────────────────────────────
    //  초기화
    // ─────────────────────────────────────────────
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            if (ValidationRuntimeContext.IsActive && Instance.gameObject.scene != gameObject.scene)
            {
                PlayerLightController previous = Instance;
                Instance = this;
                Destroy(previous);
            }
            else
            {
                Destroy(this);
                return;
            }
        }
        Instance = this;

        // Inspector 미연결 시 자식에서 자동 탐색
        if (playerLight == null)
            playerLight = GetComponentInChildren<Light2D>(includeInactive: true);

        if (playerLight == null)
        {
            Debug.LogError("[PlayerLightController] Light2D를 찾지 못했습니다! " +
                           "Inspector의 playerLight 슬롯에 자식 Light2D를 연결해주세요.");
            return;
        }

        // 기본 intensity 0 으로 시작 (컴포넌트 enabled는 건드리지 않음)
        playerLight.intensity = 0f;
        Debug.Log("[PlayerLightController] 초기화 완료. Light2D: " + playerLight.name);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ─────────────────────────────────────────────
    //  Public API
    // ─────────────────────────────────────────────

    /// <summary>조명을 켭니다 (intensity 0 → maxIntensity 페이드).</summary>
    public void Enable()
    {
        if (playerLight == null)
        {
            Debug.LogWarning("[PlayerLightController] Enable() 호출됐지만 playerLight가 null입니다.");
            return;
        }
        Debug.Log("[PlayerLightController] Enable() 호출됨");
        StartFade(playerLight.intensity, maxIntensity);
    }

    /// <summary>조명을 끕니다 (intensity → 0 페이드).</summary>
    public void Disable()
    {
        if (playerLight == null) return;
        Debug.Log("[PlayerLightController] Disable() 호출됨");
        StartFade(playerLight.intensity, 0f);
    }

    /// <summary>페이드 없이 즉시 켭니다.</summary>
    public void EnableImmediate()
    {
        if (playerLight == null) return;
        if (fadeCoroutine != null) { StopCoroutine(fadeCoroutine); fadeCoroutine = null; }
        playerLight.intensity = maxIntensity;
    }

    /// <summary>페이드 없이 즉시 끕니다.</summary>
    public void DisableImmediate()
    {
        if (playerLight == null) return;
        if (fadeCoroutine != null) { StopCoroutine(fadeCoroutine); fadeCoroutine = null; }
        playerLight.intensity = 0f;
    }

    // ─────────────────────────────────────────────
    //  내부 유틸
    // ─────────────────────────────────────────────
    private void StartFade(float from, float to)
    {
        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        fadeCoroutine = StartCoroutine(FadeRoutine(from, to));
    }

    private IEnumerator FadeRoutine(float from, float to)
    {
        float elapsed = 0f;
        while (elapsed < fadeTime)
        {
            elapsed += Time.deltaTime;
            if (playerLight != null)
                playerLight.intensity = Mathf.Lerp(from, to, elapsed / fadeTime);
            yield return null;
        }
        if (playerLight != null)
            playerLight.intensity = to;

        fadeCoroutine = null;
    }
}
