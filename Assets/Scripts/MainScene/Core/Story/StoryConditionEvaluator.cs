using System.Collections.Generic;
using UnityEngine.SceneManagement;

public static class StoryConditionEvaluator
{
    public static bool AreMet(IReadOnlyList<StoryCondition> conditions, bool requireAll)
    {
        if (conditions == null || conditions.Count == 0) return true;

        foreach (var condition in conditions)
            if (IsMet(condition) != requireAll) return !requireAll;

        return requireAll;
    }

    private static bool IsMet(StoryCondition condition)
    {
        if (condition == null || string.IsNullOrWhiteSpace(condition.key)) return false;
        if (condition.mode == StoryConditionMode.Scene)
            return SceneManager.GetSceneByName(condition.key).isLoaded;

        var story = StoryProgressionManager.Instance;
        if (story == null) return false;
        return condition.mode switch
        {
            StoryConditionMode.Flag => story.GetFlag(condition.key) == condition.requiredValue,
            StoryConditionMode.Progress => story.GetProgress(condition.key) >= condition.requiredProgress,
            _ => false
        };
    }
}
