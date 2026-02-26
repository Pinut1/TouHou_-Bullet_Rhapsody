using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("References")]
    public PlayerStats playerStats;
    public GameObject gameOverPanel;  // 게임오버 UI 패널

    private bool isGameOver = false;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        gameOverPanel.SetActive(false);
        // 초기 timeScale은 TimeManager가 관리
    }

    void Update()
    {
        if (!isGameOver && playerStats != null && playerStats.isDead)
        {
            GameOver();
        }
    }

    public void GameOver()
    {
        isGameOver = true;
        // Time.timeScale을 직접 건드리지 않고 TimeManager에 위임
        if (TimeManager.Instance != null)
            TimeManager.Instance.SetPaused(true);
        gameOverPanel.SetActive(true);
    }

    public void Retry()
    {
        if (TimeManager.Instance != null)
            TimeManager.Instance.SetPaused(false);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitGame()
    {
        if (TimeManager.Instance != null)
            TimeManager.Instance.SetPaused(false);
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }
}
