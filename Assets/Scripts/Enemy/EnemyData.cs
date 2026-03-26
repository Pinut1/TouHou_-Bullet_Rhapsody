using UnityEngine;

public enum EnemyType
{
    Shooter,
    Spreader,
    Bomber,
    Chaser
}

[CreateAssetMenu(fileName = "New Enemy Data", menuName = "Enemy Data")]
public class EnemyData : ScriptableObject
{
    public EnemyType enemyType;
    public int maxHealth = 100;
    public float moveSpeed = 3f;
    public float moveChangeTime = 2f;
    public int contactDamage = 1;

    [Header("점수")]
    [Tooltip("처치 시 GameData에 누적되는 점수. 쫄몹=1, 중형=3, 중보스=10")]
    public int scoreValue = 1;

    [Header("Shooter & Spreader Settings")]
    public GameObject bulletPrefab;
    public float bulletSpeed = 5f;
    public float fireRate = 2f;

    [Header("Burst Settings (Shooter)")]
    public int bulletsPerBurst = 1;
    public float burstInterval = 0.1f;

    [Header("Spread Settings (Spreader)")]
    public int bulletsPerShot = 3;
    public float spreadAngle = 15f;

    [Header("Bomber Settings")]
    public float detectRange = 5f;
    public float fuseRange = 2f;
    public float fuseTime = 1f;
    public float explosionRange = 3f;
    public int explosionDamage = 2;
}
