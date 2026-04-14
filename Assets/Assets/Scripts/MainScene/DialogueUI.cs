using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DialogueUI : MonoBehaviour
{
    [Header("UI引用")]
    public TextMeshProUGUI dialogueText;
    public Button closeButton;

    [Header("对话内容")]
    [TextArea(3, 5)]
    public string[] dialogueLines;

    private NPCInteraction currentNPC;
    private int currentLine = 0;

    void Start()
    {
        if (closeButton) closeButton.onClick.AddListener(NextLine);
        gameObject.SetActive(false);
    }

    public void ShowDialogue(NPCInteraction npc)
    {
        currentNPC = npc;
        currentLine = 0;
        gameObject.SetActive(true);

        if (dialogueText && dialogueLines.Length > 0)
            dialogueText.text = dialogueLines[0];
    }

    public void NextLine()
    {
        currentLine++;

        if (currentLine < dialogueLines.Length)
        {
            if (dialogueText)
                dialogueText.text = dialogueLines[currentLine];
        }
        else
        {
            CloseDialogue();
        }
    }

    public void CloseDialogue()
    {
        gameObject.SetActive(false);

        if (currentNPC)
            currentNPC.EndInteraction();
    }
}