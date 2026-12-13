using UnityEngine;
using System.Security.Cryptography;
using System.Text;

/// <summary>
/// PlayerPrefs 기반 영구 저장 데이터 관리.
/// 게임을 껐다 켜도 유지되는 영구 재화(Shards)와 업그레이드 수치를 담당한다.
///
/// [수정 사항 - 2026-03-27]
/// - LuckyCoins 관련 메서드 제거 -> Shards 로 통합
/// - PurchaseUpgrade 에서 GameData.Instance.shards 직접 차감
/// - 데모 기준 업그레이드 비용 반영: HP(10/20/35), 게이지(15/25/40), 골드(8/15/25)
/// </summary>
public static class PermanentData
{
    // ─────────────────────────────────────────────
    //  보안 키 (빌드 바이너리에 포함됨 — 역디컴파일 시 노출 가능)
    // ─────────────────────────────────────────────
    private const string SECRET = "TBR_2026_secret_@#!";

    // ─────────────────────────────────────────────
    //  슬롯 관리
    //  세이브 슬롯별로 모든 키에 "s{slot}_" prefix를 붙임
    // ─────────────────────────────────────────────
    private static int _activeSlot = 0;

    /// <summary>현재 활성 슬롯 인덱스 (0~2)</summary>
    public static int ActiveSlot => _activeSlot;

    /// <summary>슬롯 선택 시 SaveSlotManager에서 호출</summary>
    public static void SetSlot(int slot) => _activeSlot = Mathf.Clamp(slot, 0, 2);

    // ─────────────────────────────────────────────
    //  PlayerPrefs 키 (슬롯 prefix 포함)
    // ─────────────────────────────────────────────
    private static string KEY_SHARDS        => $"s{_activeSlot}_shards";
    private static string KEY_HP_UPGRADE    => $"s{_activeSlot}_hp_up";
    private static string KEY_GAUGE_UPGRADE => $"s{_activeSlot}_gauge_up";
    private static string KEY_GOLD_UPGRADE  => $"s{_activeSlot}_gold_up";
    // 퍽 관련 메타 성장 (2026-12-09)
    private static string KEY_REROLL        => $"s{_activeSlot}_reroll_up";
    private static string KEY_EXTRA_CHOICE  => $"s{_activeSlot}_choice_up";
    private static string KEY_START_PERK    => $"s{_activeSlot}_startperk_up";
    private static string KEY_RARE_CHANCE   => $"s{_activeSlot}_rare_up";

    // ─────────────────────────────────────────────
    //  업그레이드 종류
    // ─────────────────────────────────────────────
    public enum UpgradeType { MaxHP, Gauge, StartGold, Reroll, ExtraChoice, StartPerk, RareChance }

    // ─────────────────────────────────────────────
    //  업그레이드 설정 (레벨 0→1, 1→2, 2→3 비용 - 데모 기준)
    // ─────────────────────────────────────────────
    public static readonly int[] MaxHPCost     = { 10, 20, 35 };
    public static readonly int[] GaugeCost     = { 15, 25, 40 };
    public static readonly int[] StartGoldCost = {  8, 15, 25 };
    public static readonly int[] RerollCost      = { 12, 25, 40 };
    public static readonly int[] ExtraChoiceCost = { 45 };
    public static readonly int[] StartPerkCost   = { 20, 40 };
    public static readonly int[] RareChanceCost  = { 15, 30, 50 };

    public const int MaxHPPerLevel     = 1;   // 레벨당 최대 HP +1
    public const int GaugePerLevel     = 10;  // 레벨당 게이지 +10
    public const int StartGoldPerLevel = 20;  // 레벨당 시작 골드 +20
    public const int MaxUpgradeLevel   = 3;   // 기존 3종 기준 (UpgradeUI 호환)

    /// <summary>종류별 최대 레벨 (비용 배열 길이)</summary>
    public static int MaxLevel(UpgradeType type) => Costs(type).Length;

    /// <summary>다음 레벨 비용 (최대 레벨이면 0)</summary>
    public static int NextCost(UpgradeType type)
    {
        int level = GetUpgrade(type);
        return level >= MaxLevel(type) ? 0 : Costs(type)[level];
    }

