using System;
using System.Collections;
using UnityEngine;

public class WeaponController : MonoBehaviour
{
    [Header("References")]
    public Transform weaponSprite;
    public SpriteRenderer weaponRenderer;
    public SpriteRenderer playerRenderer;
    [Header("Sorting")]
    public int sortOrderFront = 10;
    public int sortOrderBack = -10;
    [Header("Shooting")]
    public Transform firePoint;
    [Header("Ammo")]
    public int currentAmmo;
    public bool isReloading;
    [HideInInspector] public float reloadProgress;
    public int[] savedAmmo = new int[3];

    public event Action<int, int> AmmoChanged;
    public event Action<bool, float> ReloadChanged;
    public event Action ShotFired;
    public bool IsFixedMode { get; private set; }

    private Camera _mainCamera;
    private WeaponInventory _inventory;
    private PlayerStats _stats;
    private float _fireCooldown;
    private Coroutine _reloadRoutine;

    private void Awake()
    {
        _inventory = GetComponentInParent<WeaponInventory>();
        _stats = GetComponentInParent<PlayerStats>();
    }

    public void InitializeFromSnapshot(GameData data, bool hasSnapshot, bool isReisen)
    {
        CancelReload();
        _mainCamera = Camera.main;
        _inventory = GetComponentInParent<WeaponInventory>();
        _stats = GetComponentInParent<PlayerStats>();
        IsFixedMode = isReisen;
        if (savedAmmo == null || savedAmmo.Length != 3) savedAmmo = new int[3];

        WeaponData weapon = ActiveWeapon;
        if (isReisen)
        {
            int ammo = weapon != null ? weapon.maxAmmo : 0;
            if (hasSnapshot && data != null)
            {
                if (data.hasReisenCombatSnapshot && data.savedFixedAmmo >= 0)
                    ammo = data.savedFixedAmmo;
                else if (data.savedWeaponSlots != null && data.savedWeaponSlots.Length > 0 &&
                         data.savedAmmoSlots != null && data.savedAmmoSlots.Length > 0 &&
                         data.savedWeaponSlots[0] == weapon)
                    ammo = data.savedAmmoSlots[0];
            }
            currentAmmo = weapon != null ? Mathf.Clamp(ammo, 0, weapon.maxAmmo) : 0;
            savedAmmo[0] = currentAmmo;
        }
        else if (hasSnapshot && data != null && data.savedAmmoSlots != null && data.savedAmmoSlots.Length >= 3)
        {
            for (int i = 0; i < 3; i++) savedAmmo[i] = data.savedAmmoSlots[i];
            currentAmmo = weapon != null ? Mathf.Clamp(savedAmmo[_inventory.currentWeaponIndex], 0, weapon.maxAmmo) : 0;
        }
        else
        {
            for (int i = 0; i < 3; i++)
                savedAmmo[i] = _inventory.weaponInventory[i] != null ? _inventory.weaponInventory[i].maxAmmo : 0;
            currentAmmo = savedAmmo[0];
        }

        PublishAmmo();
        if (currentAmmo == 0 && weapon != null) BeginReload();
    }

    public void SaveTo(GameData data)
    {
        if (_inventory == null) return;
        savedAmmo[_inventory.currentWeaponIndex] = currentAmmo;
        if (data.savedAmmoSlots == null || data.savedAmmoSlots.Length != 3) data.savedAmmoSlots = new int[3];
        for (int i = 0; i < 3; i++) data.savedAmmoSlots[i] = savedAmmo[i];
        if (IsFixedMode) data.savedFixedAmmo = currentAmmo;
    }

    private WeaponData ActiveWeapon => _inventory != null
        ? (IsFixedMode ? _inventory.DefaultPistol : _inventory.currentWeapon)
        : null;

    private void Update()
    {
        if (_mainCamera == null) _mainCamera = Camera.main;
        if (IsInputBlocked()) return;

        float delta = TimeManager.Instance != null ? TimeManager.Instance.PlayerActionRealDeltaTime :
            (Time.timeScale > 0f ? Time.unscaledDeltaTime : 0f);
        _fireCooldown = Mathf.Max(0f, _fireCooldown - delta);
        RotateTowardsMouse();
        UpdateSorting();
        if (Input.GetMouseButton(0) && !CombatValidationFlow.BlocksPointerInput) TryFire();
        if (Input.GetKeyDown(KeyCode.R)) BeginReload();
    }

    public bool TryFire()
    {
        WeaponData weapon = ActiveWeapon;
        if (IsInputBlocked() || weapon == null || isReloading || currentAmmo <= 0 || _fireCooldown > 0f) return false;
        _fireCooldown = Mathf.Max(0f, weapon.fireRate);
        FireWeapon(weapon);
        currentAmmo--;
        PublishAmmo();
        ShotFired?.Invoke();
        if (currentAmmo <= 0) BeginReload();
        return true;
    }

    private void FireWeapon(WeaponData weapon)
    {
        if (firePoint == null) return;
        if (weapon.isHitscan) { HitscanShot(weapon); return; }
        int count = Mathf.Max(1, weapon.bulletsPerShot);
        float baseAngle = firePoint.rotation.eulerAngles.z;
        float startAngle = baseAngle - weapon.spreadAngle * (count - 1) * 0.5f;
        for (int i = 0; i < count; i++)
        {
            Quaternion rotation = Quaternion.Euler(0f, 0f, startAngle + weapon.spreadAngle * i);
            GameObject bullet = Instantiate(weapon.bulletPrefab, firePoint.position, rotation);
            bullet.GetComponent<BulletController>()?.Init(weapon.bulletSpeed, weapon.bulletLifeTime, weapon.weaponDamage);
        }
    }

