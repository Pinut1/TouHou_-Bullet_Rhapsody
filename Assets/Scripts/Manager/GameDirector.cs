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
        IsCutscenePlaying = true;

        // Time.timeScale을 직접 건드리지 않고 TimeManager에 위임
        if (TimeManager.Instance != null)
            TimeManager.Instance.SetCutscene(true);
        
        if (spellCardDisplay != null)
        {
            spellCardDisplay.gameObject.SetActive(true);
            spellCardDisplay.Show(illustration, spellName);
        }
        else
        {
            Debug.LogWarning("[GameDirector] SpellCardDisplay UI가 연결되지 않았습니다.");
        }

        yield return new WaitForSecondsRealtime(duration);

        if (spellCardDisplay != null)
        {
            spellCardDisplay.Hide();
            yield return new WaitForSecondsRealtime(0.5f);
            spellCardDisplay.gameObject.SetActive(false);
        }

        // TimeManager에 컷씬 종료 알림 → 불렛타임 중이었으면 자동 복구
        if (TimeManager.Instance != null)
            TimeManager.Instance.SetCutscene(false);
        IsCutscenePlaying = false;
    }
}
