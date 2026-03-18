using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 보스 HP바 UI 컨트롤러
/// 
/// 사용법:
///   1. 기존 UI 캔버스 안에 BossHPRoot 오브젝트 생성 (기본 비활성화)
///   2. BossHPRoot 안에 Slider, BossNameText, PhaseText 배치
///   3. 이 스크립트를 아무 활성 오브젝트에 부착 (BossHPRoot 아닌 곳)
///   4. Inspector에서 각 필드 연결
///   5. RoomController.StartBattle()에서 SetBoss() 호출
/// </summary>
public class BossHPBar : MonoBehaviour
{
    [Header("UI 참조")]
    [SerializeField] private GameObject bossHPRoot;         // 평소 비활성화, 보스전 시 활성화
    [SerializeField] private Slider hpSlider;
    [SerializeField] private TextMeshProUGUI bossNameText;
    private Boss currentBoss;

    void Update()
    {
        if (currentBoss == null) return;

        // 매 프레임 HP 비율을 슬라이더에 반영
        hpSlider.value = (float)currentBoss.CurrentHP / currentBoss.maxHP;
    }

    /// <summary>
    /// RoomController에서 보스 스폰 후 호출.
    /// 보스 참조를 받아 HP바를 활성화하고 이벤트를 구독한다.
    /// </summary>
    public void SetBoss(Boss boss, string bossName)
    {
        currentBoss = boss;

        bossNameText.text = bossName;
        hpSlider.value = 1f;

        bossHPRoot.SetActive(true);

        // 이벤트 구독
        boss.OnBossDeath    += HideBossHP;
    }

    private void HideBossHP()
    {
        bossHPRoot.SetActive(false);
        currentBoss = null;
    }
}
