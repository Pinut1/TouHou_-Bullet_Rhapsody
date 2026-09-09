using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// LoadingScene에 배치하는 매니저.
/// - 씬 전환 중 검은 화면 + 로딩 이미지를 유지합니다.
/// - DontDestroyOnLoad로 살아남아 다음 씬에서 TilemapPainter.OnMapReady 이벤트를 받습니다.
/// - 맵 생성이 없는 씬(EternalScene 등)은 타임아웃(fallbackTimeout)으로 자동 페이드아웃합니다.
///
/// [씬 구성]
/// Canvas (Screen Space - Overlay, Sort Order: 99)
///   ├── Background (Image — 검은 배경 #000000, alpha 1)
///   ├── LoadingImage (Image — 캐릭터 일러스트)
///   └── PrayingText (TextMeshProUGUI — "少女祈祷中...")
/// </summary>
public class LoadingManager : MonoBehaviour
{
    // ─────────────────────────────────────────────
    //  Inspector
    // ─────────────────────────────────────────────
    [Header("UI References")]
    [SerializeField] private Canvas   rootCanvas;
    [SerializeField] private Image    backgroundImage;
    [SerializeField] private Image    loadingImage;
    [SerializeField] private TextMeshProUGUI prayingText;

    [Header("이미지 목록")]
    [Tooltip("Inspector에서 각 씬에 쓸 이미지 스프라이트를 순서대로 연결")]
    [SerializeField] private Sprite[] loadingSprites;

    [Header("페이드 설정")]
    [SerializeField] private float fadeInTime      = 0.4f;
    [SerializeField] private float holdTime        = 0.6f;   // 이미지 최소 표시 시간
    [SerializeField] private float fadeOutTime     = 0.5f;
    [SerializeField] private float fallbackTimeout = 4f;     // 맵 없는 씬 타임아웃

    // ─────────────────────────────────────────────
    //  PlayerPrefs Keys
    // ─────────────────────────────────────────────
    private const string KEY_TARGET  = "LoadingTarget";
    private const string KEY_IMG_IDX = "LoadingImageIndex";

    private bool _mapReady = false;
    private bool _isValidationLoad;
    private ValidationRuntimeContext.LoadingRequest _validationRequest;

    // ─────────────────────────────────────────────
    //  Awake / Start
    // ─────────────────────────────────────────────
    private void Awake()
    {
        // Canvas 오브젝트 자체를 DontDestroyOnLoad 해야 UI가 씬 전환 후에도 살아남음
        // ⚠️ LoadingManager.cs는 반드시 Canvas 오브젝트에 직접 붙여야 합니다
        DontDestroyOnLoad(gameObject);

        if (rootCanvas != null)
            rootCanvas.sortingOrder = 99;
    }

    private void Start()
    {
        _isValidationLoad = ValidationRuntimeContext.TryGetLoadingRequest(out _validationRequest);
        string targetScene = _isValidationLoad
            ? _validationRequest.TargetScene
            : PlayerPrefs.GetString(KEY_TARGET, "MainMenuScene");
        int imgIndex = _isValidationLoad
            ? _validationRequest.LoadingImageIndex
            : PlayerPrefs.GetInt(KEY_IMG_IDX, -1);

        Sprite sprite = PickSprite(imgIndex);
        if (loadingImage != null && sprite != null)
            loadingImage.sprite = sprite;

        SetAlpha(0f);
        StartCoroutine(LoadRoutine(targetScene));
    }

    // ─────────────────────────────────────────────
    //  로딩 루틴
    // ─────────────────────────────────────────────
    private IEnumerator LoadRoutine(string targetScene)
    {
        // 1. 페이드 인 (검은 화면 + 이미지 등장)
        yield return StartCoroutine(Fade(0f, 1f, fadeInTime));

        // 2. 비동기 씬 로딩 (아직 활성화 안 함)
        AsyncOperation op = LoadTargetAsync(targetScene);
        if (op == null)
        {
            Debug.LogError($"[LoadingManager] 씬 로드 요청을 시작하지 못했습니다: {targetScene}");
            yield break;
        }
        op.allowSceneActivation = false;

        // 3. 최소 holdTime 대기 + 씬 준비 완료 대기
        float elapsed = 0f;
        while (elapsed < holdTime || op.progress < 0.9f)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        // 4. 씬 활성화 (화면은 아직 검은 상태 유지)
        _mapReady = false;
        if (!_isValidationLoad) TilemapPainter.OnMapReady += HandleMapReady;
        op.allowSceneActivation = true;

        // 5. 검증 씬은 명시적 ready 신호, 기존 씬은 맵 완료/타임아웃을 기다립니다.
        float waitTimer = 0f;
        while ((_isValidationLoad
                    ? !ValidationRuntimeContext.IsSceneReady(_validationRequest)
                    : !_mapReady) && waitTimer < fallbackTimeout)
        {
            waitTimer += Time.unscaledDeltaTime;
            yield return null;
        }

        if (!_isValidationLoad) TilemapPainter.OnMapReady -= HandleMapReady;
        if (_isValidationLoad && !ValidationRuntimeContext.IsSceneReady(_validationRequest))
        {
            Debug.LogError($"[LoadingManager] 검증 씬 ready 신호 시간 초과: {_validationRequest.TargetScene}");
            yield break;
        }

        // 6. 페이드 아웃 (검은 화면 → 투명)
        yield return StartCoroutine(Fade(1f, 0f, fadeOutTime));

        // 7. 자기 자신 제거
        if (_isValidationLoad) ValidationRuntimeContext.CompleteLoadingRequest(_validationRequest);
        Destroy(gameObject);
    }

    private AsyncOperation LoadTargetAsync(string targetScene)
    {
#if UNITY_EDITOR
        if (_isValidationLoad)
        {
            string path = $"Assets/Scenes/{targetScene}.unity";
            return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                path, new LoadSceneParameters(LoadSceneMode.Single));
        }
#endif
        return SceneManager.LoadSceneAsync(targetScene);
    }

    private void HandleMapReady() => _mapReady = true;

    // ─────────────────────────────────────────────
    //  페이드 유틸
    // ─────────────────────────────────────────────
    private IEnumerator Fade(float from, float to, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            SetAlpha(Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration)));
            yield return null;
        }
        SetAlpha(to);
    }

    private void SetAlpha(float alpha)
    {
        SetImageAlpha(backgroundImage, alpha);
        SetImageAlpha(loadingImage, alpha);
        if (prayingText != null)
        {
            Color c = prayingText.color;
            prayingText.color = new Color(c.r, c.g, c.b, alpha);
        }
    }

    private void SetImageAlpha(Image img, float alpha)
    {
        if (img == null) return;
        Color c = img.color;
        img.color = new Color(c.r, c.g, c.b, alpha);
    }

    // ─────────────────────────────────────────────
    //  이미지 선택
    // ─────────────────────────────────────────────
    private Sprite PickSprite(int index)
    {
        if (loadingSprites == null || loadingSprites.Length == 0) return null;
        if (index < 0 || index >= loadingSprites.Length)
            return loadingSprites[Random.Range(0, loadingSprites.Length)];
        return loadingSprites[index];
    }
}
