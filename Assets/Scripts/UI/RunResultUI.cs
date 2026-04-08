using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 런 종료 결산 UI — 사망 / 클리어 두 경우 모두 처리합니다.
///
/// [이벤트 구독]
///   PlayerStats.OnPlayerDeath  → 사망 결산
///   StageManager.OnRunCleared  → 클리어 결산
///
/// [BGM]
///   BossBGMController와 동일한 패턴으로 페이드인 재생
///   사망 / 클리어 BGM 분리, 영원정으로 버튼 클릭 시 페이드아웃
/// </summary>
public class RunResultUI : MonoBehaviour
{
    enum ResultMode { Death, Clear }

    [Header("UI References")]
    [SerializeField] private GameObject      panel;
    [SerializeField] private Image           characterImage;
    [SerializeField] private Image           titleImage;
    [SerializeField] private TextMeshProUGUI shardsText;
    [SerializeField] private TextMeshProUGUI enemiesText;
    [SerializeField] private TextMeshProUGUI stageText;
    [SerializeField] private Button          returnButton;

    [Header("설정")]
    [SerializeField] private float showDelay       = 1.2f;
    [SerializeField] private int   deathImageIndex = 2;
    [SerializeField] private int   clearImageIndex = 3;

    [Header("캐릭터 일러스트 스프라이트")]
    [SerializeField] private Sprite deathCharacterSprite;
    [SerializeField] private Sprite clearCharacterSprite;

    [Header("타이포그래피 스프라이트")]
    [SerializeField] private Sprite deathTitleSprite;
    [SerializeField] private Sprite clearTitleSprite;

    [Header("BGM")]
    [SerializeField] private AudioClip deathBGM;           // 사망 시 BGM
    [SerializeField] private AudioClip clearBGM;           // 클리어 시 BGM
    [SerializeField] [Range(0f, 1f)] private float bgmVolume   = 0.8f;
    [SerializeField] private float bgmFadeInTime  = 1f;
    [SerializeField] private float bgmFadeOutTime = 1.5f;

    // ── BGM 전용 AudioSource (BossBGMController와 동일한 구조) ──
    private AudioSource _bgmSource;

    // ─────────────────────────────────────────────

    private void Awake()
    {
        if (panel != null) panel.SetActive(false);

        // BGM용 AudioSource 런타임 생성 — BossBGMController와 동일한 패턴
        _bgmSource             = gameObject.AddComponent<AudioSource>();
        _bgmSource.loop        = true;
        _bgmSource.playOnAwake = false;
        _bgmSource.volume      = 0f;

        PlayerStats.OnPlayerDeath += OnDeath;
        StageManager.OnRunCleared += OnClear;
    }

    private void OnDestroy()
    {
        PlayerStats.OnPlayerDeath -= OnDeath;
        StageManager.OnRunCleared -= OnClear;
    }

    // ── 이벤트 핸들러 ─────────────────────────────

    private void OnDeath() => StartCoroutine(Show(ResultMode.Death));
    private void OnClear() => StartCoroutine(Show(ResultMode.Clear));

    // ── 표시 루틴 ─────────────────────────────────

    private IEnumerator Show(ResultMode mode)
    {
        yield return new WaitForSeconds(showDelay);

        // 캐릭터 일러스트 교체
        if (characterImage != null)
        {
            Sprite charSprite = (mode == ResultMode.Clear) ? clearCharacterSprite : deathCharacterSprite;
            characterImage.sprite = charSprite;
            if (charSprite != null) characterImage.SetNativeSize();
        }

        // 타이틀 타이포그래피 교체
        if (titleImage != null)
        {
            Sprite titleSprite = (mode == ResultMode.Clear) ? clearTitleSprite : deathTitleSprite;
            titleImage.sprite = titleSprite;
            if (titleSprite != null) titleImage.SetNativeSize();
        }

        // 런 결과 텍스트
        if (GameData.Instance != null)
        {
            int shards  = GameData.Instance.shards;
            int enemies = GameData.Instance.enemiesKilled;
            int stage   = GameData.Instance.currentStage;

            if (shardsText  != null) shardsText.text  = $"획득 조각    {shards} 개";
            if (enemiesText != null) enemiesText.text = $"처치    {enemies} 마리";
            if (stageText   != null) stageText.text   = $"도달 스테이지  {stage-1}";
        }

        // 버튼 연결
        int imgIndex = (mode == ResultMode.Clear) ? clearImageIndex : deathImageIndex;
        if (returnButton != null)
        {
            returnButton.onClick.RemoveAllListeners();
            returnButton.onClick.AddListener(() => OnReturn(imgIndex));
        }

        // 패널 표시
        if (panel != null) panel.SetActive(true);

        // BGM 재생 — 사망/클리어 분기
        AudioClip clip = (mode == ResultMode.Clear) ? clearBGM : deathBGM;
        PlayBGM(clip);
    }

    // ── BGM 제어 (BossBGMController와 동일한 구조) ────────────

    private void PlayBGM(AudioClip clip)
    {
        if (clip == null || _bgmSource == null) return;

        StopAllCoroutines();  // 혹시 진행 중인 페이드 코루틴 정리
        _bgmSource.clip   = clip;
        _bgmSource.volume = 0f;
        _bgmSource.Play();
        StartCoroutine(FadeTo(bgmVolume, bgmFadeInTime));
    }

    private void FadeOutBGM()
    {
        StopAllCoroutines();
        StartCoroutine(FadeTo(0f, bgmFadeOutTime, stopOnDone: true));
    }

    private IEnumerator FadeTo(float target, float duration, bool stopOnDone = false)
    {
        if (_bgmSource == null) yield break;

        float start   = _bgmSource.volume;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed          += Time.unscaledDeltaTime;  // timeScale 0에서도 동작
            _bgmSource.volume = Mathf.Lerp(start, target, elapsed / duration);
            yield return null;
        }

        _bgmSource.volume = target;
        if (stopOnDone) _bgmSource.Stop();
    }

    // ── 버튼 ──────────────────────────────────────

    public void OnReturn(int imageIndex)
    {
        // BGM 페이드아웃 후 씬 전환
        FadeOutBGM();

        PlayerPrefs.SetInt("DeathReturn", 1);
        PlayerPrefs.Save();

        GameData.Instance?.ResetRunData();
        SceneLoader.Load("EternalScene", imageIndex);
    }
}