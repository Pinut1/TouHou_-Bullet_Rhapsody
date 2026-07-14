using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 대사 JSON의 "sprite" 키값 → Sprite 에셋 매핑 레지스트리.
///
/// 사용법:
///   1. Project창 우클릭 → Create → Game → Character Sprite Registry
///   2. entries 배열에 키(예: "reisen") + Sprite 드래그
///   3. DialogueSystem Inspector의 Sprite Registry 슬롯에 드래그 연결
/// </summary>
[CreateAssetMenu(menuName = "Game/Character Sprite Registry", fileName = "CharacterSpriteRegistry")]
public class CharacterSpriteRegistry : ScriptableObject
{
    [System.Serializable]
    public class Entry
    {
        [Tooltip("JSON의 sprite 필드와 동일한 값 (소문자 권장, 예: reisen, cirno, rumia)")]
        public string key;
        public Sprite sprite;
    }

    public Entry[] entries;

    private Dictionary<string, Sprite> _cache;

    /// <summary>키에 해당하는 Sprite 반환. 없으면 null.</summary>
    public Sprite Get(string key)
    {
        if (string.IsNullOrEmpty(key)) return null;

        if (_cache == null)
        {
            _cache = new Dictionary<string, Sprite>(System.StringComparer.OrdinalIgnoreCase);
            if (entries != null)
            {
                foreach (var e in entries)
                {
                    if (e != null && !string.IsNullOrEmpty(e.key) && e.sprite != null)
                        _cache[e.key] = e.sprite;
                }
            }
        }

        return _cache.TryGetValue(key, out var sprite) ? sprite : null;
    }

    // 에디터에서 entries 수정 시 캐시 무효화
    private void OnValidate() => _cache = null;
}
