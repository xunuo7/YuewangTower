using System;
using System.Collections.Generic;

/// <summary>目标状态直接来自剧情条件，不另存一份任务进度。</summary>
[Serializable]
public class StoryObjective
{
    public string id;
    public string title;
    public string instruction;
    public bool optional;
    public List<StoryCondition> prerequisites = new List<StoryCondition>();
    public List<StoryCondition> completion = new List<StoryCondition>();

    public bool IsCompleted => completion.Count > 0 && StoryConditionEvaluator.AreMet(completion, true);
    public bool IsAvailable => StoryConditionEvaluator.AreMet(prerequisites, true);
}
