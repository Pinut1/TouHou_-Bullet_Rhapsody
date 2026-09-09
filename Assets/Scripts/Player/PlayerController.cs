using System;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    private static readonly int IsRollingAnim = Animator.StringToHash("IsRolling");
    private static readonly int InputX = Animator.StringToHash("InputX");
    private static readonly int InputY = Animator.StringToHash("InputY");
    private static readonly int IsMoving = Animator.StringToHash("IsMoving");

    public float moveSpeed = 5f;
    [Header("Rolling")]
    public float rollSpeed = 4f;
    public float rollDuration = 0.76f;
    public float rollCooldown = 1f;
    public bool isRolling;
    public bool isInvincible => _stats != null && _stats.IsImmune;
    public float RollCooldownRemaining => _rollCooldownRemaining;
    [Header("Legacy Bomb System")]
    public GameObject bombPrefab;
    public Transform bombSpawnPoint;

    public event Action<float, float> RollCooldownChanged;

    private Rigidbody2D _body;
    private Animator _animator;
    private PlayerInventory _inventory;
    private PlayerStats _stats;
    private PlayerBombController _bombController;
    private Vector2 _moveInput;
    private Vector2 _rollDirection;
    private float _rollRemaining;
    private float _rollCooldownRemaining;
    private bool _isReisen;

    private void Awake()
    {
        _body = GetComponent<Rigidbody2D>();
        _animator = GetComponent<Animator>();
        _inventory = GetComponent<PlayerInventory>();
        _stats = GetComponent<PlayerStats>();
        _bombController = GetComponent<PlayerBombController>();
    }

    public void InitializeRuntime(bool isReisen)
    {
        _body = GetComponent<Rigidbody2D>();
        _animator = GetComponent<Animator>();
        _inventory = GetComponent<PlayerInventory>();
        _stats = GetComponent<PlayerStats>();
        _bombController = GetComponent<PlayerBombController>();
        _isReisen = isReisen;
        if (_animator != null)
        {
            _animator.updateMode = isReisen ? AnimatorUpdateMode.UnscaledTime : AnimatorUpdateMode.Normal;
            _animator.speed = 1f;
        }
        isRolling = false;
        _rollRemaining = 0f;
        _rollCooldownRemaining = 0f;
        _stats?.SetPersistentImmunity(PlayerStats.ImmunitySource.Roll, false);
        PublishRoll();
    }

    private void FixedUpdate()
    {
        if (_body == null) return;
        float multiplier = Time.timeScale > 0f && Time.timeScale < 1f ? 1f / Time.timeScale : (Time.timeScale > 0f ? 1f : 0f);
        Vector2 direction = isRolling ? _rollDirection * rollSpeed : _moveInput * moveSpeed;
        _body.linearVelocity = direction * multiplier;
    }

    private void Update()
    {
        if (_stats != null && _stats.isDead)
        {
            SetAnimationPaused(false);
            StopMoving();
            return;
        }
        if ((TimeManager.Instance != null && TimeManager.Instance.IsGameplayPaused) ||
            (GameDirector.Instance != null && GameDirector.Instance.IsCutscenePlaying))
        {
            SetAnimationPaused(true);
            StopMoving();
            return;
        }

        bool hitstop = TimeManager.Instance != null && TimeManager.Instance.IsHitstopActive;
        SetAnimationPaused(hitstop);
        if (hitstop)
        {
            StopMoving();
            if (Input.GetKeyDown(KeyCode.Q)) HandleBomb();
            return;
        }

        _moveInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")).normalized;
        float delta = TimeManager.Instance != null ? TimeManager.Instance.PlayerActionRealDeltaTime : Time.unscaledDeltaTime;
        UpdateRoll(delta);
        UpdateAnimation();
        if (Input.GetKeyDown(KeyCode.Q)) HandleBomb();
    }

    private void HandleBomb()
    {
        if (_isReisen)
        {
            _bombController?.TryActivate();
            return;
        }
        if (_inventory == null || _inventory.Bombs <= 0 || bombPrefab == null || !_inventory.TryUseBomb()) return;
        Vector3 mouse = Camera.main != null ? Camera.main.ScreenToWorldPoint(Input.mousePosition) : transform.position;
        mouse.z = 0f;
        GameObject bomb = Instantiate(bombPrefab, bombSpawnPoint != null ? bombSpawnPoint.position : transform.position, Quaternion.identity);
        bomb.GetComponent<BombProjectile>()?.ThrowTo(mouse);
    }

    private void UpdateRoll(float delta)
    {
        if (_rollCooldownRemaining > 0f)
        {
            _rollCooldownRemaining = Mathf.Max(0f, _rollCooldownRemaining - delta);
            PublishRoll();
        }
        if (Input.GetKeyDown(KeyCode.Space) && !isRolling && _rollCooldownRemaining <= 0f)
        {
            isRolling = true;
            _rollDirection = _moveInput.sqrMagnitude > 0f ? _moveInput : Vector2.down;
            _rollRemaining = rollDuration;
            _rollCooldownRemaining = rollCooldown;
            _stats?.SetPersistentImmunity(PlayerStats.ImmunitySource.Roll, true);
            if (_animator != null) _animator.SetBool(IsRollingAnim, true);
            PublishRoll();
        }
        if (!isRolling) return;
        _rollRemaining -= delta;
        if (_rollRemaining > 0f) return;
        isRolling = false;
        _stats?.SetPersistentImmunity(PlayerStats.ImmunitySource.Roll, false);
        if (_animator != null) _animator.SetBool(IsRollingAnim, false);
    }

    private void StopMoving()
    {
        _moveInput = Vector2.zero;
        if (_body != null) _body.linearVelocity = Vector2.zero;
        UpdateAnimation();
    }

    private void UpdateAnimation()
    {
        if (_animator == null) return;
        bool moving = _moveInput.sqrMagnitude > 0.01f;
        _animator.SetBool(IsMoving, moving);
        if (!moving) return;
        _animator.SetFloat(InputX, _moveInput.x);
        _animator.SetFloat(InputY, _moveInput.y);
    }

    private void PublishRoll() => RollCooldownChanged?.Invoke(_rollCooldownRemaining, rollCooldown);

    private void SetAnimationPaused(bool paused)
    {
        if (_animator != null) _animator.speed = paused ? 0f : 1f;
    }
}
