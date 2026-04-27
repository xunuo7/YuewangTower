using UnityEngine;
using System;

/// <summary>
/// YuScene完成监听器 - 监听御马小游戏完成并通知剧情系统
/// 当御马小游戏成功完成时，设置yuScene_completed flag
/// </summary>
public class YuSceneCompletionListener : MonoBehaviour
{
    [Header("配置")]
    [SerializeField] private string storyFlagKey = StoryFlagKeys.YU_SCENE_COMPLETED;
    [SerializeField] private bool autoFindSuccessUI = true;

    [Header("成功面板引用")]
    [SerializeField] private GameObject successPanel;

    [Header("调试")]
    [SerializeField] private bool logEvents = true;

    private bool hasTriggered = false;

    public event Action OnYuSceneCompleted;

    private void Start()
    {
        if (autoFindSuccessUI && successPanel == null)
            FindSuccessPanel();

        hasTriggered = false;
    }

    private void FindSuccessPanel()
    {
        GameUIController uiController = FindObjectOfType<GameUIController>();
        if (uiController != null)
            successPanel = uiController.ui_success;
    }

    private void Update()
    {
        if (hasTriggered) return;

        if (successPanel != null && successPanel.activeSelf)
            TriggerGameCompleted();
    }

    private void TriggerGameCompleted()
    {
        if (hasTriggered) return;

        hasTriggered = true;
        Log("御马小游戏完成！");

        if (StoryProgressionManager.Instance != null)
        {
            StoryProgressionManager.Instance.SetFlag(storyFlagKey, true);
            StoryProgressionManager.Instance.TriggerEvent(StoryEventIds.YU_SCENE_COMPLETED);
            Log($"已设置Flag: {storyFlagKey} = true");
        }

        OnYuSceneCompleted?.Invoke();
    }

    public void NotifyGameCompleted()
    {
        TriggerGameCompleted();
    }

    public bool IsCompleted()
    {
        if (StoryProgressionManager.Instance != null)
            return StoryProgressionManager.Instance.GetFlag(storyFlagKey);
        return hasTriggered;
    }

    public void ResetCompletion()
    {
        hasTriggered = false;
        if (StoryProgressionManager.Instance != null)
            StoryProgressionManager.Instance.SetFlag(storyFlagKey, false);
    }

    private void Log(string message)
    {
        if (logEvents)
            Debug.Log($"[YuSceneListener] {message}");
    }

    [ContextMenu("测试触发完成")]
    public void TestCompletion()
    {
        TriggerGameCompleted();
    }

    [ContextMenu("重置完成状态")]
    public void TestResetCompletion()
    {
        ResetCompletion();
    }
}
