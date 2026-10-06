using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 优化版场景管理器 - 确保最多同时加载2个场景
/// 逻辑：主场景永远不卸载，子场景一次只加载一个
/// </summary>
public class OptimizedSceneManager : MonoBehaviour
{
    public static OptimizedSceneManager Instance { get; private set; }

    [Header("场景配置")]
    [SerializeField] private string mainSceneName = "MainScene";
    [SerializeField] private List<string> subSceneNames = new List<string>();

    [Header("加载设置")]
    [SerializeField] private float minLoadDelay = 0.5f;
    [SerializeField] private float sceneUnloadTimeout = 5f;
    [SerializeField] private bool showLoadingScreen = true;
    [SerializeField] private GameObject loadingScreenPrefab;

    [Header("过渡设置")]
    [SerializeField] private bool useSceneTransition = true;
    [SerializeField] private float transitionFadeDuration = 0.4f;

    [Header("调试信息")]
    [SerializeField] private bool debugLogs = true;
    [SerializeField] private int currentLoadedScenes = 0;
    [SerializeField] private string currentSubScene = "";
    [SerializeField] private Stack<string> sceneHistory = new Stack<string>();

    // 私有变量
    private GameObject loadingScreenInstance;
    private bool isTransitioning = false;
    private Dictionary<string, AsyncOperation> loadingOperations = new Dictionary<string, AsyncOperation>();
    private HashSet<string> loadedScenes = new HashSet<string>();
    
    // 玩家状态保存
    private Vector3 savedPlayerPosition;
    private Quaternion savedPlayerRotation;
    private Vector3 savedCameraPosition;
    private bool hasSavedPlayerState = false;

    // 相机位置覆盖（用于从小游戏返回时恢复正确的相机位置）
    private bool useOverrideCameraPosition = false;
    private Vector3 overrideCameraPosition;

    #region 单例和初始化

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            
            // 延迟初始化，确保场景已加载
            StartCoroutine(DelayedInitialize());
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private IEnumerator DelayedInitialize()
    {
        // 等待一帧，确保场景加载完成
        yield return null;
        
        loadedScenes.Clear();
        sceneHistory.Clear();

        // 确保主场景已加载
        Scene mainScene = SceneManager.GetSceneByName(mainSceneName);
        
        // 如果还没加载，等待场景加载事件
        int maxWaitFrames = 10;
        int waitCount = 0;
        while (!mainScene.isLoaded && waitCount < maxWaitFrames)
        {
            yield return null;
            mainScene = SceneManager.GetSceneByName(mainSceneName);
            waitCount++;
        }
        
        if (!mainScene.isLoaded)
        {
            Debug.LogError($"主场景未加载！请确保游戏从主场景启动。场景名: {mainSceneName}");
        }
        else
        {
            loadedScenes.Add(mainSceneName);
            currentLoadedScenes = 1;
            SceneManager.SetActiveScene(mainScene);

            if (debugLogs) Debug.Log($"主场景已加载: {mainSceneName}");
        }
    }

    #endregion

    #region 公共接口 - 子场景管理

    /// <summary>
    /// 加载子场景（自动卸载当前子场景）
    /// </summary>
    public void LoadSubScene(string sceneName)
    {
        if (isTransitioning)
        {
            Debug.LogWarning("场景切换中，请稍后再试");
            return;
        }

        if (!IsValidSubScene(sceneName))
        {
            Debug.LogError($"无效的子场景名称: {sceneName}");
            return;
        }

        if (currentSubScene == sceneName)
        {
            Debug.LogWarning($"场景 {sceneName} 已加载");
            return;
        }

        StartCoroutine(LoadSubSceneRoutine(sceneName));
    }

    /// <summary>
    /// 设置相机覆盖位置（用于从小游戏返回时恢复正确的相机位置）
    /// 在调用 LoadSubScene 之前设置此值
    /// </summary>
    public void SetOverrideCameraPosition(Vector3 position)
    {
        useOverrideCameraPosition = true;
        overrideCameraPosition = position;
        Debug.Log($"[OptimizedSceneManager] 已设置相机覆盖位置: {position}");
    }

