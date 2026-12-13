using UnityEngine;

public class TimeManager : MonoBehaviour
{
    public static TimeManager Instance { get; private set; }

    [Header("Bullet Time")]
    public float maxGauge = 100f;
    public float currentGauge;
    public float gaugeConsumeRate = 30f;
    public float bulletTimeScale = 0.3f;

    public bool isBulletTime = false;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // 영구 업그레이드 보너스 반영
        maxGauge += PermanentData.GetGaugeBonus();

        currentGauge = maxGauge;
    }

    // Update is called once per frame
    void Update()
    {
        // 컷신·대사·퍽 선택으로 멈춰 있는 동안은 불릿 타임을 켜고 끄지 않는다.
        // 여기서 timeScale을 바꾸면 멈춤이 풀리거나, 복구 뒤 0.3배속이 남는다.
        if (_cutscenePauseDepth > 0 || InputGate.Blocked) return;

        if(Input.GetMouseButton(1) && currentGauge > 0)
        {
            if(!isBulletTime) StartBulletTime();

            currentGauge -= gaugeConsumeRate * Time.unscaledDeltaTime;

            if(currentGauge <= 0 )
            {
                currentGauge = 0;
                EndBulletTime();
            }
        }
        else if(isBulletTime)
        {
            EndBulletTime();
        }
    }

    void StartBulletTime()
    {
        isBulletTime = true;
        Time.timeScale = bulletTimeScale;
        Time.fixedDeltaTime = Time.timeScale * 0.02f;
    }

    void EndBulletTime()
    {
        isBulletTime = false;
        Time.timeScale = 1f;
        Time.fixedDeltaTime = Time.timeScale * 0.02f;
    }   

    // 불릿 타임 중에 씬이 바뀌면 물리 간격(0.006)과 배속이 다음 씬에 남지 않게 기본값으로 돌린다
    void OnDestroy()
    {
        if (Instance != this) return;
        if (isBulletTime || _cutscenePauseDepth > 0)
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
        }
        Instance = null;
    }

    public void AddGauge(float amount)
    {
        currentGauge = Mathf.Min(currentGauge + amount , maxGauge);
    }

    // ── 컷씬/대화용 일시정지 ─────────────────────────────
    // 현재 시간 설정을 저장한 뒤 0으로 멈추고, 복원 시 저장값으로 되돌림.
    // Time.timeScale을 직접 건드리는 다른 시스템(DialogueSystem, GameDirector)은
    // 이 메서드를 통해서만 timeScale을 변경해야 BulletTime 상태가 보존됨.
    private float _savedTimeScale = 1f;
    private float _savedFixedDeltaTime = 0.02f;
    private int _cutscenePauseDepth;

    public void PauseForCutscene()
    {
        if (_cutscenePauseDepth == 0)
        {
            _savedTimeScale = Time.timeScale;
            _savedFixedDeltaTime = Time.fixedDeltaTime;
        }

        _cutscenePauseDepth++;
        Time.timeScale = 0f;
    }

    public void ResumeFromCutscene()
    {
        if (_cutscenePauseDepth <= 0) return;

        _cutscenePauseDepth--;
        if (_cutscenePauseDepth > 0) return;

        Time.timeScale = _savedTimeScale;
        Time.fixedDeltaTime = _savedFixedDeltaTime;
    }
}
