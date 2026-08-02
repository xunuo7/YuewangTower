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

    [Header("运行时数据")]
    [SerializeField] private List<StoryFlag> runtimeFlags = new List<StoryFlag>();

    // 运行时Flag存储（字典用于快速访问）
    private Dictionary<string, bool> flagDict = new Dictionary<string, bool>();
    // 进度值存储（如任务完成次数等）
    private Dictionary<string, int> progressDict = new Dictionary<string, int>();

    // ========== 事件定义 ==========
    public static event Action<string, bool> OnFlagChanged;    // Flag变化时触发
    public static event Action<int> OnActChanged;              // Act变化时触发
    public static event Action<string> OnStoryEventTriggered; // 事件触发时触发

    // ========== 配置数据结构 ==========

    /// <summary>剧情配置（可在Inspector中配置）</summary>
    [System.Serializable]
    public class StoryConfig
    {
        public int startAct = 1;                    // 起始章节
        public List<StoryFlag> initialFlags;       // 初始Flag
        public List<StoryAct> acts;                 // 章节列表
    }

    /// <summary>剧情Flag定义</summary>
    [System.Serializable]
    public class StoryFlag
    {
        public string key;          // Flag标识
        public bool value;         // Flag值
        public string description;  // 描述（用于Editor）
    }

    /// <summary>章节定义</summary>
    [System.Serializable]
    public class StoryAct
    {
        public int actNumber;           // 章节编号
        public string actName;         // 章节名称
        public List<StoryCondition> entryConditions;  // 进入条件
    }

    /// <summary>进入条件定义</summary>
    [System.Serializable]
    public class StoryCondition
    {
        public string flagKey;        // 需要的Flag
        public bool requiredValue;    // 需要Flag为什么值
        public string description;    // 描述
    }

    private int currentAct = 1;

    public int CurrentAct => currentAct;

    private void Awake()
    {
        // 单例模式
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);  // 场景切换时不销毁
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

        // 从配置初始化
        if (storyConfig != null)
        {
            currentAct = storyConfig.startAct;
            foreach (var flag in storyConfig.initialFlags)
            {
                SetFlagInternal(flag.key, flag.value);
            }
        }

        SyncRuntimeFlagsToDict();
        Debug.Log("[Story] StoryProgressionManager 初始化完成，当前Act: " + currentAct);
    }

    /// <summary>同步运行时Flag到列表（用于序列化显示）</summary>
    private void SyncRuntimeFlagsToDict()
    {
        runtimeFlags.Clear();
        foreach (var kvp in flagDict)
        {
            runtimeFlags.Add(new StoryFlag { key = kvp.Key, value = kvp.Value });
        }
    }

    // ========== 公共API ==========

    /// <summary>设置Flag（触发事件通知）</summary>
    public void SetFlag(string key, bool value)
    {
        if (SetFlagInternal(key, value))
        {
            OnFlagChanged?.Invoke(key, value);
        }
    }

    /// <summary>内部设置Flag（不触发事件）</summary>
    private bool SetFlagInternal(string key, bool value)
    {
        bool isNew = !flagDict.ContainsKey(key);
        bool changed = isNew || flagDict[key] != value;

        flagDict[key] = value;

        if (changed)
        {
            UpdateRuntimeFlags(key, value);
            Debug.Log($"[Story] Flag设置: {key} = {value}");
        }

        return changed;
    }

    private void UpdateRuntimeFlags(string key, bool value)
    {
        var flag = runtimeFlags.Find(f => f.key == key);
        if (flag != null)
            flag.value = value;
        else
            runtimeFlags.Add(new StoryFlag { key = key, value = value });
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
        progressDict[key] = value;
        Debug.Log($"[Story] Progress设置: {key} = {value}");
    }

    /// <summary>增加进度值</summary>
    public void AddProgress(string key, int delta = 1)
    {
        int current = GetProgress(key);
        SetProgress(key, current + delta);
    }

    // ========== 条件检查 ==========

    /// <summary>检查单个条件（格式如 "flagKey=true" 或 "flagKey=1"）</summary>
    public bool CheckCondition(string condition)
    {
        if (string.IsNullOrEmpty(condition)) return true;

        // 解析条件字符串
        string[] parts = condition.Split(new[] { '=' }, 2);
        if (parts.Length != 2)
        {
            Debug.LogWarning($"[Story] 无效的条件格式: {condition}");
            return true;
        }

        string key = parts[0].Trim();
        string valueStr = parts[1].Trim();

        // 布尔值条件
        if (valueStr.Equals("true", StringComparison.OrdinalIgnoreCase) ||
            valueStr.Equals("false", StringComparison.OrdinalIgnoreCase))
        {
            bool expectedValue = valueStr.Equals("true", StringComparison.OrdinalIgnoreCase);
            return GetFlag(key) == expectedValue;
        }

        // 整数值条件
        if (int.TryParse(valueStr, out int expectedInt))
        {
            return GetProgress(key) == expectedInt;
        }

        Debug.LogWarning($"[Story] 无法解析的条件值: {valueStr}");
        return true;
    }

    /// <summary>检查多个条件（所有条件都满足才返回true）</summary>
    public bool CheckConditions(List<string> conditions)
    {
        if (conditions == null || conditions.Count == 0) return true;

        foreach (var condition in conditions)
        {
            if (!CheckCondition(condition))
                return false;
        }
        return true;
    }

    // ========== 章节管理 ==========

    /// <summary>推进到指定章节</summary>
    public void AdvanceToAct(int act)
    {
        if (act != currentAct)
        {
            currentAct = act;
            OnActChanged?.Invoke(currentAct);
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

    /// <summary>检查是否可以进入指定章节</summary>
    public bool CanEnterAct(int act)
    {
        if (storyConfig == null || storyConfig.acts == null) return true;

        var actData = storyConfig.acts.Find(a => a.actNumber == act);
        if (actData == null) return true;

        // 转换条件格式并检查
        return CheckConditions(actData.entryConditions.ConvertAll(c => $"{c.flagKey}={c.requiredValue}"));
    }

    // ========== 事件系统 ==========

    /// <summary>触发一个事件（会被所有监听者接收）</summary>
    public void TriggerEvent(string eventId)
    {
        OnStoryEventTriggered?.Invoke(eventId);
        Debug.Log($"[Story] 事件触发: {eventId}");
    }

    /// <summary>注册一个新Flag（如果已存在则忽略）</summary>
    public void RegisterFlag(string key, bool initialValue = false)
    {
        if (!flagDict.ContainsKey(key))
        {
            SetFlagInternal(key, initialValue);
        }
    }

    public List<string> GetAllFlags()
    {
        return new List<string>(flagDict.Keys);
    }

    /// <summary>重置所有Flag到初始状态</summary>
    public void ResetAllFlags()
    {
        flagDict.Clear();
        runtimeFlags.Clear();
        Initialize();
        Debug.Log("[Story] 所有Flag已重置");
    }

    /// <summary>获取调试信息字符串</summary>
    public string GetDebugInfo()
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("=== Story Progression Debug ===");
        sb.AppendLine($"Current Act: {currentAct}");
        sb.AppendLine("Flags:");
        foreach (var kvp in flagDict)
        {
            sb.AppendLine($"  - {kvp.Key}: {kvp.Value}");
        }
        sb.AppendLine("Progress:");
        foreach (var kvp in progressDict)
        {
            sb.AppendLine($"  - {kvp.Key}: {kvp.Value}");
        }
        return sb.ToString();
    }
}
