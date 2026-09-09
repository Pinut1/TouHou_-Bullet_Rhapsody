using UnityEngine;
using UnityEngine.UI;

public class BulletTimeGauge : MonoBehaviour
{
    public Slider gaugeSlider;
    public Color normalColor = Color.cyan, warningColor = Color.red;
    public float warningThreshold = 0.3f;
    private Image _fill;
    private PlayerCombatKit _kit;
    private void Awake()
    {
        if (gaugeSlider != null)
        {
            _fill = gaugeSlider.fillRect != null ? gaugeSlider.fillRect.GetComponent<Image>() : null;
            gaugeSlider.interactable = false;
        }
    }
    private void OnEnable()
    {
        PlayerRuntimeBootstrap.PlayerReady += Bind;
        PlayerRuntimeBootstrap existing = FindFirstObjectByType<PlayerRuntimeBootstrap>();
        if (existing != null && existing.IsInitialized) Bind(existing);
    }
    private void OnDisable()
    {
        PlayerRuntimeBootstrap.PlayerReady -= Bind;
        if (_kit != null) _kit.GaugeChanged -= Refresh;
        _kit = null;
    }
    private void Bind(PlayerRuntimeBootstrap player)
    {
        if (_kit != null) _kit.GaugeChanged -= Refresh;
        _kit = player.CombatKit;
        if (_kit != null && player.IsReisen) { _kit.GaugeChanged += Refresh; Refresh(_kit.CurrentGauge, _kit.MaxGauge); }
    }
    private void Update()
    {
        if (_kit != null && _kit.IsReisen || TimeManager.Instance == null) return;
        Refresh(TimeManager.Instance.currentGauge, TimeManager.Instance.maxGauge);
    }
    private void Refresh(float current, float max)
    {
        if (gaugeSlider == null) return;
        float ratio = max > 0f ? current / max : 0f;
        gaugeSlider.value = ratio;
        if (_fill != null) _fill.color = ratio <= warningThreshold ? warningColor : normalColor;
    }
}
