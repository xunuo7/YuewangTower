using UnityEngine;

public class NPCInteractionManager : MonoBehaviour
{
    public NPCInteraction[] npcs;
    public DialogueUI dialogueUI;

    public void StartNPCInteraction(NPCInteraction npc)
    {
        // 结束所有其他NPC的交互
        foreach (NPCInteraction other in npcs)
        {
            if (other != npc) other.EndInteraction();
        }

        // 开始当前NPC的交互
        npc.Interact();

        // 显示对话框
        if (dialogueUI) dialogueUI.ShowDialogue(npc);
    }
}