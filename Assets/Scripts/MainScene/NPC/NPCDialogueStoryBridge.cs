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
    [SerializeField] private List<StoryCondition> preConditions;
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
        public List<StoryCondition> conditions;
    }

    private bool hasTriggered = false;
    [SerializeField] private bool triggerOnce = true;

    public string UnavailableReason
    {
        get
        {
            if (dialoguePanel == null) return "暂无可用对话";
            if (triggerOnce && hasTriggered) return "暂无新对话";
            if (checkConditionsBeforeDialogue && !CheckPreConditions() && string.IsNullOrEmpty(conditionsFailedDialogueFile))
                return "尚未满足交谈条件";
            return null;
        }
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

        if (StoryConditionEvaluator.AreMet(preConditions, true))
            return true;

        return false;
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
            if ((string.IsNullOrEmpty(mapping.flagKey) || StoryConditionEvaluator.CheckFlag(mapping.flagKey, mapping.requiredValue)) &&
                StoryConditionEvaluator.AreMet(mapping.conditions, true))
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
        dialoguePanel.gameObject.SetActive(true);
        dialoguePanel.LoadDialoguesFromFile(dialogueFile);
        dialoguePanel.OnDialogueFinished += OnDialogueComplete;

        hasTriggered = true;
    }

    private void OnDialogueComplete()
    {
        if (dialoguePanel != null)
            dialoguePanel.OnDialogueFinished -= OnDialogueComplete;

        Log($"对话完成: {npcId}");
        ExecuteCompletionActions();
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
        if (dialoguePanel != null)
            dialoguePanel.OnDialogueFinished -= OnDialogueComplete;
        hasTriggered = false;
        Log($"NPC {npcId} 触发状态已重置");
    }

    private void Log(string message)
    {
        if (logDialogueEvents)
            Debug.Log($"[NPCDialogue][{npcId}] {message}");
    }

    [ContextMenu("重置触发状态")]
    public void TestResetTrigger() => ResetTrigger();
}
