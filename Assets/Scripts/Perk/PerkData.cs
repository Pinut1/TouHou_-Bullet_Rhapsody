using System;
using UnityEngine;

/// <summary>
/// 퍽이 바꾸는 수치. Percent 계열은 "기본값 × (1 + 합)"으로, 나머지는 더해서 쓴다.
/// </summary>
public enum StatType
{
    DamagePercent,       // 탄 피해
    FireRatePercent,     // 연사 속도 (발사 간격이 줄어듦)
    MoveSpeedPercent,    // 이동 속도
    BulletSpeedPercent,  // 탄속
    RollCooldownPercent, // 구르기 쿨타임 (음수면 짧아짐)
    MaxHP,               // 최대 체력 (하트 수)
    Pierce,              // 관통 횟수
    ExtraShots,          // 한 번에 추가로 나가는 탄 수
    Split,               // 명중 시 갈라지는 파편 수
    Homing,              // 유도 강도 (초당 회전 각도 계수)
}

[Serializable]
public struct StatModifier
{
    public StatType stat;
    public float value;
}

public enum PerkRarity { Common, Rare }

/// <summary>
/// 퍽 한 종류. Resources/Perks 아래 에셋으로 두고 에셋 이름을 ID로 쓴다 (런 이월 시 이름으로 저장).
/// 에셋은 Tools > Perks > Build Perk Assets 로 생성한다.
/// </summary>
[CreateAssetMenu(fileName = "NewPerk", menuName = "Perk")]
public class PerkData : ScriptableObject
{
    public string displayName;
    [TextArea] public string description;
    public PerkRarity rarity = PerkRarity.Common;
    public int maxStacks = 3;
    public Color color = Color.white;
    public StatModifier[] modifiers;
}
