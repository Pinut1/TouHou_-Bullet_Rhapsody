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
    //  PlayerPrefs 키
    // ─────────────────────────────────────────────
    private const string KEY_SHARDS        = "perm_shards";
    private const string KEY_HP_UPGRADE    = "upgrade_maxhp";
    private const string KEY_GAUGE_UPGRADE = "upgrade_gauge";
    private const string KEY_GOLD_UPGRADE  = "upgrade_startgold";

    // ─────────────────────────────────────────────
    //  업그레이드 종류
    // ─────────────────────────────────────────────
    public enum UpgradeType { MaxHP, Gauge, StartGold }

    // ─────────────────────────────────────────────
    //  업그레이드 설정 (레벨 0→1, 1→2, 2→3 비용 - 데모 기준)
    // ─────────────────────────────────────────────
    public static readonly int[] MaxHPCost     = { 10, 20, 35 };
    public static readonly int[] GaugeCost     = { 15, 25, 40 };
    public static readonly int[] StartGoldCost = {  8, 15, 25 };

    public const int MaxHPPerLevel     = 1;   // 레벨당 최대 HP +1
    public const int GaugePerLevel     = 10;  // 레벨당 게이지 +10
    public const int StartGoldPerLevel = 20;  // 레벨당 시작 골드 +20
    public const int MaxUpgradeLevel   = 3;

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
        if (currentLevel >= MaxUpgradeLevel)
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

    // ─────────────────────────────────────────────
    //  데이터 초기화 (디버그/테스트용)
    // ─────────────────────────────────────────────
    public static void ResetAll()
    {
        DeleteSecure(KEY_SHARDS);
        DeleteSecure(KEY_HP_UPGRADE);
        DeleteSecure(KEY_GAUGE_UPGRADE);
        DeleteSecure(KEY_GOLD_UPGRADE);
        PlayerPrefs.Save();
        Debug.Log("[PermanentData] 전체 초기화 완료");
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
        _                     => ""
    };

    private static int GetCost(UpgradeType type, int currentLevel) => type switch
    {
        UpgradeType.MaxHP     => MaxHPCost[currentLevel],
        UpgradeType.Gauge     => GaugeCost[currentLevel],
        UpgradeType.StartGold => StartGoldCost[currentLevel],
        _                     => 9999
    };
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
        _                     => ""
    };

    private static int GetCost(UpgradeType type, int currentLevel) => type switch
    {
        UpgradeType.MaxHP     => MaxHPCost[currentLevel],
        UpgradeType.Gauge     => GaugeCost[currentLevel],
        UpgradeType.StartGold => StartGoldCost[currentLevel],
        _                     => 9999
    };
}
