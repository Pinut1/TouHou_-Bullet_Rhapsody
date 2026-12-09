using UnityEngine;
using TMPro;

public class AmmoDisplay : MonoBehaviour
{
    [Header("References")]
    public WeaponController weaponController;
    public WeaponInventory weaponInventory;
    public TextMeshProUGUI ammoText;

    void Start()
    {
        FindPlayerComponents();
    }

    void FindPlayerComponents()
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player == null) return;
        weaponInventory   = player.GetComponent<WeaponInventory>();
        weaponController  = player.GetComponentInChildren<WeaponController>();
    }

    void Update()
    {
        if (weaponInventory == null || weaponController == null)
        {
            FindPlayerComponents();
            return;
        }

        if (weaponInventory.currentWeapon == null) return;

        if (weaponController.isReloading)
        {
            ammoText.text = "재장전...";
        }
        else
        {
            ammoText.text = weaponController.currentAmmo + " / " + WeaponController.MaxAmmo(weaponInventory.currentWeapon);
        }
    }
}
