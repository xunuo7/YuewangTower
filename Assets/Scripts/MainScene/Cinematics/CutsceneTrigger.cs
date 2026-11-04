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
    [SerializeField] private List<StoryCondition> triggerConditions = new List<StoryCondition>();

    [Header("触发后操作")]
    [SerializeField] private List<StoryAction> postTriggerActions = new List<StoryAction>();

    [Header("事件")]
    public UnityEvent OnCutsceneStarted;
    public UnityEvent OnCutsceneFinished;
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
        if (StoryConditionEvaluator.AreMet(triggerConditions, true))
            return true;

        Debug.Log("[CutsceneTrigger] 条件不满足");
        return false;
    }

    private void StartCutscene()
    {
        if (string.IsNullOrEmpty(cutsceneId))
        {
            Debug.LogWarning("[CutsceneTrigger] cutsceneId为空");
            return;
        }

        if (!CutsceneService.IsAvailable)
        {
            Debug.LogWarning("[CutsceneTrigger] 过场播放实现未找到");
            return;
        }

        hasTriggered = true;
        isWaitingForCutscene = true;

        CutsceneService.Play(cutsceneId, OnVideoFinished);

        OnCutsceneStarted?.Invoke();
        Debug.Log($"[CutsceneTrigger] 触发视频: {cutsceneId}");
    }

    private void OnVideoFinished()
    {
        if (isWaitingForCutscene)
        {
            isWaitingForCutscene = false;

            OnCutsceneFinished?.Invoke();
            StoryActionRunner.Execute(postTriggerActions, this);

            if (autoDestroyAfterTrigger)
            {
                Destroy(gameObject);
            }

            Debug.Log($"[CutsceneTrigger] 视频完成: {cutsceneId}");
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

    public void Reset()
    {
        hasTriggered = false;
        isWaitingForCutscene = false;
    }
}
