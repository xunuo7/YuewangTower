using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Story/Progression")]
public sealed class StoryConfig : ScriptableObject
{
    public int startAct = 1;
    public List<StoryFlagChange> initialFlags = new();
    public List<Act> acts = new();
    public List<StoryObjective> objectives = new();

    [Serializable]
    public class Act
    {
        public int actNumber;
        public string actName;
        [TextArea] public string mapDescription;
        public List<StoryCondition> entryConditions = new();
    }
}
