using System;

public enum StoryConditionMode
{
    Flag = 0,
    Progress = 1,
    Scene = 2
}

[Serializable]
public class StoryCondition
{
    public StoryConditionMode mode;
    public string flagKey;
    public bool requiredValue;
    public int requiredProgress = 1;
    public string description;
}

public enum StoryActionType
{
    SetFlag = 0,
    AdvanceAct = 1,
    TriggerEvent = 2,
    PlayCutscene = 3,
    LoadScene = 4,
    UnloadScene = 5,
    Teleport = 8
}

[Serializable]
public class StoryAction
{
    public StoryActionType type;
    public string target;
    public string value;
    public float delay;
}
