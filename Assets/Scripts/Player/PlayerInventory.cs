using System;
using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    [Header("Resources")]
    public int gold;
    public int keys;
    public int bombs;

    public event Action<int> GoldChanged;
    public event Action<int> KeysChanged;
    public event Action<int, int> BombsChanged;

    public int Gold => gold;
    public int Keys => keys;
    public int Bombs => bombs;
    public int BombCapacity { get; private set; } = 1;
    public bool HasBombCapacityLimit { get; private set; }

    public void InitializeFromSnapshot(GameData data, bool hasSnapshot, bool isReisen = false)
    {
        HasBombCapacityLimit = isReisen;
        if (hasSnapshot && data != null)
        {
            gold = Mathf.Max(0, data.savedGold);
            keys = Mathf.Max(0, data.savedKeys);
            BombCapacity = isReisen ? Mathf.Clamp(data.savedBombCapacity > 0 ? data.savedBombCapacity : 1, 1, 3) : Mathf.Max(1, data.savedBombs);
            bombs = isReisen ? Mathf.Clamp(data.savedBombs, 0, BombCapacity) : Mathf.Max(0, data.savedBombs);
        }
        else
        {
            gold = Mathf.Max(0, gold + PermanentData.GetStartGoldBonus());
            keys = Mathf.Max(0, keys);
            BombCapacity = isReisen ? 1 : Mathf.Max(1, bombs);
            bombs = isReisen ? Mathf.Clamp(bombs, 0, BombCapacity) : Mathf.Max(0, bombs);
        }
        PublishAll();
    }

    public void SaveTo(GameData data)
    {
        data.savedGold = gold;
        data.savedKeys = keys;
        data.savedBombs = bombs;
        data.savedBombCapacity = BombCapacity;
    }

    public void AddGold(int amount)
    {
        gold = Mathf.Max(0, gold + amount);
        GoldChanged?.Invoke(gold);
    }

    public bool TrySpendGold(int amount)
    {
        if (amount < 0 || gold < amount) return false;
        gold -= amount;
        GoldChanged?.Invoke(gold);
        return true;
    }

    public void AddKey(int amount = 1)
    {
        keys = Mathf.Max(0, keys + amount);
        KeysChanged?.Invoke(keys);
    }

    public void UseKey(int amount = 1)
    {
        keys = Mathf.Max(0, keys - Mathf.Max(0, amount));
        KeysChanged?.Invoke(keys);
    }

    public void SetBombCapacity(int capacity)
    {
        BombCapacity = HasBombCapacityLimit ? Mathf.Clamp(capacity, 1, 3) : Mathf.Max(1, capacity);
        if (HasBombCapacityLimit) bombs = Mathf.Clamp(bombs, 0, BombCapacity);
        BombsChanged?.Invoke(bombs, BombCapacity);
    }

    public void AddBomb(int amount = 1)
    {
        bombs = HasBombCapacityLimit
            ? Mathf.Clamp(bombs + Mathf.Max(0, amount), 0, BombCapacity)
            : Mathf.Max(0, bombs + Mathf.Max(0, amount));
        if (!HasBombCapacityLimit) BombCapacity = Mathf.Max(BombCapacity, bombs);
        BombsChanged?.Invoke(bombs, BombCapacity);
    }

    public bool TryUseBomb()
    {
        if (bombs <= 0) return false;
        bombs--;
        BombsChanged?.Invoke(bombs, BombCapacity);
        return true;
    }

    public void UseBomb(int amount = 1)
    {
        bombs = Mathf.Max(0, bombs - Mathf.Max(0, amount));
        BombsChanged?.Invoke(bombs, BombCapacity);
    }

    public void RefillBombs()
    {
        bombs = BombCapacity;
        BombsChanged?.Invoke(bombs, BombCapacity);
    }

    private void PublishAll()
    {
        GoldChanged?.Invoke(gold);
        KeysChanged?.Invoke(keys);
        BombsChanged?.Invoke(bombs, BombCapacity);
    }
}
