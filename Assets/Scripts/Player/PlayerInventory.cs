using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    [Header("Resources")]
    public int gold = 0;
    public int keys = 0;
    public int bombs = 0;

    void Start()
    {
        if (GameData.Instance != null && GameData.Instance.hasRunPlayerData)
        {
            // 이전 스테이지에서 이월된 인벤토리 복원
            gold  = GameData.Instance.savedGold;
            keys  = GameData.Instance.savedKeys;
            bombs = GameData.Instance.savedBombs;
        }
        else
        {
            // 런 첫 시작 — 영구 업그레이드 보너스만 적용
            gold += PermanentData.GetStartGoldBonus();
        }
    }

    public void AddGold(int amount)
    {
        gold += amount;
        Debug.Log("Gold + " + amount + " | Total: " + gold);
    }

    /// <summary>
    /// 잔액이 충분할 때만 차감. 검증을 인벤토리가 소유하므로
    /// 새 구매처가 잔액 확인을 빼먹어도 공짜 구매가 불가능함.
    /// </summary>
    public bool TrySpendGold(int amount)
    {
        if (gold < amount) return false;
        gold -= amount;
        return true;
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
