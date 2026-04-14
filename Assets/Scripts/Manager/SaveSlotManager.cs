using UnityEngine;
using System;

/// <summary>
/// 세이브 슬롯 관리 싱글턴 (DontDestroyOnLoad)
///
/// [슬롯 데이터 구조]
/// PlayerPrefs 키: "slot{n}_존재여부", "slot{n}_shards", "slot{n}_character", "slot{n}_lastPlayed"
/// 업그레이드/Shards 상세는 PermanentData가 "s{n}_" prefix로 관리
///
/// [흐름]
/// TitleManager → SaveSlotUI → SelectSlot(n) → EternalScene 로드
/// </summary>
public class SaveSlotManager : MonoBehaviour
{
    public static SaveSlotManager Instance { get; private set; }

    public const int SLOT_COUNT = 3;

    // PlayerPrefs 메타 키 (슬롯 존재 여부 등 — PermanentData와 분리)
    private static string MetaKey(int slot, string key) => $"slot{slot}_{key}";

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // ── 슬롯 선택 ────────────────────────────────────────────
    /// <summary>슬롯 선택 — PermanentData, GameData에 슬롯 인덱스 반영</summary>
    public void SelectSlot(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= SLOT_COUNT) return;

        // PermanentData 슬롯 전환
        PermanentData.SetSlot(slotIndex);

        // GameData 슬롯 기록
        if (GameData.Instance != null)
        {
            GameData.Instance.currentSlot = slotIndex;
            GameData.Instance.ResetRunData(); // 런 데이터 초기화 (새 런 시작)
            GameData.Instance.LoadShards();   // 해당 슬롯 Shards 로드
        }

        // 슬롯이 비어있으면 초기화 표시
        if (!SlotExists(slotIndex))
            InitSlot(slotIndex);

        Debug.Log($"[SaveSlotManager] 슬롯 {slotIndex} 선택");
    }

    // ── 슬롯 정보 조회 (UI 표시용) ───────────────────────────
    public SlotInfo GetSlotInfo(int slotIndex)
    {
        bool exists = SlotExists(slotIndex);
        return new SlotInfo
        {
            slotIndex     = slotIndex,
            isEmpty       = !exists,
            shards        = exists ? PermanentData.PeekShards(slotIndex) : 0,
            lastCharacter = (GameData.CharacterType)PlayerPrefs.GetInt(MetaKey(slotIndex, "character"), 0),
            lastPlayed    = PlayerPrefs.GetString(MetaKey(slotIndex, "lastPlayed"), ""),
        };
    }

    // ── 메타 저장 (씬 전환 시 캐릭터/날짜 기록) ──────────────
    public void SaveCurrentMeta()
    {
        if (GameData.Instance == null) return;
        int slot = GameData.Instance.currentSlot;
        PlayerPrefs.SetInt   (MetaKey(slot, "character"),  (int)GameData.Instance.selectedCharacter);
        PlayerPrefs.SetString(MetaKey(slot, "lastPlayed"), DateTime.Now.ToString("yyyy/MM/dd"));
        PlayerPrefs.Save();
    }

    // ── 슬롯 삭제 ────────────────────────────────────────────
    public void DeleteSlot(int slotIndex)
    {
        PlayerPrefs.DeleteKey(MetaKey(slotIndex, "exists"));
        PlayerPrefs.DeleteKey(MetaKey(slotIndex, "character"));
        PlayerPrefs.DeleteKey(MetaKey(slotIndex, "lastPlayed"));
        PermanentData.ResetSlot(slotIndex);
        PlayerPrefs.Save();
        Debug.Log($"[SaveSlotManager] 슬롯 {slotIndex} 삭제 완료");
    }

    // ── 내부 유틸 ─────────────────────────────────────────────
    private bool SlotExists(int slot)
        => PlayerPrefs.GetInt(MetaKey(slot, "exists"), 0) == 1;

    private void InitSlot(int slot)
    {
        PlayerPrefs.SetInt   (MetaKey(slot, "exists"),     1);
        PlayerPrefs.SetString(MetaKey(slot, "lastPlayed"), DateTime.Now.ToString("yyyy/MM/dd"));
        PlayerPrefs.Save();
    }

    // ── 슬롯 정보 구조체 ──────────────────────────────────────
    [Serializable]
    public class SlotInfo
    {
        public int                    slotIndex;
        public bool                   isEmpty;
        public int                    shards;
        public GameData.CharacterType lastCharacter;
        public string                 lastPlayed;
    }
}
