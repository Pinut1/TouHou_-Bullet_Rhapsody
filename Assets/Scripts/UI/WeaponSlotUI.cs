using UnityEngine;
using UnityEngine.UI;

public class WeaponSlotUI : MonoBehaviour
{
    public WeaponInventory weaponInventory;
    public Image[] slotImages = new Image[3];
    public Image[] slotBorders = new Image[3];
    public Sprite emptySlotSprite;
    public Color selectedColor = Color.yellow, normalColor = Color.gray;
    public float selectedScale = 1.15f;
    private int _lastIndex = -1;
    private CanvasGroup _visibility;
    private void Awake()
    {
        _visibility = GetComponent<CanvasGroup>();
        if (_visibility == null) _visibility = gameObject.AddComponent<CanvasGroup>();
    }
    private void OnEnable()
    {
        PlayerRuntimeBootstrap.PlayerReady += Bind;
        PlayerRuntimeBootstrap.PlayerUnavailable += Unbind;
        PlayerRuntimeBootstrap existing = FindFirstObjectByType<PlayerRuntimeBootstrap>();
        if (existing != null && existing.IsInitialized) Bind(existing);
    }
    private void OnDisable()
    {
        PlayerRuntimeBootstrap.PlayerReady -= Bind;
        PlayerRuntimeBootstrap.PlayerUnavailable -= Unbind;
    }
    private void Bind(PlayerRuntimeBootstrap player)
    {
        weaponInventory = player.GetComponent<WeaponInventory>();
        _lastIndex = -1;
        SetVisible(!player.IsReisen);
    }
    private void Unbind(PlayerRuntimeBootstrap player)
    {
        if (weaponInventory == null || weaponInventory.gameObject != player.gameObject) return;
        weaponInventory = null;
        _lastIndex = -1;
        SetVisible(false);
    }
    private void SetVisible(bool visible)
    {
        if (_visibility == null) _visibility = GetComponent<CanvasGroup>();
        if (_visibility == null) _visibility = gameObject.AddComponent<CanvasGroup>();
        _visibility.alpha = visible ? 1f : 0f;
        _visibility.interactable = visible;
        _visibility.blocksRaycasts = visible;
    }
    private void Update()
    {
        if (weaponInventory == null) return;
        for (int i = 0; i < 3; i++)
        {
            if (slotImages == null || i >= slotImages.Length || slotImages[i] == null) continue;
            WeaponData weapon = weaponInventory.weaponInventory[i];
            slotImages[i].sprite = weapon != null ? weapon.weaponIcon : emptySlotSprite;
            slotImages[i].color = weapon != null ? Color.white : new Color(1f, 1f, 1f, 0.3f);
        }
        int current = weaponInventory.currentWeaponIndex;
        if (current == _lastIndex) return;
        _lastIndex = current;
        for (int i = 0; i < 3; i++)
        {
            bool selected = i == current;
            if (slotBorders != null && i < slotBorders.Length && slotBorders[i] != null) slotBorders[i].color = selected ? selectedColor : normalColor;
            if (slotImages != null && i < slotImages.Length && slotImages[i] != null) slotImages[i].transform.localScale = selected ? Vector3.one * selectedScale : Vector3.one;
        }
    }
}
