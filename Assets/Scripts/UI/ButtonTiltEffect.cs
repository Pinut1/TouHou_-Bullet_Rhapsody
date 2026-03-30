using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 버튼에 달아두면 클릭 시 달칵하며 기울어지는 효과를 냅니다.
/// Button 오브젝트의 EventTrigger 없이 IPointerDown/Up 인터페이스로 동작합니다.
/// </summary>
public class ButtonTiltEffect : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [Header("Tilt Settings")]
    [Tooltip("기울어지는 최대 각도 (Z축)")]
    public float tiltAngle = 8f;

    [Tooltip("눌렸을 때 축소 비율 (0.9 = 90% 크기)")]
    public float pressedScale = 0.9f;

    [Header("Animation Settings")]
    [Tooltip("눌릴 때 속도")]
    public float pressSpeed = 20f;

    [Tooltip("복귀할 때 스프링 강도")]
    public float springSpeed = 12f;

    [Tooltip("스프링 반동 오버슛 비율 (1 이상이면 살짝 튕김)")]
    public float overshoot = 1.15f;

    // --- internals ---
    private Vector3 originalScale;
    private Quaternion originalRotation;
    private Coroutine animCoroutine;

    // 눌릴 방향을 약간 랜덤하게 (-1 or 1)
    private float tiltDir;

    private void Awake()
    {
        originalScale    = transform.localScale;
        originalRotation = transform.localRotation;
    }

    public void OnPointerDown(PointerEventData _)
    {
        // 왼쪽/오른쪽 중 랜덤하게 기울기
        tiltDir = (Random.value > 0.5f) ? 1f : -1f;

        if (animCoroutine != null) StopCoroutine(animCoroutine);
        animCoroutine = StartCoroutine(PressAnim());
    }

    public void OnPointerUp(PointerEventData _)
    {
        if (animCoroutine != null) StopCoroutine(animCoroutine);
        animCoroutine = StartCoroutine(ReleaseAnim());
    }

    // ── 누를 때: 빠르게 축소 + 기울기 ──────────────────────────────
    IEnumerator PressAnim()
    {
        Vector3 targetScale = originalScale * pressedScale;
        Quaternion targetRot = Quaternion.Euler(0f, 0f, tiltAngle * tiltDir);

        while (true)
        {
            transform.localScale    = Vector3.Lerp(transform.localScale, targetScale, Time.deltaTime * pressSpeed);
            transform.localRotation = Quaternion.Lerp(transform.localRotation, targetRot, Time.deltaTime * pressSpeed);

            // 목표에 충분히 가까우면 종료
            if (Vector3.Distance(transform.localScale, targetScale) < 0.001f)
            {
                transform.localScale    = targetScale;
                transform.localRotation = targetRot;
                yield break;
            }
            yield return null;
        }
    }

    // ── 뗄 때: 스프링처럼 튕기며 복귀 ──────────────────────────────
    IEnumerator ReleaseAnim()
    {
        // 1단계: 오버슛 (살짝 반대로 더 커짐)
        Vector3 overshootScale = originalScale * overshoot;
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime * springSpeed;
            transform.localScale    = Vector3.Lerp(transform.localScale, overshootScale, t);
            transform.localRotation = Quaternion.Lerp(transform.localRotation, originalRotation, t);
            yield return null;
        }

        // 2단계: 원래 크기로 부드럽게 복귀
        while (true)
        {
            transform.localScale    = Vector3.Lerp(transform.localScale, originalScale, Time.deltaTime * springSpeed);
            transform.localRotation = Quaternion.Lerp(transform.localRotation, originalRotation, Time.deltaTime * springSpeed);

            if (Vector3.Distance(transform.localScale, originalScale) < 0.001f)
            {
                transform.localScale    = originalScale;
                transform.localRotation = originalRotation;
                yield break;
            }
            yield return null;
        }
    }
}
