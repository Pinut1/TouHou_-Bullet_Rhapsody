using System.Collections;
using UnityEngine;

/// <summary>퍽 트리거용 간단한 시각 효과 — 퍼지면서 사라지는 원 (스프라이트 없이 LineRenderer로)</summary>
public class PerkFx : MonoBehaviour
{
    static Material material;

    public static void Ring(Vector3 center, float radius, Color color)
    {
        var go = new GameObject("PerkFx_Ring");
        go.transform.position = center;
        go.AddComponent<PerkFx>().StartCoroutine(Play(go, radius, color));
    }

    static IEnumerator Play(GameObject go, float radius, Color color)
    {
        if (material == null) material = new Material(Shader.Find("Sprites/Default"));
        var line = go.AddComponent<LineRenderer>();
        line.material = material;
        line.loop = true;
        line.useWorldSpace = false;
        line.positionCount = 32;
        line.widthMultiplier = 0.08f;
        line.sortingOrder = 999;

        const float duration = 0.25f;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float k = t / duration;
            float r = Mathf.Lerp(radius * 0.3f, radius, k);
            for (int i = 0; i < 32; i++)
            {
                float a = i / 32f * Mathf.PI * 2f;
                line.SetPosition(i, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f));
            }
            var c = color; c.a = 1f - k;
            line.startColor = line.endColor = c;
            yield return null;
        }
        Destroy(go);
    }
}
