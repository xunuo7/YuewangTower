using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class DialoguesModern : MonoBehaviour
{
    public static DialoguesModern Instance { get; private set; }

    [Header("角色显示")]
    [SerializeField] private GameObject roleA;
    [SerializeField] private GameObject roleB;

    [Header("文本")]
    [SerializeField] private TMP_Text roleNameText;
    [SerializeField] private TMP_Text detailText;

    [Header("打字机效果")]
    [SerializeField] private float typewriterSpeed = 0.05f;

    [Header("对话面板按钮")]
    [SerializeField] private GameObject returnButton;
    [SerializeField] private GameObject GameButton;
    [SerializeField] private bool hideButtonsOnStart = true;

    private List<DialogueEntry> dialogueEntries = new List<DialogueEntry>();
    private int currentIndex = 0;
    private bool isTyping = false;
    private Coroutine typingCoroutine;
    private string currentNPCID = "";
    private NPCInteraction currentNPCInteraction;

    private bool isDialogueActive = false;
    public string currentDialogueFile = "dialogues";

    public event Action OnDialogueStarted;
    public event Action OnDialogueFinished;
    public event Action<int, DialogueEntry> OnDialogueLineChanged;
    public event Action<string> OnSpeakerChanged;

    public bool IsDialogueActive => isDialogueActive;
    public int CurrentLineIndex => currentIndex;
    public int TotalLines => dialogueEntries.Count;

    [Serializable]
    public class DialogueEntry
    {
        public string roleName;
        public string content;
        public bool gameComplete = false;
    }

    [Serializable]
    private class DialogueData
    {
        public List<DialogueEntry> dialogues;
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
    }

    void Start()
    {
        LoadDialogues();
        if (dialogueEntries.Count > 0)
        {
            ShowDialogue(0);
        }

        HideAllButtons();
    }

    private void HideAllButtons()
    {
        if (returnButton != null) returnButton.SetActive(false);
        if (GameButton != null) GameButton.SetActive(false);
    }

    void Update()
    {
    }

    void LoadDialogues()
    {
        LoadDialoguesFromFile(currentDialogueFile);
    }

    public void LoadDialoguesFromFile(string filename)
    {
        currentDialogueFile = filename;
        TextAsset jsonFile = Resources.Load<TextAsset>(filename);
        if (jsonFile == null)
        {
            Debug.LogError($"未找到对话文件: Assets/Resources/{filename}.json");
            return;
        }

        DialogueData data = JsonUtility.FromJson<DialogueData>(jsonFile.text);
        if (data == null || data.dialogues == null)
        {
            Debug.LogError($"对话文件格式错误: {filename}.json");
            return;
        }

        dialogueEntries.Clear();
        bool gameCompleted = IsGameCompleted();
        Debug.Log($"[DialoguesModern] LoadDialoguesFromFile: filename={filename}, gameCompleted={gameCompleted}");

        foreach (var entry in data.dialogues)
        {
            if (entry.gameComplete == false || (entry.gameComplete == true && gameCompleted))
            {
                dialogueEntries.Add(entry);
            }
        }

        Debug.Log($"[DialoguesModern] 加载完成: 共 {dialogueEntries.Count} 条对话");
        currentIndex = 0;
    }

    private bool IsGameCompleted()
    {
        if (StoryProgressionManager.Instance != null)
        {
            return StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.YU_SCENE_COMPLETED);
        }
        return PlayerPrefs.GetInt("HorseGameCompleted", 0) == 1;
    }

    public void SetGameCompleted()
    {
        if (StoryProgressionManager.Instance != null)
        {
            StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.YU_SCENE_COMPLETED, true);
        }
        PlayerPrefs.SetInt("HorseGameCompleted", 1);
        PlayerPrefs.Save();
    }

    void HandleInput()
    {
    }

    /// <summary>
    /// 下一句对话（供按钮调用）
    /// </summary>
    public void NextLine()
    {
        if (isTyping)
        {
            StopCoroutine(typingCoroutine);
            if (detailText != null)
            {
                detailText.text = dialogueEntries[currentIndex].content;
            }
            isTyping = false;
        }
        else
        {
            currentIndex++;
            if (currentIndex < dialogueEntries.Count)
            {
                ShowDialogue(currentIndex);
            }
            else
            {
                FinishDialogue();
            }
        }
    }

    void ShowDialogue(int index)
    {
        if (index < 0 || index >= dialogueEntries.Count)
        {
            Debug.LogWarning($"[DialoguesModern] ShowDialogue 索引无效: index={index}, Count={dialogueEntries.Count}");
            return;
        }

        if (!isDialogueActive)
        {
            isDialogueActive = true;
            OnDialogueStarted?.Invoke();
        }

        DialogueEntry entry = dialogueEntries[index];
        Debug.Log($"[DialoguesModern] ShowDialogue({index}): roleName='{entry.roleName}', content='{entry.content}', gameComplete={entry.gameComplete}");

        string previousRole = currentIndex > 0 ? dialogueEntries[currentIndex - 1].roleName : "";
        if (previousRole != entry.roleName && !string.IsNullOrEmpty(previousRole))
        {
            OnSpeakerChanged?.Invoke(entry.roleName);
        }

        bool isRoleA = entry.roleName == "A";
        if (roleA != null) roleA.SetActive(isRoleA);
        if (roleB != null) roleB.SetActive(!isRoleA);

        if (roleNameText != null)
            roleNameText.text = entry.roleName + ":";
        else
            Debug.LogWarning("[DialoguesModern] roleNameText 为空！");

        if (typingCoroutine != null)
            StopCoroutine(typingCoroutine);
        typingCoroutine = StartCoroutine(TypewriterEffect(entry.content));

        UpdateButtonVisibility();

        OnDialogueLineChanged?.Invoke(currentIndex, entry);
    }

    private void UpdateButtonVisibility()
    {
        if (!hideButtonsOnStart) return;

        bool isLastLine = currentIndex >= dialogueEntries.Count - 1;
        bool gameCompleted = IsGameCompleted();
        bool shouldShowButtons = isLastLine && !gameCompleted;

        if (returnButton != null)
            returnButton.SetActive(shouldShowButtons);

        if (GameButton != null)
            GameButton.SetActive(shouldShowButtons);
    }

    private void FinishDialogue()
    {
        isDialogueActive = false;
        OnDialogueFinished?.Invoke();
        ManualClose();
    }

    // 打字机效果协程
    IEnumerator TypewriterEffect(string content)
    {
        Debug.Log($"[DialoguesModern] TypewriterEffect 开始: content='{content}'");
        isTyping = true;
        if (detailText != null)
        {
            detailText.text = "";
            Debug.Log("[DialoguesModern] detailText 已清空");
        }
        else
        {
            Debug.LogWarning("[DialoguesModern] detailText 为空！");
        }

        foreach (char c in content)
        {
            if (detailText != null)
                detailText.text += c;
            yield return new WaitForSeconds(typewriterSpeed);
        }

        Debug.Log($"[DialoguesModern] TypewriterEffect 完成: 最终文本='{detailText?.text}'");

        isTyping = false;
    }

    /// <summary>
    /// 设置当前NPC的ID
    /// </summary>
    public void SetNPCID(string npcID)
    {
        currentNPCID = npcID;
    }

    /// <summary>
    /// 设置当前NPC交互脚本
    /// </summary>
    public void SetNPCInteraction(NPCInteraction npcInteraction)
    {
        currentNPCInteraction = npcInteraction;
    }

    /// <summary>
    /// 手动关闭对话 - 转发给 NPCInteraction 处理
    /// </summary>
    public void ManualClose()
    {
        isDialogueActive = false;

        if (currentNPCInteraction != null)
        {
            currentNPCInteraction.EndInteraction();
        }
        else
        {
            Debug.LogWarning("currentNPCInteraction 为空，无法关闭对话");
        }
    }

    public void ShowDialoguePanel()
    {
        gameObject.SetActive(true);
    }

    public void HideDialoguePanel()
    {
        gameObject.SetActive(false);
    }

    public void ResetDialogue()
    {
        currentIndex = 0;
        isTyping = false;
        isDialogueActive = false;

        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            typingCoroutine = null;
        }

        if (dialogueEntries.Count > 0)
        {
            ShowDialogue(0);
        }

        HideAllButtons();
    }

    public void ResetToLine(int index)
    {
        if (index >= 0 && index < dialogueEntries.Count)
        {
            currentIndex = index;
            ShowDialogue(index);
        }
    }

    public DialogueEntry GetCurrentEntry()
    {
        if (currentIndex >= 0 && currentIndex < dialogueEntries.Count)
        {
            return dialogueEntries[currentIndex];
        }
        return null;
    }

    public string GetDialogueFile()
    {
        return currentDialogueFile;
    }
}