    private void HitscanShot(WeaponData weapon)
    {
        Vector2 origin = firePoint.position;
        Vector2 direction = firePoint.right;
        RaycastHit2D hit = Physics2D.Raycast(origin, direction, weapon.hitscanRange, LayerMask.GetMask("Enemy", "Wall"));
        Vector2 end = hit.collider != null ? hit.point : origin + direction * weapon.hitscanRange;
        if (hit.collider != null) hit.collider.GetComponentInParent<IDamageable>()?.TakeDamage(weapon.weaponDamage);
        StartCoroutine(LaserVisual(origin, end, weapon.laserDuration));
    }

    private IEnumerator LaserVisual(Vector2 start, Vector2 end, float duration)
    {
        GameObject laser = new("Laser");
        LineRenderer line = laser.AddComponent<LineRenderer>();
        line.startWidth = line.endWidth = 0.05f;
        line.positionCount = 2;
        line.SetPosition(0, start);
        line.SetPosition(1, end);
        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null) line.material = new Material(shader);
        line.startColor = line.endColor = Color.red;
        line.sortingLayerName = weaponRenderer != null ? weaponRenderer.sortingLayerName : "Default";
        line.sortingOrder = 999;
        float remaining = duration;
        while (remaining > 0f)
        {
            remaining -= TimeManager.Instance != null ? TimeManager.Instance.GameplayRealDeltaTime : Time.unscaledDeltaTime;
            yield return null;
        }
        Destroy(laser);
    }

    public void BeginReload()
    {
        WeaponData weapon = ActiveWeapon;
        if (IsInputBlocked() || weapon == null || isReloading || currentAmmo >= weapon.maxAmmo) return;
        _reloadRoutine = StartCoroutine(Reload(weapon));
    }

    private IEnumerator Reload(WeaponData weapon)
    {
        isReloading = true;
        reloadProgress = 0f;
        ReloadChanged?.Invoke(true, 0f);
        float elapsed = 0f;
        while (elapsed < weapon.reloadTime)
        {
            if (_stats != null && _stats.isDead) { CancelReload(); yield break; }
            elapsed += TimeManager.Instance != null ? TimeManager.Instance.PlayerActionRealDeltaTime :
                (Time.timeScale > 0f ? Time.unscaledDeltaTime : 0f);
            reloadProgress = weapon.reloadTime <= 0f ? 1f : Mathf.Clamp01(elapsed / weapon.reloadTime);
            ReloadChanged?.Invoke(true, reloadProgress);
            yield return null;
        }
        currentAmmo = weapon.maxAmmo;
        isReloading = false;
        reloadProgress = 0f;
        _reloadRoutine = null;
        PublishAmmo();
        ReloadChanged?.Invoke(false, 0f);
    }

    public void CancelReload()
    {
        if (_reloadRoutine != null) StopCoroutine(_reloadRoutine);
        _reloadRoutine = null;
        isReloading = false;
        reloadProgress = 0f;
        ReloadChanged?.Invoke(false, 0f);
    }

    public void OnWeaponChanged(int oldIndex, int newIndex)
    {
        if (IsFixedMode) return;
        savedAmmo[oldIndex] = currentAmmo;
        CancelReload();
        WeaponData next = _inventory.weaponInventory[newIndex];
        currentAmmo = next != null ? Mathf.Clamp(savedAmmo[newIndex], 0, next.maxAmmo) : 0;
        PublishAmmo();
    }

    public void InitSlotAmmo(int slotIndex, int ammo)
    {
        if (slotIndex >= 0 && slotIndex < savedAmmo.Length) savedAmmo[slotIndex] = Mathf.Max(0, ammo);
    }

    private void PublishAmmo() => AmmoChanged?.Invoke(currentAmmo, ActiveWeapon != null ? ActiveWeapon.maxAmmo : 0);

    private bool IsInputBlocked()
    {
        if (_stats != null && _stats.isDead) return true;
        if (TimeManager.Instance != null && (TimeManager.Instance.IsGameplayPaused || TimeManager.Instance.IsHitstopActive)) return true;
        return GameDirector.Instance != null && GameDirector.Instance.IsCutscenePlaying;
    }

    private void RotateTowardsMouse()
    {
        if (_mainCamera == null || weaponSprite == null) return;
        Vector3 mouse = _mainCamera.ScreenToWorldPoint(Input.mousePosition); mouse.z = 0f;
        Vector2 direction = (mouse - transform.position).normalized;
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        weaponSprite.localScale = mouse.x < transform.position.x ? new Vector3(1f, -1f, 1f) : Vector3.one;
    }

    private void UpdateSorting()
    {
        if (_mainCamera == null || weaponRenderer == null) return;
        Vector3 mouse = _mainCamera.ScreenToWorldPoint(Input.mousePosition);
        weaponRenderer.sortingOrder = mouse.x < transform.position.x ? sortOrderBack : sortOrderFront;
    }

    private void OnDisable() => CancelReload();
}
