using UnityEngine;
using TMPro;

/// <summary>
/// 디버그용 치트키 모음
/// 별도 오브젝트에 붙여서 사용 (GameManager 오브젝트 권장)
///
/// [치트키 목록]
/// F3 — 무적 모드 토글 (PlayerController.isInvincible 영구 고정)
/// </summary>
public class DebugCheats : MonoBehaviour
{
    [Header("UI (선택)")]
    [Tooltip("무적 상태 표시 텍스트 (없어도 됨)")]
    [SerializeField] private TextMeshProUGUI invincibleText;

    private bool _invincibleMode = false;
    private PlayerController _pc;
    private PlayerStats      _ps;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F3))
            ToggleInvincible();
    }

    private void ToggleInvincible()
    {
        // 플레이어 탐색 (씬 전환 시 재탐색 필요할 수 있으므로 매번 체크)
        if (_pc == null) _pc = FindFirstObjectByType<PlayerController>();
        if (_ps == null) _ps = FindFirstObjectByType<PlayerStats>();

        if (_pc == null || _ps == null)
        {
            Debug.LogWarning("[DebugCheats] 플레이어를 찾을 수 없습니다.");
            return;
        }

        _invincibleMode = !_invincibleMode;
        _pc.isInvincible = _invincibleMode;

        // 무적 모드 ON이면 피격 무적 코루틴이 꺼도 계속 유지되도록
        // PlayerStats의 iFrameDuration을 극단적으로 늘리는 방식 대신
        // Update에서 매 프레임 isInvincible을 강제 유지
        Debug.Log($"[DebugCheats] 무적 모드: {(_invincibleMode ? "ON" : "OFF")}");

        // UI 텍스트 업데이트
        if (invincibleText != null)
        {
            invincibleText.text    = _invincibleMode ? "무적 ON" : "";
            invincibleText.color   = _invincibleMode ? Color.yellow : Color.white;
            invincibleText.enabled = _invincibleMode;
        }
    }

    void LateUpdate()
    {
        // 무적 모드 ON이면 매 프레임 강제 유지
        // (PlayerStats의 InvincibilityFrame 코루틴이 꺼도 덮어씀)
        if (_invincibleMode && _pc != null)
            _pc.isInvincible = true;
    }
}