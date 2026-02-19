using UnityEngine;

[CreateAssetMenu(fileName = "NewWeapon", menuName = "Weapon")]

public class WeaponData : ScriptableObject  
{
    public string weaponName;
    public string weaponDescription;

    public Sprite weaponIcon;
    public WeaponType weaponType;
    public int weaponValue;

    public GameObject weaponPrefab;
    public GameObject bulletPrefab;

    public float bulletSpeed;
    public float bulletLifeTime;
    public float fireRate;
    public int weaponDamage;

    [Header("Ammo")]
    public int maxAmmo = 30;
    public float reloadTime = 1.5f;

    public enum WeaponType
    {
        AssultRifle,
        Shotgun,
        SniperRifle,
        SMG,
        LMG,
        Pistol,
        RocketLauncher,
        Flamethrower,
        LaserRifle,
        PlasmaRifle,
        Railgun,
        Minigun
    }
}
