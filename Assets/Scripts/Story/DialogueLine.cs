using UnityEngine;

/// <summary>
/// 대화 한 줄 데이터.
/// BossRegistry.CharacterDialogueSet.lines[] 에 사용.
/// </summary>
[System.Serializable]
public class DialogueLine
{
    [Tooltip("화자 이름 (NameBox에 표시됨)")]
    public string speakerName;

    [Tooltip("스탠딩 일러스트 스프라이트 (NAI로 뽑은 투명배경 PNG)")]
    public Sprite characterSprite;

    [Tooltip("Left = 레이센(플레이어), Right = 보스")]
    public CharacterPosition position;

    [TextArea(2, 5)]
    [Tooltip("대사 내용")]
    public string text;
}

public enum CharacterPosition { Left, Right }