    /// <summary>
    /// 返回主场景（卸载当前子场景）
    /// </summary>
    public void ReturnToMainScene()
    {
        if (string.IsNullOrEmpty(currentSubScene))
        {
            Debug.LogWarning("当前没有加载的子场景");
            return;
        }

        if (isTransitioning)
        {
            Debug.LogWarning("场景切换中，请稍后再试");
            return;
        }

        StartCoroutine(ReturnToMainSceneRoutine());
    }

    /// <summary>
    /// 直接跳转到指定子场景（从当前子场景跳转）
    /// 注意：这会先卸载当前子场景，再加载新子场景
    /// </summary>
    public void SwitchToSubScene(string newSceneName)
    {
        if (string.IsNullOrEmpty(currentSubScene))
        {
            // 如果没有子场景加载，直接加载
            LoadSubScene(newSceneName);
            return;
        }

        StartCoroutine(SwitchSubSceneRoutine(newSceneName));
    }

    /// <summary>
    /// 重新加载当前子场景
    /// </summary>
    public void ReloadCurrentSubScene()
    {
        if (string.IsNullOrEmpty(currentSubScene))
        {
            Debug.LogWarning("没有可重新加载的子场景");
            return;
        }

        StartCoroutine(ReloadSubSceneRoutine());
    }

    #endregion

    #region 协程实现

    /// <summary>
    /// 加载子场景的完整流程
    /// </summary>
    private IEnumerator LoadSubSceneRoutine(string sceneName)
    {
        isTransitioning = true;

        if (debugLogs) Debug.Log($"开始加载子场景: {sceneName}");

        if (useSceneTransition && SceneTransitionManager.Instance != null)
        {
            if (debugLogs) Debug.Log($"使用过渡效果，淡出开始");
            SceneTransitionManager.Instance.SetFadeDuration(transitionFadeDuration);
            SceneTransitionManager.Instance.FadeOut(null);

            while (SceneTransitionManager.Instance.IsFading)
            {
                yield return null;
            }

            if (debugLogs) Debug.Log($"淡出完成，开始加载场景");
        }

        yield return StartCoroutine(FinishLoadSubScene(sceneName));
    }

    private IEnumerator FinishLoadSubScene(string sceneName)
    {

        // 1. 保存主场景玩家状态并禁用玩家控制
        SaveMainScenePlayerState();

        // 2. 显示加载界面
        if (showLoadingScreen && loadingScreenPrefab != null)
        {
            ShowLoadingScreen();
            yield return new WaitForSeconds(0.1f); // 确保UI加载
        }

        // 3. 如果已有子场景，先卸载
        if (!string.IsNullOrEmpty(currentSubScene))
        {
            yield return UnloadSceneRoutine(currentSubScene);
        }

        // 4. 记录场景历史
        if (!string.IsNullOrEmpty(currentSubScene))
        {
            sceneHistory.Push(currentSubScene);
        }

        // 5. 加载新场景
        yield return LoadSceneAdditiveRoutine(sceneName);

        // 6. 更新状态
        currentSubScene = sceneName;
        loadedScenes.Add(sceneName);
        currentLoadedScenes = loadedScenes.Count;

        // 7. 禁用主场景的摄像机（子场景有自己的摄像机）
        DisableMainSceneCamera();

        // 7.5 清除子场景的光照影响
        ClearSubSceneLighting(sceneName);

        // 8. 等待最小间隔
        yield return new WaitForSeconds(minLoadDelay);

        // 9. 隐藏加载界面
        HideLoadingScreen();

        isTransitioning = false;

        if (debugLogs) Debug.Log($"子场景加载完成: {sceneName}，当前场景数: {currentLoadedScenes}");

        // 10. 触发事件
        OnSceneLoaded?.Invoke(sceneName);

        if (useSceneTransition && SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.FadeIn();
        }
    }

