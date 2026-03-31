using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    [Header("Resources")]
    public int gold = 0;
    public int keys = 0;
    public int bombs = 0;

    void Start()
    {
        // 영구 업그레이드 시작 골드 보너스 반영
        gold += PermanentData.GetStartGoldBonus();
    }

    public void AddGold(int amount)
    {
        gold += amount;
        Debug.Log("Gold + " + amount + " | Total: " + gold);
    }

    public void SpendGold(int amount)
    {
        gold = Mathf.Max(0, gold - amount);
    }

    public void AddKey(int amount = 1)
    {
        keys += amount;
        Debug.Log("Key + " + amount + " | Total: " + keys);
    }

    public void UseKey(int amount = 1)
    {
        keys = Mathf.Max(0, keys - amount);
    }

    public void AddBomb(int amount = 1)
    {
        bombs += amount;
        Debug.Log("Bomb + " + amount + " | Total: " + bombs);
    }

    public void UseBomb(int amount = 1)
    {
        bombs = Mathf.Max(0, bombs - amount);
    }
}
