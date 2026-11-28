using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 剧情进度管理器 - 统一管理游戏中的剧情进度、Flag和事件
/// </summary>
public class StoryProgressionManager : MonoBehaviour
{
    public static StoryProgressionManager Instance { get; private set; }

    [Header("剧情配置")]
    [SerializeField] private StoryConfig storyConfig;

    // 运行时Flag存储（字典用于快速访问）
    private Dictionary<string, bool> flagDict = new Dictionary<string, bool>();
    // 进度值存储（如任务完成次数等）
    private Dictionary<string, int> progressDict = new Dictionary<string, int>();

    // ========== 事件定义 ==========
    public static event Action<string, bool> OnFlagChanged;    // Flag变化时触发
    public static event Action<int> OnActChanged;              // Act变化时触发
    public static event Action<string> OnStoryEventTriggered; // 事件触发时触发
    public static event Action OnProgressChanged;

    private int currentAct = 1;

    public int CurrentAct => currentAct;
    public IReadOnlyList<StoryConfig.Act> Acts =>
        storyConfig != null ? storyConfig.acts : Array.Empty<StoryConfig.Act>();
    public IReadOnlyList<StoryObjective> Objectives =>
        storyConfig != null ? storyConfig.objectives : Array.Empty<StoryObjective>();

    public (StoryObjective main, StoryObjective side) GetTrackedObjectives()
    {
        StoryObjective main = null, side = null;
        foreach (var objective in Objectives)
        {
            if (objective.IsCompleted || !objective.IsAvailable) continue;
            if (objective.optional) side ??= objective;
            else main ??= objective;
            if (main != null && side != null) break;
        }
        return (main, side);
    }

    private void Awake()
    {
        // 单例模式
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(transform.root.gameObject);  // 场景切换时不销毁
            Initialize();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Initialize()
    {
        flagDict.Clear();
        progressDict.Clear();
        currentAct = 1;

        // 从配置初始化
        if (storyConfig != null)
        {
            currentAct = storyConfig.startAct;
            foreach (var flag in storyConfig.initialFlags)
            {
                SetFlagInternal(flag.key, flag.value);
            }
        }

        Debug.Log("[Story] StoryProgressionManager 初始化完成，当前Act: " + currentAct);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public StoryProgressSnapshot CaptureSnapshot()
    {
        var snapshot = new StoryProgressSnapshot { act = currentAct };
        foreach (var item in flagDict)
            snapshot.flags.Add(new StoryProgressSnapshot.FlagValue { key = item.Key, value = item.Value });
        foreach (var item in progressDict)
            snapshot.progress.Add(new StoryProgressSnapshot.ProgressValue { key = item.Key, value = item.Value });
        return snapshot;
    }

    // 存档在读取入口校验；恢复只刷新状态，不重播 Flag 触发器或剧情事件。
    public void RestoreSnapshot(StoryProgressSnapshot snapshot)
    {
        flagDict.Clear();
        progressDict.Clear();
        currentAct = snapshot.act;
        foreach (var flag in snapshot.flags) flagDict.Add(flag.key, flag.value);
        foreach (var progress in snapshot.progress) progressDict.Add(progress.key, progress.value);
        OnProgressChanged?.Invoke();
    }

    public void ResetProgress()
    {
        Initialize();
        OnProgressChanged?.Invoke();
    }

    // ========== 公共API ==========

    /// <summary>设置Flag（触发事件通知）</summary>
    public void SetFlag(string key, bool value)
    {
        if (SetFlagInternal(key, value))
        {
            OnFlagChanged?.Invoke(key, value);
            UpdateActFromConditions();
            OnProgressChanged?.Invoke();
        }
    }

    public void CommitDialogueFlags(IReadOnlyList<StoryFlagChange> completion, IReadOnlyList<StoryFlagChange> choices)
    {
        var updates = new Dictionary<string, bool>();
        if (completion != null)
            foreach (var change in completion) updates[change.key] = change.value;
        foreach (var choice in choices) updates[choice.key] = choice.value;

        var changed = new List<KeyValuePair<string, bool>>();
        foreach (var update in updates)
            if (SetFlagInternal(update.Key, update.Value)) changed.Add(update);
        if (changed.Count == 0) return;

        UpdateActFromConditions();
        foreach (var update in changed) OnFlagChanged?.Invoke(update.Key, update.Value);
        OnProgressChanged?.Invoke();
    }

    /// <summary>内部设置Flag（不触发事件）</summary>
    private bool SetFlagInternal(string key, bool value)
    {
        bool isNew = !flagDict.ContainsKey(key);
        bool changed = isNew || flagDict[key] != value;

        flagDict[key] = value;

        if (changed)
            Debug.Log($"[Story] Flag设置: {key} = {value}");

        return changed;
    }

    /// <summary>获取Flag值</summary>
    public bool GetFlag(string key)
    {
        return flagDict.ContainsKey(key) && flagDict[key];
    }

    /// <summary>获取进度值</summary>
    public int GetProgress(string key)
    {
        return progressDict.ContainsKey(key) ? progressDict[key] : 0;
    }

    /// <summary>设置进度值</summary>
    public void SetProgress(string key, int value)
    {
        if (progressDict.TryGetValue(key, out int previous) && previous == value) return;
        progressDict[key] = value;
        Debug.Log($"[Story] Progress设置: {key} = {value}");
        UpdateActFromConditions();
        OnProgressChanged?.Invoke();
    }

    /// <summary>增加进度值</summary>
    public void AddProgress(string key, int delta = 1)
    {
        int current = GetProgress(key);
        SetProgress(key, current + delta);
    }

    // ========== 章节管理 ==========

    private void UpdateActFromConditions()
    {
        if (storyConfig?.acts == null) return;
        int next = currentAct;
        foreach (var act in storyConfig.acts)
            if (act.actNumber > next && act.entryConditions != null && act.entryConditions.Count > 0 &&
                StoryConditionEvaluator.AreMet(act.entryConditions, true)) next = act.actNumber;
        if (next == currentAct) return;
        currentAct = next;
        OnActChanged?.Invoke(next);
    }

    /// <summary>推进到指定章节</summary>
    public void AdvanceToAct(int act)
    {
        if (act != currentAct)
        {
            currentAct = act;
            OnActChanged?.Invoke(currentAct);
            OnProgressChanged?.Invoke();
            Debug.Log($"[Story] 剧情推进至 Act {act}: {GetActName(act)}");
        }
    }

    public string GetActName(int act)
    {
        if (storyConfig != null && storyConfig.acts != null)
        {
            var actData = storyConfig.acts.Find(a => a.actNumber == act);
            if (actData != null)
                return actData.actName;
        }
        return $"Act {act}";
    }

    // ========== 事件系统 ==========

    /// <summary>触发一个事件（会被所有监听者接收）</summary>
    public void TriggerEvent(string eventId)
    {
        OnStoryEventTriggered?.Invoke(eventId);
        Debug.Log($"[Story] 事件触发: {eventId}");
    }

}
