using UnityEngine;

public class WeaponInventory : MonoBehaviour
{
    [SerializeField] private WeaponData defaultPistol;
    
    public int weaponCount = 0;

    public WeaponData[] weaponInventory = new WeaponData[3];
    public WeaponData currentWeapon;

    public int currentWeaponIndex;

    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        weaponCount = 1;

        weaponInventory[0] = defaultPistol;

        currentWeapon = defaultPistol;
        
        currentWeaponIndex = 0;
    }

    // Update is called once per frame
    void Update()
    {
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
            GetComponentInChildren<WeaponController>().OnWeaponChanged(oldIndex, currentWeaponIndex);
        }
        if(Input.GetKeyDown(KeyCode.Alpha2) && weaponInventory[1] != null && currentWeaponIndex != 1)
        {
            currentWeaponIndex = 1;
            currentWeapon = weaponInventory[currentWeaponIndex];
            UpdateWeaponVisual();
            GetComponentInChildren<WeaponController>().OnWeaponChanged(oldIndex, currentWeaponIndex);
        }
        if(Input.GetKeyDown(KeyCode.Alpha3) && weaponInventory[2] != null && currentWeaponIndex != 2)
        {
            currentWeaponIndex = 2;
            currentWeapon = weaponInventory[currentWeaponIndex];
            UpdateWeaponVisual();
            GetComponentInChildren<WeaponController>().OnWeaponChanged(oldIndex, currentWeaponIndex);
        }
    }
    
    void UpdateWeaponVisual()
    {
        // WeaponController한테 "모습 바꿔!" 알려주기
        WeaponController controller = GetComponentInChildren<WeaponController>();
        controller.weaponRenderer.sprite = currentWeapon.weaponIcon;
    }
    
    public void AddWeapon(WeaponData weapon)
    {
        for(int i = 1; i < weaponInventory.Length; i++)
        {
            if(weaponInventory[i] == null)
            {
                weaponInventory[i] = weapon;
                weaponCount++;
                GetComponentInChildren<WeaponController>().InitSlotAmmo(i, weapon.maxAmmo);
                return;
            }
        }

        if(weaponCount == 3)
        {
            DropWeapon();
            weaponInventory[currentWeaponIndex] = weapon;
            currentWeapon = weapon;
        }
        
    }

    public void DropWeapon()
    {
        if(currentWeaponIndex == 0) Debug.Log("기본 무기는 버릴 수 없습니다.");

        else
        {
            Instantiate(weaponInventory[currentWeaponIndex].weaponPrefab, transform.position, Quaternion.identity);
            weaponInventory[currentWeaponIndex] = null;
            currentWeapon = weaponInventory[0];
        }
    }
}
