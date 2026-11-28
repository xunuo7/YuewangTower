using System.Collections;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>
/// 唯一场景流程管理器：主场景常驻 + 单个 Additive 子场景，最多两个场景。
/// 所有加载/卸载/返回只经过这里；外部 API 保持与旧版一致。
/// </summary>
public class OptimizedSceneManager : MonoBehaviour
{
    private enum FlowState
    {
        MainOnly,
        LoadingSub,
        InSub,
        Returning
    }

    private enum TransitionKind
    {
        Load,
        Return,
        Reload
    }

    public static OptimizedSceneManager Instance { get; private set; }

    [Header("场景配置")]
    [SerializeField] private string mainSceneName = "MainScene";
    [SerializeField] private SceneCatalog sceneCatalog;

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
    [SerializeField] private string currentSubScene = "";

    private static readonly ProfilerMarker FadeOutMarker = new ProfilerMarker("SceneFlow.FadeOut");
    private static readonly ProfilerMarker FadeInMarker = new ProfilerMarker("SceneFlow.FadeIn");
    private static readonly ProfilerMarker CaptureMarker = new ProfilerMarker("SceneFlow.Capture");
    private static readonly ProfilerMarker UnloadPrepareMarker = new ProfilerMarker("SceneFlow.UnloadPrepare");
    private static readonly ProfilerMarker UnloadRequestMarker = new ProfilerMarker("SceneFlow.UnloadRequest");
    private static readonly ProfilerMarker UnloadCompleteMarker = new ProfilerMarker("SceneFlow.UnloadComplete");
    private static readonly ProfilerMarker LoadRequestMarker = new ProfilerMarker("SceneFlow.LoadRequest");
    private static readonly ProfilerMarker LoadActivateMarker = new ProfilerMarker("SceneFlow.LoadActivate");
    private static readonly ProfilerMarker RestoreMarker = new ProfilerMarker("SceneFlow.Restore");

    private GameObject loadingScreenInstance;
    private FlowState state = FlowState.MainOnly;
    private readonly HashSet<string> loadedScenes = new HashSet<string>();
    private SceneCatalog resolvedCatalog;
    private bool catalogResolutionAttempted;

    private Vector3 savedPlayerPosition;
    private Quaternion savedPlayerRotation;
    private bool hasSavedPlayerState;
    private Camera mainSceneCamera;

    public string CurrentSubScene => currentSubScene;
    public string MainSceneName => mainSceneName;
    public bool IsTransitioning => state == FlowState.LoadingSub || state == FlowState.Returning;
    public int LoadedSceneCount => loadedScenes.Count;

    public delegate void SceneEventHandler(string sceneName);
    public delegate void VoidEventHandler();

