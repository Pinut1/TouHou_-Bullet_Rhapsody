using UnityEngine;
using TMPro;

public class AmmoDisplay : MonoBehaviour
{
    [Header("References")]
    public WeaponController weaponController;
    public WeaponInventory weaponInventory;
    public TextMeshProUGUI ammoText;

    void Update()
    {
        if (weaponInventory.currentWeapon == null) return;

        if (weaponController.isReloading)
        {
            ammoText.text = "재장전...";
        }
        else
        {
            ammoText.text = weaponController.currentAmmo + " / " + weaponInventory.currentWeapon.maxAmmo;
        }
    }
}
