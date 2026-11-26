using System.Collections.Generic;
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

    private bool isGameActive = false;
    private readonly HashSet<PlayerControlSource> pauseSources = new HashSet<PlayerControlSource>();

    public bool IsGameActive => isGameActive;
    public bool IsPaused => pauseSources.Count > 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ConfigureFrameRate()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 120;
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(transform.root.gameObject);
            PlayerControlGate.Acquire(
                PlayerControlSource.GameFlow,
                PlayerControlChannel.Move | PlayerControlChannel.Look | PlayerControlChannel.Interact);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start() => Initialize();

    private void OnDestroy()
    {
        if (Instance != this)
            return;

        Instance = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        PlayerControlGate.Release(PlayerControlSource.GameFlow);
        ResetTimeScale();
    }

    private void Initialize()
    {
        if (autoSubscribeToSceneEvents)
            SceneManager.sceneLoaded += OnSceneLoaded;

        isGameActive = false;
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
        PlayerControlGate.Release(PlayerControlSource.GameFlow);
        Log("游戏已开始");
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        string sceneRole = scene.name == mainSceneName ? "主场景" : "其他场景";
        Log($"{sceneRole}加载完成: {scene.name}, 模式: {mode}");
    }

    public void EndGame()
    {
        if (!isGameActive) return;
        ResetTimeScale();
        isGameActive = false;
        PlayerControlGate.Acquire(PlayerControlSource.GameFlow,
            PlayerControlChannel.Move | PlayerControlChannel.Look | PlayerControlChannel.Interact);
    }

    /// <summary>
    /// 暂停游戏
    /// </summary>
    public void PauseGame(PlayerControlSource source = PlayerControlSource.GamePause)
    {
        if (!pauseSources.Add(source)) return;
        PlayerControlGate.Acquire(
            source,
            PlayerControlChannel.Gameplay);
        Time.timeScale = 0f;
        Log("游戏已暂停");
    }

    /// <summary>
    /// 恢复游戏
    /// </summary>
    public void ResumeGame(PlayerControlSource source = PlayerControlSource.GamePause)
    {
        if (!pauseSources.Remove(source)) return;
        Time.timeScale = IsPaused ? 0f : 1f;
        PlayerControlGate.Release(source);
        Log("游戏已恢复");
    }

    /// <summary>
    /// 强制恢复时间缩放，供场景返回/重置等流程使用。
    /// </summary>
    public void ResetTimeScale()
    {
        foreach (PlayerControlSource source in pauseSources)
            PlayerControlGate.Release(source);
        pauseSources.Clear();
        Time.timeScale = 1f;
    }

    private void Log(string message)
    {
        if (logFlowEvents)
            Debug.Log($"[GameFlow] {message}");
    }
}