    public event SceneEventHandler OnSceneLoaded;
    public event SceneEventHandler OnSceneUnloaded;
    public event VoidEventHandler OnReturnedToMain;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(transform.root.gameObject);
            ResolveCatalog();
            StartCoroutine(DelayedInitialize());
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        PlayerControlGate.Release(PlayerControlSource.SceneLoading);
    }

    private IEnumerator DelayedInitialize()
    {
        yield return null;

        loadedScenes.Clear();

        Scene mainScene = SceneManager.GetSceneByName(mainSceneName);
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
            yield break;
        }

        loadedScenes.Add(mainSceneName);

        if (state == FlowState.MainOnly && string.IsNullOrEmpty(currentSubScene))
            SceneManager.SetActiveScene(mainScene);

        if (debugLogs)
            Debug.Log($"主场景已加载: {mainSceneName}");
    }

    public void LoadSubScene(string sceneName)
    {
        if (IsTransitioning)
        {
            Debug.LogWarning("场景切换中，请稍后再试");
            return;
        }

        if (!IsValidSubScene(sceneName))
            return;

        if (currentSubScene == sceneName)
        {
            Debug.LogWarning($"场景 {sceneName} 已加载");
            return;
        }

        if (string.IsNullOrEmpty(currentSubScene))
        {
            NPCGameStateManager.Instance?.CaptureCheckpoint();
            NPCGameStateManager.Instance?.SaveNow();
        }
        StartCoroutine(TransitionRoutine(sceneName, TransitionKind.Load));
    }

    public void ReturnToMainScene()
    {
        if (string.IsNullOrEmpty(currentSubScene))
        {
            Debug.LogWarning("当前没有加载的子场景");
            return;
        }

        if (IsTransitioning)
        {
            Debug.LogWarning("场景切换中，请稍后再试");
            return;
        }

        StartCoroutine(TransitionRoutine(null, TransitionKind.Return));
    }

    public void ReloadCurrentSubScene()
    {
        if (string.IsNullOrEmpty(currentSubScene))
        {
            Debug.LogWarning("没有可重新加载的子场景");
            return;
        }

        if (IsTransitioning)
        {
            Debug.LogWarning("场景切换中，请稍后再试");
            return;
        }

        StartCoroutine(TransitionRoutine(currentSubScene, TransitionKind.Reload));
    }

    private IEnumerator TransitionRoutine(string targetScene, TransitionKind kind)
    {
        state = kind == TransitionKind.Return ? FlowState.Returning : FlowState.LoadingSub;
        BrushGameManager.Instance?.CancelDrawing();
        PlayerControlGate.Acquire(
            PlayerControlSource.SceneLoading,
            PlayerControlChannel.Move | PlayerControlChannel.Look |
            PlayerControlChannel.Interact | PlayerControlChannel.UI);
        float startedAt = Time.realtimeSinceStartup;
        string label = kind == TransitionKind.Return
            ? "ReturnToMain"
            : kind == TransitionKind.Reload ? "ReloadSubScene" : $"LoadSubScene({targetScene})";

        if (debugLogs)
            Debug.Log($"[SceneFlow] 开始 {label}");

        try
        {
            if (kind != TransitionKind.Reload)
                yield return StartCoroutine(FadeOutAndWait());

            if (kind == TransitionKind.Return)
                yield return StartCoroutine(ReturnFlow());
            else
                yield return StartCoroutine(LoadFlow(targetScene, kind == TransitionKind.Reload));
        }
        finally
        {
            state = string.IsNullOrEmpty(currentSubScene) ? FlowState.MainOnly : FlowState.InSub;
            PlayerControlGate.Release(PlayerControlSource.SceneLoading);
            if (string.IsNullOrEmpty(currentSubScene))
            {
                NPCGameStateManager.Instance?.CaptureCheckpoint();
                NPCGameStateManager.Instance?.SaveNow();
            }

            if (debugLogs)
                Debug.Log($"[SceneFlow] 结束 {label}，耗时 {Time.realtimeSinceStartup - startedAt:F2}s");
        }
    }

    private IEnumerator FadeOutAndWait()
    {
        if (!useSceneTransition || SceneTransitionManager.Instance == null)
            yield break;

        using (FadeOutMarker.Auto())
        {
            SceneTransitionManager.Instance.SetFadeDuration(transitionFadeDuration);
            SceneTransitionManager.Instance.FadeOut(null);
        }

        while (SceneTransitionManager.Instance.IsFading)
            yield return null;
    }

    private void FadeIn()
    {
        if (!useSceneTransition || SceneTransitionManager.Instance == null)
            return;

        using (FadeInMarker.Auto())
            SceneTransitionManager.Instance.FadeIn();
    }

    private IEnumerator LoadFlow(string sceneName, bool reload)
    {
        if (!reload)
        {
            using (CaptureMarker.Auto())
                SaveMainScenePlayerState();

            if (showLoadingScreen && loadingScreenPrefab != null)
            {
                ShowLoadingScreen();
                yield return new WaitForSeconds(0.1f);
            }
        }

        if (!string.IsNullOrEmpty(currentSubScene))
        {
            string oldScene = currentSubScene;
            yield return StartCoroutine(UnloadSceneRoutine(oldScene));

            if (currentSubScene == oldScene)
                currentSubScene = string.Empty;
        }

        yield return StartCoroutine(LoadSceneAdditiveRoutine(sceneName));

        if (!SceneManager.GetSceneByName(sceneName).isLoaded)
        {
            Debug.LogError($"[SceneFlow] 场景加载失败，恢复主场景: {sceneName}");
            HideLoadingScreen();
            RestoreMainSceneComponents();

            if (string.IsNullOrEmpty(currentSubScene))
                RecoverMainSceneState();

            FadeIn();
            yield break;
        }

        currentSubScene = sceneName;
        loadedScenes.Add(sceneName);

        if (reload)
        {
            using (LoadActivateMarker.Auto())
            {
                ClearSubSceneLighting(sceneName);
                SyncAdditiveSceneComponents(sceneName);
            }

            if (debugLogs)
                Debug.Log($"[SceneFlow] 子场景重新加载完成: {sceneName}");

            yield break;
        }

        using (LoadActivateMarker.Auto())
        {
            DisableMainSceneCamera();
            ClearSubSceneLighting(sceneName);
            SyncAdditiveSceneComponents(sceneName);
        }

        yield return new WaitForSeconds(minLoadDelay);
        HideLoadingScreen();
        state = FlowState.InSub;

        if (debugLogs)
            Debug.Log($"[SceneFlow] 子场景加载完成: {sceneName}，当前场景数: {loadedScenes.Count}");

        OnSceneLoaded?.Invoke(sceneName);
        FadeIn();
    }

    private IEnumerator ReturnFlow()
    {
        GameFlowManager.Instance?.ResetTimeScale();

        using (LoadActivateMarker.Auto())
            EnableMainSceneCamera();

        if (showLoadingScreen && loadingScreenPrefab != null)
        {
            ShowLoadingScreen();
            yield return new WaitForSeconds(0.1f);
        }

        string subScene = currentSubScene;
        yield return StartCoroutine(UnloadSceneRoutine(subScene));

        currentSubScene = string.Empty;
        RecoverMainSceneState();

        yield return new WaitForSeconds(minLoadDelay);
        HideLoadingScreen();
        state = FlowState.MainOnly;

        if (debugLogs)
            Debug.Log($"[SceneFlow] 已返回主场景，当前场景数: {loadedScenes.Count}");

        OnReturnedToMain?.Invoke();
        FadeIn();
    }

    private void RecoverMainSceneState()
    {
        EnableMainSceneCamera();
        RestoreMainSceneComponents();

        Scene mainScene = SceneManager.GetSceneByName(mainSceneName);
        if (mainScene.IsValid())
            SceneManager.SetActiveScene(mainScene);

        using (RestoreMarker.Auto())
            RestoreMainScenePlayerState();

        RestoreMainSceneLightingState();
    }

    private IEnumerator LoadSceneAdditiveRoutine(string sceneName)
    {
        if (loadedScenes.Contains(sceneName))
        {
            if (debugLogs)
                Debug.LogWarning($"场景 {sceneName} 已加载，跳过加载");

            yield break;
        }

        if (debugLogs)
            Debug.Log($"[SceneFlow] 开始异步加载: {sceneName}");

        // 子场景自带 EventSystem/AudioListener，加载前先停用主场景的，避免激活瞬间重复
        Scene mainScene = SceneManager.GetSceneByName(mainSceneName);
        SetComponentsEnabled<EventSystem>(mainScene, false);
        SetComponentsEnabled<AudioListener>(mainScene, false);

        AsyncOperation asyncLoad;
        using (LoadRequestMarker.Auto())
            asyncLoad = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);

        if (asyncLoad == null)
        {
            Debug.LogError($"[SceneFlow] 场景加载请求失败: {sceneName}");
            yield break;
        }

        asyncLoad.allowSceneActivation = false;

        while (!asyncLoad.isDone)
        {
            if (asyncLoad.progress >= 0.9f)
            {
#if UNITY_EDITOR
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

        using (LoadActivateMarker.Auto())
        {
            Scene scene = SceneManager.GetSceneByName(sceneName);
            if (scene.IsValid())
            {
                SceneManager.SetActiveScene(scene);
                SetupSceneCamera(scene);

                if (debugLogs)
                    Debug.Log($"[SceneFlow] 场景激活: {sceneName}");
            }
        }
    }

    private IEnumerator UnloadSceneRoutine(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName) || !loadedScenes.Contains(sceneName))
        {
            if (debugLogs)
                Debug.LogWarning($"场景 {sceneName} 未加载，跳过卸载");

            yield break;
        }

        if (debugLogs)
            Debug.Log($"[SceneFlow] 开始异步卸载: {sceneName}");

        using (UnloadPrepareMarker.Auto())
            PrepareSceneForUnload(sceneName);

        AsyncOperation asyncUnload;
        using (UnloadRequestMarker.Auto())
            asyncUnload = SceneManager.UnloadSceneAsync(sceneName);

        if (asyncUnload == null)
        {
            Debug.LogError($"[SceneFlow] 场景卸载请求创建失败: {sceneName}");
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

        using (UnloadCompleteMarker.Auto())
        {
            Resources.UnloadUnusedAssets();
            System.GC.Collect();
            loadedScenes.Remove(sceneName);
        }

        OnSceneUnloaded?.Invoke(sceneName);

        if (debugLogs)
            Debug.Log($"[SceneFlow] 场景卸载完成: {sceneName}");
    }

    private bool IsValidSubScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogError("[SceneFlow] 子场景名称为空");
            return false;
        }

        if (sceneName == mainSceneName)
        {
            Debug.LogError($"不能加载主场景作为子场景: {sceneName}");
            return false;
        }

        SceneCatalog catalog = ResolveCatalog();
        if (catalog != null)
        {
            if (!catalog.ContainsScene(sceneName))
            {
                Debug.LogError($"场景未在 SceneCatalog 注册: {sceneName}");
                return false;
            }

            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"场景未加入 Build Settings: {sceneName}");
                return false;
            }

            return true;
        }

        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string scenePath = SceneUtility.GetScenePathByBuildIndex(i);
            if (System.IO.Path.GetFileNameWithoutExtension(scenePath) == sceneName)
                return true;
        }

        Debug.LogError($"场景不存在于 Build Settings: {sceneName}");
        return false;
    }

    private SceneCatalog ResolveCatalog()
    {
        if (catalogResolutionAttempted)
            return resolvedCatalog;

        catalogResolutionAttempted = true;
        resolvedCatalog = sceneCatalog != null ? sceneCatalog : SceneCatalog.LoadFromResources();
        return resolvedCatalog;
    }

    private void PrepareSceneForUnload(string sceneName)
    {
        Scene scene = SceneManager.GetSceneByName(sceneName);
        if (!scene.IsValid())
            return;

        GameObject[] rootObjects = scene.GetRootGameObjects();
        foreach (GameObject obj in rootObjects)
        {
            MonoBehaviour[] scripts = obj.GetComponentsInChildren<MonoBehaviour>();
            foreach (MonoBehaviour script in scripts)
            {
                if (script != null)
                    script.enabled = false;
            }

            Camera[] cameras = obj.GetComponentsInChildren<Camera>();
            foreach (Camera cam in cameras)
                cam.enabled = false;

            AudioSource[] audioSources = obj.GetComponentsInChildren<AudioSource>();
            foreach (AudioSource audio in audioSources)
                audio.enabled = false;
        }
    }

    private void SetupSceneCamera(Scene scene)
    {
        GameObject[] rootObjects = scene.GetRootGameObjects();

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

        if (mainCamera != null)
        {
            mainCamera.enabled = true;
            DisableMainSceneCamera();
        }
    }

    /// <summary>
    /// 返回主场景的 MainCamera。切换流程中直接使用该引用，避免 Camera.main 在
    /// 摄像头启用/禁用的同一帧返回 null。
    /// </summary>
    public Camera GetMainSceneCamera()
    {
        IPlayerRig rig = PlayerRigService.Active;
        if (rig != null && rig.ViewCamera != null)
        {
            mainSceneCamera = rig.ViewCamera;
            return mainSceneCamera;
        }

        if (mainSceneCamera != null)
            return mainSceneCamera;

        Scene mainScene = SceneManager.GetSceneByName(mainSceneName);
        if (!mainScene.IsValid())
            return null;

        foreach (GameObject obj in mainScene.GetRootGameObjects())
        {
            foreach (Camera cam in obj.GetComponentsInChildren<Camera>(true))
            {
                if (cam.CompareTag("MainCamera"))
                {
                    mainSceneCamera = cam;
                    return cam;
                }
            }
        }

        return null;
    }

    private void DisableMainSceneCamera()
    {
        Camera cam = GetMainSceneCamera();
        if (cam != null)
            cam.enabled = false;
    }

    /// <summary>
    /// 叠加场景激活后只保留一套全局单例组件：EventSystem 用主场景的，
    /// AudioListener 用子场景的（存在时），避免每帧重复告警。
    /// </summary>
    private void SyncAdditiveSceneComponents(string subSceneName)
    {
        Scene subScene = SceneManager.GetSceneByName(subSceneName);
        Scene mainScene = SceneManager.GetSceneByName(mainSceneName);

        SetComponentsEnabled<EventSystem>(subScene, false);
        SetComponentsEnabled<EventSystem>(mainScene, true);
        SetComponentsEnabled<AudioListener>(mainScene, !HasEnabledComponent<AudioListener>(subScene));
    }

    private void RestoreMainSceneComponents()
    {
        Scene mainScene = SceneManager.GetSceneByName(mainSceneName);
        SetComponentsEnabled<AudioListener>(mainScene, true);
        SetComponentsEnabled<EventSystem>(mainScene, true);
    }

    private static bool HasEnabledComponent<T>(Scene scene) where T : Behaviour
    {
        if (!scene.IsValid())
            return false;

        foreach (GameObject obj in scene.GetRootGameObjects())
        {
            foreach (T component in obj.GetComponentsInChildren<T>(true))
            {
                if (component.enabled)
                    return true;
            }
        }

        return false;
    }

    private static void SetComponentsEnabled<T>(Scene scene, bool enabled) where T : Behaviour
    {
        if (!scene.IsValid())
            return;

        foreach (GameObject obj in scene.GetRootGameObjects())
        {
            foreach (T component in obj.GetComponentsInChildren<T>(true))
                component.enabled = enabled;
        }
    }

    private void EnableMainSceneCamera()
    {
        Camera cam = GetMainSceneCamera();
        if (cam != null)
            cam.enabled = true;

        if (debugLogs)
            Debug.Log("[SceneFlow] 已启用主场景 MainCamera");
    }

    private void SaveMainScenePlayerState()
    {
        IPlayerRig rig = PlayerRigService.Active;
        if (rig != null && rig.Root != null)
        {
            savedPlayerPosition = rig.Root.position;
            savedPlayerRotation = rig.Root.rotation;
            hasSavedPlayerState = true;

            if (debugLogs)
                Debug.Log($"[SceneFlow] 已保存玩家状态: 位置={savedPlayerPosition}, 旋转={savedPlayerRotation}");

            return;
        }

        Scene mainScene = SceneManager.GetSceneByName(mainSceneName);
        if (!mainScene.IsValid())
        {
            if (debugLogs)
                Debug.LogWarning("主场景无效，无法保存玩家状态");

            return;
        }

        GameObject[] rootObjects = mainScene.GetRootGameObjects();
        foreach (GameObject obj in rootObjects)
        {
            PlayerControl player = obj.GetComponentInChildren<PlayerControl>();
            if (player == null)
                continue;

            savedPlayerPosition = player.transform.position;
            savedPlayerRotation = player.transform.rotation;
            hasSavedPlayerState = true;

            if (debugLogs)
                Debug.Log($"[SceneFlow] 已保存玩家状态: 位置={savedPlayerPosition}, 旋转={savedPlayerRotation}");

            return;
        }

        if (debugLogs)
            Debug.LogWarning("未在主场景中找到 PlayerControl");
    }

    private PlayerControl FindPlayerControlInScene(Scene targetScene)
    {
        if (!targetScene.IsValid())
            return null;

        GameObject[] rootObjects = targetScene.GetRootGameObjects();
        foreach (GameObject obj in rootObjects)
        {
            PlayerControl player = obj.GetComponentInChildren<PlayerControl>();
            if (player != null)
                return player;
        }

        return null;
    }

    private void ClearSubSceneLighting(string sceneName)
    {
        // 御马场景使用自身的旧版光照，由相机上的 YuSceneRendering 隔离主场景灯光。
        if (sceneName == SceneNames.YU) return;
        Scene scene = SceneManager.GetSceneByName(sceneName);
        if (!scene.IsValid())
            return;

        GameObject[] rootObjects = scene.GetRootGameObjects();
        foreach (GameObject obj in rootObjects)
        {
            Light[] lights = obj.GetComponentsInChildren<Light>(true);
            foreach (Light light in lights)
                light.enabled = false;
        }

        DynamicGI.UpdateEnvironment();

        if (debugLogs)
            Debug.Log($"[SceneFlow] 已清除子场景 {sceneName} 的光照影响");
    }

    private void RestoreMainSceneLightingState()
    {
        DynamicGI.UpdateEnvironment();

        if (debugLogs)
            Debug.Log("[SceneFlow] 已刷新主场景光照");
    }

    private void RestoreMainScenePlayerState()
    {
        IPlayerRig rig = PlayerRigService.Active;
        if (rig != null && rig.Root != null)
        {
            if (hasSavedPlayerState)
                rig.SetPose(savedPlayerPosition, savedPlayerRotation);

            rig.ForceReset();

            PlayerCameraController camCtrl = rig.ViewCamera != null
                ? rig.ViewCamera.GetComponent<PlayerCameraController>()
                : null;
            if (camCtrl != null)
            {
                camCtrl.enabled = true;
                camCtrl.ForceReset(true);
            }

            if (debugLogs)
                Debug.Log("[SceneFlow] 玩家和相机状态已恢复");

            return;
        }

        Scene mainScene = SceneManager.GetSceneByName(mainSceneName);
        if (!mainScene.IsValid())
        {
            if (debugLogs)
                Debug.LogWarning("主场景无效，无法恢复 Player 状态");

            return;
        }

        GameObject[] rootObjects = mainScene.GetRootGameObjects();
        bool playerRestored = false;
        bool cameraRestored = false;

        foreach (GameObject obj in rootObjects)
        {
            if (!playerRestored)
            {
                PlayerControl player = obj.GetComponentInChildren<PlayerControl>();
                if (player != null)
                {
                    if (hasSavedPlayerState)
                    {
                        player.transform.position = savedPlayerPosition;
                        player.transform.rotation = savedPlayerRotation;
                    }

                    player.gameObject.SetActive(true);
                    player.enabled = true;
                    player.RefreshCameraReference();
                    playerRestored = true;
                }
            }

            if (!cameraRestored)
            {
                PlayerCameraController camCtrl = obj.GetComponentInChildren<PlayerCameraController>();
                if (camCtrl != null)
                {
                    if (hasSavedPlayerState)
                    {
                        PlayerControl player = FindPlayerControlInScene(mainScene);
                        if (player != null)
                        {
                            player.transform.position = savedPlayerPosition;
                            player.transform.rotation = savedPlayerRotation;
                        }
                    }

                    camCtrl.enabled = true;
                    camCtrl.ForceReset(true);
                    cameraRestored = true;
                }
            }

            if (playerRestored && cameraRestored)
                break;
        }

        if (debugLogs)
        {
            if (!playerRestored)
                Debug.LogWarning("未在主场景中找到 PlayerControl");

            if (!cameraRestored)
                Debug.LogWarning("未在主场景中找到 CameraController");

            if (playerRestored && cameraRestored)
                Debug.Log("[SceneFlow] 玩家和相机状态已恢复");
        }
    }

    private void ShowLoadingScreen()
    {
        if (loadingScreenPrefab == null)
            return;

        if (loadingScreenInstance == null)
        {
            loadingScreenInstance = Instantiate(loadingScreenPrefab);
            DontDestroyOnLoad(loadingScreenInstance);
        }

        loadingScreenInstance.SetActive(true);
    }

    private void HideLoadingScreen()
    {
        if (loadingScreenInstance != null)
            loadingScreenInstance.SetActive(false);
    }
}
