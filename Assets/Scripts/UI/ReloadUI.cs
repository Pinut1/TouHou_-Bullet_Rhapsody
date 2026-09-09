using UnityEngine;
using UnityEngine.UI;

public class ReloadUI : MonoBehaviour
{
    public WeaponController weaponController;
    public GameObject reloadGaugeObj;
    public Image fillImage;
    public Sprite[] reloadFrames;
    private void OnEnable()
    {
        PlayerRuntimeBootstrap.PlayerReady += Bind;
        PlayerRuntimeBootstrap existing = FindFirstObjectByType<PlayerRuntimeBootstrap>();
        if (existing != null && existing.IsInitialized) Bind(existing);
    }
    private void OnDisable() => PlayerRuntimeBootstrap.PlayerReady -= Bind;
    private void Bind(PlayerRuntimeBootstrap player) => weaponController = player.GetComponentInChildren<WeaponController>(true);
    private void Start() { if (reloadGaugeObj != null) reloadGaugeObj.SetActive(false); }
    private void Update()
    {
        bool active = weaponController != null && weaponController.isReloading;
        if (reloadGaugeObj != null) reloadGaugeObj.SetActive(active);
        if (!active || fillImage == null || reloadFrames == null || reloadFrames.Length == 0) return;
        int index = Mathf.Clamp(Mathf.FloorToInt(weaponController.reloadProgress * reloadFrames.Length), 0, reloadFrames.Length - 1);
        fillImage.sprite = reloadFrames[index];
    }
}
