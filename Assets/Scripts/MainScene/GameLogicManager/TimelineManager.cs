using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

/// <summary>
/// Timeline过场动画管理器 - 统一管理所有Timeline的播放
/// </summary>
public class TimelineManager : MonoBehaviour
{
    public static TimelineManager Instance { get; private set; }

    [Header("Timeline 注册")]
    [SerializeField] private List<TimelineRegistration> timelineRegistrations = new List<TimelineRegistration>();

    [Header("设置")]
    [SerializeField] private bool autoFindTimelines = true;  // 是否自动查找场景中的Timeline
    [SerializeField] private bool logTimelineEvents = true;

    // Timeline字典（ID -> Director）
    private Dictionary<string, PlayableDirector> timelineDict = new Dictionary<string, PlayableDirector>();
    // 配置字典（ID -> Config）
    private Dictionary<string, TimelineConfig> configDict = new Dictionary<string, TimelineConfig>();

    // 当前播放状态
    private PlayableDirector currentlyPlaying;
    private string currentTimelineId;
    private bool isPlaying = false;

    // ========== 事件定义 ==========
    public static event Action<string> OnTimelineStarted;          // Timeline开始播放
    public static event Action<string> OnTimelineFinished;         // Timeline播放完成
    public static event Action<string, float> OnTimelineProgress; // Timeline播放进度
    public static event Action<string> OnTimelineInterrupted;     // Timeline被中断

    // ========== 配置数据结构 ==========

    [System.Serializable]
    public class TimelineRegistration
    {
        public string timelineId;      // Timeline唯一标识
        public PlayableDirector director;  // Timeline组件
        public TimelineConfig config;  // 配置
    }

    /// <summary>Timeline配置（可在Inspector中配置播放行为）</summary>
    [Serializable]
    public class TimelineConfig
    {
        public bool autoStart = false;
        public bool loop = false;
        public bool interruptible = true;
        public float fadeDuration = 0.5f;
        public List<TimelineSignal> signals;
        public List<TimelineAction> onStartActions;
        public List<TimelineAction> onFinishActions;
        public List<TimelineAction> onInterruptActions;

        public TimelineConfig()
        {
            signals = new List<TimelineSignal>();
            onStartActions = new List<TimelineAction>();
            onFinishActions = new List<TimelineAction>();
            onInterruptActions = new List<TimelineAction>();
        }
    }

    /// <summary>Timeline信号点（特定时间触发事件）</summary>
    [System.Serializable]
    public class TimelineSignal
    {
        public double time;      // 触发时间
        public string signalId;  // 信号ID
    }

    /// <summary>Timeline执行的动作</summary>
    [System.Serializable]
    public class TimelineAction
    {
        public enum ActionType
        {
            SetFlag,           // 设置Flag
            AdvanceAct,        // 推进章节
            TriggerEvent,      // 触发事件
            LoadScene,         // 加载场景
            UnloadScene,       // 卸载场景
            PlayAnotherTimeline, // 播放另一个Timeline
            CallMethod         // 调用方法
        }

        public ActionType type;  // 动作类型
        public string target;    // 目标（如Flag名）
        public string value;    // 值
        public float delay;     // 延迟执行时间
    }

    // ========== 属性 ==========

    public bool IsPlaying => isPlaying;
    public string CurrentTimelineId => currentTimelineId;

    // ========== 生命周期 ==========

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Initialize();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Initialize()
    {
        timelineDict.Clear();
        configDict.Clear();

        // 手动注册
        foreach (var registration in timelineRegistrations)
        {
            if (registration.director != null && !string.IsNullOrEmpty(registration.timelineId))
            {
                RegisterTimeline(registration.timelineId, registration.director, registration.config);
            }
        }

        // 自动查找
        if (autoFindTimelines)
        {
            AutoFindTimelines();
        }

        SceneManager.sceneLoaded += OnSceneLoaded;
        Log("TimelineManager 初始化完成，已注册 " + timelineDict.Count + " 个Timeline");
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // 场景加载后重新查找Timeline
        if (autoFindTimelines)
        {
            AutoFindTimelines();
        }
    }

