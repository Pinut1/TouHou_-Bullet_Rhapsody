using UnityEngine;
using System.Collections;

public class WeaponController : MonoBehaviour
{
    [Header("References")]
    public Transform weaponSprite;        // Weapon (Pistol) Transform
    public SpriteRenderer weaponRenderer; // Weapon SpriteRenderer
    public SpriteRenderer playerRenderer; // Player SpriteRenderer
    
    [Header("Sorting")]
    public int sortOrderFront = 10;  // 캐릭터 앞
    public int sortOrderBack = -10;  // 캐릭터 뒤
    

    [Header("Shooting")]
    public Transform firePoint;
    private float nextFireTime;

    [Header("Ammo")]
    public int currentAmmo;
    public bool isReloading = false;
    [HideInInspector] public float reloadProgress = 0f; // 0.0 ~ 1.0 (UI용)
    public int[] savedAmmo = new int[3];   // 슬롯별 잔탄 저장 (StageManager.SavePlayerState에서 접근)

    private Camera mainCamera;
    
    WeaponInventory inventory;

    void Start()
    {
        mainCamera = Camera.main;
        inventory  = GetComponentInParent<WeaponInventory>();

        if (GameData.Instance != null && GameData.Instance.hasRunPlayerData)
        {
            // 이전 스테이지에서 이월된 탄약 복원
            for (int i = 0; i < 3; i++)
                savedAmmo[i] = GameData.Instance.savedAmmoSlots[i];
            currentAmmo = savedAmmo[inventory.currentWeaponIndex];
        }
        else
        {
            // 런 첫 시작 — 모든 슬롯 최대 탄약으로 초기화
            for (int i = 0; i < 3; i++)
            {
                if (inventory.weaponInventory[i] != null)
                    savedAmmo[i] = MaxAmmo(inventory.weaponInventory[i]);
            }
            currentAmmo = savedAmmo[0];
        }
    }
    
    void Update()
    {
        // 씬 재로드 후 카메라 재캐싱 (DontDestroyOnLoad 플레이어 대응)
        if (mainCamera == null) mainCamera = Camera.main;

        // 컷신·대사·퍽 선택·영구 강화 창 중에는 조준·사격 무시 (대사 넘기는 클릭이 사격으로 새지 않게)
        if (InputGate.Blocked)
            return;

        RotateTowardsMouse();
        UpdateSorting();
        Shoot();

        // R키 재장전
        if (Input.GetKeyDown(KeyCode.R) && !isReloading)
        {
            StartCoroutine(Reload());
        }
    }

    void Shoot()
    {
        WeaponData weapon = inventory.currentWeapon;
        if (weapon == null) return;
        if (isReloading) return;
        if (currentAmmo <= 0) return;

        if (Input.GetMouseButton(0) && Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + weapon.fireRate / (1f + (PlayerPerks.Instance != null ? PlayerPerks.Instance.Get(StatType.FireRatePercent) : 0f));

            if (weapon.isHitscan)
            {
                // 히트스캔 (저격총)
                HitscanShot(weapon);
            }
            else if (weapon.bulletsPerShot <= 1)
            {
                // 단발
                FireBullet(weapon, firePoint.rotation.eulerAngles.z);
            }
            else
            {
                // 산탄 (spread shot)
                float baseAngle = firePoint.rotation.eulerAngles.z;
                float startAngle = baseAngle - (weapon.spreadAngle * (weapon.bulletsPerShot - 1) / 2f);

                for (int i = 0; i < weapon.bulletsPerShot; i++)
                {
                    float angle = startAngle + (weapon.spreadAngle * i);
                    FireBullet(weapon, angle);
                }
            }

            currentAmmo--;

            if (currentAmmo <= 0)
                StartCoroutine(Reload());
        }   
    }

    // 탄 하나 발사 + 퍽 반영 (피해·탄속·관통·분열·유도), 추가 탄 퍽이면 좌우로 더 쏜다
    void FireBullet(WeaponData weapon, float angle)
    {
        int extra = PlayerPerks.Count(StatType.ExtraShots);
        for (int i = 0; i <= extra; i++)
        {
            // 0, +8, -8, +16, -16 ... 순서로 벌어진다
            float offset = i == 0 ? 0f : ((i + 1) / 2) * 8f * (i % 2 == 1 ? 1f : -1f);
            GameObject bullet = Instantiate(weapon.bulletPrefab, firePoint.position, Quaternion.Euler(0, 0, angle + offset));
            var controller = bullet.GetComponent<BulletController>();
            controller.Init(PlayerPerks.Scale(weapon.bulletSpeed, StatType.BulletSpeedPercent), weapon.bulletLifeTime, PerkDamage(weapon));
            controller.ApplyPerks(PlayerPerks.Count(StatType.Pierce), PlayerPerks.Count(StatType.Split),
                PlayerPerks.Instance != null ? PlayerPerks.Instance.Get(StatType.Homing) : 0f);
        }
    }

    /// <summary>퍽(탄창 확장)을 반영한 장탄 수</summary>
    public static int MaxAmmo(WeaponData weapon)
        => Mathf.Max(1, Mathf.RoundToInt(PlayerPerks.Scale(weapon.maxAmmo, StatType.MagazinePercent)));

    public static int PerkDamage(WeaponData weapon)
        => Mathf.Max(1, Mathf.RoundToInt(PlayerPerks.Scale(weapon.weaponDamage, StatType.DamagePercent)));

