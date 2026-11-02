using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 游戏流程管理器 - 协调整个游戏的主流程
/// 职责：游戏开始/暂停/恢复、场景加载协调
/// </summary>
public class GameFlowManager : MonoBehaviour
{
    public static GameFlowManager Instance { get; private set; }

    [Header("场景配置")]
    [SerializeField] private string mainSceneName = SceneNames.MAIN;
    [SerializeField] private bool autoSubscribeToSceneEvents = true;

    [Header("调试")]
    [SerializeField] private bool logFlowEvents = true;

    public static event Action OnGameStarted;
    public static event Action OnGamePaused;
    public static event Action OnGameResumed;
    public static event Action OnGameReset;

    private bool isGameActive = false;
    private bool isPaused = false;

    public bool IsGameActive => isGameActive;
    public bool IsPaused => isPaused;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }

        PlayerControl.iscanplay = false;
    }

    private void Start() => Initialize();

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Initialize()
    {
        if (autoSubscribeToSceneEvents)
            SceneManager.sceneLoaded += OnSceneLoaded;

        isGameActive = false;
        OnGameStarted?.Invoke();
        Log("游戏流程初始化完成");
    }

    /// <summary>
    /// 开始游戏 - 启用玩家控制
    /// </summary>
    public void StartGame()
    {
        if (isGameActive)
        {
            Log("游戏已经开始，无需重复启动");
            return;
        }

        isGameActive = true;
        EnablePlayerControl();
        Log("游戏已开始");
    }

    private void EnablePlayerControl()
    {
        PlayerControl.iscanplay = true;
        Log("玩家控制已启用");
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        string sceneRole = scene.name == mainSceneName ? "主场景" : "其他场景";
        Log($"{sceneRole}加载完成: {scene.name}, 模式: {mode}");
    }

    /// <summary>
    /// 暂停游戏
    /// </summary>
    public void PauseGame()
    {
        if (isPaused) return;
        isPaused = true;
        Time.timeScale = 0f;
        OnGamePaused?.Invoke();
        Log("游戏已暂停");
    }

    /// <summary>
    /// 恢复游戏
    /// </summary>
    public void ResumeGame()
    {
        if (!isPaused) return;
        isPaused = false;
        Time.timeScale = 1f;
        OnGameResumed?.Invoke();
        Log("游戏已恢复");
    }

    /// <summary>
    /// 强制恢复时间缩放，供场景返回/重置等流程使用。
    /// </summary>
    public void ResetTimeScale()
    {
        if (isPaused)
        {
            ResumeGame();
            return;
        }

        Time.timeScale = 1f;
    }

    /// <summary>
    /// 重置游戏流程
    /// </summary>
    public void ResetGame()
    {
        isGameActive = false;
        isPaused = false;
        Time.timeScale = 1f;

        PlayerControl.iscanplay = false;

        OnGameReset?.Invoke();
        Log("游戏流程已重置");
    }

    private void Log(string message)
    {
        if (logFlowEvents)
            Debug.Log($"[GameFlow] {message}");
    }
}
