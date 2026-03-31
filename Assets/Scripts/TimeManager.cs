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
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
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
        if(Input.GetKey(KeyCode.LeftShift) && currentGauge > 0)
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

    public void AddGauge(float amount)
    {
        currentGauge = Mathf.Min(currentGauge + amount , maxGauge);
    }
}
