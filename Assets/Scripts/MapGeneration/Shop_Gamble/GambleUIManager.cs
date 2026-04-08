using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 겜블 UI 싱글턴 — 씬에 배치, 씬 오브젝트 참조 보관.
/// GambleRoom(NPC 프리팹)이 이 싱글턴을 통해 UI를 열고 닫습니다.
///
/// [씬 세팅]
/// 1. 빈 오브젝트 만들고 이 스크립트 추가 (GambleUIManager)
/// 2. Canvas 아래에 GamblePanel 배치 (기본 SetActive OFF)
/// 3. Inspector에서 각 필드 연결
///
/// [GamblePanel 구성]
///   GamblePanel
///     ├─ DescText    (TextMeshProUGUI)
///     ├─ CostText    (TextMeshProUGUI)
///     ├─ TriesText   (TextMeshProUGUI)
///     ├─ GambleButton (Button)
///     ├─ ResultText  (TextMeshProUGUI)
///     └─ CloseButton (Button)
/// </summary>
public class GambleUIManager : MonoBehaviour
{
    public static GambleUIManager Instance { get; private set; }

    [Header("UI 참조 — 씬의 Canvas 오브젝트 연결")]
    public GameObject      gamblePanel;
    public TextMeshProUGUI descText;
    public TextMeshProUGUI costText;
    public TextMeshProUGUI triesText;
    public TextMeshProUGUI resultText;
    public Button          gambleButton;
    public Button          closeButton;

    // 현재 연결된 GambleRoom (버튼 콜백용)
    private GambleRoom _activeRoom;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        if (gamblePanel != null) gamblePanel.SetActive(false);

        gambleButton?.onClick.AddListener(OnGambleButtonClicked);
        closeButton?.onClick.AddListener(CloseGamble);
    }

    // ─────────────────────────────────────────────
    //  겜블 열기 — GambleRoom에서 호출
    // ─────────────────────────────────────────────
    public void OpenGamble(GambleRoom room, int cost, int triesLeft)
    {
        _activeRoom = room;
        RefreshUI(cost, triesLeft);
        if (resultText  != null) resultText.text = "";
        if (gamblePanel != null) gamblePanel.SetActive(true);
    }

    // ─────────────────────────────────────────────
    //  겜블 닫기
    // ─────────────────────────────────────────────
    public void CloseGamble()
    {
        if (gamblePanel != null) gamblePanel.SetActive(false);
        _activeRoom?.OnUIClose();
    }

    // ─────────────────────────────────────────────
    //  UI 갱신 — GambleRoom이 호출
    // ─────────────────────────────────────────────
    public void RefreshUI(int cost, int triesLeft)
    {
        if (descText  != null) descText.text  = "테위: 한번 해볼래~? 운이 좋으면 좋은 거 나올지도~";
        if (costText  != null) costText.text  = $"비용: {cost}G";
        if (triesText != null) triesText.text = $"남은 횟수: {triesLeft}";
    }

    public void SetGambleButtonInteractable(bool interactable)
    {
        if (gambleButton != null) gambleButton.interactable = interactable;
    }

    public void ShowResult(string msg)
    {
        if (resultText != null) resultText.text = msg;
    }

    // ─────────────────────────────────────────────
    //  버튼 콜백
    // ─────────────────────────────────────────────
    void OnGambleButtonClicked()
    {
        _activeRoom?.TryGamble();
    }
}
