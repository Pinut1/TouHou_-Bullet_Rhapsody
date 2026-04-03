using UnityEngine;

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