    /// <summary>自动查找场景中所有PlayableDirector并注册</summary>
    private void AutoFindTimelines()
    {
        PlayableDirector[] directors = FindObjectsOfType<PlayableDirector>();
        foreach (var director in directors)
        {
            string id = director.gameObject.name;

            TimelineConfig config = director.GetComponent<TimelineConfig>();
            if (config == null)
            {
                config = new TimelineConfig();
            }

            if (!timelineDict.ContainsKey(id))
            {
                RegisterTimeline(id, director, config);
            }
        }
    }

    // ========== 注册与管理 ==========

    /// <summary>注册一个Timeline</summary>
    public void RegisterTimeline(string timelineId, PlayableDirector director, TimelineConfig config = null)
    {
        if (director == null)
        {
            Debug.LogWarning($"[Timeline] 无法注册Timeline: {timelineId}, director为空");
            return;
        }

        timelineDict[timelineId] = director;

        // 关联配置
        if (config != null)
        {
            configDict[timelineId] = config;
        }
        else if (!configDict.ContainsKey(timelineId))
        {
            configDict[timelineId] = new TimelineConfig();
        }

        // 订阅停止事件
        director.stopped += OnDirectorStopped;

        Log($"已注册 Timeline: {timelineId}");
    }

    /// <summary>注销一个Timeline</summary>
    public void UnregisterTimeline(string timelineId)
    {
        if (timelineDict.TryGetValue(timelineId, out PlayableDirector director))
        {
            director.stopped -= OnDirectorStopped;
            timelineDict.Remove(timelineId);
            configDict.Remove(timelineId);
            Log($"已注销 Timeline: {timelineId}");
        }
    }

    // ========== 播放控制 ==========

    /// <summary>播放Timeline（同步方式）</summary>
    public bool Play(string timelineId, Action onComplete = null)
    {
        if (!timelineDict.TryGetValue(timelineId, out PlayableDirector director))
        {
            Debug.LogWarning($"[Timeline] Timeline未找到: {timelineId}");
            return false;
        }

        // 处理正在播放的情况
        if (isPlaying && currentlyPlaying != null)
        {
            TimelineConfig currentConfig = configDict.ContainsKey(currentTimelineId)
                ? configDict[currentTimelineId] : null;

            // 如果当前不可中断，则忽略
            if (currentConfig != null && !currentConfig.interruptible)
            {
                Log("当前Timeline不可中断");
                return false;
            }

            // 中断当前Timeline
            Log("中断当前Timeline: " + currentTimelineId);
            currentlyPlaying.Stop();
            OnTimelineInterrupted?.Invoke(currentTimelineId);
            ExecuteActions(GetConfig(currentTimelineId)?.onInterruptActions);
        }

        // 开始播放新Timeline
        currentTimelineId = timelineId;
        currentlyPlaying = director;
        isPlaying = true;

        // 执行开始动作
        ExecuteActions(GetConfig(timelineId)?.onStartActions);

        // 播放
        director.Play();
        OnTimelineStarted?.Invoke(timelineId);
        Log("开始播放 Timeline: " + timelineId);

        // 注册完成回调
        if (onComplete != null)
        {
            StartCoroutine(WaitForTimelineComplete(timelineId, onComplete));
        }

        return true;
    }

    /// <summary>停止Timeline</summary>
    public bool Stop(string timelineId)
    {
        if (!timelineDict.TryGetValue(timelineId, out PlayableDirector director))
            return false;

        director.Stop();
        OnTimelineFinished?.Invoke(timelineId);
        return true;
    }

    /// <summary>暂停Timeline</summary>
    public bool Pause(string timelineId)
    {
        if (!timelineDict.TryGetValue(timelineId, out PlayableDirector director))
            return false;

        director.Pause();
        return true;
    }

    /// <summary>恢复Timeline</summary>
    public bool Resume(string timelineId)
    {
        if (!timelineDict.TryGetValue(timelineId, out PlayableDirector director))
            return false;

        director.Resume();
        return true;
    }

    /// <summary>停止所有Timeline</summary>
    public void StopAll()
    {
        foreach (var kvp in timelineDict)
        {
            if (kvp.Value.playableGraph.IsPlaying())
            {
                kvp.Value.Stop();
            }
        }

        isPlaying = false;
        currentlyPlaying = null;
        currentTimelineId = null;
    }

