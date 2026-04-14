using UnityEngine;

public class TitleManager : MonoBehaviour
{
    [Header("슬롯 선택 패널")]
    [SerializeField] private SaveSlotUI saveSlotUI;

    /// <summary>"게임 시작" 버튼 OnClick에 연결</summary>
    public void StartGame()
    {
        if (saveSlotUI != null)
            saveSlotUI.Show();
        else
        {
            // SaveSlotUI가 없으면 바로 진행 (에디터 테스트용)
            Debug.LogWarning("[TitleManager] SaveSlotUI가 연결되지 않았습니다. 슬롯 0으로 진행합니다.");
            SaveSlotManager.Instance?.SelectSlot(0);
            SceneLoader.Load("EternalScene");
        }
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
