// MiniGameExit.cs - 与OptimizedSceneManager配合使用
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

public class MiniGameExit : MonoBehaviour
{
    [Header("基本设置")]
    [SerializeField] private Button exitButton;

    [Header("可选设置")]
    [SerializeField] private float exitDelay = 0.1f;

    private bool isExiting = false;

    private void Start()
    {
        if (exitButton == null)
            exitButton = GetComponent<Button>();

        if (exitButton != null)
            exitButton.onClick.AddListener(ExitNow);

        Debug.Log("MiniGameExit 初始化完成");
    }

    /// <summary>
    /// 退出当前子场景
    /// </summary>
    public void ExitNow()
    {
        if (isExiting) return;

        isExiting = true;
        Debug.Log("正在退出当前场景...");

        if (exitButton != null)
            exitButton.interactable = false;

        // 通过OptimizedSceneManager返回主场景
        if (OptimizedSceneManager.Instance != null)
        {
            // 调用OptimizedSceneManager的返回方法
            OptimizedSceneManager.Instance.ReturnToMainScene();
            Debug.Log("已调用OptimizedSceneManager返回主场景");
        }
        else
        {
            // 如果OptimizedSceneManager不存在，使用备用方案
            Debug.LogWarning("OptimizedSceneManager不存在，使用备用方案");
            StartCoroutine(FallbackExitRoutine());
        }

        isExiting = false;
    }

    /// <summary>
    /// 备用退出方案
    /// </summary>
    private IEnumerator FallbackExitRoutine()
    {
        yield return new WaitForSeconds(exitDelay);

        // 获取当前场景
        Scene currentScene = SceneManager.GetActiveScene();

        // 查找主场景
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (scene != currentScene && scene.isLoaded)
            {
                // 激活主场景
                SceneManager.SetActiveScene(scene);

                // 确保主场景摄像头启用
                GameObject[] rootObjects = scene.GetRootGameObjects();
                foreach (GameObject obj in rootObjects)
                {
                    Camera[] cameras = obj.GetComponentsInChildren<Camera>(true);
                    foreach (Camera cam in cameras)
                    {
                        if (cam.CompareTag("MainCamera"))
                        {
                            cam.enabled = true;
                            cam.depth = 0;
                            Debug.Log($"启用了主摄像头: {cam.name}");
                        }
                    }
                }
                break;
            }
        }

        // 卸载当前子场景
        SceneManager.UnloadSceneAsync(currentScene);
        Debug.Log($"场景 {currentScene.name} 正在卸载");
    }

    /// <summary>
    /// 检查当前场景是否是子场景
    /// </summary>
    public bool IsSubScene()
    {
        if (OptimizedSceneManager.Instance != null)
        {
            string currentSceneName = SceneManager.GetActiveScene().name;
            return currentSceneName != OptimizedSceneManager.Instance.MainSceneName;
        }
        return false;
    }
}