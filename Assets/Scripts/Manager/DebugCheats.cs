using UnityEngine;
using TMPro;

/// <summary>
/// 디버그용 치트키 모음
/// 별도 오브젝트에 붙여서 사용 (GameManager 오브젝트 권장)
///
/// [치트키 목록]
/// F3 — 무적 모드 토글
/// F4 — 무기 데미지 100
/// F5 — 보스방으로 순간이동
/// F6 — 게이지 무한 토글
/// </summary>
public class DebugCheats : MonoBehaviour
{
    [Header("UI (선택)")]
    [Tooltip("무적 상태 표시 텍스트 (없어도 됨)")]
    [SerializeField] private TextMeshProUGUI invincibleText;

    private bool _invincibleMode  = false;
    private bool _infiniteGauge   = false;
    private PlayerController _pc;
    private PlayerStats      _ps;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F3))
            ToggleInvincible();

        if (Input.GetKeyDown(KeyCode.F4))
            MaxWeaponDamage();

        if (Input.GetKeyDown(KeyCode.F5))
            TeleportToBossRoom();

        if (Input.GetKeyDown(KeyCode.F6))
            ToggleInfiniteGauge();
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

    private void MaxWeaponDamage()
    {
        WeaponInventory inventory = FindFirstObjectByType<WeaponInventory>();
        if (inventory != null && inventory.currentWeapon != null)
        {
            var copy = Object.Instantiate(inventory.currentWeapon);
            copy.weaponDamage = 100;
            inventory.currentWeapon = copy;
            Debug.Log("[DebugCheats] 무기 데미지가 100으로 증가했습니다.");
        }
        else
        {
            Debug.LogWarning("[DebugCheats] WeaponInventory 또는 현재 무기를 찾을 수 없습니다.");
        }
    }

    private void TeleportToBossRoom()
    {
        if (_pc == null) _pc = FindFirstObjectByType<PlayerController>();

        if (_pc == null)
        {
            Debug.LogWarning("[DebugCheats] 플레이어를 찾을 수 없습니다.");
            return;
        }

        if (StageManager.Instance == null)
        {
            Debug.LogWarning("[DebugCheats] StageManager가 없습니다. StageScene에서만 사용 가능.");
            return;
        }

        RoomNode bossRoom = StageManager.Instance.GetRoomByType(RoomType.Boss);
        if (bossRoom == null)
        {
            Debug.LogWarning("[DebugCheats] 보스방을 찾을 수 없습니다.");
            return;
        }

        // 보스방의 이웃 방(보스방 바로 앞 방)으로 순간이동
        if (bossRoom.Neighbors.Count > 0)
        {
            RoomNode beforeBossRoom = bossRoom.Neighbors[0];
            if (beforeBossRoom.Controller != null)
            {
                _pc.transform.position = beforeBossRoom.Controller.transform.position;
                Debug.Log($"[DebugCheats] 보스방 앞 통로 방으로 순간이동: {beforeBossRoom.Controller.transform.position}");
            }
        }
        else
        {
            // 연결된 방이 없는 예외적인 경우 (혹은 직접 생성 맵의 경우), 원래대로 보스방 떨어짐
            if (bossRoom.Controller != null)
            {
                _pc.transform.position = bossRoom.Controller.transform.position;
                Debug.Log($"[DebugCheats] (통로방 없음) 보스방으로 순간이동: {bossRoom.Controller.transform.position}");
            }
        }
    }

    private void ToggleInfiniteGauge()
    {
        _infiniteGauge = !_infiniteGauge;
        Debug.Log($"[DebugCheats] 게이지 무한: {(_infiniteGauge ? "ON" : "OFF")}");
    }

    void LateUpdate()
    {
        if (_invincibleMode && _pc != null)
            _pc.isInvincible = true;

        if (_infiniteGauge && TimeManager.Instance != null)
            TimeManager.Instance.currentGauge = TimeManager.Instance.maxGauge;
    }
}