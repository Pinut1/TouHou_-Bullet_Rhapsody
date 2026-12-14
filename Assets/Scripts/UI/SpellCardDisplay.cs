using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using TMPro;

/// <summary>
/// 스펠카드 선언 연출 UI
///
/// 사용 방법 (Boss_Cirno 등에서):
///   1. Time.timeScale = 0f
///   2. spellCardDisplay.Show(illustration, "스펠카드 이름")
///   3. yield return new WaitForSecondsRealtime(displayDuration)
///   4. spellCardDisplay.Hide()
///   5. Time.timeScale = 1f
///
/// Canvas 구성 예시:
///   Canvas (Screen Space - Overlay, Sort Order 높게)
///     └ SpellCardRoot  ← 이 오브젝트에 SpellCardDisplay 부착 + CanvasGroup
///         ├ Background  (Image, 반투명 검정)
///         ├ Illustration (Image)
///         └ SpellName   (TextMeshProUGUI)
/// </summary>
public class SpellCardDisplay : MonoBehaviour
{
    [Header("UI 참조")]
    [SerializeField] private CanvasGroup     canvasGroup;
    [SerializeField] private Image           illustrationImage;
    [SerializeField] private TextMeshProUGUI spellNameText;

    [Header("일러스트가 없는 스펠카드 (임시 그림 보스)")]
    [Tooltip("일러스트가 없으면 이름·그림 대신 오른쪽 아래에 이 문구만 작게 띄운다")]
    [SerializeField] private string placeholderText = "Loading ...";

    [Header("연출 설정")]
    [SerializeField] private float fadeInTime  = 0.2f;
    [SerializeField] private float fadeOutTime = 0.3f;

    // ───────────────────────────────────
    //  초기화
    // ───────────────────────────────────
    void Awake()
    {
        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        // SetActive 대신 CanvasGroup으로 숨김 — 오브젝트는 항상 활성 상태 유지
        // (비활성화하면 FindObjectOfType·StartCoroutine 모두 동작 불가)
        SetVisible(false);
    }

    // ───────────────────────────────────
    //  공개 API
    // ───────────────────────────────────

    /// <summary>일러스트·스펠명을 설정하고 페이드 인.
    /// 일러스트가 없으면(그림이 아직 없는 보스) 이전 보스 그림이 남지 않게 숨기고, 오른쪽 아래에 작은 문구만 띄운다.</summary>
    public void Show(Sprite illustration, string spellName)
    {
        bool hasArt = illustration != null;

        if (illustrationImage != null)
        {
            illustrationImage.enabled = hasArt;
            if (hasArt) illustrationImage.sprite = illustration;
        }

        if (spellNameText != null)
        {
            spellNameText.enabled = hasArt;
            spellNameText.text = spellName;
        }

        var label = PlaceholderLabel();
        if (label != null) label.gameObject.SetActive(!hasArt);

        StopAllCoroutines();
        StartCoroutine(FadeUnscaled(0f, 1f, fadeInTime));
    }

    /// <summary>페이드 아웃 후 비활성화 (timeScale 무관하게 동작)</summary>
    public void Hide()
    {
        StopAllCoroutines();
        StartCoroutine(HideRoutine());
    }

    // 오른쪽 아래 작은 문구 — 스펠명 텍스트의 글꼴을 그대로 써서 처음 필요할 때 만든다.
    // 스펠카드 루트는 화면 가운데 상자라서, 화면 모서리에 붙이려고 최상위 Canvas 아래에 두고 알파만 루트를 따라가게 한다.
    private TextMeshProUGUI _placeholderLabel;

    private TextMeshProUGUI PlaceholderLabel()
    {
        if (_placeholderLabel != null || spellNameText == null) return _placeholderLabel;

        var canvas = GetComponentInParent<Canvas>();
        var go = new GameObject("SpellCardPlaceholderLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(canvas != null ? canvas.rootCanvas.transform : transform, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-32f, 24f);
        rect.sizeDelta = new Vector2(480f, 60f);

        _placeholderLabel = go.GetComponent<TextMeshProUGUI>();
        _placeholderLabel.font = spellNameText.font;
        _placeholderLabel.fontSize = 28f;
        _placeholderLabel.alignment = TextAlignmentOptions.BottomRight;
        _placeholderLabel.color = Color.white;
        _placeholderLabel.raycastTarget = false;
        _placeholderLabel.text = placeholderText;
        _placeholderLabel.alpha = canvasGroup != null ? canvasGroup.alpha : 0f;
        return _placeholderLabel;
    }

    // ───────────────────────────────────
    //  내부 코루틴
    // ───────────────────────────────────
    private IEnumerator HideRoutine()
    {
        yield return StartCoroutine(FadeUnscaled(canvasGroup.alpha, 0f, fadeOutTime));
        SetVisible(false);
    }

    /// <summary>Time.timeScale = 0 에서도 동작하는 페이드 (unscaledDeltaTime 사용)</summary>
    private IEnumerator FadeUnscaled(float from, float to, float duration)
    {
        float elapsed = 0f;
        canvasGroup.alpha = from;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(from, to, elapsed / duration);
            SyncLabelAlpha();
            yield return null;
        }

        canvasGroup.alpha = to;
        SyncLabelAlpha();
    }

    private void SyncLabelAlpha()
    {
        if (_placeholderLabel != null) _placeholderLabel.alpha = canvasGroup.alpha * 0.75f;
    }

    private void SetVisible(bool visible)
    {
        canvasGroup.alpha          = visible ? canvasGroup.alpha : 0f;
        canvasGroup.interactable   = visible;
        canvasGroup.blocksRaycasts = visible;
        SyncLabelAlpha();
    }

    void OnDestroy()
    {
        if (_placeholderLabel != null) Destroy(_placeholderLabel.gameObject);
    }
}
