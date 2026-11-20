using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class StoryActionRunner
{
    public static void Execute(IReadOnlyList<StoryAction> actions, MonoBehaviour host)
    {
        if (actions == null || host == null)
            return;

        for (int i = 0; i < actions.Count; i++)
        {
            StoryAction action = actions[i];
            if (action.delay > 0f)
                host.StartCoroutine(ExecuteDelayed(action, action.delay));
            else
                Execute(action);
        }
    }

    private static IEnumerator ExecuteDelayed(StoryAction action, float delay)
    {
        yield return new WaitForSeconds(delay);
        Execute(action);
    }

    public static void Execute(StoryAction action)
    {
        if (action == null)
            return;

        switch (action.type)
        {
            case StoryActionType.SetFlag:
                if (StoryProgressionManager.Instance == null)
                    return;
                StoryProgressionManager.Instance.SetFlag(action.target, action.flagValue);
                break;

            case StoryActionType.AdvanceAct:
                if (StoryProgressionManager.Instance == null)
                    return;
                StoryProgressionManager.Instance.AdvanceToAct(action.number);
                break;

            case StoryActionType.TriggerEvent:
                if (StoryProgressionManager.Instance == null)
                    return;
                StoryProgressionManager.Instance.TriggerEvent(action.target);
                break;

            case StoryActionType.SkipCutscene:
                CutsceneService.Skip();
                break;

            case StoryActionType.LoadScene:
                if (OptimizedSceneManager.Instance == null)
                    return;
                OptimizedSceneManager.Instance.LoadSubScene(action.target);
                break;

            case StoryActionType.UnloadScene:
                if (OptimizedSceneManager.Instance == null)
                    return;
                OptimizedSceneManager.Instance.ReturnToMainScene();
                break;

            case StoryActionType.Teleport:
                if (TowerTeleportManager.Instance == null)
                {
                    Debug.LogWarning("[StoryAction] TowerTeleportManager 实例未找到");
                    return;
                }
                TowerTeleportManager.Instance.TeleportToFloor(action.number);
                break;
        }
    }
}
