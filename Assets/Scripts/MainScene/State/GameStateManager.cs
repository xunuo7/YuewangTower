using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;
using YuewangTower.Input;

public class NPCGameStateManager : MonoBehaviour
{
    public static NPCGameStateManager Instance;

    [System.Serializable]
    public class NPCSessionState
    {
        public string sceneName;
        public string npcID;
        public Vector3 playerPosition;
        public Quaternion playerRotation;
        public string npcObjectName;
        public CameraState cameraState = new CameraState();

        [System.Serializable]
        public class CameraState
        {
            public Vector3 position;
            public Quaternion rotation;
            public bool isControllerEnabled = true;
        }
    }

    [Header("场景设置")]
    public string miniGameSceneName = "MiniGameScene";
    public float stateRestoreDelay = 0.1f; // 状态恢复延迟

    [Header("调试设置")]
    [SerializeField] private bool debugLogs = true;
    [SerializeField] private bool autoRestoreOnReturn = true;

    // 状态变量
    private NPCSessionState currentNPCSession = null;
    private bool isReturningFromMiniGame = false;
    private bool isRestoringState = false;
    private bool sessionRestoreBlocked = false;

    #region 单例和初始化

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(transform.root.gameObject);
            Initialize();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Initialize()
    {
        // 加载保存的会话状态
        LoadSavedSession();

        // 订阅场景事件
        SubscribeToSceneEvents();

        DebugLog("NPCGameStateManager 初始化完成");
    }

    private void SubscribeToSceneEvents()
    {
        // 取消原有的Unity SceneManager订阅
        SceneManager.sceneLoaded -= OnUnitySceneLoaded;

        // 订阅OptimizedSceneManager事件
        if (OptimizedSceneManager.Instance != null)
        {
            OptimizedSceneManager.Instance.OnSceneLoaded += OnSceneLoaded;
            OptimizedSceneManager.Instance.OnSceneUnloaded += OnSceneUnloaded;
            OptimizedSceneManager.Instance.OnReturnedToMain += OnReturnedToMain;
            DebugLog("已订阅OptimizedSceneManager事件");
        }
        else
        {
            // 备用：订阅Unity SceneManager
            SceneManager.sceneLoaded += OnUnitySceneLoaded;
            DebugLog("OptimizedSceneManager未找到，使用Unity SceneManager事件");
        }
    }

    private void OnDisable()
    {
        if (!sessionRestoreBlocked)
            return;

        sessionRestoreBlocked = false;
        PlayerControlGate.Release(PlayerControlSource.SessionRestore);
    }

    private void OnDestroy()
    {
        if (sessionRestoreBlocked)
        {
            sessionRestoreBlocked = false;
            PlayerControlGate.Release(PlayerControlSource.SessionRestore);
        }

        // 取消订阅事件
        SceneManager.sceneLoaded -= OnUnitySceneLoaded;

        if (OptimizedSceneManager.Instance != null)
        {
            OptimizedSceneManager.Instance.OnSceneLoaded -= OnSceneLoaded;
            OptimizedSceneManager.Instance.OnSceneUnloaded -= OnSceneUnloaded;
            OptimizedSceneManager.Instance.OnReturnedToMain -= OnReturnedToMain;
        }
    }

    #endregion

    #region NPC会话管理

    public void SaveNPCSession(string npcID, GameObject dialogueUI = null, string npcObjectName = "")
    {
        if (string.IsNullOrEmpty(npcID)) return;

        DebugLog($"保存NPC会话: NPC={npcID}, 场景={SceneManager.GetActiveScene().name}");

        currentNPCSession = new NPCSessionState
        {
            sceneName = SceneManager.GetActiveScene().name,
            npcID = npcID,
            npcObjectName = npcObjectName
        };

        // 保存玩家位置
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            currentNPCSession.playerPosition = player.transform.position;
            currentNPCSession.playerRotation = player.transform.rotation;
            DebugLog($"保存玩家位置: {currentNPCSession.playerPosition}");
        }

        // 保存摄像机状态
        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            currentNPCSession.cameraState.position = mainCamera.transform.position;
            currentNPCSession.cameraState.rotation = mainCamera.transform.rotation;

