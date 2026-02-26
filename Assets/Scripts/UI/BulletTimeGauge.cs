using UnityEngine;
using UnityEngine.UI;

public class BulletTimeGauge : MonoBehaviour
{
    [Header("References")]
    public Slider gaugeSlider;      // Unity Slider

    [Header("Colors")]
    public Color normalColor = Color.cyan;
    public Color warningColor = Color.red;
    public float warningThreshold = 0.3f;  // 30% 이하면 빨강

    private Image fillImage;  // Slider 안의 Fill 이미지

    void Start()
    {
        // Slider의 Fill 영역 Image 가져오기
        fillImage = gaugeSlider.fillRect.GetComponent<Image>();
        gaugeSlider.interactable = false;  // 유저가 드래그 못 하게
    }

    void Update()
    {
        if (TimeManager.Instance == null) return;

        float ratio = TimeManager.Instance.currentGauge / TimeManager.Instance.maxGauge;
        gaugeSlider.value = ratio;

        // 게이지 30% 이하면 색상 경고
        if (fillImage != null)
            fillImage.color = (ratio <= warningThreshold) ? warningColor : normalColor;
    }
}
