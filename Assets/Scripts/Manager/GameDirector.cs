using UnityEngine;
using System.Collections;

public class GameDirector : MonoBehaviour
{
    public static GameDirector Instance { get; private set; }

    public bool IsCutscenePlaying { get; private set; }

    [Header("UI Reference")]
    [SerializeField] private SpellCardDisplay spellCardDisplay;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        // Inspector에 연결되지 않았다면 씬에서 자동 탐색
        if (spellCardDisplay == null)
        {
            spellCardDisplay = FindAnyObjectByType<SpellCardDisplay>(FindObjectsInactive.Include);
        }
        
        // 평소에는 꺼둠
        if (spellCardDisplay != null)
            spellCardDisplay.gameObject.SetActive(false);
    }

    /// <summary>
    /// 보스의 스펠카드 선언 연출을 총괄합니다.
    /// 시간 정지 -> 일러스트/이름 팝업 -> 시간 복구를 일괄 처리합니다.
    /// </summary>
    public IEnumerator PlaySpellCardCutscene(Sprite illustration, string spellName, float duration)
    {
        // 컷신이 겹치면 가장 최근 것만 표시창을 끈다 (이전 컷신이 새 컷신의 창을 꺼 버리지 않게)
        int cutsceneId = ++_latestCutsceneId;
        IsCutscenePlaying = true;
        // TimeManager를 통해 일시정지 — BulletTime 상태 보존
        if (TimeManager.Instance != null)
            TimeManager.Instance.PauseForCutscene();
        else
            Time.timeScale = 0f;

        if (spellCardDisplay != null)
        {
            spellCardDisplay.gameObject.SetActive(true);
            spellCardDisplay.Show(illustration, spellName);
        }
        else
        {
            Debug.LogWarning("[GameDirector] SpellCardDisplay UI가 연결되지 않았습니다.");
        }

        // unscaledTime 기준 대기 (시간 정지 중에도 작동)
        yield return new WaitForSecondsRealtime(duration);

        if (spellCardDisplay != null && cutsceneId == _latestCutsceneId && spellCardDisplay.gameObject.activeInHierarchy)
        {
            spellCardDisplay.Hide();
            // 완전히 페이드아웃 되도록 약간의 추가 대기 후 다시 꺼줌
            yield return new WaitForSecondsRealtime(0.5f);
            if (cutsceneId == _latestCutsceneId)
                spellCardDisplay.gameObject.SetActive(false);
        }

        if (TimeManager.Instance != null)
            TimeManager.Instance.ResumeFromCutscene();
        else
            Time.timeScale = 1f;
        if (cutsceneId == _latestCutsceneId)
            IsCutscenePlaying = false;
    }

    private int _latestCutsceneId;
}
