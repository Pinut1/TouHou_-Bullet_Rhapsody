using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 런 종료 결산 UI — 사망 / 클리어 두 경우 모두 처리합니다.
///
/// [이벤트 구독]
///   PlayerStats.OnPlayerDeath  → 사망 결산
///   StageManager.OnRunCleared  → 클리어 결산
/// [씬 Canvas 구성]
/// Canvas
///   └── ResultPanel (기본 비활성화, 이 스크립트 부착)
///       ├── CharacterImage (Image — 사망/클리어 캐릭터 일러스트 스프라이트)
///       ├── TitleImage     (Image — 사망/클리어 타이포그래피 스프라이트)
///       ├── ShardsText     (TMP — "획득 조각: N개")
///       ├── EnemiesText    (TMP — "처치: N마리")
///       ├── StageText      (TMP — "도달 스테이지: N")
///       └── ReturnButton   (Button — "영원정으로")
/// </summary>
public class RunResultUI : MonoBehaviour
{
    enum ResultMode { Death, Clear }

    [Header("UI References")]
    [SerializeField] private GameObject      panel;
    [SerializeField] private Image           characterImage; // 캐릭터 일러스트 (사망/클리어)
    [SerializeField] private Image           titleImage;     // 타이포그래피 이미지 (사망/클리어)
    [SerializeField] private TextMeshProUGUI shardsText;
    [SerializeField] private TextMeshProUGUI enemiesText;
    [SerializeField] private TextMeshProUGUI stageText;
    [SerializeField] private Button          returnButton;

    [Header("설정")]
    [SerializeField] private float showDelay       = 1.2f;
    [SerializeField] private int   deathImageIndex = 2;   // 소녀치료중 로딩 이미지
    [SerializeField] private int   clearImageIndex = 3;   // 소녀이송중 로딩 이미지

    [Header("캐릭터 일러스트 스프라이트")]
    [SerializeField] private Sprite deathCharacterSprite;  // 사망 시 캐릭터 (만신창이 레이무 등)
    [SerializeField] private Sprite clearCharacterSprite;  // 클리어 시 캐릭터 (멀쩡한 레이무 등)

    [Header("타이포그래피 스프라이트")]
    [SerializeField] private Sprite deathTitleSprite;  // 사망 타이틀 이미지 (예: 만신창이)
    [SerializeField] private Sprite clearTitleSprite;  // 클리어 타이틀 이미지 (예: CLEAR!)

    // ─────────────────────────────────────────────

    private void Awake()
    {
        Debug.Log("Result Panel Awake");
        if (panel != null) panel.SetActive(false);

        // 오브젝트가 비활성 상태여도 이벤트를 받기 위해 Awake에서 구독
        PlayerStats.OnPlayerDeath += OnDeath;
        StageManager.OnRunCleared += OnClear;
    }

    private void OnDestroy()
    {
        PlayerStats.OnPlayerDeath -= OnDeath;
        StageManager.OnRunCleared -= OnClear;
    }

    // ── 이벤트 핸들러 ─────────────────────────────

    private void OnDeath()  => StartCoroutine(Show(ResultMode.Death));
    private void OnClear()  => StartCoroutine(Show(ResultMode.Clear));

    // ── 표시 루틴 ─────────────────────────────────

    private IEnumerator Show(ResultMode mode)
    {  Debug.Log("Result Panel Show");
        yield return new WaitForSeconds(showDelay);

        // 참조 null 체크
        Debug.Log($"[RunResultUI] panel={panel}, characterImage={characterImage}, titleImage={titleImage}");

        // 캐릭터 일러스트 교체
        if (characterImage != null)
        {
            Sprite charSprite = (mode == ResultMode.Clear) ? clearCharacterSprite : deathCharacterSprite;
            characterImage.sprite = charSprite;
            if (charSprite != null) characterImage.SetNativeSize();
        }

        // 타이틀 타이포그래피 교체
        if (titleImage != null)
        {
            Sprite titleSprite = (mode == ResultMode.Clear) ? clearTitleSprite : deathTitleSprite;
            titleImage.sprite = titleSprite;
            if (titleSprite != null) titleImage.SetNativeSize();
        }

        // 런 결과
        if (GameData.Instance != null)
        {
            int shards  = GameData.Instance.shards;
            int enemies = GameData.Instance.enemiesKilled;
            int stage   = GameData.Instance.currentStage;

            Debug.Log($"{shards} {enemies} {stage}");
            if (shardsText  != null) shardsText.text  = $"획득 조각    {shards} 개";
            if (enemiesText != null) enemiesText.text = $"처치    {enemies} 마리";
            if (stageText   != null) stageText.text   = $"도달 스테이지  {stage}";
        }

        // 버튼 연결
        int imgIndex = (mode == ResultMode.Clear) ? clearImageIndex : deathImageIndex;
        if (returnButton != null)
        {
            returnButton.onClick.RemoveAllListeners();
            returnButton.onClick.AddListener(() => OnReturn(imgIndex));
        }

        Debug.Log($"[RunResultUI] panel.SetActive(true) 호출 — mode={mode}");
        if (panel != null) panel.SetActive(true);

    }

    // ── 버튼 ─────────────────────────────────────

    public void OnReturn(int imageIndex)
    {
        PlayerPrefs.SetInt("DeathReturn", 1);
        PlayerPrefs.Save();

        GameData.Instance?.ResetRunData();
        SceneLoader.Load("EternalScene", imageIndex);
    }
}
