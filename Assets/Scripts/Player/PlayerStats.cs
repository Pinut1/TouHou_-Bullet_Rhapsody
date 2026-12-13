using UnityEngine;
using System.Collections;

public class PlayerStats : MonoBehaviour, IDamageable
{
    // 사망 이벤트 — GameOverUI가 구독
    public static event System.Action OnPlayerDeath;

    [Header("HP Settings")]
    public int maxHP = 5;
    public int currentHP;
    
    [Header("Armor Settings (Blue Hearts)")]
    public int maxArmor = 3;
    public int currentArmor = 0;

    [Header("Other Stats")]
    public float moveSpeedMultiplier = 1f;
    public int luck = 0;
    public float abilityGauge = 0f;

    [Header("Flags")]
    public bool isDead = false;
    public bool hasTakenDamage = false; // No-hit tracker for EX Stage

    [Header("I-Frames")]
    public float iFrameDuration = 1f;
    public float blinkInterval = 0.1f;

    private PlayerController pc;
    private SpriteRenderer sr;

    void Start()
    {
        // 영구 업그레이드 보너스 반영
        maxHP += PermanentData.GetMaxHPBonus() + PlayerPerks.Count(StatType.MaxHP);

        // 이전 스테이지에서 이월된 HP 복원 (없으면 maxHP로 시작)
        if (GameData.Instance != null && GameData.Instance.hasRunPlayerData && GameData.Instance.savedHP > 0)
            currentHP = Mathf.Min(GameData.Instance.savedHP, maxHP);
        else
            currentHP = maxHP;

        currentArmor = 0;
        pc = GetComponent<PlayerController>();
        sr = GetComponent<SpriteRenderer>();
    }

    public void TakeDamage(int damage)
    {
        if (isDead) return;
        
        // 구르기나 피탄 무적인지 확인
        if (pc != null && pc.isInvincible) return;

        // 한 대라도 맞으면 EX 해금 조건 실패 (혹은 랭크 하락 등)
        hasTakenDamage = true;
        DevLog.Log("Player was hit! No-hit run failed.");

        // 1. 방어막부터 깎음
        if (currentArmor > 0)
        {
            currentArmor -= damage;
            if (currentArmor < 0) 
            {
                // 아머를 뚫고 들어온 오버 데미지 처리 (원하면)
                currentHP += currentArmor;
                currentArmor = 0;
            }
            DevLog.Log("Armor hit! Remaining Armor: " + currentArmor);
        }
        // 2. 방어막이 없으면 진짜 체력 깎음
        else
        {
            currentHP -= damage;
            DevLog.Log("HP hit! Remaining HP: " + currentHP);
        }
        RunEvents.RaisePlayerHit();

        if (currentHP <= 0)
        {
            currentHP = 0;
            isDead = true;
            Debug.Log("Player Died!");
            OnPlayerDeath?.Invoke();
        }
        else
        {
            // 피탄 무적 시작
            StartCoroutine(InvincibilityFrame());
        }
    }

    IEnumerator InvincibilityFrame()
    {
        if (pc != null) pc.isInvincible = true;

        float timer = 0;
        while (timer < iFrameDuration)
        {
            if (sr != null) sr.color = new Color(1, 1, 1, 0.3f);
            yield return new WaitForSeconds(blinkInterval);
            if (sr != null) sr.color = Color.white;
            yield return new WaitForSeconds(blinkInterval);
            timer += blinkInterval * 2;
        }

        if (sr != null) sr.color = Color.white;
        if (pc != null) pc.isInvincible = false;
    }

    public void Heal(int amount)
    {
        currentHP = Mathf.Min(currentHP + amount, maxHP);
    }

    public void AddArmor(int amount)
    {
        currentArmor = Mathf.Min(currentArmor + amount, maxArmor);
    }
}
