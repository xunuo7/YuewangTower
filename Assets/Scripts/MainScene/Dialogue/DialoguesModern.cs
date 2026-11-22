using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using YuewangTower.Input;
using UnityEngine.Events;

public class DialoguesModern : MonoBehaviour
{
    public static DialoguesModern Instance { get; private set; }

    [Header("角色精灵图")]
    [SerializeField] private Image roleAImage;
    [SerializeField] private Image roleBImage;
    [SerializeField] private Sprite roleADefaultSprite;
    [SerializeField] private Sprite roleBDefaultSprite;
    [SerializeField] private Color activeRoleColor = Color.white;
    [SerializeField] private Color inactiveRoleColor = new Color(0.5f, 0.5f, 0.5f, 1f);

    [Header("文本")]
    [SerializeField] private TMP_Text roleNameText;
    [SerializeField] private TMP_Text detailText;

    [Header("打字机效果")]
    [SerializeField] private float typewriterSpeed = 0.05f;

    [Header("对话面板按钮")]
    [SerializeField] private GameObject returnButton;
    [SerializeField] private GameObject GameButton;
    [SerializeField] private GameObject nextLineButton;
    [SerializeField] private bool hideButtonsOnStart = true;
    [SerializeField] private string completionFlagKey;
    [SerializeField] private GameObject choicesPanel;
    [SerializeField] private Button[] choiceButtons = Array.Empty<Button>();
    private UnityAction[] choiceCallbacks;
    private List<StoryFlagChange> completionFlags;
    private readonly List<StoryFlagChange> pendingChoiceFlags = new();
    private bool suppressTraining;
    private int selectedChoice;
    private int previousChoiceDirection;
    private Button miniGameButton;
    private EventSystem dialogueEventSystem;
    private bool previousNavigationEvents;

    private List<DialogueEntry> dialogueEntries = new List<DialogueEntry>();
    private int currentIndex = 0;
    private bool isTyping = false;
    private Coroutine typingCoroutine;
    private NPCInteraction currentNPCInteraction;

    private bool isDialogueActive = false;
    public string currentDialogueFile = "dialogues";

    public event Action OnDialogueFinished;

    public bool IsDialogueActive => isDialogueActive;

    private bool CanStartMiniGame => !isTyping && miniGameButton != null &&
        miniGameButton.isActiveAndEnabled && miniGameButton.IsInteractable();
    private bool HasChoices => dialogueEntries.Count > 0 && dialogueEntries[currentIndex].choices != null &&
        dialogueEntries[currentIndex].choices.Count > 0;

    [Serializable]
    public class DialogueEntry
    {
        public string roleName;
        public string content;
        public List<StoryCondition> conditions;
        public List<DialogueChoice> choices;
    }

    [Serializable]
    public class DialogueChoice
    {
        public string text;
        public string roleName;
        public string response;
        public List<StoryFlagChange> flags;
    }

    [Serializable]
    private class DialogueData
    {
        public List<DialogueEntry> dialogues;
        public List<StoryFlagChange> completionFlags;
        public bool suppressTraining;
    }

    private void Awake()
    {
        miniGameButton = GameButton != null ? GameButton.GetComponent<Button>() : null;
        choiceCallbacks = new UnityAction[choiceButtons.Length];
        for (int i = 0; i < choiceButtons.Length; i++)
        {
            int index = i;
            choiceCallbacks[i] = () => ChooseResponse(index);
        }
    }

    private void OnEnable()
    {
        Instance = this;
        for (int i = 0; i < choiceButtons.Length; i++) choiceButtons[i].onClick.AddListener(choiceCallbacks[i]);
        dialogueEventSystem = EventSystem.current;
        if (dialogueEventSystem != null)
        {
            previousNavigationEvents = dialogueEventSystem.sendNavigationEvents;
            // 对话单独处理键盘操作，避免 Enter 同时触发 UI Submit 和下一句。
            dialogueEventSystem.sendNavigationEvents = false;
        }
    }

    private void OnDisable()
    {
        if (Instance == this) Instance = null;
        for (int i = 0; i < choiceButtons.Length; i++) choiceButtons[i].onClick.RemoveListener(choiceCallbacks[i]);
        if (choicesPanel != null) choicesPanel.SetActive(false);
        pendingChoiceFlags.Clear();
        if (dialogueEventSystem != null)
            dialogueEventSystem.sendNavigationEvents = previousNavigationEvents;
        if (typingCoroutine != null) StopCoroutine(typingCoroutine);
        typingCoroutine = null;
        isTyping = false;
        isDialogueActive = false;
        currentNPCInteraction?.SetDialogueSpeaking(false);
        currentNPCInteraction = null;
    }

