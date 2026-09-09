using UnityEngine;
using System.Collections;

public class GameDirector : MonoBehaviour
{
    public static GameDirector Instance { get; private set; }

    public bool IsCutscenePlaying { get; private set; }

    [Header("UI Reference")]
    [SerializeField] private SpellCardDisplay spellCardDisplay;
    private TimeManager.PauseHandle _pauseHandle;
    private bool _skipRequested;
    private bool _cancelRequested;
    private uint _cutsceneGeneration;
    private bool _ownsFallbackPause;
    private float _fallbackTimeScale = 1f;
    private float _fallbackFixedDelta = 0.02f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            if (ValidationRuntimeContext.IsActive && Instance.gameObject.scene != gameObject.scene)
            {
                GameDirector previous = Instance;
                Instance = this;
                Destroy(previous);
                return;
            }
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

    private void Update()
    {
        if (!IsCutscenePlaying) return;
        if (ValidationRuntimeContext.IsActive && ValidationRuntimeContext.HasLoadingRequest) return;
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.Escape))
            RequestSkip();
    }

    /// <summary>
    /// 보스의 스펠카드 선언 연출을 총괄합니다.
    /// 시간 정지 -> 일러스트/이름 팝업 -> 시간 복구를 일괄 처리합니다.
    /// </summary>
    public IEnumerator PlaySpellCardCutscene(Sprite illustration, string spellName, float duration)
    {
        if (IsCutscenePlaying)
        {
            Debug.LogWarning("[GameDirector] 이미 스펠 연출이 진행 중이어서 중복 요청을 거부했습니다.");
            yield break;
        }
        IsCutscenePlaying = true;
        uint generation = ++_cutsceneGeneration;
        _skipRequested = false;
        _cancelRequested = false;
        if (TimeManager.Instance != null)
            _pauseHandle = TimeManager.Instance.AcquirePause(this);
        else
        {
            _fallbackTimeScale = Time.timeScale;
            _fallbackFixedDelta = Time.fixedDeltaTime;
            _ownsFallbackPause = true;
            Time.timeScale = 0f;
        }

        try
        {
            if (spellCardDisplay != null)
            {
                spellCardDisplay.gameObject.SetActive(true);
                spellCardDisplay.Show(illustration, spellName);
            }
            else
            {
                Debug.LogWarning("[GameDirector] SpellCardDisplay UI가 연결되지 않았습니다.");
            }

            float elapsed = 0f;
            while (elapsed < duration && !CutsceneStopped(generation))
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            if (generation == _cutsceneGeneration && spellCardDisplay != null && !_cancelRequested)
            {
                spellCardDisplay.Hide();
                float hideElapsed = 0f;
                while (hideElapsed < 0.5f && !CutsceneStopped(generation))
                {
                    hideElapsed += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
        }
        finally
        {
            if (generation == _cutsceneGeneration) EndCutscene();
        }
    }

    public void RequestSkip() => _skipRequested = true;

    public void CancelCurrentCutscene()
    {
        ++_cutsceneGeneration;
        _cancelRequested = true;
        EndCutscene();
    }

    private bool CutsceneStopped(uint generation) =>
        generation != _cutsceneGeneration || _skipRequested || _cancelRequested;

    private void EndCutscene()
    {
        ReleaseCutsceneResources();
        IsCutscenePlaying = false;
    }

    private void ReleaseCutsceneResources()
    {
        if (spellCardDisplay != null) spellCardDisplay.gameObject.SetActive(false);
        _pauseHandle?.Dispose();
        _pauseHandle = null;
        if (_ownsFallbackPause)
        {
            Time.timeScale = _fallbackTimeScale;
            Time.fixedDeltaTime = _fallbackFixedDelta;
            _ownsFallbackPause = false;
        }
    }

    private void OnDisable() => CancelCurrentCutscene();

    private void OnDestroy()
    {
        CancelCurrentCutscene();
        if (ReferenceEquals(Instance, this)) Instance = null;
    }
}