    static int[] Costs(UpgradeType type) => type switch
    {
        UpgradeType.MaxHP       => MaxHPCost,
        UpgradeType.Gauge       => GaugeCost,
        UpgradeType.StartGold   => StartGoldCost,
        UpgradeType.Reroll      => RerollCost,
        UpgradeType.ExtraChoice => ExtraChoiceCost,
        UpgradeType.StartPerk   => StartPerkCost,
        UpgradeType.RareChance  => RareChanceCost,
        _                       => new int[0],
    };

    // ─────────────────────────────────────────────
    //  영구 재화 (Shards)
    // ─────────────────────────────────────────────
    public static int LoadShards()
        => SecureGetInt(KEY_SHARDS, 0);

    public static void SaveShards(int amount)
    {
        SecureSetInt(KEY_SHARDS, amount);
    }

    // ─────────────────────────────────────────────
    //  업그레이드 조회
    // ─────────────────────────────────────────────
    public static int GetUpgrade(UpgradeType type)
        => SecureGetInt(GetKey(type), 0);

    // ─────────────────────────────────────────────
    //  업그레이드 구매
    //  성공 시 true, 실패(재화 부족 or 최대 레벨) 시 false
    // ─────────────────────────────────────────────
    public static bool PurchaseUpgrade(UpgradeType type)
    {
        int currentLevel = GetUpgrade(type);
        if (currentLevel >= MaxLevel(type))
        {
            Debug.Log($"[PermanentData] {type} 이미 최대 레벨");
            return false;
        }

        int cost = GetCost(type, currentLevel);
        
        // GameData의 shards에서 직접 차감
        if (GameData.Instance == null || GameData.Instance.shards < cost)
        {
            Debug.Log($"[PermanentData] 조각 부족 — 필요:{cost}");
            return false;
        }

        GameData.Instance.shards -= cost;
        GameData.Instance.SaveShards(); // 차감 후 저장

        SecureSetInt(GetKey(type), currentLevel + 1);
        Debug.Log($"[PermanentData] {type} 업그레이드 → 레벨 {currentLevel + 1} (비용 {cost} 조각)");
        return true;
    }

    // ─────────────────────────────────────────────
    //  적용 수치 계산 (PlayerStats, TimeManager 등에서 호출)
    // ─────────────────────────────────────────────
    /// <summary>업그레이드로 추가된 최대 HP 보너스</summary>
    public static int GetMaxHPBonus()
        => GetUpgrade(UpgradeType.MaxHP) * MaxHPPerLevel;

    /// <summary>업그레이드로 추가된 게이지 보너스</summary>
    public static float GetGaugeBonus()
        => GetUpgrade(UpgradeType.Gauge) * GaugePerLevel;

    /// <summary>업그레이드로 추가된 시작 골드 보너스</summary>
    public static int GetStartGoldBonus()
        => GetUpgrade(UpgradeType.StartGold) * StartGoldPerLevel;

    /// <summary>런마다 퍽 선택지를 다시 뽑을 수 있는 횟수</summary>
    public static int GetRerollsPerRun() => GetUpgrade(UpgradeType.Reroll);

    /// <summary>퍽 선택지 장수 (기본 3)</summary>
    public static int GetChoiceCount() => 3 + GetUpgrade(UpgradeType.ExtraChoice);

    /// <summary>런 시작 시 받는 무작위 퍽 수</summary>
    public static int GetStartPerks() => GetUpgrade(UpgradeType.StartPerk);

    /// <summary>희귀 퍽 등장 가중치 (일반 = 1)</summary>
    public static float GetRareWeight() => 0.4f + 0.2f * GetUpgrade(UpgradeType.RareChance);

    /// <summary>테스트용: 레벨을 직접 지정 (점검 후 원래 값으로 되돌릴 때)</summary>
    public static void SetUpgradeLevelForTest(UpgradeType type, int level) => SecureSetInt(GetKey(type), level);

    // ─────────────────────────────────────────────
    //  데이터 초기화 (디버그/테스트용)
    // ─────────────────────────────────────────────
    public static void ResetAll()
    {
        DeleteSecure(KEY_SHARDS);
        DeleteSecure(KEY_HP_UPGRADE);
        DeleteSecure(KEY_GAUGE_UPGRADE);
        DeleteSecure(KEY_GOLD_UPGRADE);
        DeleteSecure(KEY_REROLL);
        DeleteSecure(KEY_EXTRA_CHOICE);
        DeleteSecure(KEY_START_PERK);
        DeleteSecure(KEY_RARE_CHANCE);
        PlayerPrefs.Save();
        Debug.Log("[PermanentData] 전체 초기화 완료");
    }

