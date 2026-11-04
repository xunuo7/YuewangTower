using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class StoryConditionEvaluator
{
    public static bool AreMet(IReadOnlyList<StoryCondition> conditions, bool requireAll)
    {
        if (conditions == null || conditions.Count == 0)
            return true;

        if (requireAll)
        {
            for (int i = 0; i < conditions.Count; i++)
            {
                if (!IsMet(conditions[i]))
                    return false;
            }
            return true;
        }

        for (int i = 0; i < conditions.Count; i++)
        {
            if (IsMet(conditions[i]))
                return true;
        }
        return false;
    }

    public static bool IsMet(StoryCondition condition)
    {
        if (condition == null)
            return true;

        switch (condition.mode)
        {
            case StoryConditionMode.Scene:
                return IsSceneLoaded(condition.flagKey);
            case StoryConditionMode.Progress:
                return HasReachedProgress(condition.flagKey, condition.requiredProgress);
            default:
                return CheckFlag(condition.flagKey, condition.requiredValue);
        }
    }

    public static bool CheckFlag(string key, bool requiredValue)
    {
        if (StoryProgressionManager.Instance == null)
        {
            Debug.LogWarning("[StoryCondition] StoryProgressionManager 未找到，条件按通过处理");
            return true;
        }

        return StoryProgressionManager.Instance.GetFlag(key) == requiredValue;
    }

    public static bool HasReachedProgress(string key, int requiredProgress)
    {
        if (string.IsNullOrEmpty(key))
            return true;

        if (StoryProgressionManager.Instance == null)
        {
            Debug.LogWarning("[StoryCondition] StoryProgressionManager 未找到，条件按通过处理");
            return true;
        }

        return StoryProgressionManager.Instance.GetProgress(key) >= requiredProgress;
    }

    public static bool IsSceneLoaded(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
            return true;

        Scene scene = SceneManager.GetSceneByName(sceneName);
        return scene.IsValid() && scene.isLoaded;
    }
}
