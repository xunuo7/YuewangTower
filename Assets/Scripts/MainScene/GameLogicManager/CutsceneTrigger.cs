using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class CutsceneTrigger : MonoBehaviour
{
    [Header("触发配置")]
    [SerializeField] private string cutsceneId;
    [SerializeField] private TriggerType triggerType = TriggerType.OnStart;
    [SerializeField] private bool triggerOnce = true;
    [SerializeField] private bool autoDestroyAfterTrigger = false;

    [Header("触发条件")]
    [SerializeField] private List<ConditionConfig> triggerConditions = new List<ConditionConfig>();

    [Header("触发后操作")]
    [SerializeField] private List<PostTriggerAction> postTriggerActions = new List<PostTriggerAction>();

    [Header("事件")]
    public UnityEvent OnCutsceneStarted;
    public UnityEvent OnCutsceneFinished;
    public UnityEvent OnTriggerFailed;
    public UnityEvent OnConditionsNotMet;

    private bool hasTriggered = false;
    private bool isWaitingForCutscene = false;

    public enum TriggerType
    {
        OnStart,
        OnTriggerEnter,
        OnTriggerExit,
        OnButtonClick,
        OnEvent,
        Manual
    }

    [System.Serializable]
    public class ConditionConfig
    {
        public string flagKey;
        public bool requiredValue;
        public string description;
    }

    [System.Serializable]
    public class PostTriggerAction
    {
        public enum ActionType
        {
            SetFlag,
            AdvanceAct,
            TriggerEvent,
            PlayAnotherCutscene,
            LoadScene,
            UnloadScene
        }

        public ActionType type;
        public string target;
        public string value;
        public float delay;
    }

    public bool HasTriggered => hasTriggered;

    private void Start()
    {
        if (triggerType == TriggerType.OnStart)
        {
            TryTrigger();
        }
    }

    public void TryTrigger()
    {
        if (triggerOnce && hasTriggered)
        {
            return;
        }

        if (!CheckConditions())
        {
            OnConditionsNotMet?.Invoke();
            return;
        }

        StartCutscene();
    }

    private bool CheckConditions()
    {
        if (triggerConditions == null || triggerConditions.Count == 0)
        {
            return true;
        }

        if (StoryProgressionManager.Instance == null)
        {
            Debug.LogWarning("[CutsceneTrigger] StoryProgressionManager未找到");
            return true;
        }

        foreach (var condition in triggerConditions)
        {
            bool currentValue = StoryProgressionManager.Instance.GetFlag(condition.flagKey);
            if (currentValue != condition.requiredValue)
            {
                Debug.Log($"[CutsceneTrigger] 条件不满足: {condition.flagKey} = {currentValue}, 需要 = {condition.requiredValue}");
                return false;
            }
        }

        return true;
    }

    private void StartCutscene()
    {
        if (string.IsNullOrEmpty(cutsceneId))
        {
            Debug.LogWarning("[CutsceneTrigger] cutsceneId为空");
            return;
        }

        if (TimelineManager.Instance == null)
        {
            Debug.LogWarning("[CutsceneTrigger] TimelineManager未找到");
            return;
        }

        hasTriggered = true;
        isWaitingForCutscene = true;

        TimelineManager.OnTimelineFinished += OnTimelineFinished;

        bool success = TimelineManager.Instance.Play(cutsceneId);

        if (success)
        {
            OnCutsceneStarted?.Invoke();
            Debug.Log($"[CutsceneTrigger] 触发过场动画: {cutsceneId}");
        }
        else
        {
            hasTriggered = false;
            isWaitingForCutscene = false;
            OnTriggerFailed?.Invoke();
            Debug.LogWarning($"[CutsceneTrigger] 无法播放Timeline: {cutsceneId}");
        }
    }

    private void OnTimelineFinished(string timelineId)
    {
        if (timelineId == cutsceneId && isWaitingForCutscene)
        {
            isWaitingForCutscene = false;
            TimelineManager.OnTimelineFinished -= OnTimelineFinished;

            OnCutsceneFinished?.Invoke();
            ExecutePostTriggerActions();

            if (autoDestroyAfterTrigger)
            {
                Destroy(gameObject);
            }

            Debug.Log($"[CutsceneTrigger] 过场动画完成: {cutsceneId}");
        }
    }

    private void ExecutePostTriggerActions()
    {
        if (postTriggerActions == null) return;

        foreach (var action in postTriggerActions)
        {
            if (action.delay > 0)
            {
                StartCoroutine(ExecuteActionWithDelay(action, action.delay));
            }
            else
            {
                ExecuteAction(action);
            }
        }
    }

    private IEnumerator ExecuteActionWithDelay(PostTriggerAction action, float delay)
    {
        yield return new WaitForSeconds(delay);
        ExecuteAction(action);
    }

    private void ExecuteAction(PostTriggerAction action)
    {
        if (StoryProgressionManager.Instance == null) return;

        switch (action.type)
        {
            case PostTriggerAction.ActionType.SetFlag:
                bool boolValue = action.value.Equals("true", StringComparison.OrdinalIgnoreCase);
                StoryProgressionManager.Instance.SetFlag(action.target, boolValue);
                break;

            case PostTriggerAction.ActionType.AdvanceAct:
                if (int.TryParse(action.value, out int act))
                {
                    StoryProgressionManager.Instance.AdvanceToAct(act);
                }
                break;

            case PostTriggerAction.ActionType.TriggerEvent:
                StoryProgressionManager.Instance.TriggerEvent(action.target);
                break;

            case PostTriggerAction.ActionType.PlayAnotherCutscene:
                TimelineManager.Instance.Play(action.target);
                break;

            case PostTriggerAction.ActionType.LoadScene:
                if (OptimizedSceneManager.Instance != null)
                {
                    OptimizedSceneManager.Instance.LoadSubScene(action.target);
                }
                break;

            case PostTriggerAction.ActionType.UnloadScene:
                if (OptimizedSceneManager.Instance != null)
                {
                    OptimizedSceneManager.Instance.ReturnToMainScene();
                }
                break;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (triggerType == TriggerType.OnTriggerEnter && other.CompareTag("Player"))
        {
            TryTrigger();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (triggerType == TriggerType.OnTriggerExit && other.CompareTag("Player"))
        {
            TryTrigger();
        }
    }

    public void OnButtonPressed()
    {
        if (triggerType == TriggerType.OnButtonClick)
        {
            TryTrigger();
        }
    }

    public void TriggerFromEvent(string eventId)
    {
        if (triggerType == TriggerType.OnEvent)
        {
            TryTrigger();
        }
    }

    public void Reset()
    {
        hasTriggered = false;
        isWaitingForCutscene = false;
    }
}
