using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// 플레이어가 이번 런에서 고른 퍽과, 퍽으로 바뀐 수치를 계산한다.
/// 무기·이동·체력 쪽은 기본값을 직접 바꾸지 않고 여기서 배율/가산치를 읽어 간다
/// (WeaponData 같은 공유 SO를 변조하지 않기 위해).
/// 같은 태그를 2·4개 모으면 시너지 보너스가 더해지고, 트리거형 퍽은 RunEvents에 반응한다.
/// 런 동안 GameData.ownedPerkIds에 이름으로 남겨 면이 바뀌어도 유지한다.
/// </summary>
public class PlayerPerks : MonoBehaviour
{
    public static PlayerPerks Instance { get; private set; }
    public event Action OnChanged;

    readonly Dictionary<PerkData, int> stacks = new Dictionary<PerkData, int>();
    readonly Dictionary<StatType, float> totals = new Dictionary<StatType, float>();
    readonly Dictionary<StatType, float> synergyTotals = new Dictionary<StatType, float>();

    public IReadOnlyDictionary<PerkData, int> Stacks => stacks;

    static PerkData[] all;
    public static PerkData[] All => all ??= Resources.LoadAll<PerkData>("Perks");

    /// <summary>태그별 시너지: (필요 개수, 보너스)</summary>
    public static readonly Dictionary<PerkTag, (int need, StatModifier bonus)[]> Synergies = new Dictionary<PerkTag, (int, StatModifier)[]>
    {
        [PerkTag.Firepower] = new[] { (2, Mod(StatType.DamagePercent, 0.1f)),       (4, Mod(StatType.DamagePercent, 0.15f)) },
        [PerkTag.Barrage]   = new[] { (2, Mod(StatType.BulletSpeedPercent, 0.15f)),  (4, Mod(StatType.Pierce, 1f)) },
        [PerkTag.Mobility]  = new[] { (2, Mod(StatType.RollCooldownPercent, -0.15f)), (4, Mod(StatType.MoveSpeedPercent, 0.1f)) },
        [PerkTag.Survival]  = new[] { (2, Mod(StatType.MaxHP, 1f)),                  (4, Mod(StatType.HitClearRadius, 2f)) },
        [PerkTag.Hunt]      = new[] { (2, Mod(StatType.KillGauge, 5f)),              (4, Mod(StatType.KillHealChance, 0.05f)) },
    };

    static StatModifier Mod(StatType stat, float value) => new StatModifier { stat = stat, value = value };

    public static string SynergyText(StatModifier m) => m.stat switch
    {
        StatType.DamagePercent       => $"피해 +{m.value * 100:0}%",
        StatType.BulletSpeedPercent  => $"탄속 +{m.value * 100:0}%",
        StatType.Pierce              => $"관통 +{m.value:0}",
        StatType.RollCooldownPercent => $"구르기 쿨 {m.value * 100:0}%",
        StatType.MoveSpeedPercent    => $"이속 +{m.value * 100:0}%",
        StatType.MaxHP               => $"최대 체력 +{m.value:0}",
        StatType.HitClearRadius      => "피격 시 주변 탄 소거",
        StatType.KillGauge           => $"처치 시 게이지 +{m.value:0}",
        StatType.KillHealChance      => $"처치 시 {m.value * 100:0}% 회복",
        _ => m.stat.ToString(),
    };

    float rollBoostUntil;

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
        RecalculateSynergies();
        GrantStartPerks();

