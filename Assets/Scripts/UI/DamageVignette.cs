using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class DamageVignette : MonoBehaviour
{
    public Image vignetteImage;  // 풀스크린 빨간 Image
    public float flashDuration = 0.3f;
    public float maxAlpha = 0.4f;

    private PlayerStats playerStats;
    private int lastHP;
    private int lastArmor;

    void Start()
    {
        playerStats = FindFirstObjectByType<PlayerStats>();
        lastHP = playerStats.currentHP;
        lastArmor = playerStats.currentArmor;

        // 시작 시 투명
        Color c = vignetteImage.color;
        c.a = 0;
        vignetteImage.color = c;
    }

    void Update()
    {
        // HP나 아머가 줄었으면 플래시
        bool tookDamage = false;

        if (playerStats.currentHP < lastHP) tookDamage = true;
        if (playerStats.currentArmor < lastArmor) tookDamage = true;

        if (tookDamage)
        {
            StopAllCoroutines();
            StartCoroutine(Flash());
        }
        lastHP = playerStats.currentHP;
        lastArmor = playerStats.currentArmor;
    }

    IEnumerator Flash()
    {
        // 페이드 인
        float half = flashDuration / 2f;
        float timer = 0;
        while (timer < half)
        {
            timer += Time.unscaledDeltaTime;
            float alpha = Mathf.Lerp(0, maxAlpha, timer / half);
            SetAlpha(alpha);
            yield return null;
        }

        // 페이드 아웃
        timer = 0;
        while (timer < half)
        {
            timer += Time.unscaledDeltaTime;
            float alpha = Mathf.Lerp(maxAlpha, 0, timer / half);
            SetAlpha(alpha);
            yield return null;
        }
        SetAlpha(0);
    }

    void SetAlpha(float a)
    {
        Color c = vignetteImage.color;
        c.a = a;
        vignetteImage.color = c;
    }
}
