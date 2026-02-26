using UnityEngine;

/// <summary>
/// Time.timeScale을 제어하는 유일한 권한자.
/// 다른 스크립트는 직접 Time.timeScale을 건드리지 않고,
/// SetPaused / SetCutscene 등의 메서드를 호출하여 "요청"만 합니다.
/// 우선순위: GamePaused > Cutscene > BulletTime > Normal
/// </summary>
public class TimeManager : MonoBehaviour
{
    public static TimeManager Instance { get; private set; }

    [Header("Bullet Time")]
    public float maxGauge = 100f;
    public float currentGauge;
    public float gaugeConsumeRate = 30f;
    public float bulletTimeScale = 0.3f;

    // 외부에서 읽기 전용으로 현재 상태 확인
    public bool isBulletTime  { get; private set; }
    public bool isCutscene    { get; private set; }
    public bool isGamePaused  { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        currentGauge = maxGauge;
    }

    void Update()
    {
        // 게임 일시정지 또는 컷씬 중에는 불렛타임 입력 무시
        if (isGamePaused || isCutscene)
            return;

        if (Input.GetKey(KeyCode.LeftShift) && currentGauge > 0)
        {
            if (!isBulletTime)
            {
                isBulletTime = true;
                ApplyTimeScale();
            }

            currentGauge -= gaugeConsumeRate * Time.unscaledDeltaTime;

            if (currentGauge <= 0)
            {
                currentGauge = 0;
                isBulletTime = false;
                ApplyTimeScale();
            }
        }
        else if (isBulletTime)
        {
            isBulletTime = false;
            ApplyTimeScale();
        }
    }

    // ── 외부에서 호출하는 메서드 ─────────────────

    /// <summary>게임 일시정지 (게임오버 등) — 최고 우선순위</summary>
    public void SetPaused(bool value)
    {
        isGamePaused = value;
        ApplyTimeScale();
    }

    /// <summary>컷씬 연출 (스펠카드 등) — 두 번째 우선순위</summary>
    public void SetCutscene(bool value)
    {
        isCutscene = value;
        ApplyTimeScale();
    }

    /// <summary>불렛타임 게이지 회복</summary>
    public void AddGauge(float amount)
    {
        currentGauge = Mathf.Min(currentGauge + amount, maxGauge);
    }

    // ── 핵심: 우선순위에 따라 최종 timeScale 결정 ──

    private void ApplyTimeScale()
    {
        if (isGamePaused)
            Time.timeScale = 0f;
        else if (isCutscene)
            Time.timeScale = 0f;
        else if (isBulletTime)
            Time.timeScale = bulletTimeScale;
        else
            Time.timeScale = 1f;

        Time.fixedDeltaTime = Time.timeScale * 0.02f;
    }
}
