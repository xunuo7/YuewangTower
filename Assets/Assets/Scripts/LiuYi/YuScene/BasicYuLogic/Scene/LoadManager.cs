using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;

public class LoadManager : MonoBehaviour
{
    // ✅ 这是你新推荐的场景加载器，用场景名称加载
    public SceneLoader sceneLoader; // 拖入挂载了 SceneLoader 脚本的 GameObject

    // ✅ UI 相关（如果你要用带进度条的加载，可以启用下面的变量）
    public GameObject loadingPanel;  // 拖入你的加载UI面板
    public Slider loadingSlider;     // 拖入面板里的 Slider

    // 可选：如果你想支持带进度条的场景加载，可以使用下面这个方法
    public void LoadSceneWithProgress(string sceneName)
    {
        StartCoroutine(LoadSceneAsyncWithProgress(sceneName));
    }

    IEnumerator LoadSceneAsyncWithProgress(string sceneName)
    {
        if (loadingPanel != null)
            loadingPanel.SetActive(true);

        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);

        while (!operation.isDone)
        {
            float progress = Mathf.Clamp01(operation.progress / 0.9f); // 0~1
            if (loadingSlider != null)
                loadingSlider.value = progress;
            yield return null;
        }

        if (loadingPanel != null)
            loadingPanel.SetActive(false);
    }

    public void Load_GameScene()
    {
        sceneLoader.LoadSubGameScene("GameScene"); // 替换为你的实际场景名称
    }

    public void LoadChatScene()
    {
        LoadSceneWithProgress("ChatScene"); // 如果你想带进度条加载
    }

    public void Load_LoadScene()
    {
        sceneLoader.LoadSubGameScene("LoadScene"); // 请使用实际的场景名称
    }

    public void Load_LiScene()
    {
        sceneLoader.LoadSubGameScene("LiScene"); // 礼
    }

    public void Load_MusicScene()
    {
        sceneLoader.LoadSubGameScene("YueScene"); // 乐
    }

    public void Load_ShotScene()
    {
        sceneLoader.LoadSubGameScene("SheScene"); // 射
    }

    public void Load_DriveScene()
    {
        sceneLoader.LoadSubGameScene("YuScene"); // 御
    }

    public void Load_BookScene()
    {
        sceneLoader.LoadSubGameScene("ShuScene"); // 书
    }

    public void Load_MathScene()
    {
        sceneLoader.LoadSubGameScene("MathScene"); // 数
    }

    public void Load_GameOverScene()
    {
        sceneLoader.LoadSubGameScene("GameOverScene"); // 游戏结束场景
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