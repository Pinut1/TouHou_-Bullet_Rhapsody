using System;
using UnityEngine;

/// <summary>Coordinates player restoration and publishes readiness only after every component is initialized.</summary>
public class PlayerRuntimeBootstrap : MonoBehaviour
{
    public static event Action<PlayerRuntimeBootstrap> PlayerReady;
    public static event Action<PlayerRuntimeBootstrap> PlayerUnavailable;

    public bool IsInitialized { get; private set; }
    public bool IsReisen { get; private set; }
    public int StageNumber { get; private set; }
    public PlayerCombatKit CombatKit { get; private set; }

    private PlayerStats _stats;
    private PlayerInventory _inventory;
    private WeaponInventory _weapons;
    private WeaponController _weaponController;
    private PlayerController _controller;
    private PlayerBombController _bombs;
    private TimeManager _timeManager;

    private void Start()
    {
        if (!IsInitialized)
            InitializeForStage(GameData.Instance != null ? GameData.Instance.currentStage : 1);
    }

    public static PlayerRuntimeBootstrap EnsureAndInitialize(GameObject player, int stageNumber)
    {
        if (player == null) return null;
        PlayerController parentController = player.GetComponentInParent<PlayerController>(true);
        GameObject root = parentController != null ? parentController.gameObject : player.transform.root.gameObject;
        PlayerRuntimeBootstrap bootstrap = root.GetComponent<PlayerRuntimeBootstrap>();
        if (bootstrap == null) bootstrap = root.AddComponent<PlayerRuntimeBootstrap>();
        if (root.GetComponent<PlayerCombatKit>() == null) root.AddComponent<PlayerCombatKit>();
        if (root.GetComponent<PlayerBombController>() == null) root.AddComponent<PlayerBombController>();
        if (root.GetComponentInChildren<PlayerHitbox>(true) == null && root.GetComponent<Collider2D>() != null)
            root.AddComponent<PlayerHitbox>();
        bootstrap.CacheComponents();
        bootstrap.InitializeForStage(stageNumber);
        return bootstrap;
    }

    public void InitializeForStage(int stageNumber)
    {
        if (IsInitialized) return;
        StageNumber = Mathf.Max(1, stageNumber);
        IsReisen = GameData.Instance == null || GameData.Instance.selectedCharacter == GameData.CharacterType.Reisen;

        GameData data = GameData.Instance;
        bool snapshot = data != null && data.hasRunPlayerData;

        CacheComponents();

        CombatKit?.ConfigureFromTimeManager(_timeManager);
        _stats?.InitializeFromSnapshot(data, snapshot);
        _inventory?.InitializeFromSnapshot(data, snapshot, IsReisen);
        _weapons?.InitializeFromSnapshot(data, snapshot, IsReisen);
        CombatKit?.Initialize(IsReisen, data != null ? data.savedGauge : 0f, snapshot && data.hasReisenCombatSnapshot);
        int restoredBombCapacity = snapshot && data.hasReisenCombatSnapshot ? data.savedBombCapacity : 0;
        _bombs?.Initialize(IsReisen, restoredBombCapacity);

        if (IsReisen && _inventory != null && _bombs != null)
        {
            int lastRefill = data != null ? data.lastBombRefillStage : 0;
            if (!snapshot || lastRefill != StageNumber)
            {
                _inventory.RefillBombs();
                if (data != null) data.lastBombRefillStage = StageNumber;
            }
        }

        _weaponController?.InitializeFromSnapshot(data, snapshot, IsReisen);
        _controller?.InitializeRuntime(IsReisen);
        foreach (PlayerHitbox hitbox in GetComponentsInChildren<PlayerHitbox>(true))
            hitbox.InitializeRuntime();
        _timeManager?.BindPlayerCombatKit(CombatKit);
        IsInitialized = true;
        PlayerReady?.Invoke(this);
    }

    public void SaveTo(GameData data)
    {
        if (data == null || !IsInitialized) return;
        CacheComponents();
        _stats?.SaveTo(data);
        _inventory?.SaveTo(data);
        _weapons?.SaveTo(data);
        _weaponController?.SaveTo(data);

        if (IsReisen && CombatKit != null)
        {
            data.savedGauge = CombatKit.CurrentGauge;
            data.savedBombCapacity = _bombs?.Capacity ?? 1;
            data.hasReisenCombatSnapshot = true;
        }
        data.hasRunPlayerData = true;
    }

    private void CacheComponents()
    {
        _stats = GetComponent<PlayerStats>();
        _inventory = GetComponent<PlayerInventory>();
        _weapons = GetComponent<WeaponInventory>();
        _weaponController = GetComponentInChildren<WeaponController>(true);
        _controller = GetComponent<PlayerController>();
        CombatKit = GetComponent<PlayerCombatKit>();
        _bombs = GetComponent<PlayerBombController>();
        _timeManager = GetComponent<TimeManager>();
    }

    private void OnDestroy()
    {
        if (IsInitialized) PlayerUnavailable?.Invoke(this);
    }
}
