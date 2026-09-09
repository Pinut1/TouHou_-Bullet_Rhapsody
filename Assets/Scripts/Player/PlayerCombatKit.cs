using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Reisen-only combat state. The component may exist on a shared prefab but stays inert for other characters.</summary>
public class PlayerCombatKit : MonoBehaviour
{
    [Header("Ability")]
    [SerializeField] private float baseMaxGauge = 100f;
    [SerializeField] private float gaugeConsumeRate = 20f;
    [SerializeField] private float idleRecoveryPerSecond = 1f;
    [SerializeField] private float grazeReward = 3f;
    [SerializeField] private float grazeMarginWorldUnits = 0.15f;

    public event Action<float, float> GaugeChanged;
    public event Action<bool> AbilityStateChanged;

    public bool IsReisen { get; private set; }
    public bool IsInitialized { get; private set; }
    public bool IsUsingAbility { get; private set; }
    public float CurrentGauge { get; private set; }
    public float MaxGauge { get; private set; }
    public WeaponData FixedWeapon => _weaponInventory != null ? _weaponInventory.DefaultPistol : null;
    public int CurrentAmmo => _weaponController != null ? _weaponController.currentAmmo : 0;
    public int MaxAmmo => FixedWeapon != null ? FixedWeapon.maxAmmo : 0;
    public float RollCooldownRemaining => _playerController != null ? _playerController.RollCooldownRemaining : 0f;
    public float RollCooldownDuration => _playerController != null ? _playerController.rollCooldown : 0f;

    private readonly HashSet<long> _grazedActivations = new();
    private readonly List<GrazeCandidate> _grazeCandidates = new();
    private PlayerStats _stats;
    private PlayerController _playerController;
    private WeaponInventory _weaponInventory;
    private WeaponController _weaponController;
    private bool _actualHitThisFrame;

    private readonly struct GrazeCandidate
    {
        public readonly EnemyBullet Bullet;
        public readonly uint ActivationId;
        public GrazeCandidate(EnemyBullet bullet) { Bullet = bullet; ActivationId = bullet.ActivationId; }
    }

    public void ConfigureFromTimeManager(TimeManager manager)
    {
        if (manager == null) return;
        baseMaxGauge = manager.maxGauge;
        gaugeConsumeRate = manager.gaugeConsumeRate;
    }

    public void Initialize(bool isReisen, float restoredGauge, bool hasSnapshot)
    {
        IsReisen = isReisen;
        IsInitialized = true;
        _stats = GetComponent<PlayerStats>();
        _playerController = GetComponent<PlayerController>();
        _weaponInventory = GetComponent<WeaponInventory>();
        _weaponController = GetComponentInChildren<WeaponController>(true);

        MaxGauge = Mathf.Max(0f, baseMaxGauge + PermanentData.GetGaugeBonus());
        CurrentGauge = hasSnapshot ? Mathf.Clamp(restoredGauge, 0f, MaxGauge) : MaxGauge;
        SetAbilityState(false);

        if (IsReisen)
            EnsureGrazeSensor();

        GaugeChanged?.Invoke(CurrentGauge, MaxGauge);
    }

    public bool UpdateAbility(bool held, float gameplayRealDelta)
    {
        if (!IsReisen || !IsInitialized)
        {
            SetAbilityState(false);
            return false;
        }

        bool canUse = held && CurrentGauge > 0f && (_stats == null || !_stats.isDead);
        SetAbilityState(canUse);
        if (canUse)
        {
            SetGauge(CurrentGauge - gaugeConsumeRate * gameplayRealDelta);
            if (CurrentGauge <= 0f) SetAbilityState(false);
        }
        else if (!held && gameplayRealDelta > 0f && (_stats == null || !_stats.isDead))
        {
            SetGauge(CurrentGauge + idleRecoveryPerSecond * gameplayRealDelta);
        }

        return IsUsingAbility;
    }

    public void AddGauge(float amount)
    {
        if (!IsReisen || amount <= 0f) return;
        SetGauge(CurrentGauge + amount);
    }

    public void NotifyActualHitThisFrame() => _actualHitThisFrame = true;

    public void QueueGrazeCandidate(EnemyBullet bullet)
    {
        if (bullet != null && IsReisen) _grazeCandidates.Add(new GrazeCandidate(bullet));
    }

    private void LateUpdate()
    {
        ConfirmGrazes();
        _actualHitThisFrame = false;
        _grazeCandidates.Clear();
    }

    private void ConfirmGrazes()
    {
        if (!IsReisen || _grazeCandidates.Count == 0 || _actualHitThisFrame) return;
        if (_stats == null || _stats.isDead || _stats.IsImmune || _stats.HasPendingDamage) return;
        if (TimeManager.Instance != null && TimeManager.Instance.IsGameplayPaused) return;

        foreach (GrazeCandidate candidate in _grazeCandidates)
        {
            EnemyBullet bullet = candidate.Bullet;
            if (bullet == null || !bullet.gameObject.activeInHierarchy) continue;
            if (bullet.ActivationId != candidate.ActivationId) continue;
            long key = ((long)bullet.GetInstanceID() << 32) ^ candidate.ActivationId;
            if (_grazedActivations.Add(key)) AddGauge(grazeReward);
        }
    }

    private void SetGauge(float value)
    {
        float next = Mathf.Clamp(value, 0f, MaxGauge);
        if (Mathf.Approximately(next, CurrentGauge)) return;
        CurrentGauge = next;
        GaugeChanged?.Invoke(CurrentGauge, MaxGauge);
    }

    private void SetAbilityState(bool active)
    {
        if (IsUsingAbility == active) return;
        IsUsingAbility = active;
        AbilityStateChanged?.Invoke(active);
    }

    private void EnsureGrazeSensor()
    {
        PlayerHitbox hitbox = GetComponentInChildren<PlayerHitbox>(true);
        if (hitbox == null) return;

        Transform sensorTransform = hitbox.transform.Find("ReisenGrazeSensor");
        GameObject sensorObject;
        if (sensorTransform == null)
        {
            sensorObject = new GameObject("ReisenGrazeSensor");
            sensorObject.transform.SetParent(hitbox.transform, false);
        }
        else sensorObject = sensorTransform.gameObject;

        sensorObject.layer = hitbox.gameObject.layer;
        CircleCollider2D sensor = sensorObject.GetComponent<CircleCollider2D>();
        if (sensor == null) sensor = sensorObject.AddComponent<CircleCollider2D>();
        sensor.isTrigger = true;

        Collider2D actual = hitbox.GetComponent<Collider2D>();
        float worldRadius = actual != null ? Mathf.Max(actual.bounds.extents.x, actual.bounds.extents.y) : 0.1f;
        Vector3 centerWorld = actual != null ? actual.bounds.center : hitbox.transform.position;
        sensorObject.transform.position = centerWorld;
        float scale = Mathf.Max(Mathf.Abs(sensorObject.transform.lossyScale.x), Mathf.Abs(sensorObject.transform.lossyScale.y), 0.0001f);
        sensor.radius = (worldRadius + grazeMarginWorldUnits) / scale;

        ReisenGrazeSensor relay = sensorObject.GetComponent<ReisenGrazeSensor>();
        if (relay == null) relay = sensorObject.AddComponent<ReisenGrazeSensor>();
        relay.Bind(this);
    }

    private void OnDisable()
    {
        SetAbilityState(false);
        _grazeCandidates.Clear();
        _actualHitThisFrame = false;
    }
}
