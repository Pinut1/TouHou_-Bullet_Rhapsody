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

    /// <summary>일러스트·스펠명을 설정하고 페이드 인</summary>
    public void Show(Sprite illustration, string spellName)
    {
        if (illustrationImage != null && illustration != null)
            illustrationImage.sprite = illustration;

        if (spellNameText != null)
            spellNameText.text = spellName;

        StopAllCoroutines();
        StartCoroutine(FadeUnscaled(0f, 1f, fadeInTime));
    }

    /// <summary>페이드 아웃 후 비활성화 (timeScale 무관하게 동작)</summary>
    public void Hide()
    {
        StopAllCoroutines();
        StartCoroutine(HideRoutine());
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
            yield return null;
        }

        canvasGroup.alpha = to;
    }

    private void SetVisible(bool visible)
    {
        canvasGroup.alpha          = visible ? canvasGroup.alpha : 0f;
        canvasGroup.interactable   = visible;
        canvasGroup.blocksRaycasts = visible;
    }
}
