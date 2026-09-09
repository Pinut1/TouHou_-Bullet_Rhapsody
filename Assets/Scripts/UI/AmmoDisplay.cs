using UnityEngine;
using TMPro;

public class AmmoDisplay : MonoBehaviour
{
    public WeaponController weaponController;
    public WeaponInventory weaponInventory;
    public TextMeshProUGUI ammoText;
    private int _current, _max;
    private void OnEnable()
    {
        PlayerRuntimeBootstrap.PlayerReady += Bind; PlayerRuntimeBootstrap.PlayerUnavailable += Unbind;
        PlayerRuntimeBootstrap existing = FindFirstObjectByType<PlayerRuntimeBootstrap>();
        if (existing != null && existing.IsInitialized) Bind(existing);
    }
    private void OnDisable()
    {
        PlayerRuntimeBootstrap.PlayerReady -= Bind; PlayerRuntimeBootstrap.PlayerUnavailable -= Unbind; SetController(null);
    }
    private void Bind(PlayerRuntimeBootstrap player)
    {
        weaponInventory = player.GetComponent<WeaponInventory>();
        SetController(player.GetComponentInChildren<WeaponController>(true));
    }
    private void Unbind(PlayerRuntimeBootstrap player) { if (weaponController == player.GetComponentInChildren<WeaponController>(true)) SetController(null); }
    private void SetController(WeaponController controller)
    {
        if (weaponController != null) { weaponController.AmmoChanged -= OnAmmo; weaponController.ReloadChanged -= OnReload; }
        weaponController = controller;
        if (controller == null) return;
        controller.AmmoChanged += OnAmmo; controller.ReloadChanged += OnReload;
        OnAmmo(controller.currentAmmo, weaponInventory != null && weaponInventory.currentWeapon != null ? weaponInventory.currentWeapon.maxAmmo : 0);
    }
    private void OnAmmo(int current, int max) { _current = current; _max = max; ShowAmmo(); }
    private void OnReload(bool active, float progress) { if (ammoText != null) ammoText.text = active ? $"RELOAD {Mathf.RoundToInt(progress * 100f)}%" : $"{_current} / {_max}"; }
    private void ShowAmmo() { if (ammoText != null) ammoText.text = $"{_current} / {_max}"; }
}
