using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Video;

public class CutsceneTrigger : MonoBehaviour
{
    [Header("触发配置")]
    [SerializeField] private TriggerType triggerType = TriggerType.OnStart;
    [SerializeField] private bool triggerOnce = true;
    [SerializeField] private bool autoDestroyAfterTrigger = false;
    [SerializeField] private VideoClip clip;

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
        if (isWaitingForCutscene || (triggerOnce && hasTriggered))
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
        hasTriggered = true;
        isWaitingForCutscene = true;

        OnCutsceneStarted?.Invoke();
        CutsceneService.Play(clip, OnCutsceneFinishedCallback);
    }

    private void OnCutsceneFinishedCallback()
    {
        if (!isWaitingForCutscene)
            return;

        isWaitingForCutscene = false;

        OnCutsceneFinished?.Invoke();
        StoryActionRunner.Execute(postTriggerActions, this);

        if (autoDestroyAfterTrigger)
            Destroy(gameObject);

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
