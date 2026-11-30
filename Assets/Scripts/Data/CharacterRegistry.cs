using UnityEngine;

/// <summary>
/// 캐릭터 타입 → 플레이어 프리팹 매핑 ScriptableObject.
///
/// [사용법]
/// Project창 우클릭 → Create/TBR/Character Registry 로 에셋 생성
/// entries에 캐릭터별 프리팹 등록
/// StageManager / DebugBossSpawner Inspector에 연결
/// </summary>
[CreateAssetMenu(fileName = "CharacterRegistry", menuName = "TBR/Character Registry")]
public class CharacterRegistry : ScriptableObject
{
    [System.Serializable]
    public class CharacterEntry
    {
        public GameData.CharacterType characterType;
        public GameObject             playerPrefab;
        public string                 displayName;
        public Sprite                 portrait;
    }

    public CharacterEntry[] entries;

    public GameObject GetPrefab(GameData.CharacterType type)
    {
        foreach (var e in entries)
            if (e.characterType == type) return e.playerPrefab;

        Debug.LogWarning($"[CharacterRegistry] {type} 프리팹 미등록 — entries 확인 필요");
        return null;
    }

    public CharacterEntry GetEntry(GameData.CharacterType type)
    {
        foreach (var e in entries)
            if (e.characterType == type) return e;
        return null;
    }

    public string GetDisplayName(GameData.CharacterType type)
    {
        var entry = GetEntry(type);
        return (entry != null && !string.IsNullOrEmpty(entry.displayName))
            ? entry.displayName
            : type.ToString();
    }
}
