using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// 플레이어가 이번 런에서 고른 퍽과, 퍽으로 바뀐 수치를 계산한다.
/// 무기·이동·체력 쪽은 기본값을 직접 바꾸지 않고 여기서 배율/가산치를 읽어 간다
/// (WeaponData 같은 공유 SO를 변조하지 않기 위해).
/// 런 동안 GameData.ownedPerkIds에 이름으로 남겨 면이 바뀌어도 유지한다.
/// </summary>
public class PlayerPerks : MonoBehaviour
{
    public static PlayerPerks Instance { get; private set; }
    public event Action OnChanged;

    readonly Dictionary<PerkData, int> stacks = new Dictionary<PerkData, int>();
    readonly Dictionary<StatType, float> totals = new Dictionary<StatType, float>();

    public IReadOnlyDictionary<PerkData, int> Stacks => stacks;

    static PerkData[] all;
    public static PerkData[] All => all ??= Resources.LoadAll<PerkData>("Perks");

    void Awake()
    {
        Instance = this;
        // 이전 면에서 고른 퍽 복원 (체력 보너스는 PlayerStats.Start에서 읽어 가므로 여기선 수치만 다시 쌓는다)
        if (GameData.Instance != null)
            foreach (string id in GameData.Instance.ownedPerkIds)
            {
                var perk = All.FirstOrDefault(p => p.name == id);
                if (perk != null) Stack(perk);
            }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public float Get(StatType stat) => totals.TryGetValue(stat, out float v) ? v : 0f;

    /// <summary>기본값에 Percent 계열 보정을 곱한다.</summary>
    public static float Scale(float baseValue, StatType percentStat)
        => baseValue * (1f + (Instance != null ? Instance.Get(percentStat) : 0f));

    public static int Count(StatType stat) => Instance != null ? Mathf.RoundToInt(Instance.Get(stat)) : 0;

    public int StacksOf(PerkData perk) => stacks.TryGetValue(perk, out int n) ? n : 0;

    public bool CanTake(PerkData perk) => StacksOf(perk) < perk.maxStacks;

    /// <summary>퍽 획득. 런 데이터에 기록하고 즉시 반영한다.</summary>
    public void Add(PerkData perk)
    {
        if (perk == null || !CanTake(perk)) return;
        Stack(perk);
        GameData.Instance?.ownedPerkIds.Add(perk.name);

        // 최대 체력 퍽은 늘어난 만큼 바로 채워 준다
        float hp = perk.modifiers.Where(m => m.stat == StatType.MaxHP).Sum(m => m.value);
        if (hp > 0 && TryGetComponent(out PlayerStats stats))
        {
            stats.maxHP += Mathf.RoundToInt(hp);
            stats.Heal(Mathf.RoundToInt(hp));
        }
        OnChanged?.Invoke();
    }

    void Stack(PerkData perk)
    {
        stacks[perk] = StacksOf(perk) + 1;
        foreach (var m in perk.modifiers)
            totals[m.stat] = Get(m.stat) + m.value;
    }

    /// <summary>아직 더 받을 수 있는 퍽 중에서 서로 다른 count개를 고른다. 희귀 퍽은 덜 나온다.</summary>
    public List<PerkData> RollChoices(int count)
    {
        var pool = All.Where(CanTake).ToList();
        var picked = new List<PerkData>();
        while (picked.Count < count && pool.Count > 0)
        {
            float total = pool.Sum(Weight);
            float roll = UnityEngine.Random.value * total;
            foreach (var perk in pool)
            {
                roll -= Weight(perk);
                if (roll > 0f) continue;
                picked.Add(perk);
                pool.Remove(perk);
                break;
            }
        }
        return picked;
    }

    static float Weight(PerkData perk) => perk.rarity == PerkRarity.Rare ? 0.4f : 1f;
}
