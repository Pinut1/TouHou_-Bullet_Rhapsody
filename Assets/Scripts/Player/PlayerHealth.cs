using UnityEngine;
using System.Collections;

public class PlayerHealth : MonoBehaviour
{
    public int maxHP = 5;
    public int currentHP;
    public bool isDead = false;

    [Header("피격 무적")]
    public float iFrameDuration = 1f;     // 무적 지속 시간
    public float blinkInterval = 0.1f;    // 깜빡 간격

    private PlayerController pc;
    private SpriteRenderer sr;

    void Start()
    {
        currentHP = maxHP;
        pc = GetComponent<PlayerController>();
        sr = GetComponent<SpriteRenderer>();
    }

    public void TakeDamage(int damage)
    {
        Debug.Log("Player Take Damage");
        // 무적이면 무시 (구르기 or 피탄 무적)
        if (pc.isInvincible) return;

        currentHP -= damage;
        Debug.Log("Player Current HP: " + currentHP);

        if (currentHP <= 0)
        {
            currentHP = 0;
            isDead = true;
            // 사망 처리
        }
        else
        {
            // 피탄 무적 시작
            StartCoroutine(InvincibilityFrame());
        }
    }

    IEnumerator InvincibilityFrame()
    {
        pc.isInvincible = true;

        // 스프라이트 깜빡임
        float timer = 0;
        while (timer < iFrameDuration)
        {
            sr.color = new Color(1, 1, 1, 0.3f);  // 반투명
            yield return new WaitForSeconds(blinkInterval);
            sr.color = Color.white;                 // 원래대로
            yield return new WaitForSeconds(blinkInterval);
            timer += blinkInterval * 2;
        }

        sr.color = Color.white;
        pc.isInvincible = false;
    }

    public void Heal(int amount)
    {
        currentHP = Mathf.Min(currentHP + amount, maxHP);
    }
}
