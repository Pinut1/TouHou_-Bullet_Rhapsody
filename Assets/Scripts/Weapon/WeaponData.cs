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

    [Header("Spread (Shotgun)")]
    public int bulletsPerShot = 1;
    public float spreadAngle = 0f;

    [Header("Hitscan (Sniper)")]
    public bool isHitscan = false;       // true = 레이캐스트 방식
    public float hitscanRange = 20f;     // 사정거리
    public float laserDuration = 0.1f;   // 레이저 시각 유지 시간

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
        Minigun,
        Granade
    }
}
