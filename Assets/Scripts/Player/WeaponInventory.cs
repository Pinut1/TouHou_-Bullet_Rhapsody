using UnityEngine;

public class WeaponInventory : MonoBehaviour
{
    [SerializeField] private WeaponData defaultPistol;
    
    public int weaponCount = 0;

    public WeaponData[] weaponInventory = new WeaponData[3];
    public WeaponData currentWeapon;

    public int currentWeaponIndex;

    private WeaponController wc;  // 캐싱된 WeaponController 참조

    void Start()
    {
        wc = GetComponentInChildren<WeaponController>();

        if (GameData.Instance != null && GameData.Instance.hasRunPlayerData)
        {
            // 이전 스테이지에서 이월된 무기 슬롯 복원
            for (int i = 0; i < 3; i++)
                weaponInventory[i] = GameData.Instance.savedWeaponSlots[i];

            currentWeaponIndex = GameData.Instance.savedWeaponIndex;
            currentWeapon      = weaponInventory[currentWeaponIndex] ?? defaultPistol;
            weaponCount        = 0;
            for (int i = 0; i < 3; i++)
                if (weaponInventory[i] != null) weaponCount++;
        }
        else
        {
            // 런 첫 시작
            weaponCount        = 1;
            weaponInventory[0] = defaultPistol;
            currentWeapon      = defaultPistol;
            currentWeaponIndex = 0;
        }
    }

    // Update is called once per frame
    void Update()
    {
        // 퍽 선택창의 1·2·3 키와 겹치지 않게 (대사·컷신 중에도 무기 교체 막음)
        if (InputGate.Blocked) return;

        WeaponSwap();
    }

    public void WeaponSwap()
    {
        int oldIndex = currentWeaponIndex;

        if(Input.GetKeyDown(KeyCode.Alpha1) && weaponInventory[0] != null && currentWeaponIndex != 0)
        {
            currentWeaponIndex = 0;
            currentWeapon = weaponInventory[currentWeaponIndex];
            UpdateWeaponVisual();
            wc.OnWeaponChanged(oldIndex, currentWeaponIndex);
        }
        if(Input.GetKeyDown(KeyCode.Alpha2) && weaponInventory[1] != null && currentWeaponIndex != 1)
        {
            currentWeaponIndex = 1;
            currentWeapon = weaponInventory[currentWeaponIndex];
            UpdateWeaponVisual();
            wc.OnWeaponChanged(oldIndex, currentWeaponIndex);
        }
        if(Input.GetKeyDown(KeyCode.Alpha3) && weaponInventory[2] != null && currentWeaponIndex != 2)
        {
            currentWeaponIndex = 2;
            currentWeapon = weaponInventory[currentWeaponIndex];
            UpdateWeaponVisual();
            wc.OnWeaponChanged(oldIndex, currentWeaponIndex);
        }
    }
    
    void UpdateWeaponVisual()
    {
        wc.weaponRenderer.sprite = currentWeapon.weaponIcon;
    }
    
    public void AddWeapon(WeaponData weapon)
    {
        // 빈 슬롯 찾기 (1번, 2번)
        for(int i = 1; i < weaponInventory.Length; i++)
        {
            if(weaponInventory[i] == null)
            {
                weaponInventory[i] = weapon;
                weaponCount++;
                wc.InitSlotAmmo(i, weapon.maxAmmo);
                return;
            }
        }

        // 슬롯 다 참 → 현재 무기 버리고 교체
        if(weaponCount == 3)
        {
            // 0번(기본 무기) 선택 중이면 1번 슬롯을 버림
            int dropIndex = (currentWeaponIndex == 0) ? 1 : currentWeaponIndex;
            
            DropWeapon(dropIndex);
            weaponInventory[dropIndex] = weapon;
            currentWeaponIndex = dropIndex;
            currentWeapon = weapon;
            weaponCount++;
            
            wc.InitSlotAmmo(dropIndex, weapon.maxAmmo);
            wc.currentAmmo = weapon.maxAmmo;  // 현재 탄약도 동기화!
            UpdateWeaponVisual();
        }
    }

    public void DropWeapon(int index)
    {
        if(index == 0)
        {
            Debug.Log("기본 무기는 버릴 수 없습니다.");
            return;
        }

        if(weaponInventory[index] == null) return;

        // 월드에 무기 프리팹 생성 (드랍)
        GameObject dropped = Instantiate(weaponInventory[index].weaponPrefab, transform.position, Quaternion.identity);

        // 랜덤 방향으로 튕겨나감
        Rigidbody2D rb = dropped.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            Vector2 randomDir = Random.insideUnitCircle.normalized;
            rb.AddForce(randomDir * 5f, ForceMode2D.Impulse);
        }

        // 픽업 딜레이 (0.5초)
        ItemPickup pickup = dropped.GetComponent<ItemPickup>();
        if (pickup != null)
            pickup.DisablePickup(0.5f);

        weaponInventory[index] = null;
        weaponCount--;

        // 탄약 초기화
        wc.InitSlotAmmo(index, 0);
    }
}
