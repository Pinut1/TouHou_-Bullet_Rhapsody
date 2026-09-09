using UnityEngine;
using TMPro;

/// <summary>
/// 디버그용 치트키 모음
/// 별도 오브젝트에 붙여서 사용 (GameManager 오브젝트 권장)
///
/// [치트키 목록]
/// F1 — 치트 패널(OnGUI) 토글
/// F3 — 무적 모드 토글
/// F4 — 무기 데미지 100
/// F5 — 보스방으로 순간이동
/// F6 — 게이지 무한 토글
///
/// 키보드 없이도 F1 패널에서 전부 조작 가능 (공격력은 슬라이더로 미세 조절)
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

    // ─────────────────────────────────────────────
    //  OnGUI 패널 상태
    // ─────────────────────────────────────────────
    private bool  _showPanel = false;
    private Rect  _panelRect = new Rect(10, 10, 260, 0);  // 높이는 GUILayout이 자동 계산
    private float _damageSlider = -1f;                     // -1 = 아직 무기에서 안 읽음

    // 슬라이더로 데미지를 바꿀 때마다 Instantiate하면 ScriptableObject가 쌓이므로
    // 치트용 사본은 한 번만 만들어 재사용
    private WeaponData _weaponCopy;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F1))
            _showPanel = !_showPanel;

        if (Input.GetKeyDown(KeyCode.F3))
            ToggleInvincible();

        if (Input.GetKeyDown(KeyCode.F4))
            SetWeaponDamage(100);

        if (Input.GetKeyDown(KeyCode.F5))
            TeleportToBossRoom();

        if (Input.GetKeyDown(KeyCode.F6))
            ToggleInfiniteGauge();
    }

    // ─────────────────────────────────────────────
    //  OnGUI 치트 패널
    // ─────────────────────────────────────────────
    void OnGUI()
    {
        if (!_showPanel)
        {
            // 패널 닫힘 상태에서도 열 수 있는 작은 버튼 (키보드 없이 접근용)
            if (GUI.Button(new Rect(10, 10, 90, 24), "Cheats (F1)"))
                _showPanel = true;
            return;
        }

        _panelRect = GUILayout.Window(987654, _panelRect, DrawPanel, "DEBUG CHEATS (F1 닫기)");
    }

    private void DrawPanel(int id)
    {
        var inventory = FindFirstObjectByType<WeaponInventory>();

        // ── 토글류 ──
        bool inv = GUILayout.Toggle(_invincibleMode, $" 무적 모드 (F3) — {(_invincibleMode ? "ON" : "OFF")}");
        if (inv != _invincibleMode) ToggleInvincible();

        bool gauge = GUILayout.Toggle(_infiniteGauge, $" 게이지 무한 (F6) — {(_infiniteGauge ? "ON" : "OFF")}");
        if (gauge != _infiniteGauge) ToggleInfiniteGauge();

        GUILayout.Space(8);

        // ── 공격력 ──
        if (inventory != null && inventory.currentWeapon != null)
        {
            if (_damageSlider < 0f)
                _damageSlider = inventory.currentWeapon.weaponDamage;

            GUILayout.Label($"무기 데미지: {(int)_damageSlider}  (현재: {inventory.currentWeapon.weaponDamage})");
            _damageSlider = GUILayout.HorizontalSlider(_damageSlider, 1f, 500f);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("적용"))      SetWeaponDamage((int)_damageSlider);
            if (GUILayout.Button("100 (F4)")) { _damageSlider = 100f; SetWeaponDamage(100); }
            if (GUILayout.Button("500"))      { _damageSlider = 500f; SetWeaponDamage(500); }
            GUILayout.EndHorizontal();
        }
        else
        {
            GUILayout.Label("무기 데미지: (무기 없음)");
        }

        GUILayout.Space(8);

        // ── 플레이어 ──
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("HP 풀회복")) HealFull();
        if (GUILayout.Button("골드 +100")) AddGold(100);
        GUILayout.EndHorizontal();

        GUILayout.Space(8);

        // ── 이동 ──
        if (GUILayout.Button("보스방 앞으로 순간이동 (F5)"))
            TeleportToBossRoom();

        GUI.DragWindow();  // 타이틀바 드래그로 패널 이동
    }

    private void HealFull()
    {
        if (_ps == null) _ps = FindFirstObjectByType<PlayerStats>();
        if (_ps == null)
        {
            Debug.LogWarning("[DebugCheats] PlayerStats를 찾을 수 없습니다.");
            return;
        }
        _ps.Heal(_ps.maxHP);
        Debug.Log("[DebugCheats] HP 풀회복");
    }

    private void AddGold(int amount)
    {
        var inv = FindFirstObjectByType<PlayerInventory>();
        if (inv == null)
        {
            Debug.LogWarning("[DebugCheats] PlayerInventory를 찾을 수 없습니다.");
            return;
        }
        inv.AddGold(amount);
        Debug.Log($"[DebugCheats] 골드 +{amount} (현재: {inv.gold})");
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
        _ps.SetPersistentImmunity(PlayerStats.ImmunitySource.Debug, _invincibleMode);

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

    private void SetWeaponDamage(int damage)
    {
        WeaponInventory inventory = FindFirstObjectByType<WeaponInventory>();
        if (inventory == null || inventory.currentWeapon == null)
        {
            Debug.LogWarning("[DebugCheats] WeaponInventory 또는 현재 무기를 찾을 수 없습니다.");
            return;
        }

        // 원본 에셋 오염 방지: 치트용 사본에만 데미지 적용
        // 무기를 교체했으면(사본이 더 이상 장착 무기가 아니면) 새 사본 생성
        if (_weaponCopy == null || inventory.currentWeapon != _weaponCopy)
        {
            _weaponCopy = Object.Instantiate(inventory.currentWeapon);
            inventory.currentWeapon = _weaponCopy;
        }

        _weaponCopy.weaponDamage = damage;
        Debug.Log($"[DebugCheats] 무기 데미지 → {damage}");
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
        if (_ps != null)
            _ps.SetPersistentImmunity(PlayerStats.ImmunitySource.Debug, _invincibleMode);

        if (_infiniteGauge && TimeManager.Instance != null)
            TimeManager.Instance.currentGauge = TimeManager.Instance.maxGauge;
    }
}