        RunEvents.EnemyKilled += OnEnemyKilled;
        RunEvents.PlayerHit   += OnPlayerHit;
        RunEvents.RoomCleared += OnRoomCleared;
        RunEvents.Rolled      += OnRolled;
    }

    void OnDestroy()
    {
        RunEvents.EnemyKilled -= OnEnemyKilled;
        RunEvents.PlayerHit   -= OnPlayerHit;
        RunEvents.RoomCleared -= OnRoomCleared;
        RunEvents.Rolled      -= OnRolled;
        if (Instance == this) Instance = null;
    }

    public float Get(StatType stat)
    {
        float v = (totals.TryGetValue(stat, out float a) ? a : 0f) + (synergyTotals.TryGetValue(stat, out float b) ? b : 0f);
        // 구르기 직후에는 피해 보너스가 붙는다
        if (stat == StatType.DamagePercent && Time.time < rollBoostUntil) v += Get(StatType.RollDamagePercent);
        return v;
    }

    /// <summary>기본값에 Percent 계열 보정을 곱한다.</summary>
    public static float Scale(float baseValue, StatType percentStat)
        => baseValue * (1f + (Instance != null ? Instance.Get(percentStat) : 0f));

    public static int Count(StatType stat) => Instance != null ? Mathf.RoundToInt(Instance.Get(stat)) : 0;

    public int StacksOf(PerkData perk) => stacks.TryGetValue(perk, out int n) ? n : 0;

    public bool CanTake(PerkData perk) => StacksOf(perk) < perk.maxStacks;

    /// <summary>해당 태그를 가진 퍽의 보유 개수 (중첩 포함)</summary>
    public int TagCount(PerkTag tag) => stacks.Where(p => p.Key.tags != null && p.Key.tags.Contains(tag)).Sum(p => p.Value);

    /// <summary>퍽 획득. 런 데이터에 기록하고 즉시 반영한다.</summary>
    public void Add(PerkData perk)
    {
        if (perk == null || !CanTake(perk)) return;
        int hpBefore = Count(StatType.MaxHP);
        Stack(perk);
        RecalculateSynergies();
        GameData.Instance?.ownedPerkIds.Add(perk.name);

        // 최대 체력이 늘었으면(퍽이든 생존 시너지든) 늘어난 만큼 바로 채워 준다
        int hpGain = Count(StatType.MaxHP) - hpBefore;
        if (hpGain > 0 && TryGetComponent(out PlayerStats stats))
        {
            stats.maxHP += hpGain;
            stats.Heal(hpGain);
        }
        OnChanged?.Invoke();
    }

    void Stack(PerkData perk)
    {
        stacks[perk] = StacksOf(perk) + 1;
        foreach (var m in perk.modifiers)
            totals[m.stat] = (totals.TryGetValue(m.stat, out float v) ? v : 0f) + m.value;
    }

    void RecalculateSynergies()
    {
        synergyTotals.Clear();
        foreach (var pair in Synergies)
        {
            int count = TagCount(pair.Key);
            foreach (var (need, bonus) in pair.Value)
                if (count >= need)
                    synergyTotals[bonus.stat] = (synergyTotals.TryGetValue(bonus.stat, out float v) ? v : 0f) + bonus.value;
        }
    }

    // 영구 강화 '시작 퍽': 런 첫 면에서 한 번, 체력을 건드리지 않는 일반 퍽을 무작위로 준다
    // (Awake 시점이라 PlayerStats.Start보다 먼저 — 최대 체력 퍽은 제외해 이중 반영을 피한다)
    void GrantStartPerks()
    {
        var data = GameData.Instance;
        if (data == null || data.startPerksGiven) return;
        data.startPerksGiven = true;
        var pool = All.Where(p => p.rarity == PerkRarity.Common && p.modifiers.All(m => m.stat != StatType.MaxHP)).ToList();
        for (int i = 0; i < PermanentData.GetStartPerks() && pool.Count > 0; i++)
        {
            var perk = pool[UnityEngine.Random.Range(0, pool.Count)];
            pool.Remove(perk);
            Stack(perk);
            data.ownedPerkIds.Add(perk.name);
        }
        RecalculateSynergies();
    }

    // ── 트리거형 효과 ──────────────────────────────────────
    void OnEnemyKilled(Vector3 position)
    {
        if (UnityEngine.Random.value < Get(StatType.KillHealChance) && TryGetComponent(out PlayerStats stats))
            stats.Heal(1);

        float gauge = Get(StatType.KillGauge);
        if (gauge > 0 && TimeManager.Instance != null) TimeManager.Instance.AddGauge(gauge);

        int blasts = Count(StatType.KillExplosion);
        if (blasts > 0) Explode(position, blasts);
    }

    // 연쇄 폭발: 처치 지점 주변 적에게 무기 피해의 60% × 중첩 수
    void Explode(Vector3 position, int stack)
    {
        var weapon = GetComponent<WeaponInventory>()?.currentWeapon;
        int damage = weapon != null ? Mathf.Max(1, Mathf.RoundToInt(WeaponController.PerkDamage(weapon) * 0.6f * stack)) : stack;
        foreach (var hit in Physics2D.OverlapCircleAll(position, 1.8f, LayerMask.GetMask("Enemy")))
            hit.GetComponentInParent<IDamageable>()?.TakeDamage(damage);
        PerkFx.Ring(position, 1.8f, new Color(1f, 0.55f, 0.2f));
    }

    void OnPlayerHit()
    {
        float radius = Get(StatType.HitClearRadius);
        if (radius <= 0) return;
        foreach (var bullet in FindObjectsByType<EnemyBullet>(FindObjectsSortMode.None))
            if (Vector2.Distance(bullet.transform.position, transform.position) <= radius)
                bullet.ReturnToPool();
        PerkFx.Ring(transform.position, radius, new Color(0.6f, 0.85f, 1f));
    }

    void OnRoomCleared()
    {
        int heal = Count(StatType.RoomClearHeal);
        if (heal > 0 && TryGetComponent(out PlayerStats stats)) stats.Heal(heal);
        int gold = Count(StatType.RoomClearGold);
        if (gold > 0 && TryGetComponent(out PlayerInventory inventory)) inventory.AddGold(gold);
    }

    void OnRolled()
    {
        if (Get(StatType.RollDamagePercent) > 0) rollBoostUntil = Time.time + 1.5f;
    }

    /// <summary>아직 더 받을 수 있는 퍽 중에서 서로 다른 count개를 고른다. 희귀 퍽은 덜 나온다.</summary>
    public List<PerkData> RollChoices(int count)
    {
        var pool = All.Where(CanTake).ToList();
        var picked = new List<PerkData>();
        while (picked.Count < count && pool.Count > 0)
        {
            float roll = UnityEngine.Random.value * pool.Sum(Weight);
            var chosen = pool.Last();
            foreach (var perk in pool)
            {
                roll -= Weight(perk);
                if (roll <= 0f) { chosen = perk; break; }
            }
            picked.Add(chosen);
            pool.Remove(chosen);
        }
        return picked;
    }

    static float Weight(PerkData perk) => perk.rarity == PerkRarity.Rare ? PermanentData.GetRareWeight() : 1f;
}
