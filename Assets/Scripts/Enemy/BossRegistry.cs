using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 스테이지별 보스 프리팹 + 데이터를 등록하는 ScriptableObject.
/// RoomController가 GameData.currentStage 기준으로 보스를 꺼내서 스폰한다.
///
/// 사용법:
///   1. Project창 우클릭 → Create/Game/Boss Registry 로 에셋 생성
///   2. storyBosses 배열에 스테이지 번호, 보스 프리팹, BossData 등록
///   3. RoomController Inspector에 이 Registry 연결
///
/// 확장:
///   - rogueBossPool: 로그라이크 모드에서 스테이지별 풀 랜덤 선택용
/// </summary>
[CreateAssetMenu(fileName = "BossRegistry", menuName = "Game/Boss Registry")]
public class BossRegistry : ScriptableObject
{
    [System.Serializable]
    public class BossEntry
    {
        [Header("입장 대화 (캐릭터별)")]
        public CharacterDialogueSet[] dialogueByCharacter;
        public DialogueLine[]         defaultDialogue;

        [Header("격파 후 대화 (캐릭터별)")]
        public CharacterDialogueSet[] defeatDialogueByCharacter;
        public DialogueLine[]         defaultDefeatDialogue;
        [Tooltip("이 보스가 등장하는 스테이지 번호 (1부터 시작)")]
        public int        stage;
        [Tooltip("스폰할 보스 프리팹 (Boss_XXX 컴포넌트 포함)")]
        public GameObject bossPrefab;
        [Tooltip("보스 데이터 (BGM, 스펠카드, 스프라이트, 점수 등)")]
        public BossData   bossData;
        [Tooltip("입장 대화 JSON 파일명 (확장자 제외, 예: boss_cirno)\n" +
                 "Assets/Resources/Dialogues/ 폴더에 위치")]
        public string     dialogueKey;
    }

    [Header("스토리 모드 — 스테이지 번호 : 보스 1:1 매핑")]
    public List<BossEntry> storyBosses = new List<BossEntry>();

    [Header("로그라이크 모드 — 스테이지별 보스 풀 (추후 확장)")]
    [Tooltip("추후 로그라이크 모드에서 사용. 지금은 비워둬도 됨")]
    public List<BossEntry> rogueBossPool = new List<BossEntry>();

    // ─────────────────────────────────────────────
    //  조회 메서드
    // ─────────────────────────────────────────────

    /// <summary>
    /// 스토리 모드에서 스테이지 번호에 맞는 BossEntry 반환.
    /// 해당 스테이지가 없으면 null 반환.
    /// </summary>
    public BossEntry GetStoryBoss(int stage)
    {
        foreach (var entry in storyBosses)
        {
            if (entry.stage == stage)
                return entry;
        }
        Debug.LogWarning($"[BossRegistry] 스테이지 {stage}에 등록된 보스가 없습니다.");
        return null;
    }

    /// <summary>
    /// 로그라이크 모드에서 스테이지 번호 풀에서 랜덤 BossEntry 반환.
    /// 해당 스테이지 풀이 없으면 null 반환.
    /// </summary>
    public BossEntry GetRandomRogueBoss(int stage)
    {
        var pool = new List<BossEntry>();
        foreach (var entry in rogueBossPool)
        {
            if (entry.stage == stage)
                pool.Add(entry);
        }

        if (pool.Count == 0)
        {
            Debug.LogWarning($"[BossRegistry] 로그라이크 모드 스테이지 {stage} 풀이 비어있습니다.");
            return null;
        }

        return pool[Random.Range(0, pool.Count)];
    }

    [System.Serializable]
    public class CharacterDialogueSet
    {
        public GameData.CharacterType character;
        public DialogueLine[]         lines;
    }

}
