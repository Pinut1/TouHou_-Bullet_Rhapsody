using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 퍽 20종과 PerkConfig 에셋을 Resources 아래에 만든다 (있으면 값만 갱신).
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

        // 화력·탄막·기동·생존 (기존 10종에 태그 부여)
        Perk("Perk_Damage", "강화 탄환", "탄 피해 +20%", PerkRarity.Common, 5, new Color(0.95f, 0.35f, 0.35f), new[] { PerkTag.Firepower }, (StatType.DamagePercent, 0.2f));
        Perk("Perk_FireRate", "속사", "연사 속도 +15%", PerkRarity.Common, 5, new Color(1f, 0.6f, 0.25f), new[] { PerkTag.Firepower }, (StatType.FireRatePercent, 0.15f));
        Perk("Perk_MoveSpeed", "가벼운 발걸음", "이동 속도 +10%", PerkRarity.Common, 3, new Color(0.45f, 0.85f, 0.45f), new[] { PerkTag.Mobility }, (StatType.MoveSpeedPercent, 0.1f));
        Perk("Perk_MaxHP", "여분의 하트", "최대 체력 +1 (바로 1 회복)", PerkRarity.Common, 3, new Color(1f, 0.5f, 0.7f), new[] { PerkTag.Survival }, (StatType.MaxHP, 1f));
        Perk("Perk_BulletSpeed", "고속탄", "탄속 +25%", PerkRarity.Common, 3, new Color(0.4f, 0.85f, 0.95f), new[] { PerkTag.Barrage }, (StatType.BulletSpeedPercent, 0.25f));
        Perk("Perk_Pierce", "관통탄", "탄이 적을 1번 더 뚫고 지나갑니다", PerkRarity.Rare, 2, new Color(0.7f, 0.45f, 0.95f), new[] { PerkTag.Barrage, PerkTag.Firepower }, (StatType.Pierce, 1f));
        Perk("Perk_Spread", "확산 사격", "좌우로 탄이 1발씩 더 나갑니다\n(탄 피해 -10%)", PerkRarity.Rare, 2, new Color(1f, 0.85f, 0.3f), new[] { PerkTag.Barrage }, (StatType.ExtraShots, 2f), (StatType.DamagePercent, -0.1f));
        Perk("Perk_Split", "분열탄", "명중하면 작은 파편 2개로 갈라집니다", PerkRarity.Rare, 2, new Color(0.55f, 0.75f, 1f), new[] { PerkTag.Barrage }, (StatType.Split, 2f));
        Perk("Perk_Homing", "유도탄", "탄이 가까운 적 쪽으로 휘어집니다", PerkRarity.Rare, 2, new Color(0.75f, 1f, 0.4f), new[] { PerkTag.Barrage }, (StatType.Homing, 1f));
        Perk("Perk_Roll", "재빠른 구르기", "구르기 쿨타임 -25%", PerkRarity.Common, 2, new Color(0.9f, 0.9f, 0.9f), new[] { PerkTag.Mobility }, (StatType.RollCooldownPercent, -0.25f));
        // 신규 10종 — 장탄·재장전, 트리거형(처치·피격·방 정리·구르기)
        Perk("Perk_Magazine", "탄창 확장", "장탄 수 +50%", PerkRarity.Common, 2, new Color(0.85f, 0.75f, 0.5f), new[] { PerkTag.Barrage }, (StatType.MagazinePercent, 0.5f));
        Perk("Perk_Reload", "빠른 장전", "재장전 시간 -30%", PerkRarity.Common, 2, new Color(0.6f, 0.9f, 0.8f), new[] { PerkTag.Mobility }, (StatType.ReloadPercent, -0.3f));
        Perk("Perk_Marksman", "저격 자세", "탄 피해 +35%, 연사 속도 -15%", PerkRarity.Common, 3, new Color(0.85f, 0.3f, 0.5f), new[] { PerkTag.Firepower }, (StatType.DamagePercent, 0.35f), (StatType.FireRatePercent, -0.15f));
        Perk("Perk_RollShot", "돌진 사격", "구르기 직후 1.5초간 탄 피해 +40%", PerkRarity.Common, 3, new Color(1f, 0.75f, 0.55f), new[] { PerkTag.Mobility, PerkTag.Firepower }, (StatType.RollDamagePercent, 0.4f));
        Perk("Perk_Vampire", "흡혈 탄환", "적을 처치하면 8% 확률로 체력 1 회복", PerkRarity.Rare, 2, new Color(0.8f, 0.15f, 0.25f), new[] { PerkTag.Hunt, PerkTag.Survival }, (StatType.KillHealChance, 0.08f));
        Perk("Perk_ChainBlast", "연쇄 폭발", "적을 처치하면 주변에 작은 폭발", PerkRarity.Rare, 2, new Color(1f, 0.5f, 0.15f), new[] { PerkTag.Hunt, PerkTag.Firepower }, (StatType.KillExplosion, 1f));
        Perk("Perk_HunterBreath", "사냥꾼의 호흡", "적을 처치하면 불릿 타임 게이지 +8", PerkRarity.Common, 3, new Color(0.5f, 0.6f, 1f), new[] { PerkTag.Hunt }, (StatType.KillGauge, 8f));
        Perk("Perk_Spoils", "전리품", "방을 정리할 때마다 골드 +5", PerkRarity.Common, 3, new Color(1f, 0.85f, 0.2f), new[] { PerkTag.Hunt }, (StatType.RoomClearGold, 5f));
        Perk("Perk_Barrier", "반사 결계", "맞으면 주변의 적 탄이 사라집니다", PerkRarity.Rare, 1, new Color(0.6f, 0.85f, 1f), new[] { PerkTag.Survival }, (StatType.HitClearRadius, 2.5f));
        Perk("Perk_Rest", "숨 고르기", "방을 정리할 때마다 체력 1 회복", PerkRarity.Rare, 1, new Color(0.55f, 1f, 0.7f), new[] { PerkTag.Survival }, (StatType.RoomClearHeal, 1f));

        var config = Load<PerkConfig>("Assets/Resources/PerkConfig.asset");
        config.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        EditorUtility.SetDirty(config);

        AssetDatabase.SaveAssets();
        Debug.Log($"[PerkAssetBuilder] 퍽 20종 + PerkConfig 생성 (폰트: {(config.font != null ? config.font.name : "없음")})");
    }

    static void Perk(string id, string name, string description, PerkRarity rarity, int maxStacks, Color color, PerkTag[] tags, params (StatType stat, float value)[] mods)
    {
        var perk = Load<PerkData>($"{PerkDir}/{id}.asset");
        perk.displayName = name;
        perk.description = description;
        perk.rarity = rarity;
        perk.maxStacks = maxStacks;
        perk.color = color;
        perk.tags = tags;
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
