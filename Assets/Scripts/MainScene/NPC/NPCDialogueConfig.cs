using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Story/NPC Dialogue")]
public sealed class NPCDialogueConfig : ScriptableObject
{
    public string defaultDialogueFile;
    // First matching variant wins.
    public List<Variant> variants = new();

    [Serializable]
    public class Variant
    {
        public string dialogueFile;
        public List<StoryCondition> conditions = new();
    }
}
