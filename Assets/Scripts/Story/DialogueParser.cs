using UnityEngine;

/// <summary>
/// Assets/Resources/Dialogues/ 폴더의 JSON 파일을 읽어 DialogueLine[] 로 변환.
///
/// JSON 파일 형식:
/// {
///   "sections": [
///     {
///       "character": "default",
///       "lines": [
///         { "speaker": "치르노", "side": "Right", "sprite": "cirno", "text": "⑨가 상대해줄게!" }
///       ]
///     },
///     {
///       "character": "reisen",
///       "lines": [
///         { "speaker": "레이센", "side": "Left",  "sprite": "reisen", "text": "여기가 마물의 호수..." },
///         { "speaker": "치르노", "side": "Right", "sprite": "cirno",  "text": "토끼가 왔네!" }
///       ]
///     }
///   ]
/// }
///
/// "side" 값: "Left" 또는 "Right" (대소문자 무관)
/// "sprite" 값: CharacterSpriteRegistry에 등록된 key와 일치해야 함
/// </summary>
public static class DialogueParser
{
    // ── JsonUtility 용 데이터 모델 ─────────────────────────

    [System.Serializable]
    private class JsonRoot
    {
        public JsonSection[] sections;
    }

    [System.Serializable]
    private class JsonSection
    {
        public string     character; // "default", "reisen", "reimu" …
        public JsonLine[] lines;
    }

    [System.Serializable]
    private class JsonLine
    {
        public string speaker; // 이름박스에 표시될 이름
        public string side;    // "Left" / "Right"
        public string sprite;  // CharacterSpriteRegistry 키
        public string text;    // 대사 본문
    }

    // ─────────────────────────────────────────────────────────

    /// <summary>
    /// JSON 파일을 로드하고 캐릭터에 맞는 DialogueLine[] 반환.
    /// </summary>
    /// <param name="dialogueKey">파일명 (확장자 제외, 예: "boss_cirno")</param>
    /// <param name="characterKey">선택 캐릭터 키 (예: "reisen"). 없으면 "default" 폴백.</param>
    /// <param name="registry">스프라이트 매핑 레지스트리</param>
    public static DialogueLine[] Load(string dialogueKey,
                                      string characterKey,
                                      CharacterSpriteRegistry registry)
    {
        if (string.IsNullOrEmpty(dialogueKey)) return null;

        TextAsset asset = Resources.Load<TextAsset>($"Dialogues/{dialogueKey}");
        if (asset == null)
        {
            Debug.LogWarning($"[DialogueParser] Resources/Dialogues/{dialogueKey}.json 을 찾을 수 없습니다.");
            return null;
        }

        JsonRoot root = JsonUtility.FromJson<JsonRoot>(asset.text);
        if (root?.sections == null || root.sections.Length == 0)
        {
            Debug.LogWarning($"[DialogueParser] {dialogueKey}.json 의 sections 배열이 비어 있습니다.");
            return null;
        }

        // 1순위: 캐릭터 키 일치 섹션, 없으면 2순위: "default"
        JsonSection section = FindSection(root.sections, characterKey)
                           ?? FindSection(root.sections, "default");

        if (section?.lines == null || section.lines.Length == 0) return null;

        var lines = new DialogueLine[section.lines.Length];
        for (int i = 0; i < section.lines.Length; i++)
        {
            JsonLine jl = section.lines[i];
            lines[i] = new DialogueLine
            {
                speakerName     = jl.speaker,
                characterSprite = registry?.Get(jl.sprite),
                position        = string.Equals(jl.side, "Left",
                                      System.StringComparison.OrdinalIgnoreCase)
                                  ? CharacterPosition.Left
                                  : CharacterPosition.Right,
                text            = jl.text
            };
        }
        return lines;
    }

    private static JsonSection FindSection(JsonSection[] sections, string key)
    {
        if (string.IsNullOrEmpty(key)) return null;
        foreach (var s in sections)
            if (string.Equals(s.character, key, System.StringComparison.OrdinalIgnoreCase))
                return s;
        return null;
    }
}
