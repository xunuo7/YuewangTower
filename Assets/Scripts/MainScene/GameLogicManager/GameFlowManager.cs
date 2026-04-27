using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 游戏流程管理器 - 协调整个游戏的主流程
/// 负责：开场动画 → 主场景流程控制 → 场景切换协调
/// </summary>
public class GameFlowManager : MonoBehaviour
{
    public static GameFlowManager Instance { get; private set; }

    [Header("开场动画配置")]
    [SerializeField] private string introCutsceneId = TimelineIds.INTRO;
    [SerializeField] private bool playIntroOnStart = true;
    [SerializeField] private float introDelay = 1f;

    [Header("场景配置")]
    [SerializeField] private string mainSceneName = SceneNames.MAIN;
    [SerializeField] private bool autoSubscribeToSceneEvents = true;

    [Header("流程配置")]
    [SerializeField] private bool enableStoryIntegration = true;
    [SerializeField] private int startAct = 1;

    [Header("调试")]
    [SerializeField] private bool logFlowEvents = true;

    public static event Action OnGameStarted;
    public static event Action OnIntroFinished;
    public static event Action OnGameFlowReady;
    public static event Action OnGamePaused;
    public static event Action OnGameResumed;

    private bool hasPlayedIntro = false;
    private bool isFlowActive = false;
    private bool isPaused = false;

    public bool HasPlayedIntro => hasPlayedIntro;
    public bool IsFlowActive => isFlowActive;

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

        if (enableStoryIntegration && StoryProgressionManager.Instance != null)
            StoryProgressionManager.Instance.AdvanceToAct(startAct);

        if (playIntroOnStart && !hasPlayedIntro)
            StartCoroutine(PlayIntroDelayed());
        else
        {
            isFlowActive = true;
            OnGameFlowReady?.Invoke();
        }

        OnGameStarted?.Invoke();
        Log("游戏流程初始化完成");
    }

    private IEnumerator PlayIntroDelayed()
    {
        yield return new WaitForSeconds(introDelay);
        PlayIntro();
    }

    public void PlayIntro()
    {
        if (hasPlayedIntro)
        {
            Log("开场动画已播放，跳过");
            return;
        }

        if (TimelineManager.Instance != null && TimelineManager.Instance.HasTimeline(introCutsceneId))
        {
            Log("播放开场动画: " + introCutsceneId);
            TimelineManager.OnTimelineFinished += OnIntroTimelineFinished;
            TimelineManager.Instance.Play(introCutsceneId);
        }
        else
        {
            Log("未找到开场Timeline，直接完成");
            CompleteIntro();
        }
    }

    private void OnIntroTimelineFinished(string timelineId)
    {
        if (timelineId == introCutsceneId)
        {
            TimelineManager.OnTimelineFinished -= OnIntroTimelineFinished;
            CompleteIntro();
        }
    }

    private void CompleteIntro()
    {
        hasPlayedIntro = true;
        isFlowActive = true;

        if (enableStoryIntegration && StoryProgressionManager.Instance != null)
            StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.INTRO_PLAYED, true);

        OnIntroFinished?.Invoke();
        OnGameFlowReady?.Invoke();
        Log("开场动画流程完成，游戏流程已就绪");
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Log($"场景加载完成: {scene.name}, 模式: {mode}");

        if (scene.name == mainSceneName && !hasPlayedIntro && playIntroOnStart)
            StartCoroutine(PlayIntroDelayed());
    }

    public void PauseFlow()
    {
        if (isPaused) return;
        isPaused = true;
        Time.timeScale = 0f;
        OnGamePaused?.Invoke();
        Log("游戏流程已暂停");
    }

    public void ResumeFlow()
    {
        if (!isPaused) return;
        isPaused = false;
        Time.timeScale = 1f;
        OnGameResumed?.Invoke();
        Log("游戏流程已恢复");
    }

    public void ResetFlow()
    {
        hasPlayedIntro = false;
        isFlowActive = false;
        isPaused = false;

        if (StoryProgressionManager.Instance != null)
        {
            StoryProgressionManager.Instance.ResetAllFlags();
            StoryProgressionManager.Instance.AdvanceToAct(startAct);
        }

        Log("游戏流程已重置");
    }

    public void ReplayIntro()
    {
        hasPlayedIntro = false;
        PlayIntro();
    }

    public bool IsGameReady() => isFlowActive && !isPaused;

    public string GetCurrentState()
    {
        if (isPaused) return "Paused";
        if (!isFlowActive) return "Initializing";
        if (!hasPlayedIntro) return "IntroPlaying";
        return "Playing";
    }

    private void Log(string message)
    {
        if (logFlowEvents)
            Debug.Log($"[GameFlow] {message}");
    }

    [ContextMenu("重播开场动画")]
    public void TestReplayIntro() => ReplayIntro();

    [ContextMenu("重置游戏流程")]
    public void TestResetFlow() => ResetFlow();

    [ContextMenu("显示当前状态")]
    public void TestShowState()
    {
        Debug.Log($"[GameFlow] 当前状态: {GetCurrentState()}, 已播放开场: {hasPlayedIntro}, 流程激活: {isFlowActive}");
    }
}
