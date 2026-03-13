using UnityEngine;
using TMPro;

public class GameOverUI : MonoBehaviour
{
    [Header("UI Elements")]
    public TextMeshProUGUI gameOverText;
    public UnityEngine.UI.Button retryButton;
    public UnityEngine.UI.Button quitButton;

    void Start()
    {
        retryButton.onClick.AddListener(OnRetry);
        quitButton.onClick.AddListener(OnQuit);
    }

    void OnRetry()
    {
        GameManager.Instance.Retry();
    }

    void OnQuit()
    {
        GameManager.Instance.QuitGame();
    }
}