    /// <summary>특정 슬롯만 초기화 (슬롯 삭제 시 SaveSlotManager에서 호출)</summary>
    public static void ResetSlot(int slot)
    {
        int prev = _activeSlot;
        SetSlot(slot);
        DeleteSecure(KEY_SHARDS);
        DeleteSecure(KEY_HP_UPGRADE);
        DeleteSecure(KEY_GAUGE_UPGRADE);
        DeleteSecure(KEY_GOLD_UPGRADE);
        DeleteSecure(KEY_REROLL);
        DeleteSecure(KEY_EXTRA_CHOICE);
        DeleteSecure(KEY_START_PERK);
        DeleteSecure(KEY_RARE_CHANCE);
        PlayerPrefs.Save();
        SetSlot(prev);
        Debug.Log($"[PermanentData] 슬롯 {slot} 초기화 완료");
    }

    /// <summary>슬롯 전환 없이 특정 슬롯의 Shards만 조회 (슬롯 UI 표시용)</summary>
    public static int PeekShards(int slot)
    {
        int prev = _activeSlot;
        SetSlot(slot);
        int value = LoadShards();
        SetSlot(prev);
        return value;
    }

    // ─────────────────────────────────────────────
    //  보안 저장/로드 핵심 로직
    //
    //  저장: 값 + SECRET 을 MD5 해싱 → 값과 해시를 같이 저장
    //  로드: 저장된 값으로 해시 재계산 → 불일치 시 변조 판정 → 0 반환
    // ─────────────────────────────────────────────
    private static void SecureSetInt(string key, int value)
    {
        string hash = ComputeHash(value.ToString() + SECRET);
        PlayerPrefs.SetInt(key, value);
        PlayerPrefs.SetString(key + "_hash", hash);
        PlayerPrefs.Save();
    }

    private static int SecureGetInt(string key, int defaultValue)
    {
        // 저장된 값이 없으면 기본값 반환 (첫 실행)
        if (!PlayerPrefs.HasKey(key))
            return defaultValue;

        int savedValue   = PlayerPrefs.GetInt(key, defaultValue);
        string savedHash = PlayerPrefs.GetString(key + "_hash", "");
        string expected  = ComputeHash(savedValue.ToString() + SECRET);

        if (savedHash != expected)
        {
            Debug.LogWarning($"[PermanentData] '{key}' 변조 감지! 값을 초기화합니다.");
            DeleteSecure(key);
            return defaultValue;
        }

        return savedValue;
    }

    private static void DeleteSecure(string key)
    {
        PlayerPrefs.DeleteKey(key);
        PlayerPrefs.DeleteKey(key + "_hash");
    }

    // ─────────────────────────────────────────────
    //  MD5 해시 계산
    //  결과를 Base64 문자열로 반환
    // ─────────────────────────────────────────────
    private static string ComputeHash(string input)
    {
        using MD5 md5 = MD5.Create();
        byte[] inputBytes = Encoding.UTF8.GetBytes(input);
        byte[] hashBytes  = md5.ComputeHash(inputBytes);
        return System.Convert.ToBase64String(hashBytes);
    }

    // ─────────────────────────────────────────────
    //  내부 유틸
    // ─────────────────────────────────────────────
    private static string GetKey(UpgradeType type) => type switch
    {
        UpgradeType.MaxHP     => KEY_HP_UPGRADE,
        UpgradeType.Gauge     => KEY_GAUGE_UPGRADE,
        UpgradeType.StartGold => KEY_GOLD_UPGRADE,
        UpgradeType.Reroll      => KEY_REROLL,
        UpgradeType.ExtraChoice => KEY_EXTRA_CHOICE,
        UpgradeType.StartPerk   => KEY_START_PERK,
        UpgradeType.RareChance  => KEY_RARE_CHANCE,
        _                     => ""
    };

    private static int GetCost(UpgradeType type, int currentLevel) => Costs(type)[currentLevel];

}
