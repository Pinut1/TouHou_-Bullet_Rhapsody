using UnityEngine;

/// <summary>
/// 스토리 대사 한 줄 데이터
/// </summary>
[System.Serializable]
public class DialogueLine
{
    [Tooltip("화자 이름 (StoryDirector의 Characters 배열과 일치해야 함)")]
    public string speakerName;

    [TextArea(2, 5)]
    [Tooltip("대사 내용")]
    public string text;
}

/// <summary>
/// 스토리 씬에서 사용할 대사 목록 ScriptableObject.
/// 우클릭 > Create > Story > Story Script Data 로 생성.
/// </summary>
[CreateAssetMenu(menuName = "Story/Story Script Data", fileName = "NewStoryScript")]
public class StoryScriptData : ScriptableObject
{
    [Tooltip("순서대로 재생될 대사 목록")]
    public DialogueLine[] lines;
}
