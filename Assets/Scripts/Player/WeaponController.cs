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
    private int[] savedAmmo = new int[3];  // 슬롯별 잔탄 저장

    private Camera mainCamera;
    
    WeaponInventory inventory;

    void Start()
    {
        mainCamera = Camera.main;
        inventory = GetComponentInParent<WeaponInventory>();
        
        // 모든 슬롯 탄약 초기화
        for (int i = 0; i < 3; i++)
        {
            if (inventory.weaponInventory[i] != null)
                savedAmmo[i] = inventory.weaponInventory[i].maxAmmo;
        }
        currentAmmo = savedAmmo[0];
    }
    
    void Update()
    {
        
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
        if (isReloading) return;  // 재장전 중엔 발사 불가
        if (currentAmmo <= 0) return;  // 탄약 없으면 발사 불가

        if (Input.GetMouseButton(0) && Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + weapon.fireRate;
            GameObject bullet = Instantiate(weapon.bulletPrefab, firePoint.position, firePoint.rotation);
            bullet.GetComponent<BulletController>().Init(weapon.bulletSpeed, weapon.bulletLifeTime, weapon.weaponDamage);
            currentAmmo--;

            // 탄약 소진 시 자동 재장전
            if (currentAmmo <= 0)
                StartCoroutine(Reload());
        }   
    }

    IEnumerator Reload()
    {
        WeaponData weapon = inventory.currentWeapon;
        if (weapon == null) yield break;
        if (currentAmmo == weapon.maxAmmo) yield break;  // 이미 풀탄

        isReloading = true;
        Debug.Log("재장전 중...");
        yield return new WaitForSeconds(weapon.reloadTime);
        currentAmmo = weapon.maxAmmo;
        isReloading = false;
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