    void HitscanShot(WeaponData weapon)
    {
        Vector2 direction = firePoint.right;
        Vector2 origin = firePoint.position;

        // Enemy, Wall 레이어만 감지 (BattleTrigger 등 무시)
        int layerMask = LayerMask.GetMask("Enemy", "Wall");
        RaycastHit2D hit = Physics2D.Raycast(origin, direction, weapon.hitscanRange, layerMask);

        Vector2 endPoint;

        if (hit.collider != null)
        {
            endPoint = hit.point;

            // IDamageable 인터페이스로 처리 — Enemy, Boss, 기타 피격 가능 오브젝트 모두 대응
            // GetComponentInParent: Collider가 자식 오브젝트에 있는 경우도 탐색
            IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
            if (target != null)
            {
                int damage = PerkDamage(weapon);
                target.TakeDamage(damage);
                DevLog.Log($"[Hitscan] 명중: {hit.collider.name}, 데미지: {damage}");
            }
        }
        else
        {
            endPoint = origin + direction * weapon.hitscanRange;
        }

        // 레이저 시각 효과
        StartCoroutine(LaserVisual(origin, endPoint, weapon.laserDuration));
    }

    // 히트스캔 레이저 머티리얼은 하나를 같이 쓴다 — 발사마다 new Material을 만들면 해제되지 않고 쌓인다
    static Material laserMaterial;

    IEnumerator LaserVisual(Vector2 start, Vector2 end, float duration)
    {
        // LineRenderer 생성
        GameObject laserObj = new GameObject("Laser");
        LineRenderer lr = laserObj.AddComponent<LineRenderer>();

        lr.startWidth = 0.05f;
        lr.endWidth = 0.05f;
        lr.positionCount = 2;
        lr.SetPosition(0, start);
        lr.SetPosition(1, end);

        // 빨간 레이저
        if (laserMaterial == null)
        {
            var shader = Shader.Find("Sprites/Default");
            if (shader != null) laserMaterial = new Material(shader);
        }
        if (laserMaterial != null) lr.sharedMaterial = laserMaterial;
        lr.startColor = Color.red;
        lr.endColor = Color.red;

        // 타일맵 위에 렌더링 — 무기 SpriteRenderer와 동일한 Sorting Layer 사용
        lr.sortingLayerName = weaponRenderer != null
            ? weaponRenderer.sortingLayerName
            : "Default";
        lr.sortingOrder = 999;  // 같은 레이어 내에서 최상단

        yield return new WaitForSeconds(duration);

        Destroy(laserObj);
    }

    IEnumerator Reload()
    {
        WeaponData weapon = inventory.currentWeapon;
        if (weapon == null) yield break;
        if (currentAmmo >= MaxAmmo(weapon)) yield break;  // 이미 풀탄

        isReloading = true;
        reloadProgress = 0f;
        float reloadTimer = 0f;

        Debug.Log("재장전 중...");
        
        float reloadTime = Mathf.Max(0.2f, PlayerPerks.Scale(weapon.reloadTime, StatType.ReloadPercent));
        while (reloadTimer < reloadTime)
        {
            reloadTimer += Time.deltaTime;
            reloadProgress = Mathf.Clamp01(reloadTimer / reloadTime);
            yield return null; // 한 프레임 대기
        }

        currentAmmo = MaxAmmo(weapon);
        isReloading = false;
        reloadProgress = 0f;
        Debug.Log("재장전 완료!");
    }

    // 무기 교체 시 호출 (WeaponInventory에서 호출)
    public void OnWeaponChanged(int oldIndex, int newIndex)
    {
        savedAmmo[oldIndex] = currentAmmo;  // 이전 무기 잔탄 저장
        StopAllCoroutines();
        isReloading = false;
        currentAmmo = savedAmmo[newIndex];  // 새 무기 잔탄 로드
    }

    // 무기 획득 시 해당 슬롯 탄약 초기화
    public void InitSlotAmmo(int slotIndex, int ammo)
    {
        savedAmmo[slotIndex] = ammo;
    }

    void RotateTowardsMouse()
    {
        if (mainCamera == null) return;
        // 마우스 월드 좌표 구하기
        Vector3 mousePos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        mousePos.z = 0;
        
        // 마우스 방향 벡터
        Vector2 direction = (mousePos - transform.position).normalized;
        
        // 각도 계산 (라디안 → 도)
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        
        // WeaponHolder 회전
        transform.rotation = Quaternion.Euler(0, 0, angle);
        
        // 좌우 반전 (마우스가 왼쪽에 있을 때)
        if (mousePos.x < transform.position.x)
        {
            // 총을 위아래로 뒤집기
            weaponSprite.localScale = new Vector3(1, -1, 1);
        }
        else
        {
            weaponSprite.localScale = new Vector3(1, 1, 1);
        }
    }
    
    void UpdateSorting()
    {
        if (mainCamera == null) return;
        // 마우스 위치에 따라 소팅 오더 변경
        Vector3 mousePos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        
        if (mousePos.x < transform.position.x)
        {
            // 마우스가 왼쪽 → 총이 캐릭터 뒤
            weaponRenderer.sortingOrder = sortOrderBack;
        }
        else
        {
            // 마우스가 오른쪽 → 총이 캐릭터 앞
            weaponRenderer.sortingOrder = sortOrderFront;
        }
    }
}

