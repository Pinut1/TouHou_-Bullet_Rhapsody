using UnityEngine;

/// <summary>
/// 강화 상점 열기 트리거.
/// 에이린(또는 카구야) 2D 스프라이트 오브젝트에 부착하세요.
/// - CircleCollider2D (IsTrigger) 필요
/// - 플레이어 범위 진입 후 E키 → 업그레이드 패널 토글
/// </summary>
public class UpgradeTrigger : MonoBehaviour
{
    [Tooltip("UpgradeUI 스크립트가 붙어있는 Panel 오브젝트")]
    [SerializeField] private GameObject upgradePanel;

    [Tooltip("범위 안 안내 UI (선택)")]
    [SerializeField] private GameObject interactPrompt;

    private bool _inRange = false;

    // ─────────────────────────────────────────────

    private void Awake()
    {
        if (upgradePanel    != null) upgradePanel.SetActive(false);
        if (interactPrompt  != null) interactPrompt.SetActive(false);
    }

    private void Update()
    {
        if (!_inRange) return;
        if (!Input.GetKeyDown(KeyCode.E)) return;

        if (upgradePanel == null) return;

        bool isOpen = upgradePanel.activeSelf;
        upgradePanel.SetActive(!isOpen);
    }

    // ─────────────────────────────────────────────

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        _inRange = true;
        if (interactPrompt != null) interactPrompt.SetActive(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        _inRange = false;
        if (interactPrompt  != null) interactPrompt.SetActive(false);
        if (upgradePanel    != null) upgradePanel.SetActive(false);
    }
}
