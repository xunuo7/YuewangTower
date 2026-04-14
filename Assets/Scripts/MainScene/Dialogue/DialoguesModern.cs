using System.Collections;
using System.Collections.Generic;
using System.Xml;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class DialoguesModern : MonoBehaviour
{
    [Header("角色显示")]
    [SerializeField] private GameObject roleA;      // 角色A
    [SerializeField] private GameObject roleB;      // 角色B

    [Header("文本")]
    [SerializeField] private TMP_Text roleNameText; // 角色名文本
    [SerializeField] private TMP_Text detailText;   // 对话内容文本

    [Header("打字机效果")]
    [SerializeField] private float typewriterSpeed = 0.05f; // 打字效果速度

    [Header("场景管理")]
    [SerializeField] private string miniGameSceneName = "MiniGameScene"; // 小游戏场景名称
    [SerializeField] private bool saveStateOnClose = true; // 关闭时是否保存状态

    private List<DialogueEntry> dialogueEntries = new List<DialogueEntry>();
    private int currentIndex = 0;
    private bool isTyping = false;                  // 是否正在打字
    private Coroutine typingCoroutine;              // 打字协程
    private bool isMiniGameLoading = false;         // 是否正在加载小游戏
    private string currentNPCID = "";               // 当前NPC的ID
    private NPCInteraction currentNPCInteraction;   // 当前NPC交互脚本

    // 用于记录对话条目的辅助类
    private class DialogueEntry
    {
        public string roleName;
        public string content;
    }

    void Start()
    {
        LoadDialogues();
        if (dialogueEntries.Count > 0)
            ShowDialogue(0);

        // 订阅场景事件
        SubscribeToSceneEvents();
    }

    void OnEnable()
    {
    }

    private void SubscribeToSceneEvents()
    {
        if (OptimizedSceneManager.Instance != null)
        {
            OptimizedSceneManager.Instance.OnSceneLoaded += OnSceneLoaded;
            OptimizedSceneManager.Instance.OnReturnedToMain += OnReturnedToMain;
        }
    }

    private void OnDestroy()
    {
        if (OptimizedSceneManager.Instance != null)
        {
            OptimizedSceneManager.Instance.OnSceneLoaded -= OnSceneLoaded;
            OptimizedSceneManager.Instance.OnReturnedToMain -= OnReturnedToMain;
        }
    }

    private void OnSceneLoaded(string sceneName)
    {
        if (sceneName == miniGameSceneName)
        {
            isMiniGameLoading = true;
            gameObject.SetActive(false);
        }
    }

    private void OnReturnedToMain()
    {
        isMiniGameLoading = false;
    }

    void Update()
    {
        // 不使用键盘/鼠标快捷键，所有交互通过按钮完成
    }

    void LoadDialogues()
    {
        // 使用TextAsset直接读取XML数据
        TextAsset xmlFile = Resources.Load<TextAsset>("dialogues");
        if (xmlFile == null)
        {
            Debug.LogError("未找到对话文件: Assets/Resources/dialogues.xml");
            return;
        }

        XmlDocument doc = new XmlDocument();
        doc.LoadXml(xmlFile.text);

        XmlNodeList nodes = doc.SelectSingleNode("dialogues").ChildNodes;
        foreach (XmlNode node in nodes)
        {
            XmlElement element = (XmlElement)node;
            dialogueEntries.Add(new DialogueEntry
            {
                roleName = element.SelectSingleNode("role").InnerText,
                content = element.SelectSingleNode("detail").InnerText
            });
        }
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
            detailText.text = dialogueEntries[currentIndex].content;
            isTyping = false;
        }
        else
        {
            currentIndex++;
            if (currentIndex < dialogueEntries.Count)
                ShowDialogue(currentIndex);
            else
                ManualClose();
        }
    }

    void ShowDialogue(int index)
    {
        DialogueEntry entry = dialogueEntries[index];

        // 切换角色显示
        bool isRoleA = entry.roleName == "A";
        if (roleA != null) roleA.SetActive(isRoleA);
        if (roleB != null) roleB.SetActive(!isRoleA);

        // 设置角色名
        if (roleNameText != null)
            roleNameText.text = entry.roleName + ":";

        // 打字机效果
        if (typingCoroutine != null)
            StopCoroutine(typingCoroutine);
        typingCoroutine = StartCoroutine(TypewriterEffect(entry.content));
    }

    // 打字机效果协程
    IEnumerator TypewriterEffect(string content)
    {
        isTyping = true;
        if (detailText != null)
            detailText.text = "";

        foreach (char c in content)
        {
            if (detailText != null)
                detailText.text += c;
            yield return new WaitForSeconds(typewriterSpeed);
        }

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
    /// 加载小游戏 - 转发给 NPCInteraction 处理
    /// </summary>
    public void LoadMiniGame()
    {
        if (currentNPCInteraction != null)
        {
            currentNPCInteraction.OnMiniGameButtonClick();
        }
        else
        {
            Debug.LogWarning("currentNPCInteraction 为空，无法加载小游戏");
        }
    }

    /// <summary>
    /// 手动关闭对话 - 转发给 NPCInteraction 处理
    /// </summary>
    public void ManualClose()
    {
        if (currentNPCInteraction != null)
        {
            currentNPCInteraction.EndInteraction();
        }
        else
        {
            Debug.LogWarning("currentNPCInteraction 为空，无法关闭对话");
        }
    }
}