    private void Start()
    {
        if (dialogueEntries.Count == 0) LoadDialoguesFromFile(currentDialogueFile);
    }

    private void Update()
    {
        bool blocked = PlayerControlGate.IsBlocked(PlayerControlChannel.UI) ||
            (GameFlowManager.Instance?.IsPaused ?? false);
        if (dialogueEventSystem != null)
            dialogueEventSystem.sendNavigationEvents = blocked ? previousNavigationEvents : false;
        if (!isDialogueActive || blocked) return;
        if (HasChoices && !isTyping)
        {
            int direction = (int)Mathf.Sign(GameInput.DialogueNavigate.ReadValue<Vector2>().y);
            if (Mathf.Abs(GameInput.DialogueNavigate.ReadValue<Vector2>().y) < .5f) direction = 0;
            if (direction != 0 && previousChoiceDirection == 0)
            {
                selectedChoice = (selectedChoice - direction + dialogueEntries[currentIndex].choices.Count) % dialogueEntries[currentIndex].choices.Count;
                choiceButtons[selectedChoice].Select();
            }
            previousChoiceDirection = direction;
        }
        if (GameInput.DialogueCancel.WasPressedThisFrame())
        {
            if (!isTyping && !HasChoices && currentIndex == dialogueEntries.Count - 1) FinishDialogue();
            else if (currentNPCInteraction != null) ManualClose();
        }
        else if (GameInput.DialogueAdvance.WasPressedThisFrame())
            NextLine();
        else if (GameInput.Interact.WasPressedThisFrame() && CanStartMiniGame)
            miniGameButton.onClick.Invoke();
    }

    public void LoadDialoguesFromFile(string filename)
    {
        if (typingCoroutine != null) StopCoroutine(typingCoroutine);
        typingCoroutine = null;
        isTyping = false;
        isDialogueActive = false;
        dialogueEntries.Clear();
        pendingChoiceFlags.Clear();
        if (choicesPanel != null) choicesPanel.SetActive(false);
        currentDialogueFile = filename;
        TextAsset jsonFile = Resources.Load<TextAsset>(filename);
        if (jsonFile == null)
        {
            Debug.LogError($"未找到对话文件: Assets/Resources/{filename}.json");
            return;
        }

        DialogueData data;
        try
        {
            data = JsonUtility.FromJson<DialogueData>(jsonFile.text);
        }
        catch (ArgumentException exception)
        {
            Debug.LogError($"对话文件格式错误: {filename}.json，{exception.Message}");
            return;
        }

        bool ValidFlags(List<StoryFlagChange> flags) =>
            flags == null || flags.TrueForAll(flag => flag != null && !string.IsNullOrWhiteSpace(flag.key));
        if (data?.dialogues == null || !ValidFlags(data.completionFlags) ||
            !data.dialogues.TrueForAll(entry => entry != null &&
                (entry.choices == null || entry.choices.TrueForAll(choice => choice != null && ValidFlags(choice.flags)))))
        {
            Debug.LogError($"对话文件格式错误: {filename}.json");
            return;
        }

        if (StoryProgressionManager.Instance == null)
        {
            Debug.LogError("无法打开剧情对话：缺少 StoryProgressionManager");
            return;
        }

        completionFlags = data.completionFlags;
        suppressTraining = data.suppressTraining;

        foreach (var entry in data.dialogues)
        {
            if ((entry.choices?.Count ?? 0) > choiceButtons.Length)
            {
                Debug.LogError($"对话选项数量超过面板配置: {filename}");
                dialogueEntries.Clear();
                return;
            }
            if (StoryConditionEvaluator.AreMet(entry.conditions, true))
            {
                dialogueEntries.Add(entry);
            }
        }

        currentIndex = 0;

        if (dialogueEntries.Count > 0)
            ShowDialogue(0);
    }

    public bool IsGameCompleted()
    {
        if (string.IsNullOrEmpty(completionFlagKey)) return false;
        return StoryProgressionManager.Instance != null && StoryProgressionManager.Instance.GetFlag(completionFlagKey);
    }

    /// <summary>
    /// 下一句对话（供按钮调用）
    /// </summary>
    public void NextLine()
    {
        if (!isDialogueActive) return;
        if (isTyping)
        {
            StopCoroutine(typingCoroutine);
            if (detailText != null)
            {
                detailText.text = dialogueEntries[currentIndex].content;
            }
            isTyping = false;
            typingCoroutine = null;
            UpdateButtonVisibility();
        }
        else if (HasChoices)
            ChooseResponse(selectedChoice);
        else if (currentIndex < dialogueEntries.Count - 1)
        {
            currentIndex++;
            ShowDialogue(currentIndex);
        }
    }

