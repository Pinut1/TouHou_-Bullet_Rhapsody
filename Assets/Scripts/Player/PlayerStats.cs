using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerStats : MonoBehaviour, IDamageable
{
    public enum ImmunitySource { Roll, Hit, Bomb, Debug }

    public static event Action OnPlayerDeath;
    public event Action<int, int> HealthChanged;
    public event Action<int, int> ArmorChanged;
    public event Action DamageQueued;
    public event Action DamageCommitted;

    [Header("HP Settings")]
    public int maxHP = 5;
    public int currentHP;
    [Header("Armor Settings")]
    public int maxArmor = 3;
    public int currentArmor;
    [Header("Other Stats")]
    public float moveSpeedMultiplier = 1f;
    public int luck;
    public float abilityGauge;
    [Header("Flags")]
    public bool isDead;
    public bool hasTakenDamage;
    [Header("Damage Timing")]
    [SerializeField] private float damagePendingSeconds = 0.3f;
    [SerializeField] private float hitstopSeconds = 0.05f;
    [Header("I-Frames")]
    public float iFrameDuration = 1f;
    public float blinkInterval = 0.1f;

    public bool HasPendingDamage => _pendingDamage > 0;
    public float PendingDamageRemaining => _pendingRemaining;
    public bool IsImmune => _persistentImmunity.Count > 0 || _timedImmunity.Count > 0;

    private readonly HashSet<ImmunitySource> _persistentImmunity = new();
    private readonly Dictionary<ImmunitySource, float> _timedImmunity = new();
    private int _pendingDamage;
    private float _pendingRemaining;
    private bool _pendingExpired;
    private bool _isReisen;
    private SpriteRenderer _spriteRenderer;
    private float _blinkRemaining;
    private int _configuredBaseMaxHP = -1;

    private void Awake() => _spriteRenderer = GetComponent<SpriteRenderer>();

    public void InitializeFromSnapshot(GameData data, bool hasSnapshot)
    {
        if (_configuredBaseMaxHP < 0) _configuredBaseMaxHP = maxHP;
        maxHP = _configuredBaseMaxHP + PermanentData.GetMaxHPBonus();
        _isReisen = data == null || data.selectedCharacter == GameData.CharacterType.Reisen;
        currentHP = hasSnapshot && data.savedHP >= 0 ? Mathf.Clamp(data.savedHP, 0, maxHP) : maxHP;
        currentArmor = hasSnapshot ? Mathf.Clamp(data.savedArmor, 0, maxArmor) : 0;
        isDead = currentHP <= 0;
        hasTakenDamage = hasSnapshot && data != null && data.savedHasTakenDamage;
        ClearTransientState();
        HealthChanged?.Invoke(currentHP, maxHP);
        ArmorChanged?.Invoke(currentArmor, maxArmor);
    }

    public void SaveTo(GameData data)
    {
        data.savedHP = currentHP;
        data.savedArmor = currentArmor;
        data.savedHasTakenDamage = hasTakenDamage;
    }

    public void TakeDamage(int damage) => TryQueueDamage(damage);

    public bool TryQueueDamage(int damage)
    {
        if (damage <= 0 || isDead || IsImmune || HasPendingDamage) return false;

        if (!_isReisen)
        {
            CommitDamage(damage);
            return true;
        }

        _pendingDamage = damage;
        _pendingRemaining = damagePendingSeconds;
        _pendingExpired = false;
        DamageQueued?.Invoke();
        TimeManager.Instance?.RequestHitstop(hitstopSeconds);
        return true;
    }

    private void Update()
    {
        float delta = TimeManager.Instance != null
            ? TimeManager.Instance.GameplayRealDeltaTime
            : (Time.timeScale > 0f ? Time.unscaledDeltaTime : 0f);
        AdvanceTimers(delta);
    }

    private void LateUpdate()
    {
        if (!_pendingExpired || !HasPendingDamage) return;
        PlayerBombController bomb = GetComponent<PlayerBombController>();
        if (bomb != null && bomb.WasActivatedThisFrame) return;
        int damage = _pendingDamage;
        CancelPendingDamage();
        CommitDamage(damage);
    }

    private void AdvanceTimers(float delta)
    {
        if (delta <= 0f) return;
        if (HasPendingDamage && !_pendingExpired)
        {
            _pendingRemaining -= delta;
            if (_pendingRemaining <= 0f) _pendingExpired = true;
        }

        if (_timedImmunity.Count > 0)
        {
            var keys = new List<ImmunitySource>(_timedImmunity.Keys);
            foreach (ImmunitySource source in keys)
            {
                float remaining = _timedImmunity[source] - delta;
                if (remaining <= 0f) _timedImmunity.Remove(source);
                else _timedImmunity[source] = remaining;
            }
        }

        if (_blinkRemaining > 0f && _spriteRenderer != null)
        {
            _blinkRemaining = Mathf.Max(0f, _blinkRemaining - delta);
            bool dim = Mathf.FloorToInt(_blinkRemaining / Mathf.Max(0.01f, blinkInterval)) % 2 == 0;
            _spriteRenderer.color = dim ? new Color(1f, 1f, 1f, 0.3f) : Color.white;
            if (_blinkRemaining <= 0f) _spriteRenderer.color = Color.white;
        }
    }

    public void AdvanceDamageWindowForTests(float delta, bool successfulBombThisFrame = false)
    {
        AdvanceTimers(delta);
        if (_pendingExpired && HasPendingDamage && !successfulBombThisFrame)
        {
            int damage = _pendingDamage;
            CancelPendingDamage();
            CommitDamage(damage);
        }
    }

    public bool CancelPendingDamage()
    {
        if (!HasPendingDamage) return false;
        _pendingDamage = 0;
        _pendingRemaining = 0f;
        _pendingExpired = false;
        return true;
    }

    private void CommitDamage(int damage)
    {
        if (isDead || damage <= 0) return;
        hasTakenDamage = true;
        int remaining = damage;
        if (currentArmor > 0)
        {
            int absorbed = Mathf.Min(currentArmor, remaining);
            currentArmor -= absorbed;
            remaining -= absorbed;
            ArmorChanged?.Invoke(currentArmor, maxArmor);
        }
        if (remaining > 0)
        {
            currentHP = Mathf.Max(0, currentHP - remaining);
            HealthChanged?.Invoke(currentHP, maxHP);
        }
        DamageCommitted?.Invoke();

        if (currentHP <= 0)
        {
            isDead = true;
            TimeManager.Instance?.ClearTransientOwners();
            OnPlayerDeath?.Invoke();
            return;
        }

        GrantImmunity(ImmunitySource.Hit, iFrameDuration);
        _blinkRemaining = iFrameDuration;
    }

    public void GrantImmunity(ImmunitySource source, float gameplayRealSeconds)
    {
        if (gameplayRealSeconds <= 0f) return;
        if (_timedImmunity.TryGetValue(source, out float old))
            _timedImmunity[source] = Mathf.Max(old, gameplayRealSeconds);
        else
            _timedImmunity.Add(source, gameplayRealSeconds);
    }

    public void SetPersistentImmunity(ImmunitySource source, bool active)
    {
        if (active) _persistentImmunity.Add(source);
        else _persistentImmunity.Remove(source);
    }

    public bool HasImmunity(ImmunitySource source) => _persistentImmunity.Contains(source) || _timedImmunity.ContainsKey(source);

    public void ClearTransientState()
    {
        CancelPendingDamage();
        _timedImmunity.Clear();
        _persistentImmunity.Clear();
        _blinkRemaining = 0f;
        if (_spriteRenderer != null) _spriteRenderer.color = Color.white;
    }

    public void Heal(int amount)
    {
        int next = Mathf.Min(currentHP + Mathf.Max(0, amount), maxHP);
        if (next == currentHP) return;
        currentHP = next;
        HealthChanged?.Invoke(currentHP, maxHP);
    }

    public void AddArmor(int amount)
    {
        int next = Mathf.Min(currentArmor + Mathf.Max(0, amount), maxArmor);
        if (next == currentArmor) return;
        currentArmor = next;
        ArmorChanged?.Invoke(currentArmor, maxArmor);
    }
}