    /// <summary>
    /// 返回主场景的完整流程
    /// </summary>
    private IEnumerator ReturnToMainSceneRoutine()
    {
        isTransitioning = true;

        if (debugLogs) Debug.Log($"开始返回主场景，当前子场景: {currentSubScene}");

        if (useSceneTransition && SceneTransitionManager.Instance != null)
        {
            if (debugLogs) Debug.Log($"使用过渡效果，淡出开始");
            SceneTransitionManager.Instance.SetFadeDuration(transitionFadeDuration);
            SceneTransitionManager.Instance.FadeOut(null);

            while (SceneTransitionManager.Instance.IsFading)
            {
                yield return null;
            }

            if (debugLogs) Debug.Log($"淡出完成，开始返回主场景");
        }

        yield return StartCoroutine(FinishReturnToMain());
    }

    private IEnumerator FinishReturnToMain()
    {
        // 0. 提前启用主场景相机（防止无相机渲染）
        EnableMainSceneCamera();

        // 1. 显示加载界面
        if (showLoadingScreen && loadingScreenPrefab != null)
        {
            ShowLoadingScreen();
            yield return new WaitForSeconds(0.1f);
        }

        // 2. 卸载当前子场景
        yield return UnloadSceneRoutine(currentSubScene);

        // 3. 重置当前子场景
        sceneHistory.Push(currentSubScene);
        currentSubScene = "";

        // 4. 确保主场景是活动场景
        Scene mainScene = SceneManager.GetSceneByName(mainSceneName);
        if (mainScene.IsValid())
        {
            SceneManager.SetActiveScene(mainScene);
        }

        // 5. 恢复主场景中的Player和CameraController状态
        RestoreMainScenePlayerState();

        // 5.5 恢复主场景的光照设置
        RestoreMainSceneLightingState();

        // 6. 重置Time.timeScale（子场景可能将其设为0）
        if (Time.timeScale != 1f)
        {
            Time.timeScale = 1f;
            if (debugLogs) Debug.Log("已重置Time.timeScale为1");
        }

        // 7. 等待最小间隔
        yield return new WaitForSeconds(minLoadDelay);

        // 8. 隐藏加载界面
        HideLoadingScreen();

        isTransitioning = false;

        if (debugLogs) Debug.Log($"已返回主场景，当前场景数: {loadedScenes.Count}");

        // 7. 触发事件
        OnReturnedToMain?.Invoke();

        if (useSceneTransition && SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.FadeIn();
        }
    }

    /// <summary>
    /// 切换子场景
    /// </summary>
    private IEnumerator SwitchSubSceneRoutine(string newSceneName)
    {
        isTransitioning = true;

        if (debugLogs) Debug.Log($"切换子场景: {currentSubScene} -> {newSceneName}");

        // 1. 显示加载界面
        if (showLoadingScreen && loadingScreenPrefab != null)
        {
            ShowLoadingScreen();
            yield return new WaitForSeconds(0.1f);
        }

        // 2. 卸载当前子场景
        yield return UnloadSceneRoutine(currentSubScene);

        // 3. 加载新子场景
        yield return LoadSceneAdditiveRoutine(newSceneName);

        // 4. 更新状态
        sceneHistory.Push(currentSubScene);
        currentSubScene = newSceneName;
        loadedScenes.Add(newSceneName);
        currentLoadedScenes = loadedScenes.Count;

        // 5. 等待最小间隔
        yield return new WaitForSeconds(minLoadDelay);

        // 6. 隐藏加载界面
        HideLoadingScreen();

        isTransitioning = false;

        if (debugLogs) Debug.Log($"子场景切换完成: {newSceneName}");

        // 7. 触发事件
        OnSceneSwitched?.Invoke(currentSubScene, newSceneName);
    }

