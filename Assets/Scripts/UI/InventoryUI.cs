using UnityEngine;
using UnityEngine.UI;
using TMPro; // TextMeshPro를 쓴다면 활성화. 일반 Text면 아래 줄만 남김.

public class InventoryUI : MonoBehaviour
{
    [Header("References")]
    public PlayerInventory playerInventory; // 주인공의 인벤토리 스크립트 연결

    [Header("UI Text Elements")]
    public TextMeshProUGUI coinText;  // x3 (우상단 또는 좌상단)
    public TextMeshProUGUI keyText;   // x3 (좌상단)
    public TextMeshProUGUI bombText;  // x99 (우하단)

    // 매 프레임 업데이트 하는 대신, 값이 바뀔 때만 갱신하는 것이 성능에 좋습니다.
    // 하지만 지금은 편의상 직관적으로 Update를 돌리겠습니다.
    private int lastGold = -1;
    private int lastKeys = -1;
    private int lastBombs = -1;

    void Start()
    {
        if (playerInventory == null)
        {
            // 혹시 Inspector에서 연결 안 했을 경우를 대비해 태그로 직접 찾음
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                playerInventory = player.GetComponent<PlayerInventory>();
            }
        }

        UpdateUI();
    }

    void Update()
    {
        if (playerInventory == null) return;

        // 인벤토리 값이 예전 값과 달라졌다면 UI 글씨 업데이트
        if (playerInventory.gold != lastGold || 
            playerInventory.keys != lastKeys || 
            playerInventory.bombs != lastBombs)
        {
            UpdateUI();
        }
    }

    void UpdateUI()
    {
        lastGold = playerInventory.gold;
        lastKeys = playerInventory.keys;
        lastBombs = playerInventory.bombs;

        // 글씨에 값 넣기 (TextMeshProUGUI 기준)
        if (coinText != null) coinText.text = "x" + lastGold.ToString();
        if (keyText != null) keyText.text = "x" + lastKeys.ToString();
        if (bombText != null) bombText.text = "x" + lastBombs.ToString();
    }
}
