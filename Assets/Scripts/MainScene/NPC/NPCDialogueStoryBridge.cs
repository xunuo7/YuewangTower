using System.Collections.Generic;
using UnityEngine;

public class NPCDialogueStoryBridge : MonoBehaviour
{
    [SerializeField] private DialoguesModern dialoguePanel;
    [SerializeField] private NPCDialogueConfig dialogueConfig;
    [SerializeField] private List<StoryCondition> preConditions = new();
    [SerializeField] private string conditionsFailedDialogueFile;

    public string UnavailableReason
    {
        get
        {
            if (dialoguePanel == null || dialogueConfig == null || StoryProgressionManager.Instance == null)
                return "暂无可用对话";
            if (string.IsNullOrEmpty(conditionsFailedDialogueFile) && !StoryConditionEvaluator.AreMet(preConditions, true))
                return "尚未满足交谈条件";
            return null;
        }
    }

    public void TriggerDialogue()
    {
        if (dialoguePanel == null || dialogueConfig == null || StoryProgressionManager.Instance == null) return;

        string dialogueFile = dialogueConfig.defaultDialogueFile;
        if (!StoryConditionEvaluator.AreMet(preConditions, true))
        {
            if (string.IsNullOrEmpty(conditionsFailedDialogueFile)) return;
            dialogueFile = conditionsFailedDialogueFile;
        }
        else
        {
            foreach (var variant in dialogueConfig.variants)
            {
                if (!StoryConditionEvaluator.AreMet(variant.conditions, true)) continue;
                dialogueFile = variant.dialogueFile;
                break;
            }
        }

        dialoguePanel.gameObject.SetActive(true);
        dialoguePanel.LoadDialoguesFromFile(dialogueFile);
    }
}
