using UnityEngine;
using UnityEngine.UI;

public class WeaponSlotUI : MonoBehaviour
{
    [Header("References")]
    public WeaponInventory weaponInventory;

    [Header("Slot Images")]
    public Image[] slotImages = new Image[3];      // 3칸 무기 아이콘
    public Image[] slotBorders = new Image[3];     // 3칸 테두리

    [Header("Settings")]
    public Sprite emptySlotSprite;                 // 빈 슬롯 아이콘
    public Color selectedColor = Color.yellow;     // 선택된 테두리 색
    public Color normalColor = Color.gray;         // 일반 테두리 색
    public float selectedScale = 1.15f;            // 선택 시 확대

    private int lastIndex = -1;

    void Start()
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
            weaponInventory = player.GetComponent<WeaponInventory>();

        // 무기는 기본 권총 하나 — 2·3번 슬롯은 숨긴다 (성장은 퍽으로)
        for (int i = 1; i < 3; i++)
        {
            if (slotBorders.Length > i && slotBorders[i] != null) slotBorders[i].gameObject.SetActive(false);
            if (slotImages.Length > i && slotImages[i] != null) slotImages[i].gameObject.SetActive(false);
        }
    }

    void Update()
    {
        if (weaponInventory == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) weaponInventory = player.GetComponent<WeaponInventory>();
            return;
        }

        UpdateSlotIcons();
        UpdateSelection();
    }

    void UpdateSlotIcons()
    {
        for (int i = 0; i < 3; i++)
        {
            if (weaponInventory.weaponInventory[i] != null)
            {
                slotImages[i].sprite = weaponInventory.weaponInventory[i].weaponIcon;
                slotImages[i].color = Color.white;
            }
            else
            {
                slotImages[i].sprite = emptySlotSprite;
                slotImages[i].color = new Color(1, 1, 1, 0.3f);  // 반투명
            }
        }
    }

    void UpdateSelection()
    {
        int current = weaponInventory.currentWeaponIndex;
        if (current == lastIndex) return;  // 변화 없으면 스킵
        lastIndex = current;

        for (int i = 0; i < 3; i++)
        {
            bool isSelected = (i == current);

            // 테두리 색상
            if (slotBorders[i] != null)
                slotBorders[i].color = isSelected ? selectedColor : normalColor;

            // 선택 슬롯 확대
            slotImages[i].transform.localScale = isSelected
                ? Vector3.one * selectedScale
                : Vector3.one;
        }
    }
}
