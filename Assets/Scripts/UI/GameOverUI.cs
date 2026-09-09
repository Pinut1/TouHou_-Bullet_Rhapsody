using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 플레이어 사망 시 표시되는 게임오버 UI.
/// - PlayerStats.OnPlayerDeath 이벤트를 구독합니다.
/// - 런 결과(획득 조각, 처치 적 수)를 표시합니다.
/// - "영원정으로" 버튼 → SceneLoader로 EternalScene 이동 (소녀치료중 이미지 사용)
///
/// [씬 구성]
/// Canvas (Sort Order 높게)
///   └── Panel (반투명 검은 배경, 기본 비활성화)
///       ├── TitleText    (TextMeshPro — "少女治療中...")
///       ├── ShardsText   (TextMeshPro — "획득 조각: N개")
///       ├── EnemiesText  (TextMeshPro — "처치: N마리")
///       └── ReturnButton (Button — "영원정으로")
/// </summary>
public class GameOverUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject    panel;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI shardsText;
    [SerializeField] private TextMeshProUGUI enemiesText;
    [SerializeField] private TextMeshProUGUI stageText;
    [SerializeField] private Button        returnButton;

    [Header("설정")]
    [Tooltip("SceneLoader에 넘길 로딩 이미지 인덱스 (소녀치료중 이미지)")]
    [SerializeField] private int treatmentImageIndex = 2;
    [SerializeField] private float showDelay = 1.2f;   // 사망 후 UI 등장 딜레이
    private TimeManager.PauseHandle _pauseHandle;

    // ─────────────────────────────────────────────

    private void Awake()
    {
        if (panel != null)
            panel.SetActive(false);
    }

    private void OnEnable()
    {
        PlayerStats.OnPlayerDeath += HandlePlayerDeath;
    }

    private void OnDisable()
    {
        PlayerStats.OnPlayerDeath -= HandlePlayerDeath;
        ReleasePause();
    }

    private void HandlePlayerDeath()
    {
        StartCoroutine(ShowAfterDelay());
    }

    private IEnumerator ShowAfterDelay()
    {
        yield return new WaitForSeconds(showDelay);

        // 결과 텍스트 업데이트
        if (GameData.Instance != null)
        {
            int shards   = GameData.Instance.shards;
            int enemies  = GameData.Instance.enemiesKilled;
            int stage    = GameData.Instance.currentStage;

            if (shardsText  != null) shardsText.text  = $"획득 조각  {shards} 개";
            if (enemiesText != null) enemiesText.text  = $"처치      {enemies} 마리";
            if (stageText   != null) stageText.text    = $"도달 스테이지  {stage}";
        }

        // 버튼 연결
        if (returnButton != null)
        {
            returnButton.onClick.RemoveAllListeners();
            returnButton.onClick.AddListener(OnReturn);
        }

        // 패널 표시
        if (panel != null)
            panel.SetActive(true);
        if (TimeManager.Instance != null && _pauseHandle == null)
            _pauseHandle = TimeManager.Instance.AcquirePause(this);
    }

    // ── 버튼 ─────────────────────────────────────

    private void OnReturn()
    {
        ReleasePause();
        if (ValidationRuntimeContext.IsActive)
        {
            SceneLoader.LoadValidation(ValidationRuntimeContext.CombatSceneName, 1, restartRun: true,
                                       loadingImageIndex: treatmentImageIndex);
            return;
        }

        // 사망 복귀 플래그 설정 (HubManager가 에이린 대사 출력에 사용)
        PlayerPrefs.SetInt("DeathReturn", 1);
        PlayerPrefs.Save();

        // GameData 런 초기화 (shards는 이월됨 — ResetRunData 내부 처리)
        GameData.Instance?.ResetRunData();

        // 소녀치료중 이미지 인덱스를 지정해서 EternalScene 로드
        SceneLoader.Load("EternalScene", treatmentImageIndex);
    }

    private void ReleasePause()
    {
        _pauseHandle?.Dispose();
        _pauseHandle = null;
    }
}
