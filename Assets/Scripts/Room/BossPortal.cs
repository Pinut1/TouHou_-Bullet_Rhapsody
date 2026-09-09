using UnityEngine;
using System.Collections;
using System;

/// <summary>
/// 보스 처치 후 보스방 중앙에 스폰되는 포탈.
/// 플레이어가 접촉하면 다음 스테이지로 이동합니다.
///
/// [프리팹 구성]
///   BossPortal
///     ├─ SpriteRenderer  (Sprite: 원형 스프라이트, Color: 초록)
///     ├─ CircleCollider2D (Is Trigger: ON)
///     └─ BossPortal.cs
/// </summary>
public class BossPortal : MonoBehaviour
{
    [Header("스프라이트 색상")]
    [SerializeField] private Color portalColor = new Color(0.2f, 1f, 0.4f, 1f); // 밝은 초록

    [Header("등장 연출")]
    [Tooltip("스폰 시 스케일이 0에서 커지는 시간 (초)")]
    [SerializeField] private float appearDuration = 0.5f;
    [Tooltip("둥둥 떠있는 진폭 (Unity Units)")]
    [SerializeField] private float floatAmplitude = 0.12f;
    [Tooltip("둥둥 떠있는 속도")]
    [SerializeField] private float floatSpeed     = 2f;

    private SpriteRenderer _sr;
    private Vector3        _basePos;
    private Action _transitionCallback;
    private bool _transitionStarted;

    public bool TransitionStarted => _transitionStarted;

    public void ConfigureTransition(Action transitionCallback)
    {
        _transitionCallback = transitionCallback;
        _transitionStarted = false;
    }

    void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
        if (_sr != null)
        {
            _sr.color = portalColor;
            _sr.sortingOrder = 50; // 타일맵보다 위
        }
    }

    void Start()
    {
        _basePos = transform.position;
        StartCoroutine(AppearEffect());
    }

    void Update()
    {
        // 위아래 둥둥 떠있는 연출
        float y = _basePos.y + Mathf.Sin(Time.time * floatSpeed) * floatAmplitude;
        transform.position = new Vector3(_basePos.x, y, _basePos.z);
    }

    // ── 스케일 팝업 등장 연출 ─────────────────────────────
    IEnumerator AppearEffect()
    {
        transform.localScale = Vector3.zero;
        float t = 0f;

        while (t < appearDuration)
        {
            t += Time.deltaTime;
            float scale = Mathf.SmoothStep(0f, 1f, t / appearDuration);
            transform.localScale = Vector3.one * scale;
            yield return null;
        }

        transform.localScale = Vector3.one;
    }

    // ── 플레이어 접촉 → 다음 스테이지 ───────────────────
    void OnTriggerEnter2D(Collider2D other)
    {
        if (_transitionStarted || other == null) return;
        Transform playerRoot = other.GetComponentInParent<PlayerController>()?.transform ?? other.transform.root;
        if (!other.CompareTag("Player") && (playerRoot == null || !playerRoot.CompareTag("Player"))) return;

        _transitionStarted = true;

        Debug.Log("[BossPortal] 플레이어가 포탈에 진입 — 다음 스테이지로 이동");
        if (_transitionCallback != null)
            _transitionCallback.Invoke();
        else
            StageManager.Instance?.LoadNextStage();
    }
}
