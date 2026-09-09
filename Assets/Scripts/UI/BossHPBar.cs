using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 보스 HP바 UI 컨트롤러
///
/// ── UI 구성 ──────────────────────────────────────────────
/// BossHPRoot
///   ├─ BossNameText       (TextMeshProUGUI)
///   ├─ NormalHPSlider     (Slider — 노멀 구간 HP)
///   └─ SpellCardHPSlider  (Slider — 스펠카드 HP, 평소 비활성화)
///
/// ── 동작 ─────────────────────────────────────────────────
/// 노멀 구간  : NormalHPSlider 표시
/// 스펠카드 중: SpellCardHPSlider 표시 (NormalHPSlider 숨김)
/// </summary>
public class BossHPBar : MonoBehaviour
{
    [Header("UI 참조")]
    [SerializeField] private GameObject      bossHPRoot;
    [SerializeField] private TextMeshProUGUI bossNameText;

    [Header("슬라이더")]
    [SerializeField] private Slider normalHPSlider;    // 노멀 구간 HP
    [SerializeField] private Slider spellCardHPSlider; // 스펠카드 HP

    private Boss currentBoss;

    // ─────────────────────────────────────────────
    //  Update
    // ─────────────────────────────────────────────
    void Update()
    {
        if (currentBoss == null) return;

        if (currentBoss.IsSpellActive)
        {
            // 스펠카드 진행 중
            normalHPSlider.gameObject.SetActive(false);
            spellCardHPSlider.gameObject.SetActive(true);

            int spellHP    = currentBoss.CurrentSpellHP;
            int spellMaxHP = currentBoss.CurrentSpellMaxHP;

            spellCardHPSlider.value = spellMaxHP > 0
                ? (float)spellHP / spellMaxHP
                : 0f;
        }
        else
        {
            // 노멀 구간
            normalHPSlider.gameObject.SetActive(true);
            spellCardHPSlider.gameObject.SetActive(false);

            normalHPSlider.value = (float)currentBoss.CurrentHP / currentBoss.maxHP;
        }
    }

    // ─────────────────────────────────────────────
    //  SetBoss — RoomController에서 보스 스폰 후 호출
    // ─────────────────────────────────────────────
    public void SetBoss(Boss boss, string bossName)
    {
        if (currentBoss != null)
        {
            currentBoss.OnBossDeathStarted -= HideBossHP;
            currentBoss.OnBossDeath -= HideBossHP;
        }

        currentBoss = boss;

        if (bossNameText != null)
            bossNameText.text = bossName;

        normalHPSlider.value    = 1f;
        spellCardHPSlider.value = 1f;

        normalHPSlider.gameObject.SetActive(true);
        spellCardHPSlider.gameObject.SetActive(false);

        bossHPRoot.SetActive(true);

        boss.OnBossDeathStarted += HideBossHP;
        boss.OnBossDeath += HideBossHP;
    }

    // ─────────────────────────────────────────────
    //  HideBossHP
    // ─────────────────────────────────────────────
    private void HideBossHP()
    {
        bossHPRoot.SetActive(false);
        if (currentBoss != null)
        {
            currentBoss.OnBossDeathStarted -= HideBossHP;
            currentBoss.OnBossDeath -= HideBossHP;
        }
        currentBoss = null;
    }

    private void OnDestroy()
    {
        if (currentBoss != null)
        {
            currentBoss.OnBossDeathStarted -= HideBossHP;
            currentBoss.OnBossDeath -= HideBossHP;
        }
    }
}
