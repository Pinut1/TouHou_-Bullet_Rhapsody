using UnityEngine;
using System.Collections;

/// <summary>
/// 보스전 BGM 재생/페이드 컨트롤러 (단일 클립)
/// </summary>
public class BossBGMController : MonoBehaviour
{
    public static BossBGMController Instance { get; private set; }

    [Header("볼륨 / 타이밍")]
    [SerializeField] [Range(0f, 1f)] private float targetVolume = 0.8f;
    [SerializeField] private float fadeInTime  = 1f;
    [SerializeField] private float fadeOutTime = 2f;

    private AudioSource src;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        src             = gameObject.AddComponent<AudioSource>();
        src.loop        = true;
        src.playOnAwake = false;
        src.volume      = 0f;
    }

    public void Play(AudioClip clip)
    {
        if (clip == null) return;
        StopAllCoroutines();
        src.clip = clip;
        src.volume = 0f;
        src.Play();
        StartCoroutine(FadeTo(targetVolume, fadeInTime));
    }

    public void FadeOut()
    {
        StopAllCoroutines();
        StartCoroutine(FadeTo(0f, fadeOutTime, stopOnDone: true));
    }

    private IEnumerator FadeTo(float target, float duration, bool stopOnDone = false)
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
    }
}
