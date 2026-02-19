using UnityEngine;
using UnityEngine.UI;

public class HPDisplay : MonoBehaviour
{
    [Header("References")]
    public PlayerHealth playerHealth;

    [Header("Heart Sprites")]
    public Sprite fullHeart;   // ❤️ 채워진 하트
    public Sprite emptyHeart;  // 🖤 빈 하트

    private Image[] hearts;    // 자식 Image 배열
    private int lastHP = -1;   // 변화 감지용

    void Start()
    {
        // HorizontalLayoutGroup 자식들의 Image를 가져온다
        hearts = GetComponentsInChildren<Image>();
        UpdateHearts();
    }

    void Update()
    {
        // HP가 바뀌었을 때만 갱신 (매 프레임 안 돌림)
        if (playerHealth.currentHP != lastHP)
        {
            UpdateHearts();
        }
    }

    void UpdateHearts()
    {
        lastHP = playerHealth.currentHP;

        for (int i = 0; i < hearts.Length; i++)
        {
            // i번째 하트가 현재 HP 이내이면 채움, 아니면 빈 하트
            hearts[i].sprite = (i < lastHP) ? fullHeart : emptyHeart;
        }
    }
}
