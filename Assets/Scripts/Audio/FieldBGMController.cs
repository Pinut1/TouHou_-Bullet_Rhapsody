using UnityEngine;
using System.Collections;

/// <summary>
/// 필드 탐색 중 재생되는 BGM을 관리합니다.
/// 보스 전투 시작 시 FadeOut(), 보스 처치/전투 종료 시 Resume()으로 제어합니다.
///
/// [Unity 세팅]
///   - SampleScene의 상시 존재하는 오브젝트(예: AudioManager)에 이 컴포넌트를 추가
///   - fieldBGMByStage 배열에 스테이지 순서대로 AudioClip 연결 (인덱스 0 = 스테이지 1)
/// </summary>
public class FieldBGMController : MonoBehaviour
{
    public static FieldBGMController Instance { get; private set; }

    [Header("스테이지별 필드 BGM (인덱스 0 = 스테이지 1)")]
    [SerializeField] private AudioClip[] fieldBGMByStage;

    [Header("볼륨 / 타이밍")]
    [SerializeField] [Range(0f, 1f)] private float targetVolume = 0.7f;
    [SerializeField] private float fadeInTime  = 1.5f;
    [SerializeField] private float fadeOutTime = 1.0f;

    private AudioSource src;
    private Coroutine   fadeCoroutine;

    // ─────────────────────────────────────────────
    //  초기화
    // ─────────────────────────────────────────────
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        src             = gameObject.AddComponent<AudioSource>();
        src.loop        = true;
        src.playOnAwake = false;
        src.volume      = 0f;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ─────────────────────────────────────────────
    //  Public API
    // ─────────────────────────────────────────────

    /// <summary>스테이지 번호(1-based)에 맞는 필드 BGM을 재생합니다.</summary>
    public void PlayForStage(int stage)
    {
        int index = stage - 1;
        if (fieldBGMByStage == null || index < 0 || index >= fieldBGMByStage.Length)
        {
            Debug.LogWarning($"[FieldBGMController] 스테이지 {stage}의 BGM 클립이 없습니다.");
            return;
        }

        AudioClip clip = fieldBGMByStage[index];
        if (clip == null) return;

        // 이미 같은 클립이 재생 중이면 스킵
        if (src.clip == clip && src.isPlaying) return;

        src.clip   = clip;
        src.volume = 0f;
        src.Play();
        FadeTo(targetVolume, fadeInTime);
        Debug.Log($"[FieldBGMController] 스테이지 {stage} 필드 BGM 재생: {clip.name}");
    }

    /// <summary>필드 BGM을 페이드아웃합니다 (보스 전투 시작 시 호출).</summary>
    public void FadeOut()
    {
        FadeTo(0f, fadeOutTime, stopOnDone: true);
    }

    /// <summary>페이드아웃된 필드 BGM을 다시 페이드인합니다 (보스 처치 후 호출).</summary>
    public void Resume()
    {
        if (src.clip == null) return;
        if (!src.isPlaying) src.Play();
        FadeTo(targetVolume, fadeInTime);
    }

    // ─────────────────────────────────────────────
    //  내부 유틸
    // ─────────────────────────────────────────────
    private void FadeTo(float target, float duration, bool stopOnDone = false)
    {
        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        fadeCoroutine = StartCoroutine(FadeRoutine(target, duration, stopOnDone));
    }

    private IEnumerator FadeRoutine(float target, float duration, bool stopOnDone)
    {
        float start   = src.volume;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed    += Time.unscaledDeltaTime;
            src.volume  = Mathf.Lerp(start, target, elapsed / duration);
            yield return null;
        }
        src.volume = target;
        if (stopOnDone) src.Stop();
        fadeCoroutine = null;
    }
}
