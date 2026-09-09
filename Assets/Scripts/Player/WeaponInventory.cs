using UnityEngine;

public class WeaponInventory : MonoBehaviour
{
    [SerializeField] private WeaponData defaultPistol;

    public int weaponCount;
    public WeaponData[] weaponInventory = new WeaponData[3];
    public WeaponData currentWeapon;
    public int currentWeaponIndex;

    public WeaponData DefaultPistol => defaultPistol;
    public bool IsReisenFixed { get; private set; }

    private WeaponController _controller;

    private void Awake() => _controller = GetComponentInChildren<WeaponController>(true);

    public void InitializeFromSnapshot(GameData data, bool hasSnapshot, bool isReisen)
    {
        _controller = GetComponentInChildren<WeaponController>(true);
        IsReisenFixed = isReisen;
        if (weaponInventory == null || weaponInventory.Length != 3) weaponInventory = new WeaponData[3];

        if (isReisen)
        {
            weaponInventory[0] = defaultPistol;
            weaponInventory[1] = null;
            weaponInventory[2] = null;
            currentWeaponIndex = 0;
            currentWeapon = defaultPistol;
            weaponCount = defaultPistol != null ? 1 : 0;
            UpdateWeaponVisual();
            return;
        }

        if (hasSnapshot && data != null && data.savedWeaponSlots != null && data.savedWeaponSlots.Length >= 3)
        {
            for (int i = 0; i < 3; i++) weaponInventory[i] = data.savedWeaponSlots[i];
            currentWeaponIndex = Mathf.Clamp(data.savedWeaponIndex, 0, 2);
            currentWeapon = weaponInventory[currentWeaponIndex] ?? defaultPistol;
        }
        else
        {
            weaponInventory[0] = defaultPistol;
            currentWeaponIndex = 0;
            currentWeapon = defaultPistol;
        }

        weaponCount = 0;
        foreach (WeaponData weapon in weaponInventory) if (weapon != null) weaponCount++;
        UpdateWeaponVisual();
    }

    public void SaveTo(GameData data)
    {
        if (data.savedWeaponSlots == null || data.savedWeaponSlots.Length != 3) data.savedWeaponSlots = new WeaponData[3];
        for (int i = 0; i < 3; i++) data.savedWeaponSlots[i] = weaponInventory[i];
        data.savedWeaponIndex = currentWeaponIndex;
    }

    private void Update()
    {
        if (!IsReisenFixed) WeaponSwap();
    }

    public void WeaponSwap()
    {
        if (IsReisenFixed || _controller == null) return;
        int next = -1;
        if (Input.GetKeyDown(KeyCode.Alpha1)) next = 0;
        else if (Input.GetKeyDown(KeyCode.Alpha2)) next = 1;
        else if (Input.GetKeyDown(KeyCode.Alpha3)) next = 2;
        if (next < 0 || next == currentWeaponIndex || weaponInventory[next] == null) return;

        int old = currentWeaponIndex;
        currentWeaponIndex = next;
        currentWeapon = weaponInventory[next];
        UpdateWeaponVisual();
        _controller.OnWeaponChanged(old, next);
    }

    private void UpdateWeaponVisual()
    {
        if (_controller != null && _controller.weaponRenderer != null && currentWeapon != null)
            _controller.weaponRenderer.sprite = currentWeapon.weaponIcon;
    }

    public bool AddWeapon(WeaponData weapon)
    {
        if (IsReisenFixed || weapon == null) return false;
        for (int i = 1; i < weaponInventory.Length; i++)
        {
            if (weaponInventory[i] != null) continue;
            weaponInventory[i] = weapon;
            weaponCount++;
            _controller?.InitSlotAmmo(i, weapon.maxAmmo);
            return true;
        }

        int dropIndex = currentWeaponIndex == 0 ? 1 : currentWeaponIndex;
        DropWeapon(dropIndex);
        weaponInventory[dropIndex] = weapon;
        currentWeaponIndex = dropIndex;
        currentWeapon = weapon;
        weaponCount++;
        _controller?.InitSlotAmmo(dropIndex, weapon.maxAmmo);
        if (_controller != null) _controller.currentAmmo = weapon.maxAmmo;
        UpdateWeaponVisual();
        return true;
    }

    public void DropWeapon(int index)
    {
        if (IsReisenFixed || index <= 0 || index >= weaponInventory.Length || weaponInventory[index] == null) return;
        GameObject dropped = Instantiate(weaponInventory[index].weaponPrefab, transform.position, Quaternion.identity);
        Rigidbody2D body = dropped.GetComponent<Rigidbody2D>();
        if (body != null) body.AddForce(Random.insideUnitCircle.normalized * 5f, ForceMode2D.Impulse);
        dropped.GetComponent<ItemPickup>()?.DisablePickup(0.5f);
        weaponInventory[index] = null;
        weaponCount--;
        _controller?.InitSlotAmmo(index, 0);
    }
}
