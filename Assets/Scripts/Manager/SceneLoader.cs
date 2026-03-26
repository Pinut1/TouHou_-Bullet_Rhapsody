using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 씬 전환 창구 — 모든 씬 전환은 이 클래스를 통해 요청합니다.
/// LoadingManager가 로딩 씬에서 실제 전환을 처리합니다.
///
/// 사용법:
///   SceneLoader.Load("SampleScene");
///   SceneLoader.Load("EternalScene", loadingImageIndex: 1);
/// </summary>
public static class SceneLoader
{
    // 로딩 씬에 넘길 정보를 PlayerPrefs로 전달
    private const string KEY_TARGET   = "LoadingTarget";
    private const string KEY_IMG_IDX  = "LoadingImageIndex";
    private const string LOADING_SCENE = "LoadingScene";

    /// <summary>
    /// 씬 전환 요청. 로딩 씬을 거쳐 targetScene으로 이동합니다.
    /// </summary>
    /// <param name="targetScene">이동할 씬 이름</param>
    /// <param name="loadingImageIndex">표시할 이미지 인덱스 (-1 = 랜덤)</param>
    public static void Load(string targetScene, int loadingImageIndex = -1)
    {
        PlayerPrefs.SetString(KEY_TARGET, targetScene);
        PlayerPrefs.SetInt(KEY_IMG_IDX, loadingImageIndex);
        PlayerPrefs.Save();

        SceneManager.LoadScene(LOADING_SCENE);
    }
}