    /// <summary>
    /// 重新加载子场景
    /// </summary>
    private IEnumerator ReloadSubSceneRoutine()
    {
        string sceneToReload = currentSubScene;

        if (debugLogs) Debug.Log($"重新加载子场景: {sceneToReload}");

        // 1. 卸载当前子场景
        yield return UnloadSceneRoutine(sceneToReload);

        // 2. 重新加载
        yield return LoadSceneAdditiveRoutine(sceneToReload);

        if (debugLogs) Debug.Log($"子场景重新加载完成: {sceneToReload}");

        // 3. 触发事件
        OnSceneReloaded?.Invoke(sceneToReload);
    }

    /// <summary>
    /// 异步加载场景（叠加模式）
    /// </summary>
    private IEnumerator LoadSceneAdditiveRoutine(string sceneName)
    {
        if (loadedScenes.Contains(sceneName))
        {
            if (debugLogs) Debug.LogWarning($"场景 {sceneName} 已加载，跳过加载");
            yield break;
        }

        if (debugLogs) Debug.Log($"开始异步加载: {sceneName}");

        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        asyncLoad.allowSceneActivation = false;
        loadingOperations[sceneName] = asyncLoad;

        float progress = 0f;
        while (!asyncLoad.isDone)
        {
            progress = Mathf.Clamp01(asyncLoad.progress / 0.9f);

            // 更新加载界面进度
            UpdateLoadingProgress(progress);

            if (asyncLoad.progress >= 0.9f)
            {
                // 等待一帧，确保场景准备就绪
#if UNITY_EDITOR
                // Unity Editor 批处理模式不会恢复 WaitForEndOfFrame。
                // 命令行测试中改为等待普通帧，交互式运行仍保持原行为。
                if (Application.isBatchMode)
                    yield return null;
                else
                    yield return new WaitForEndOfFrame();
#else
                yield return new WaitForEndOfFrame();
#endif
                asyncLoad.allowSceneActivation = true;
            }

            yield return null;
        }

        // 场景加载完成
        Scene scene = SceneManager.GetSceneByName(sceneName);
        if (scene.IsValid())
        {
            SceneManager.SetActiveScene(scene);

            // 查找并激活场景中的摄像机
            SetupSceneCamera(scene);

            if (debugLogs) Debug.Log($"场景激活: {sceneName}");
        }

        loadingOperations.Remove(sceneName);
    }

