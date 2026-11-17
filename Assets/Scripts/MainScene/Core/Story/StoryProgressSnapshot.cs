using System;
using System.Collections.Generic;

[Serializable]
public class StoryProgressSnapshot
{
    public int act;
    public List<FlagValue> flags = new List<FlagValue>();
    public List<ProgressValue> progress = new List<ProgressValue>();

    [Serializable]
    public struct FlagValue
    {
        public string key;
        public bool value;
    }

    [Serializable]
    public struct ProgressValue
    {
        public string key;
        public int value;
    }
}
