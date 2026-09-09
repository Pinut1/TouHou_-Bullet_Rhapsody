using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Owns composed gameplay time. Full pause > hitstop > bullet time.</summary>
public class TimeManager : MonoBehaviour
{
    public sealed class PauseHandle : IDisposable
    {
        private TimeManager _manager;
        private readonly int _token;

        internal PauseHandle(TimeManager manager, int token)
        {
            _manager = manager;
            _token = token;
        }

        public void Dispose()
        {
            if (_manager == null) return;
            TimeManager manager = _manager;
            _manager = null;
            manager.ReleasePause(_token);
        }
    }

    public static TimeManager Instance { get; private set; }

    [Header("Legacy / non-Reisen Bullet Time")]
    public float maxGauge = 100f;
    public float currentGauge;
    public float gaugeConsumeRate = 30f;
    public float bulletTimeScale = 0.3f;

    public bool isBulletTime { get; private set; }
    public bool IsGameplayPaused => _pauseOwners.Count > 0;
    public bool IsHitstopActive => _hitstopRemaining > 0f;
    public float GameplayRealDeltaTime => IsGameplayPaused ? 0f : Time.unscaledDeltaTime;
    public float PlayerActionRealDeltaTime => IsGameplayPaused || IsHitstopActive || IsValidationOverlayActive
        ? 0f
        : Time.unscaledDeltaTime;
    private bool IsValidationOverlayActive =>
        ValidationRuntimeContext.IsActive && ValidationRuntimeContext.HasLoadingRequest;

    private const float BaseFixedDeltaTime = 0.02f;
    private int _fullPauseDepth;
    private int _nextPauseToken;
    private readonly Dictionary<int, object> _pauseOwners = new();
    private readonly Stack<PauseHandle> _legacyCutscenePauses = new();
    private float _hitstopRemaining;
    private bool _bulletTimeRequested;
    private PlayerCombatKit _reisenKit;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            if (ValidationRuntimeContext.IsActive && Instance.gameObject.scene != gameObject.scene)
            {
                TimeManager previous = Instance;
                Instance = this;
                Destroy(previous);
                return;
            }
            Destroy(this);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        _reisenKit = GetComponent<PlayerCombatKit>();
        if (_reisenKit == null || !_reisenKit.IsReisen)
        {
            maxGauge += PermanentData.GetGaugeBonus();
            currentGauge = maxGauge;
        }
        ApplyTimeScale();
    }

    public void BindPlayerCombatKit(PlayerCombatKit kit)
    {
        _reisenKit = kit;
        if (_reisenKit != null) _reisenKit.ConfigureFromTimeManager(this);
        RefreshAbilityRequest();
    }

    private void Update()
    {
        if (_hitstopRemaining > 0f && !IsGameplayPaused)
            _hitstopRemaining = Mathf.Max(0f, _hitstopRemaining - Time.unscaledDeltaTime);

        bool held = !IsValidationOverlayActive && !CombatValidationFlow.BlocksPointerInput && Input.GetMouseButton(1);
        if (_reisenKit != null && _reisenKit.IsReisen)
            _bulletTimeRequested = _reisenKit.UpdateAbility(held, PlayerActionRealDeltaTime);
        else
            UpdateLegacyBulletTime(held);

        isBulletTime = _bulletTimeRequested && !IsGameplayPaused && !IsHitstopActive;
        ApplyTimeScale();
    }

    private void UpdateLegacyBulletTime(bool held)
    {
        if (IsGameplayPaused) return;
        _bulletTimeRequested = held && currentGauge > 0f;
        if (!_bulletTimeRequested) return;
        currentGauge = Mathf.Max(0f, currentGauge - gaugeConsumeRate * Time.unscaledDeltaTime);
        if (currentGauge <= 0f) _bulletTimeRequested = false;
    }

    private void ApplyTimeScale()
    {
        float scale = IsGameplayPaused || IsHitstopActive ? 0f : (_bulletTimeRequested ? bulletTimeScale : 1f);
        Time.timeScale = scale;
        Time.fixedDeltaTime = BaseFixedDeltaTime * Mathf.Max(scale, 0.0001f);
    }

    public void AddGauge(float amount)
    {
        if (_reisenKit != null && _reisenKit.IsReisen) { _reisenKit.AddGauge(amount); return; }
        currentGauge = Mathf.Min(currentGauge + amount, maxGauge);
    }

    public PauseHandle AcquirePause(object owner)
    {
        int token = ++_nextPauseToken;
        _pauseOwners[token] = owner ?? this;
        _fullPauseDepth = _pauseOwners.Count;
        ApplyTimeScale();
        return new PauseHandle(this, token);
    }

    public void ReleasePausesOwnedBy(object owner)
    {
        if (owner == null || _pauseOwners.Count == 0) return;
        var tokens = new List<int>();
        foreach (var pair in _pauseOwners)
            if (ReferenceEquals(pair.Value, owner)) tokens.Add(pair.Key);
        foreach (int token in tokens) _pauseOwners.Remove(token);
        _fullPauseDepth = _pauseOwners.Count;
        RefreshAbilityRequest();
        ApplyTimeScale();
    }

    public void PauseForCutscene()
    {
        _legacyCutscenePauses.Push(AcquirePause(_legacyCutscenePauses));
    }

    public void ResumeFromCutscene()
    {
        if (_legacyCutscenePauses.Count > 0) _legacyCutscenePauses.Pop().Dispose();
    }

    private void ReleasePause(int token)
    {
        if (!_pauseOwners.Remove(token)) return;
        _fullPauseDepth = _pauseOwners.Count;
        RefreshAbilityRequest();
        ApplyTimeScale();
    }

    private void RefreshAbilityRequest()
    {
        bool held = !IsValidationOverlayActive && Input.GetMouseButton(1);
        if (_reisenKit != null && _reisenKit.IsReisen)
            _bulletTimeRequested = _reisenKit.UpdateAbility(held, 0f);
        else
            _bulletTimeRequested = held && currentGauge > 0f;
        isBulletTime = _bulletTimeRequested && !IsGameplayPaused && !IsHitstopActive;
    }

    public void RequestHitstop(float realSeconds)
    {
        _hitstopRemaining = Mathf.Max(_hitstopRemaining, Mathf.Max(0f, realSeconds));
        ApplyTimeScale();
    }

    public void ClearTransientOwners()
    {
        _pauseOwners.Clear();
        _legacyCutscenePauses.Clear();
        _fullPauseDepth = 0;
        _hitstopRemaining = 0f;
        _bulletTimeRequested = false;
        isBulletTime = false;
        ApplyTimeScale();
    }

    private void OnDisable() { if (ReferenceEquals(Instance, this)) ClearTransientOwners(); }
    private void OnDestroy()
    {
        if (!ReferenceEquals(Instance, this)) return;
        ClearTransientOwners();
        Instance = null;
    }
}
