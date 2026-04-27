using System;
using System.Collections;
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// NPC对话剧情桥接器 - 将NPC对话与剧情系统连接
/// 支持：基于Flag的对话分支、对话完成后设置Flag、对话触发事件
/// </summary>
public class NPCDialogueStoryBridge : MonoBehaviour
{
    [Header("NPC配置")]
    [SerializeField] private string npcId;
    [SerializeField] private DialoguesModern dialoguePanel;

    [Header("对话文件映射")]
    [SerializeField] private string defaultDialogueFile = "dialogues";
    [SerializeField] private List<FlagDialogueMapping> flagBasedDialogues;

    [Header("对话完成后的剧情操作")]
    [SerializeField] private bool setFlagOnComplete = false;
    [SerializeField] private string completionFlagKey = "";
    [SerializeField] private bool completionFlagValue = true;
    [SerializeField] private bool triggerEventOnComplete = false;
    [SerializeField] private string completionEventId = "";

    [Header("对话前置条件")]
    [SerializeField] private bool checkConditionsBeforeDialogue = false;
    [SerializeField] private List<DialogueCondition> preConditions;
    [SerializeField] private string conditionsFailedDialogueFile;

    [Header("调试")]
    [SerializeField] private bool logDialogueEvents = true;

    [System.Serializable]
    public class FlagDialogueMapping
    {
        public string flagKey;
        public bool requiredValue;
        public string dialogueFile;
        public string description;
    }

    [System.Serializable]
    public class DialogueCondition
    {
        public string flagKey;
        public bool requiredValue;
        public string failMessage;
    }

    private bool hasTriggered = false;
    [SerializeField] private bool triggerOnce = true;

    public event Action OnDialogueStarted;
    public event Action OnDialogueEnded;
    public event Action<string> OnConditionFailed;

    private void Start()
    {
        RegisterToStorySystem();
    }

    private void OnDestroy()
    {
        UnsubscribeFromStoryEvents();
    }

    private void RegisterToStorySystem()
    {
        if (StoryProgressionManager.Instance != null)
        {
            StoryProgressionManager.OnFlagChanged += OnFlagChanged;
        }
        else
        {
            Debug.LogWarning("[NPCDialogueStoryBridge] StoryProgressionManager.Instance 为空，跳过注册");
        }
    }

    private void UnsubscribeFromStoryEvents()
    {
        if (StoryProgressionManager.Instance != null)
        {
            StoryProgressionManager.OnFlagChanged -= OnFlagChanged;
        }
    }

    private void OnFlagChanged(string flagKey, bool value)
    {
    }

    public void TriggerDialogue()
    {
        Log($"[TriggerDialogue] 被调用, triggerOnce={triggerOnce}, hasTriggered={hasTriggered}");

        if (triggerOnce && hasTriggered)
        {
            Log($"NPC {npcId} 对话已触发过，跳过");
            return;
        }

        if (checkConditionsBeforeDialogue && !CheckPreConditions())
        {
            ShowConditionsFailedDialogue();
            return;
        }

        string dialogueFile = DetermineDialogueFile();
        ShowDialogue(dialogueFile);
    }

    private bool CheckPreConditions()
    {
        if (preConditions == null || preConditions.Count == 0)
            return true;

        if (StoryProgressionManager.Instance == null)
            return true;

        foreach (var condition in preConditions)
        {
            bool currentValue = StoryProgressionManager.Instance.GetFlag(condition.flagKey);
            if (currentValue != condition.requiredValue)
            {
                Log($"前置条件不满足: {condition.flagKey} = {currentValue}, 需要 = {condition.requiredValue}");
                OnConditionFailed?.Invoke(condition.failMessage);
                return false;
            }
        }

        return true;
    }

    private void ShowConditionsFailedDialogue()
    {
        if (!string.IsNullOrEmpty(conditionsFailedDialogueFile))
        {
            ShowDialogue(conditionsFailedDialogueFile);
        }
    }

    private string DetermineDialogueFile()
    {
        if (flagBasedDialogues == null || flagBasedDialogues.Count == 0)
            return defaultDialogueFile;

        if (StoryProgressionManager.Instance == null)
            return defaultDialogueFile;

        foreach (var mapping in flagBasedDialogues)
        {
            bool currentValue = StoryProgressionManager.Instance.GetFlag(mapping.flagKey);
            if (currentValue == mapping.requiredValue)
            {
                Log($"使用Flag映射对话: {mapping.flagKey}={mapping.requiredValue} -> {mapping.dialogueFile}");
                return mapping.dialogueFile;
            }
        }

        return defaultDialogueFile;
    }

    private void ShowDialogue(string dialogueFile)
    {
        if (dialoguePanel == null)
        {
            Debug.LogError($"[NPCDialogue] {npcId} 的对话面板未设置");
            return;
        }

        Log($"触发对话: {dialogueFile}");
        dialoguePanel.LoadDialoguesFromFile(dialogueFile);
        dialoguePanel.gameObject.SetActive(true);
        dialoguePanel.ResetDialogue();
        dialoguePanel.OnDialogueFinished += OnDialogueComplete;

        hasTriggered = true;
        OnDialogueStarted?.Invoke();
    }

    private void OnDialogueComplete()
    {
        if (dialoguePanel != null)
            dialoguePanel.OnDialogueFinished -= OnDialogueComplete;

        Log($"对话完成: {npcId}");
        ExecuteCompletionActions();
        OnDialogueEnded?.Invoke();
    }

    private void ExecuteCompletionActions()
    {
        if (StoryProgressionManager.Instance == null)
            return;

        if (setFlagOnComplete && !string.IsNullOrEmpty(completionFlagKey))
        {
            StoryProgressionManager.Instance.SetFlag(completionFlagKey, completionFlagValue);
            Log($"设置Flag: {completionFlagKey} = {completionFlagValue}");
        }

        if (triggerEventOnComplete && !string.IsNullOrEmpty(completionEventId))
        {
            StoryProgressionManager.Instance.TriggerEvent(completionEventId);
            Log($"触发事件: {completionEventId}");
        }
    }

    public void ResetTrigger()
    {
        hasTriggered = false;
        Log($"NPC {npcId} 触发状态已重置");
    }

    public bool HasTriggered() => hasTriggered;

    public void SetDialogueFile(string dialogueFile)
    {
        defaultDialogueFile = dialogueFile;
    }

    public List<FlagDialogueMapping> GetFlagMappings()
    {
        return flagBasedDialogues;
    }

    private void Log(string message)
    {
        if (logDialogueEvents)
            Debug.Log($"[NPCDialogue][{npcId}] {message}");
    }

    [ContextMenu("测试触发对话")]
    public void TestTriggerDialogue() => TriggerDialogue();

    [ContextMenu("重置触发状态")]
    public void TestResetTrigger() => ResetTrigger();
}
