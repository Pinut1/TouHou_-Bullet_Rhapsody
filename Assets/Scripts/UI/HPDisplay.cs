using UnityEngine;
using UnityEngine.UI;

public class HPDisplay : MonoBehaviour
{
    [Header("References")]
    public PlayerStats playerStats;

    [Header("Heart Sprites")]
    public Sprite fullHeart;   // ❤️ 채워진 하트
    public Sprite emptyHeart;  // 🖤 빈 하트
    public Sprite armorHeart;  // 💙 방어막 하트 (추가 필요)

    [Header("UI Preferences")]
    public GameObject heartPrefab; // 하트 하나를 나타내는 Image 프리팹 (빈 하트 스프라이트 기본장착)
    public Transform heartParent;  // 하트들이 들어갈 부모 (HorizontalLayoutGroup)

    private int lastMaxHP = -1;
    private int lastHP = -1;
    private int lastArmor = -1;

    void Start()
    {
        // 씬 재로드마다 항상 태그로 재탐색 (DontDestroyOnLoad 플레이어 대응)
        // Inspector 연결은 에디터 테스트용으로만 사용하고 런타임에서는 무시
        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
            playerStats = player.GetComponent<PlayerStats>();

        if (playerStats == null)
            Debug.LogWarning("[HPDisplay] PlayerStats를 찾을 수 없습니다.");

        UpdateHearts();
    }

    void Update()
    {
        // 플레이어 스폰 타이밍 차이로 Start에서 못 찾은 경우 재시도
        if (playerStats == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
                playerStats = player.GetComponent<PlayerStats>();
            return;
        }

        // 상태가 변했을 때만 UI 갱신
        if (playerStats.currentHP != lastHP ||
            playerStats.currentArmor != lastArmor ||
            playerStats.maxHP != lastMaxHP)
        {
            UpdateHearts();
        }
    }

    public void UpdateHearts()
    {
        if (playerStats == null) return;
        lastHP = playerStats.currentHP;
        lastArmor = playerStats.currentArmor;
        lastMaxHP = playerStats.maxHP;

        // 1. 기존의 모든 하트 아이콘을 삭제
        foreach (Transform child in heartParent)
        {
            Destroy(child.gameObject);
        }

        // 2. 최대 체력(maxHP)만큼 생성
        for (int i = 0; i < playerStats.maxHP; i++)
        {
            GameObject newHeart = Instantiate(heartPrefab, heartParent);
            Image heartImage = newHeart.GetComponent<Image>();

            if (i < playerStats.currentHP)
                heartImage.sprite = fullHeart;    // 채워진 빨간 하트
            else
                heartImage.sprite = emptyHeart;   // 빈 하트
        }

        // 3. 현재 존재하는 아머(파란 하트)만큼 뒤에 이어서 생성
        for (int i = 0; i < playerStats.currentArmor; i++)
        {
            GameObject newArmor = Instantiate(heartPrefab, heartParent);
            Image armorImage = newArmor.GetComponent<Image>();
            armorImage.sprite = armorHeart;       // 아머 전용 파란 하트
        }
    }
}
