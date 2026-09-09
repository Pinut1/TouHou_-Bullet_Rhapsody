using UnityEngine;
using TMPro;

public class InventoryUI : MonoBehaviour
{
    public PlayerInventory playerInventory;
    public TextMeshProUGUI coinText, keyText, bombText;
    [SerializeField] private GameObject keyArea;
    private void OnEnable()
    {
        PlayerRuntimeBootstrap.PlayerReady += Bind; PlayerRuntimeBootstrap.PlayerUnavailable += Unbind;
        PlayerRuntimeBootstrap existing = FindFirstObjectByType<PlayerRuntimeBootstrap>();
        if (existing != null && existing.IsInitialized) Bind(existing);
    }
    private void OnDisable()
    {
        PlayerRuntimeBootstrap.PlayerReady -= Bind; PlayerRuntimeBootstrap.PlayerUnavailable -= Unbind; SetInventory(null);
    }
    private void Bind(PlayerRuntimeBootstrap player)
    {
        SetInventory(player.GetComponent<PlayerInventory>());
        GameObject area = keyArea != null ? keyArea : (keyText != null ? keyText.transform.parent.gameObject : null);
        if (area != null) area.SetActive(!player.IsReisen);
    }
    private void Unbind(PlayerRuntimeBootstrap player) { if (playerInventory == player.GetComponent<PlayerInventory>()) SetInventory(null); }
    private void SetInventory(PlayerInventory inventory)
    {
        if (playerInventory != null)
        {
            playerInventory.GoldChanged -= UpdateGold; playerInventory.KeysChanged -= UpdateKeys; playerInventory.BombsChanged -= UpdateBombs;
        }
        playerInventory = inventory;
        if (inventory == null) return;
        inventory.GoldChanged += UpdateGold; inventory.KeysChanged += UpdateKeys; inventory.BombsChanged += UpdateBombs;
        UpdateGold(inventory.Gold); UpdateKeys(inventory.Keys); UpdateBombs(inventory.Bombs, inventory.BombCapacity);
    }
    private void UpdateGold(int value) { if (coinText != null) coinText.text = "x" + value; }
    private void UpdateKeys(int value) { if (keyText != null) keyText.text = "x" + value; }
    private void UpdateBombs(int value, int capacity) { if (bombText != null) bombText.text = value + " / " + capacity; }
}