    // ========== 查询 ==========

    public float GetTimelineDuration(string timelineId)
    {
        if (timelineDict.TryGetValue(timelineId, out PlayableDirector director))
            return (float)director.duration;
        return 0f;
    }

    public float GetCurrentProgress()
    {
        if (currentlyPlaying == null) return 0f;

        double currentTime = currentlyPlaying.time;
        double duration = currentlyPlaying.duration;

        if (duration <= 0) return 0f;

        return (float)(currentTime / duration);
    }

    public TimelineConfig GetConfig(string timelineId)
    {
        return configDict.ContainsKey(timelineId) ? configDict[timelineId] : null;
    }

    public bool HasTimeline(string timelineId)
    {
        return timelineDict.ContainsKey(timelineId);
    }

    public List<string> GetAllTimelineIds()
    {
        return new List<string>(timelineDict.Keys);
    }

    // ========== 回调处理 ==========

    /// <summary>Director停止时的回调</summary>
    private void OnDirectorStopped(PlayableDirector director)
    {
        if (director == currentlyPlaying)
        {
            string finishedId = currentTimelineId;

            isPlaying = false;
            currentlyPlaying = null;
            currentTimelineId = null;

            OnTimelineFinished?.Invoke(finishedId);
            ExecuteActions(GetConfig(finishedId)?.onFinishActions);

            Log("Timeline播放完成: " + finishedId);
        }
    }

    /// <summary>等待Timeline播放完成</summary>
    private System.Collections.IEnumerator WaitForTimelineComplete(string timelineId, Action callback)
    {
        while (isPlaying && currentTimelineId == timelineId)
        {
            yield return null;
        }

        callback?.Invoke();
    }

    // ========== 动作执行 ==========

    /// <summary>执行动作列表</summary>
    public void ExecuteActions(List<TimelineAction> actions)
    {
        if (actions == null) return;

        foreach (var action in actions)
        {
            if (action.delay > 0)
                StartCoroutine(ExecuteActionWithDelay(action, action.delay));
            else
                ExecuteAction(action);
        }
    }

    private System.Collections.IEnumerator ExecuteActionWithDelay(TimelineAction action, float delay)
    {
        yield return new WaitForSeconds(delay);
        ExecuteAction(action);
    }

    /// <summary>执行单个动作</summary>
    private void ExecuteAction(TimelineAction action)
    {
        if (StoryProgressionManager.Instance == null)
        {
            Debug.LogWarning("[Timeline] StoryProgressionManager未找到");
            return;
        }

        switch (action.type)
        {
            case TimelineAction.ActionType.SetFlag:
                bool boolValue = action.value.Equals("true", StringComparison.OrdinalIgnoreCase);
                StoryProgressionManager.Instance.SetFlag(action.target, boolValue);
                break;

            case TimelineAction.ActionType.AdvanceAct:
                if (int.TryParse(action.value, out int act))
                    StoryProgressionManager.Instance.AdvanceToAct(act);
                break;

            case TimelineAction.ActionType.TriggerEvent:
                StoryProgressionManager.Instance.TriggerEvent(action.target);
                break;

            case TimelineAction.ActionType.LoadScene:
                if (OptimizedSceneManager.Instance != null)
                    OptimizedSceneManager.Instance.LoadSubScene(action.target);
                else
                    SceneManager.LoadScene(action.target, LoadSceneMode.Additive);
                break;

            case TimelineAction.ActionType.UnloadScene:
                if (OptimizedSceneManager.Instance != null)
                    OptimizedSceneManager.Instance.ReturnToMainScene();
                else
                    SceneManager.UnloadSceneAsync(action.target);
                break;

            case TimelineAction.ActionType.PlayAnotherTimeline:
                Play(action.target);
                break;
        }

        Log($"执行Action: {action.type} -> {action.target} = {action.value}");
    }

    // ========== 日志 ==========

    private void Log(string message)
    {
        if (logTimelineEvents)
        {
            Debug.Log($"[Timeline] {message}");
        }
    }
}