            PlayerCameraController cameraController = mainCamera.GetComponent<PlayerCameraController>();
            if (cameraController != null)
            {
                currentNPCSession.cameraState.isControllerEnabled = cameraController.enabled;
            }
        }

        // 保存到PlayerPrefs
        SaveSessionToPlayerPrefs();
    }

    /// <summary>
    /// 加载小游戏场景 - 适配OptimizedSceneManager
    /// </summary>
    public void LoadMiniGame()
    {
        if (currentNPCSession == null)
        {
            DebugLogWarning("没有NPC会话可以保存，创建默认会话");
            currentNPCSession = new NPCSessionState
            {
                sceneName = SceneManager.GetActiveScene().name
            };
        }

        isReturningFromMiniGame = false;

        // 优先使用OptimizedSceneManager
        if (OptimizedSceneManager.Instance != null)
        {
            DebugLog($"通过OptimizedSceneManager加载小游戏: {miniGameSceneName}");
            OptimizedSceneManager.Instance.LoadSubScene(miniGameSceneName);
        }
        else
        {
            // 备用方案：使用原始场景加载
            DebugLog($"通过SceneManager加载小游戏: {miniGameSceneName}");
            SceneManager.LoadScene(miniGameSceneName);
        }
    }

    /// <summary>
    /// 从小游戏返回 - 适配OptimizedSceneManager
    /// </summary>
    public void ReturnFromMiniGame()
    {
        if (currentNPCSession != null)
        {
            DebugLog($"从小游戏返回: {currentNPCSession.sceneName}");
            isReturningFromMiniGame = true;

            // 优先使用OptimizedSceneManager返回
            if (OptimizedSceneManager.Instance != null)
            {
                OptimizedSceneManager.Instance.ReturnToMainScene();
            }
            else
            {
                // 备用方案
                SceneLog("通过SceneManager返回主场景");
                SceneManager.LoadScene(currentNPCSession.sceneName);
            }
        }
        else
        {
            DebugLogError("没有可恢复的NPC会话，返回主菜单");
            SceneManager.LoadScene(0);
        }
    }

    #endregion

    #region 场景事件处理

    /// <summary>
    /// OptimizedSceneManager场景加载事件
    /// </summary>
    private void OnSceneLoaded(string sceneName)
    {
        DebugLog($"子场景加载: {sceneName}");

        if (sceneName == miniGameSceneName)
        {
            // 小游戏场景加载
            isReturningFromMiniGame = false;
        }
    }

    /// <summary>
    /// OptimizedSceneManager场景卸载事件
    /// </summary>
    private void OnSceneUnloaded(string sceneName)
    {
        DebugLog($"子场景卸载: {sceneName}");
    }

    /// <summary>
    /// OptimizedSceneManager返回主场景事件
    /// </summary>
    private void OnReturnedToMain()
    {
        DebugLog("返回到主场景");

        if (isReturningFromMiniGame && autoRestoreOnReturn)
        {
            DebugLog("开始恢复NPC会话状态");
            StartCoroutine(RestoreNPCSessionState());
        }

        isReturningFromMiniGame = false;
    }

    /// <summary>
    /// Unity SceneManager场景加载事件（备用）
    /// </summary>
    private void OnUnitySceneLoaded(Scene scene, LoadSceneMode mode)
    {
        DebugLog($"Unity场景加载: {scene.name}, 模式={mode}");

        // 如果是从小游戏返回
        if (isReturningFromMiniGame && scene.name != miniGameSceneName)
        {
            DebugLog("从小游戏返回，开始恢复状态");

            if (autoRestoreOnReturn)
            {
                StartCoroutine(RestoreNPCSessionState());
            }
        }

        // 重置返回标志
        if (scene.name != miniGameSceneName)
        {
            isReturningFromMiniGame = false;
        }
    }

    #endregion

    #region 状态恢复

    /// <summary>
    /// 恢复NPC会话状态
    /// </summary>
    private IEnumerator RestoreNPCSessionState()
    {
        if (isRestoringState) yield break;
        if (currentNPCSession == null) yield break;

        isRestoringState = true;
        sessionRestoreBlocked = true;
        PlayerControlGate.Acquire(
            PlayerControlSource.SessionRestore,
            PlayerControlChannel.Move | PlayerControlChannel.Look);

        DebugLog("开始恢复NPC会话状态");

        // 等待场景完全加载
        yield return new WaitForSeconds(stateRestoreDelay);

        // 1. 恢复玩家位置
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            player.transform.position = currentNPCSession.playerPosition;
            player.transform.rotation = currentNPCSession.playerRotation;
            DebugLog($"恢复玩家位置: {currentNPCSession.playerPosition}");
        }

        // 2. 恢复摄像机状态
        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            // 恢复摄像机位置和旋转
            mainCamera.transform.position = currentNPCSession.cameraState.position;
            mainCamera.transform.rotation = currentNPCSession.cameraState.rotation;

            // 恢复摄像机控制器状态
            PlayerCameraController cameraController = mainCamera.GetComponent<PlayerCameraController>();
            if (cameraController != null)
            {
                cameraController.enabled = currentNPCSession.cameraState.isControllerEnabled;

                // 强制重置摄像机控制器
                if (cameraController.enabled)
                {
                    cameraController.ForceReset(true, true);
                }
            }

            DebugLog("摄像机状态已恢复");
        }

        // 3. 恢复玩家状态
        PlayerControl playerControl = FindFirstObjectByType<PlayerControl>();
        if (playerControl != null)
        {
            playerControl.ForceReset();
        }

        // 4. 恢复光标状态
        CursorController.SetUIMode(false);

        // 5. 关闭所有对话UI
        HideAllDialogueUI();

        // 6. 清理会话状态
        ClearNPCSession();

        sessionRestoreBlocked = false;
        PlayerControlGate.Release(PlayerControlSource.SessionRestore);
        isRestoringState = false;
        DebugLog("NPC会话状态恢复完成");
    }

    /// <summary>
    /// 关闭所有对话UI
    /// </summary>
    private void HideAllDialogueUI()
    {
        DebugLog("[关闭所有对话UI]");

        // 查找所有 DialoguesModern 组件
        DialoguesModern[] allDialoguesModern = FindObjectsByType<DialoguesModern>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID);
        foreach (DialoguesModern dialogue in allDialoguesModern)
        {
            if (dialogue.gameObject.activeSelf)
            {
                dialogue.gameObject.SetActive(false);
                DebugLog($"关闭对话UI: {dialogue.gameObject.name}");
            }
        }

        // 查找标签为"TestPanel"的对象
        GameObject[] dialoguePanels = GameObject.FindGameObjectsWithTag("TestPanel");
        foreach (GameObject panel in dialoguePanels)
        {
            if (panel.activeSelf)
            {
                panel.SetActive(false);
                DebugLog($"关闭对话面板: {panel.name}");
            }
        }

        // 查找名称包含"Dialogue"的对象
        GameObject[] dialogueObjects = GameObject.FindGameObjectsWithTag("Dialogue");
        foreach (GameObject obj in dialogueObjects)
        {
            if (obj.activeSelf)
            {
                obj.SetActive(false);
                DebugLog($"关闭对话对象: {obj.name}");
            }
        }
    }

    #endregion

    #region 数据持久化

    /// <summary>
    /// 保存会话到PlayerPrefs
    /// </summary>
    private void SaveSessionToPlayerPrefs()
    {
        if (currentNPCSession != null)
        {
            string sessionJson = JsonUtility.ToJson(currentNPCSession);
            PlayerPrefs.SetString("LastNPCSession", sessionJson);
            PlayerPrefs.Save();
            DebugLog("会话已保存到PlayerPrefs");
        }
    }

    /// <summary>
    /// 从PlayerPrefs加载保存的会话
    /// </summary>
    private void LoadSavedSession()
    {
        if (PlayerPrefs.HasKey("LastNPCSession"))
        {
            string sessionJson = PlayerPrefs.GetString("LastNPCSession");
            currentNPCSession = JsonUtility.FromJson<NPCSessionState>(sessionJson);
            DebugLog($"从PlayerPrefs加载会话: 场景={currentNPCSession.sceneName}, NPC={currentNPCSession.npcID}");
        }
        else
        {
            DebugLog("PlayerPrefs中没有保存的会话");
        }
    }

    #endregion

    #region 公共接口

    public bool HasActiveNPCSession()
    {
        return currentNPCSession != null;
    }

    public string GetCurrentSceneName()
    {
        return currentNPCSession?.sceneName;
    }

    public string GetCurrentNPCID()
    {
        return currentNPCSession?.npcID;
    }

    public NPCSessionState GetCurrentSession()
    {
        return currentNPCSession;
    }

    public void ClearNPCSession()
    {
        currentNPCSession = null;
        PlayerPrefs.DeleteKey("LastNPCSession");
        DebugLog("NPC会话已清除");
    }

    public bool IsReturningFromMiniGame()
    {
        return isReturningFromMiniGame;
    }

    public void ForceStateRestore()
    {
        if (!isRestoringState)
        {
            StartCoroutine(RestoreNPCSessionState());
        }
    }

    #endregion

    #region 调试工具

    public void PrintCurrentState()
    {
        if (currentNPCSession != null)
        {
            DebugLog($"当前NPC会话状态: 场景={currentNPCSession.sceneName}, NPC={currentNPCSession.npcID}");
        }
        else
        {
            DebugLog("当前没有NPC会话");
        }
    }

    private void DebugLog(string message)
    {
        if (debugLogs)
        {
            Debug.Log($"[NPCGameStateManager] {message}");
        }
    }

    private void DebugLogWarning(string message)
    {
        Debug.LogWarning($"[NPCGameStateManager] {message}");
    }

    private void DebugLogError(string message)
    {
        Debug.LogError($"[NPCGameStateManager] {message}");
    }

    private void SceneLog(string message)
    {
        Debug.Log($"[场景管理] {message}");
    }

#if UNITY_EDITOR
    [ContextMenu("打印当前状态")]
    private void PrintStateInEditor()
    {
        PrintCurrentState();
    }

    [ContextMenu("清除会话状态")]
    private void ClearSessionInEditor()
    {
        ClearNPCSession();
    }

    [ContextMenu("测试状态恢复")]
    private void TestStateRestoreInEditor()
    {
        ForceStateRestore();
    }
#endif

    #endregion
}