    /// <summary>
    /// 异步卸载场景
    /// </summary>
    private IEnumerator UnloadSceneRoutine(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName) || !loadedScenes.Contains(sceneName))
        {
            if (debugLogs) Debug.LogWarning($"场景 {sceneName} 未加载，跳过卸载");
            yield break;
        }

        if (debugLogs) Debug.Log($"开始异步卸载: {sceneName}");

        // 1. 准备卸载（禁用场景中的对象）
        PrepareSceneForUnload(sceneName);

        // 2. 执行卸载
        AsyncOperation asyncUnload = SceneManager.UnloadSceneAsync(sceneName);

        if (asyncUnload == null)
        {
            Debug.LogError($"场景卸载请求创建失败: {sceneName}");
            yield break;
        }

        float unloadStartedAt = Time.realtimeSinceStartup;
        bool timeoutReported = false;

        while (!asyncUnload.isDone)
        {
            if (!timeoutReported && sceneUnloadTimeout > 0f &&
                Time.realtimeSinceStartup - unloadStartedAt >= sceneUnloadTimeout)
            {
                Debug.LogWarning($"场景卸载超过 {sceneUnloadTimeout:F1} 秒，继续等待: {sceneName}");
                timeoutReported = true;
            }

            yield return null;
        }

        // 3. 清理资源
        Resources.UnloadUnusedAssets();
        System.GC.Collect();

        // 4. 更新状态
        loadedScenes.Remove(sceneName);
        currentLoadedScenes = loadedScenes.Count;

        OnSceneUnloaded?.Invoke(sceneName);

        if (debugLogs) Debug.Log($"场景卸载完成: {sceneName}");
    }

    #endregion

    #region 辅助方法

    /// <summary>
    /// 验证子场景名称是否有效
    /// </summary>
    private bool IsValidSubScene(string sceneName)
    {
        if (sceneName == mainSceneName)
        {
            Debug.LogError($"不能加载主场景作为子场景: {sceneName}");
            return false;
        }

        // 检查场景是否存在
        bool sceneExists = false;
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string scenePath = SceneUtility.GetScenePathByBuildIndex(i);
            string sceneNameInBuild = System.IO.Path.GetFileNameWithoutExtension(scenePath);

            if (sceneNameInBuild == sceneName)
            {
                sceneExists = true;
                break;
            }
        }

        if (!sceneExists)
        {
            Debug.LogError($"场景不存在于Build Settings: {sceneName}");
            return false;
        }

        return true;
    }

    /// <summary>
    /// 准备卸载场景
    /// </summary>
    private void PrepareSceneForUnload(string sceneName)
    {
        Scene scene = SceneManager.GetSceneByName(sceneName);
        if (!scene.IsValid()) return;

        // 禁用场景中的所有MonoBehaviour
        GameObject[] rootObjects = scene.GetRootGameObjects();
        foreach (GameObject obj in rootObjects)
        {
            MonoBehaviour[] scripts = obj.GetComponentsInChildren<MonoBehaviour>();
            foreach (MonoBehaviour script in scripts)
            {
                if (script != null)
                {
                    script.enabled = false;
                }
            }

            // 禁用所有摄像机
            Camera[] cameras = obj.GetComponentsInChildren<Camera>();
            foreach (Camera cam in cameras)
            {
                cam.enabled = false;
            }

            // 禁用所有AudioSource
            AudioSource[] audioSources = obj.GetComponentsInChildren<AudioSource>();
            foreach (AudioSource audio in audioSources)
            {
                audio.enabled = false;
            }
        }
    }

    /// <summary>
    /// 设置场景摄像机
    /// </summary>
    private void SetupSceneCamera(Scene scene)
    {
        GameObject[] rootObjects = scene.GetRootGameObjects();

        // 查找主摄像机
        Camera mainCamera = null;
        foreach (GameObject obj in rootObjects)
        {
            Camera cam = obj.GetComponentInChildren<Camera>();
            if (cam != null && cam.CompareTag("MainCamera"))
            {
                mainCamera = cam;
                break;
            }
        }

        // 如果没有找到主摄像机，使用第一个找到的摄像机
        if (mainCamera == null)
        {
            foreach (GameObject obj in rootObjects)
            {
                Camera cam = obj.GetComponentInChildren<Camera>();
                if (cam != null)
                {
                    mainCamera = cam;
                    break;
                }
            }
        }

        // 设置摄像机
        if (mainCamera != null)
        {
            mainCamera.enabled = true;

            // 可以在这里添加摄像机切换逻辑
            // 例如：禁用主场景的摄像机
            DisableMainSceneCamera();
        }
    }

    /// <summary>
    /// 禁用主场景摄像机
    /// </summary>
    private void DisableMainSceneCamera()
    {
        Scene mainScene = SceneManager.GetSceneByName(mainSceneName);
        if (!mainScene.IsValid()) return;

        GameObject[] mainRootObjects = mainScene.GetRootGameObjects();
        foreach (GameObject obj in mainRootObjects)
        {
            Camera[] cameras = obj.GetComponentsInChildren<Camera>();
            foreach (Camera cam in cameras)
            {
                if (cam.CompareTag("MainCamera"))
                {
                    cam.enabled = false;
                }
            }
        }
    }

    /// <summary>
    /// 启用主场景摄像机
    /// </summary>
    private void EnableMainSceneCamera()
    {
        Scene mainScene = SceneManager.GetSceneByName(mainSceneName);
        if (!mainScene.IsValid()) return;

        GameObject[] mainRootObjects = mainScene.GetRootGameObjects();
        foreach (GameObject obj in mainRootObjects)
        {
            Camera[] cameras = obj.GetComponentsInChildren<Camera>();
            foreach (Camera cam in cameras)
            {
                if (cam.CompareTag("MainCamera"))
                {
                    cam.enabled = true;
                }
            }
        }

        if (debugLogs) Debug.Log("已启用主场景的MainCamera");
    }

    /// <summary>
    /// 保存主场景玩家状态并禁用玩家控制
    /// </summary>
    private void SaveMainScenePlayerState()
    {
        Scene mainScene = SceneManager.GetSceneByName(mainSceneName);
        if (!mainScene.IsValid())
        {
            if (debugLogs) Debug.LogWarning("主场景无效，无法保存玩家状态");
            return;
        }

        GameObject[] rootObjects = mainScene.GetRootGameObjects();
        foreach (GameObject obj in rootObjects)
        {
            PlayerControl player = obj.GetComponentInChildren<PlayerControl>();
            if (player != null)
            {
                savedPlayerPosition = player.transform.position;
                savedPlayerRotation = player.transform.rotation;
                hasSavedPlayerState = true;

                // 禁用玩家控制
                player.SetCanPlay(false);

                // 保存相机世界位置（优先使用覆盖位置，否则使用当前相机位置）
                if (useOverrideCameraPosition)
                {
                    savedCameraPosition = overrideCameraPosition;
                    useOverrideCameraPosition = false; // 使用后重置
                    Debug.Log($"[SaveMainScenePlayerState] 使用覆盖位置保存相机: {savedCameraPosition}");
                }
                else
                {
                    PlayerCameraController camCtrl = FindCameraControllerInScene(mainScene);
                    if (camCtrl != null)
                    {
                        savedCameraPosition = camCtrl.transform.position;
                        Debug.Log($"[SaveMainScenePlayerState] 已保存相机位置: {savedCameraPosition}");
                    }
                    else
                    {
                        savedCameraPosition = Vector3.zero;
                        Debug.LogWarning("[SaveMainScenePlayerState] 未找到CameraController，相机位置设为原点");
                    }
                }

                Debug.Log($"[SaveMainScenePlayerState] 已保存玩家状态: 位置={savedPlayerPosition}, 旋转={savedPlayerRotation}");
                return;
            }
        }

        if (debugLogs) Debug.LogWarning("未在主场景中找到PlayerControl");
    }

    /// <summary>
    /// 在指定场景中查找PlayerCameraController
    /// </summary>
    private PlayerCameraController FindCameraControllerInScene(Scene targetScene)
    {
        if (!targetScene.IsValid()) return null;

        GameObject[] rootObjects = targetScene.GetRootGameObjects();
        foreach (GameObject obj in rootObjects)
        {
            PlayerCameraController camCtrl = obj.GetComponentInChildren<PlayerCameraController>();
            if (camCtrl != null)
            {
                return camCtrl;
            }
        }
        return null;
    }

    /// <summary>
    /// 在指定场景中查找PlayerControl
    /// </summary>
    private PlayerControl FindPlayerControlInScene(Scene targetScene)
    {
        if (!targetScene.IsValid()) return null;

        GameObject[] rootObjects = targetScene.GetRootGameObjects();
        foreach (GameObject obj in rootObjects)
        {
            PlayerControl player = obj.GetComponentInChildren<PlayerControl>();
            if (player != null)
            {
                return player;
            }
        }
        return null;
    }

    /// <summary>
    /// 清除子场景的光照影响，恢复正确渲染
    /// </summary>
    private void ClearSubSceneLighting(string sceneName)
    {
        Scene scene = SceneManager.GetSceneByName(sceneName);
        if (!scene.IsValid()) return;

        GameObject[] rootObjects = scene.GetRootGameObjects();
        
        foreach (GameObject obj in rootObjects)
        {
            Light[] lights = obj.GetComponentsInChildren<Light>(true);
            foreach (Light light in lights)
            {
                light.enabled = false;
            }
        }
        
        DynamicGI.UpdateEnvironment();
        
        if (debugLogs) Debug.Log($"已清除子场景 {sceneName} 的光照影响");
    }

    /// <summary>
    /// 恢复主场景的光照设置
    /// </summary>
    private void RestoreMainSceneLightingState()
    {
        DynamicGI.UpdateEnvironment();
        
        if (debugLogs)
        {
            Debug.Log($"已刷新主场景光照");
        }
    }

    /// <summary>
    /// 恢复主场景中的Player和CameraController状态
    /// </summary>
    private void RestoreMainScenePlayerState()
    {
        Scene mainScene = SceneManager.GetSceneByName(mainSceneName);
        if (!mainScene.IsValid())
        {
            if (debugLogs) Debug.LogWarning("主场景无效，无法恢复Player状态");
            return;
        }

        GameObject[] rootObjects = mainScene.GetRootGameObjects();
        bool playerRestored = false;
        bool cameraRestored = false;

        Debug.Log($"[RestoreMainScenePlayerState] 开始恢复, hasSavedPlayerState={hasSavedPlayerState}, savedPos={savedPlayerPosition}");

        foreach (GameObject obj in rootObjects)
        {
            Debug.Log($"[RestoreMainScenePlayerState] 检查对象: {obj.name}");

            if (!playerRestored)
            {
                PlayerControl player = obj.GetComponentInChildren<PlayerControl>();
                if (player != null)
                {
                    Debug.Log($"[RestoreMainScenePlayerState] 找到PlayerControl: {player.name}, 当前Pos={player.transform.position}");

                    // 恢复玩家位置和旋转
                    if (hasSavedPlayerState)
                    {
                        player.transform.position = savedPlayerPosition;
                        player.transform.rotation = savedPlayerRotation;
                        Debug.Log($"[RestoreMainScenePlayerState] 已恢复玩家位置: {savedPlayerPosition}");
                    }

                    player.gameObject.SetActive(true);
                    player.enabled = true;
                    player.SetCanPlay(true);
                    player.RefreshCameraReference();
                    playerRestored = true;
                    Debug.Log($"[RestoreMainScenePlayerState] 已恢复Player控制: {player.name}");
                }
            }

            if (!cameraRestored)
            {
                PlayerCameraController camCtrl = obj.GetComponentInChildren<PlayerCameraController>();
                if (camCtrl != null)
                {
                    Debug.Log($"[RestoreMainScenePlayerState] 找到PlayerCameraController: {camCtrl.name}, 当前Pos={camCtrl.transform.position}, xRotation={camCtrl.xRotation}");

                    // 先恢复玩家位置（如果需要）
                    if (hasSavedPlayerState)
                    {
                        PlayerControl player = FindPlayerControlInScene(mainScene);
                        if (player != null)
                        {
                            player.transform.position = savedPlayerPosition;
                            player.transform.rotation = savedPlayerRotation;
                            Debug.Log($"[RestoreMainScenePlayerState] 已恢复玩家位置: {savedPlayerPosition}");

                            // 注意：如果 Camera 是 Player 的子对象，Camera 位置会随 Player 自动跟随，不需要单独设置
                        }
                    }

                    camCtrl.enabled = true;
                    camCtrl.ForceReset(true);
                    cameraRestored = true;
                    Debug.Log($"[RestoreMainScenePlayerState] 已调用ForceReset, 之后Pos={camCtrl.transform.position}, xRotation={camCtrl.xRotation}");
                }
            }

            if (playerRestored && cameraRestored)
                break;
        }

        if (!playerRestored && debugLogs)
            Debug.LogWarning("未在主场景中找到PlayerControl");
        if (!cameraRestored && debugLogs)
            Debug.LogWarning("未在主场景中找到CameraController");
    }

    /// <summary>
    /// 显示加载界面
    /// </summary>
    private void ShowLoadingScreen()
    {
        if (loadingScreenPrefab == null) return;

        if (loadingScreenInstance == null)
        {
            loadingScreenInstance = Instantiate(loadingScreenPrefab);
            DontDestroyOnLoad(loadingScreenInstance);
        }

        loadingScreenInstance.SetActive(true);
    }

    /// <summary>
    /// 隐藏加载界面
    /// </summary>
    private void HideLoadingScreen()
    {
        if (loadingScreenInstance != null)
        {
            loadingScreenInstance.SetActive(false);
        }
    }

    /// <summary>
    /// 更新加载进度
    /// </summary>
    private void UpdateLoadingProgress(float progress)
    {
        if (loadingScreenInstance == null) return;

        // 可以在这里添加进度条更新逻辑
        // 例如：loadingScreenInstance.GetComponent<LoadingScreen>().UpdateProgress(progress);
    }

    #endregion

    #region 公共属性和方法

    /// <summary>
    /// 获取当前子场景名称
    /// </summary>
    public string CurrentSubScene => currentSubScene;

    /// <summary>
    /// 获取主场景名称
    /// </summary>
    public string MainSceneName => mainSceneName;

    /// <summary>
    /// 是否正在切换场景
    /// </summary>
    public bool IsTransitioning => isTransitioning;

    /// <summary>
    /// 获取已加载的场景数量
    /// </summary>
    public int LoadedSceneCount => currentLoadedScenes;

    /// <summary>
    /// 检查子场景是否已加载
    /// </summary>
    public bool IsSubSceneLoaded(string sceneName)
    {
        return currentSubScene == sceneName;
    }

    /// <summary>
    /// 强制卸载所有子场景（返回纯主场景状态）
    /// </summary>
    public void ForceUnloadAllSubScenes()
    {
        StartCoroutine(ForceUnloadAllRoutine());
    }

    private IEnumerator ForceUnloadAllRoutine()
    {
        if (!string.IsNullOrEmpty(currentSubScene))
        {
            yield return UnloadSceneRoutine(currentSubScene);
            currentSubScene = "";
        }

        sceneHistory.Clear();

        // 确保主场景摄像机激活
        EnableMainSceneCamera();

        Scene mainScene = SceneManager.GetSceneByName(mainSceneName);
        if (mainScene.IsValid())
        {
            SceneManager.SetActiveScene(mainScene);
        }

        if (debugLogs) Debug.Log("已强制卸载所有子场景");
    }

    /// <summary>
    /// 获取场景历史记录
    /// </summary>
    public List<string> GetSceneHistory()
    {
        return new List<string>(sceneHistory);
    }

    #endregion

    #region 事件系统

    // 定义事件
    public delegate void SceneEventHandler(string sceneName);
    public delegate void SceneSwitchHandler(string fromScene, string toScene);
    public delegate void VoidEventHandler();

    public event SceneEventHandler OnSceneLoaded;
    public event SceneEventHandler OnSceneUnloaded;
    public event SceneEventHandler OnSceneReloaded;
    public event SceneSwitchHandler OnSceneSwitched;
    public event VoidEventHandler OnReturnedToMain;

    #endregion

    #region 编辑器辅助

#if UNITY_EDITOR
    [ContextMenu("列出所有场景")]
    private void ListAllScenesInEditor()
    {
        Debug.Log("=== 场景列表 ===");
        Debug.Log($"主场景: {mainSceneName}");
        Debug.Log($"当前子场景: {(string.IsNullOrEmpty(currentSubScene) ? "无" : currentSubScene)}");
        Debug.Log($"已加载场景数: {currentLoadedScenes}");

        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            Debug.Log($"场景[{i}]: {scene.name} ({(scene.isLoaded ? "已加载" : "未加载")})");
        }

        Debug.Log($"场景历史记录: {string.Join(" -> ", sceneHistory)}");
    }

    [ContextMenu("测试加载第一个子场景")]
    private void TestLoadFirstSubScene()
    {
        if (subSceneNames.Count > 0)
        {
            LoadSubScene(subSceneNames[0]);
        }
    }

    [ContextMenu("测试返回主场景")]
    private void TestReturnToMain()
    {
        ReturnToMainScene();
    }
#endif

    #endregion
}