    void ShowDialogue(int index)
    {
        if (index < 0 || index >= dialogueEntries.Count)
        {
            Debug.LogWarning($"[DialoguesModern] ShowDialogue 索引无效: index={index}, Count={dialogueEntries.Count}");
            return;
        }

        isDialogueActive = true;

        DialogueEntry entry = dialogueEntries[index];
        selectedChoice = 0;
        previousChoiceDirection = 0;

        bool isRoleA = entry.roleName == "我";
        if (currentNPCInteraction != null)
            currentNPCInteraction.SetDialogueSpeaking(entry.roleName == currentNPCInteraction.DisplayName);

        if (roleAImage != null && roleBImage != null && roleAImage == roleBImage)
            Debug.LogError("[DialoguesModern] roleAImage 和 roleBImage 引用了同一个 Image 组件！请在 Inspector 中分别拖入不同的 Image！");

        if (roleAImage != null)
        {
            roleAImage.sprite = roleADefaultSprite;
            Color roleAColor = isRoleA ? activeRoleColor : inactiveRoleColor;
            roleAImage.color = roleAColor;
            roleAImage.canvasRenderer.SetColor(roleAColor);
        }
        if (roleBImage != null)
        {
            roleBImage.sprite = roleBDefaultSprite;
            Color roleBColor = !isRoleA ? activeRoleColor : inactiveRoleColor;
            roleBImage.color = roleBColor;
            roleBImage.canvasRenderer.SetColor(roleBColor);
        }

        if (roleNameText != null)
            roleNameText.text = entry.roleName + ":";
        else
            Debug.LogWarning("[DialoguesModern] roleNameText 为空！");

        if (typingCoroutine != null)
            StopCoroutine(typingCoroutine);
        typingCoroutine = StartCoroutine(TypewriterEffect(entry.content));

        UpdateButtonVisibility();
    }

    private void UpdateButtonVisibility()
    {
        bool isLastLine = currentIndex >= dialogueEntries.Count - 1;
        bool showChoices = HasChoices && !isTyping;
        if (choicesPanel != null)
        {
            bool justOpened = showChoices && !choicesPanel.activeSelf;
            choicesPanel.SetActive(showChoices);
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                bool visible = showChoices && i < dialogueEntries[currentIndex].choices.Count;
                choiceButtons[i].gameObject.SetActive(visible);
                if (visible) choiceButtons[i].GetComponentInChildren<TMP_Text>().text = dialogueEntries[currentIndex].choices[i].text;
            }
            if (justOpened) choiceButtons[0].Select();
        }

        if (nextLineButton != null)
            nextLineButton.SetActive(!isLastLine && !HasChoices);

        if (!hideButtonsOnStart) return;

        bool shouldShowButtons = isLastLine && !isTyping && !HasChoices && !IsGameCompleted();

        if (returnButton != null)
            returnButton.SetActive(shouldShowButtons);

        if (GameButton != null)
            GameButton.SetActive(shouldShowButtons && !suppressTraining);
    }

    private void FinishDialogue()
    {
        CommitDialogue();
        ManualClose();
    }

    private void CommitDialogue()
    {
        isDialogueActive = false;
        currentNPCInteraction?.SetDialogueSpeaking(false);
        if ((completionFlags?.Count ?? 0) > 0 || pendingChoiceFlags.Count > 0)
            StoryProgressionManager.Instance.CommitDialogueFlags(completionFlags, pendingChoiceFlags);
        OnDialogueFinished?.Invoke();
    }

    public bool CompleteForTraining()
    {
        if (!isDialogueActive || !CanStartMiniGame) return false;
        CommitDialogue();
        return true;
    }

    public void ChooseResponse(int index)
    {
        if (!isDialogueActive || isTyping || !HasChoices || index < 0 || index >= dialogueEntries[currentIndex].choices.Count) return;
        var choice = dialogueEntries[currentIndex].choices[index];
        if (choice.flags != null) pendingChoiceFlags.AddRange(choice.flags);
        dialogueEntries.Insert(currentIndex + 1, new DialogueEntry { roleName = choice.roleName, content = choice.response });
        currentIndex++;
        ShowDialogue(currentIndex);
    }

    // 打字机效果协程
    IEnumerator TypewriterEffect(string content)
    {
        isTyping = true;
        if (detailText != null)
        {
            detailText.text = "";
        }

        foreach (char c in content)
        {
            if (detailText != null)
                detailText.text += c;
            yield return new WaitForSeconds(typewriterSpeed);
        }

        isTyping = false;
        typingCoroutine = null;
        UpdateButtonVisibility();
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
        NPCInteraction npc = currentNPCInteraction;
        gameObject.SetActive(false);
        if (npc != null) npc.EndInteraction();
    }

}
