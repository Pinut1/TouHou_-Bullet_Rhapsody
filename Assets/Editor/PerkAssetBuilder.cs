using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 퍽 MVP 10종과 PerkConfig 에셋을 Resources 아래에 만든다 (있으면 값만 갱신).
/// 메뉴: Tools > Perks > Build Perk Assets / 배치: -executeMethod PerkAssetBuilder.Build
/// </summary>
public static class PerkAssetBuilder
{
    const string PerkDir = "Assets/Resources/Perks";
    const string FontPath = "Assets/Font/경기천년제목_Bold SDF.asset";

    [MenuItem("Tools/Perks/Build Perk Assets")]
    public static void Build()
    {
        Directory.CreateDirectory(PerkDir);

        // 스탯 5
        Perk("Perk_Damage",      "강화 탄환",      "탄 피해 +20%",                         PerkRarity.Common, 5, new Color(0.95f, 0.35f, 0.35f), (StatType.DamagePercent, 0.2f));
        Perk("Perk_FireRate",    "속사",          "연사 속도 +15%",                        PerkRarity.Common, 5, new Color(1f, 0.6f, 0.25f),    (StatType.FireRatePercent, 0.15f));
        Perk("Perk_MoveSpeed",   "가벼운 발걸음",   "이동 속도 +10%",                        PerkRarity.Common, 3, new Color(0.45f, 0.85f, 0.45f), (StatType.MoveSpeedPercent, 0.1f));
        Perk("Perk_MaxHP",       "여분의 하트",     "최대 체력 +1 (바로 1 회복)",              PerkRarity.Common, 3, new Color(1f, 0.5f, 0.7f),     (StatType.MaxHP, 1f));
        Perk("Perk_BulletSpeed", "고속탄",         "탄속 +25%",                           PerkRarity.Common, 3, new Color(0.4f, 0.85f, 0.95f),  (StatType.BulletSpeedPercent, 0.25f));
        // 탄 형태 4
        Perk("Perk_Pierce",      "관통탄",         "탄이 적을 1번 더 뚫고 지나갑니다",         PerkRarity.Rare,   2, new Color(0.7f, 0.45f, 0.95f),  (StatType.Pierce, 1f));
        Perk("Perk_Spread",      "확산 사격",       "좌우로 탄이 1발씩 더 나갑니다\n(탄 피해 -10%)", PerkRarity.Rare,   2, new Color(1f, 0.85f, 0.3f),    (StatType.ExtraShots, 2f), (StatType.DamagePercent, -0.1f));
        Perk("Perk_Split",       "분열탄",         "명중하면 작은 파편 2개로 갈라집니다",       PerkRarity.Rare,   2, new Color(0.55f, 0.75f, 1f),   (StatType.Split, 2f));
        Perk("Perk_Homing",      "유도탄",         "탄이 가까운 적 쪽으로 휘어집니다",         PerkRarity.Rare,   2, new Color(0.75f, 1f, 0.4f),    (StatType.Homing, 1f));
        // 회피 1
        Perk("Perk_Roll",        "재빠른 구르기",    "구르기 쿨타임 -25%",                     PerkRarity.Common, 2, new Color(0.9f, 0.9f, 0.9f),   (StatType.RollCooldownPercent, -0.25f));

        var config = Load<PerkConfig>("Assets/Resources/PerkConfig.asset");
        config.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        EditorUtility.SetDirty(config);

        AssetDatabase.SaveAssets();
        Debug.Log($"[PerkAssetBuilder] 퍽 10종 + PerkConfig 생성 (폰트: {(config.font != null ? config.font.name : "없음")})");
    }

    static void Perk(string id, string name, string description, PerkRarity rarity, int maxStacks, Color color, params (StatType stat, float value)[] mods)
    {
        var perk = Load<PerkData>($"{PerkDir}/{id}.asset");
        perk.displayName = name;
        perk.description = description;
        perk.rarity = rarity;
        perk.maxStacks = maxStacks;
        perk.color = color;
        perk.modifiers = new StatModifier[mods.Length];
        for (int i = 0; i < mods.Length; i++)
            perk.modifiers[i] = new StatModifier { stat = mods[i].stat, value = mods[i].value };
        EditorUtility.SetDirty(perk);
    }

    static T Load<T>(string path) where T : ScriptableObject
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset != null) return asset;
        asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }
}
