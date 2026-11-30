using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class ChatManager : MonoBehaviour
{
    #region UI组件
    [SerializeField] private GameObject m_ChatPanel;
    public TMP_InputField inputField;
    [SerializeField] private TMP_Text displayText;
    #endregion

    #region 动画控制
    [SerializeField] private Animator m_Animator;
    [SerializeField] private bool m_CreateVoiceMode = false;
    #endregion

    #region 语音识别
    [SerializeField] private bool m_AutoSend = true;
    [SerializeField] private Button m_VoiceInputBotton;
    [SerializeField] private TMP_Text m_VoiceBottonText;
    [SerializeField] private TMP_Text m_RecordTips;
    [SerializeField] private VoiceInputs m_VoiceInputs;
    [SerializeField] private BaiduSpeechService speech;
    private bool recordingVoice, recognizingVoice;
    private AudioClip pendingVoiceClip;
    #endregion

    #region 打字效果
    [SerializeField] private float m_WordWaitTime = 0.2f;
    private const float MinThinkDuration = 0.85f;
    private Coroutine typing;
    private bool waitingForReply;
    private int replySequence;
    #endregion

    #region 消息显示
    private const string COLOR_VISITOR = "#9B4134";
    private const string COLOR_LINGYU = "#2E6F65";
    private const string COLOR_THINKING = "#8A806F";
    private const string VoicePrompt = "按住说话 · 语音";
    private const string InputHint = "Enter 发送 · 滚动查看问答 · 点击「问答卷宗」回看此前的交谈";
    private TMP_FontAsset journalFont;
    private ScrollRect conversationScroll;
    private string m_PendingAiPrefix = "";
    #endregion

    #region 历史记录
    [SerializeField] private List<string> m_ChatHistory;
    [SerializeField] private List<GameObject> m_TempChatBox;
    [SerializeField] private GameObject m_HistoryPanel;
    [SerializeField] private RectTransform m_rootTrans;
    [SerializeField] private ChatPrefab m_PostChatPrefab;
    [SerializeField] private ChatPrefab m_RobotChatPrefab;
    [SerializeField] private ScrollRect m_ScroTectObject;
    private Dictionary<int, int> m_UserIndexToRobotIndex = new Dictionary<int, int>();
    private int m_CurrentExpandedIndex = -1;
    #endregion

    private void Awake()
    {
        BuildJournal();
        if (m_Animator != null) m_Animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        if (inputField != null)
            inputField.onSubmit.AddListener(delegate { SendData(); });
        RegistButtonEvent();
    }

    private void BuildJournal()
    {
        var canvas = m_HistoryPanel.GetComponentInParent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        journalFont = GameplayOverlay.CreateFont(GameplayOverlay.Theme.textFont);
        foreach (var label in canvas.GetComponentsInChildren<TMP_Text>(true))
        {
            label.font = journalFont;
            label.fontSharedMaterial = journalFont.material;
            label.color = GameplayOverlay.Ink;
            label.rectTransform.localScale = Vector3.one;
        }
        void Place(RectTransform rect, Transform parent, float x, float y, float w, float h)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.localScale = Vector3.one;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
        }
        void SkinButton(Button button, Transform parent, float x, float y, float w, float h, string title, Color color)
        {
            Place((RectTransform)button.transform, parent, x, y, w, h);
            var image = button.GetComponent<Image>();
            image.sprite = GameplayOverlay.Ornate("InkBrushSweep");
            image.type = Image.Type.Simple;
            image.color = color;
            var label = button.GetComponentInChildren<TMP_Text>(true);
            GameplayOverlay.Stretch(label.rectTransform);
            label.fontSize = 22;
            label.color = GameplayOverlay.Paper;
            label.alignment = TextAlignmentOptions.Center;
            label.text = title;
        }
        var backdrop = GameplayOverlay.Rect(canvas.transform, "LingyuBackdrop", 0, 0, 0, 0);
        GameplayOverlay.Stretch(backdrop);
        GameplayOverlay.Fill(backdrop, new Color32(80, 111, 109, 255)).raycastTarget = false;
        backdrop.SetAsFirstSibling();
        var portrait = canvas.GetComponentsInChildren<RawImage>(true).Single(p => p.texture is RenderTexture);
        Place(portrait.rectTransform, canvas.transform, 1110, 92, 450, 808);
        float cropWidth = (450f / 808f) / ((float)portrait.texture.width / portrait.texture.height);
        portrait.uvRect = new Rect((1 - cropWidth) * .5f, 0, cropWidth, 1);
        portrait.raycastTarget = false;
        portrait.rectTransform.SetSiblingIndex(1);
        var panel = (RectTransform)m_ChatPanel.transform;
        var history = (RectTransform)m_HistoryPanel.transform;
        Place(panel, canvas.transform, 50, 112, 1040, 650);
        Place(history, canvas.transform, 50, 112, 1040, 650);
        foreach (var paper in new[] { panel, history })
        {
            var image = paper.GetComponent<Image>();
            image.sprite = GameplayOverlay.Ornate("ScrollBrocadeFrame");
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            GameplayOverlay.AddSlimRollers(paper, 20);
            GameplayOverlay.AddGoldTrim(paper, 56, 100, paper == panel ? 154 : 50);
        }
        panel.Find("BackGround").gameObject.SetActive(false);
        var returnButton = canvas.GetComponentsInChildren<Button>(true).Single(b => b.name == "ReturnButton");
        var historyButton = panel.Find("HistoryButton").GetComponent<Button>();
        var sendButton = panel.Find("EnterButton").GetComponent<Button>();
        SkinButton(returnButton, canvas.transform, 58, 30, 230, 42, "← 返回越王楼", GameplayOverlay.InkDark);
        SkinButton(historyButton, canvas.transform, 310, 30, 170, 42, "问答卷宗", GameplayOverlay.InkDark);
        SkinButton(sendButton, panel, 846, 517, 138, 49, "发送", GameplayOverlay.Cinnabar);
        SkinButton(m_VoiceInputBotton, canvas.transform, 58, 805, 230, 48, VoicePrompt, GameplayOverlay.Cinnabar);
        SkinButton(history.GetComponentInChildren<Button>(true), history, 820, 48, 162, 40, "返回问答", GameplayOverlay.InkDark);
        Place(m_RecordTips.rectTransform, canvas.transform, 312, 806, 760, 45);
        m_RecordTips.color = GameplayOverlay.Paper;
        m_RecordTips.fontSize = 17;
        m_RecordTips.alignment = TextAlignmentOptions.Left;
        m_RecordTips.text = "松开发送 · 灵雨将为你朗读";
        var seal = GameplayOverlay.OrnateImage(panel, "LingyuSeal", Vector2.up, Vector2.up, 57, -51, 29, 29, "SealBadge", Color.white);
        GameplayOverlay.Label(GameplayOverlay.Rect(seal.transform, "Glyph", 0, 0, 29, 29), journalFont, 18,
            GameplayOverlay.Paper, TextAlignmentOptions.Center, "灵");
        GameplayOverlay.Label(GameplayOverlay.Rect(panel, "Title", 100, 45, 570, 44), journalFont, 29,
            GameplayOverlay.Ink, TextAlignmentOptions.Left, "灵雨书阁 · 游历问答");
        GameplayOverlay.Label(GameplayOverlay.Rect(panel, "Subtitle", 680, 54, 300, 28), journalFont, 15,
            GameplayOverlay.Muted, TextAlignmentOptions.Right, "典籍与旅途见闻 · 随行解锁");
        GameplayOverlay.Label(GameplayOverlay.Rect(history, "Title", 56, 45, 700, 44), journalFont, 29,
            GameplayOverlay.Ink, TextAlignmentOptions.Left, "灵雨书阁 · 问答卷宗");
        conversationScroll = panel.GetComponentInChildren<ScrollRect>(true);
        Place((RectTransform)conversationScroll.transform, panel, 56, 120, 928, 307);
        conversationScroll.GetComponent<Image>().color = Color.clear;
        conversationScroll.horizontal = false;
        conversationScroll.scrollSensitivity = 28;
        conversationScroll.horizontalScrollbar.gameObject.SetActive(false);
        GameplayOverlay.Stretch(conversationScroll.viewport);
        conversationScroll.viewport.offsetMax = new Vector2(-14, 0);
        conversationScroll.viewport.GetComponent<Mask>().showMaskGraphic = false;
        var content = conversationScroll.content;
        content.anchorMin = new Vector2(0, 1);
        content.anchorMax = Vector2.one;
        content.pivot = new Vector2(.5f, 1);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;
        var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        var fit = content.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        displayText.fontSize = 21;
        displayText.lineSpacing = 7;
        displayText.paragraphSpacing = 10;
        displayText.alignment = TextAlignmentOptions.TopLeft;
        displayText.textWrappingMode = TextWrappingModes.Normal;
        displayText.text = "<color=" + COLOR_LINGYU + "><b>灵雨</b></color>　欢迎来到灵雨书阁。\n\n你可以询问旅途中的操作、人物与见闻。未曾听过的往事，会随探索逐步展开。";
        GameplayOverlay.Label(GameplayOverlay.Rect(panel, "TopicsTitle", 56, 445, 105, 30), journalFont, 18,
            GameplayOverlay.Cinnabar, TextAlignmentOptions.Left, "常问典故：");
        var topics = new[] { (Title: "全部操作键位", Question: "全部键位"), (Title: "阿禾与陶灯", Question: "阿禾与陶灯"),
            (Title: "马鞍里的旧信", Question: "马鞍里的旧信"), (Title: "祈雨陶盏裂纹", Question: "祈雨陶盏裂纹") };
        for (int i = 0; i < topics.Length; i++)
        {
            var rect = GameplayOverlay.Rect(panel, "Topic_" + i, 163 + i * 201, 442, 195, 35);
            var image = GameplayOverlay.Fill(rect, new Color(.55f, .3f, .2f, .06f));
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            string question = topics[i].Question;
            button.onClick.AddListener(() => SendData(question));
            GameplayOverlay.Label(GameplayOverlay.Rect(rect, "Title", 0, 0, 195, 35), journalFont, 17,
                GameplayOverlay.Muted, TextAlignmentOptions.Center, topics[i].Title);
        }
        Place((RectTransform)inputField.transform, panel, 56, 508, 760, 68);
        inputField.GetComponent<Image>().color = new Color(1, 1, 1, .07f);
        GameplayOverlay.Stretch(inputField.textViewport);
        inputField.textViewport.offsetMin = new Vector2(8, 8);
        inputField.textViewport.offsetMax = new Vector2(-8, -8);
        inputField.textComponent.fontSize = 21;
        var placeholder = (TMP_Text)inputField.placeholder;
        placeholder.fontSize = 20;
        placeholder.fontStyle = FontStyles.Normal;
        placeholder.color = GameplayOverlay.Muted;
        placeholder.text = "请在此书写所问……";
        GameplayOverlay.Fill(GameplayOverlay.Rect(panel, "InputRule", 76, 586, 888, 1), new Color(.4f, .33f, .23f, .5f)).raycastTarget = false;
        GameplayOverlay.Label(GameplayOverlay.Rect(panel, "InputHint", 76, 596, 888, 24), journalFont, 14,
            GameplayOverlay.Muted, TextAlignmentOptions.Left, InputHint);
        Place((RectTransform)m_ScroTectObject.transform, history, 56, 120, 928, 450);
        m_ScroTectObject.GetComponent<Image>().color = Color.clear;
        m_ScroTectObject.horizontal = false;
        m_ScroTectObject.scrollSensitivity = 28;
        if (m_ScroTectObject.horizontalScrollbar != null)
            m_ScroTectObject.horizontalScrollbar.gameObject.SetActive(false);
        GameplayOverlay.Stretch(m_ScroTectObject.viewport);
        m_ScroTectObject.viewport.offsetMax = new Vector2(-14, 0);
        var historyMask = m_ScroTectObject.viewport.GetComponent<Mask>();
        if (historyMask != null) historyMask.showMaskGraphic = false;
        m_rootTrans.anchorMin = new Vector2(0, 1);
        m_rootTrans.anchorMax = Vector2.one;
        m_rootTrans.pivot = new Vector2(.5f, 1);
        m_rootTrans.anchoredPosition = Vector2.zero;
        m_rootTrans.sizeDelta = Vector2.zero;
        var historyLayout = m_rootTrans.GetComponent<VerticalLayoutGroup>();
        historyLayout.padding = new RectOffset(0, 4, 4, 8);
        historyLayout.spacing = 10;
        historyLayout.childControlWidth = historyLayout.childControlHeight = true;
        historyLayout.childForceExpandWidth = true;
        historyLayout.childForceExpandHeight = false;
        historyLayout.childScaleWidth = historyLayout.childScaleHeight = false;
        var historyFitter = m_rootTrans.GetComponent<ContentSizeFitter>();
        if (historyFitter != null)
        {
            historyFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            historyFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }
        foreach (var bar in canvas.GetComponentsInChildren<Scrollbar>(true))
        {
            bar.GetComponent<Image>().color = new Color(.3f, .32f, .25f, .08f);
            bar.handleRect.GetComponent<Image>().color = new Color(.45f, .35f, .22f, .42f);
        }
        m_HistoryPanel.SetActive(false);
    }

    public void SendData() => SendData(inputField.text);

    public void SendData(string question)
    {
        if (waitingForReply || recognizingVoice || string.IsNullOrWhiteSpace(question)) return;
        if (!m_ChatPanel.activeSelf) BackChatMode();
        if (typing != null)
        {
            if (m_ChatHistory.Count > 0)
                displayText.text = m_PendingAiPrefix + m_ChatHistory[m_ChatHistory.Count - 1];
            StopCoroutine(typing);
            typing = null;
        }
        StopSpeaking();
        question = question.Trim();
        inputField.text = "";

        int seq = ++replySequence;
        float thinkStart = Time.realtimeSinceStartup;
        waitingForReply = true;
        SetAnimator("state", 1);

        if (m_CreateVoiceMode)
        {
            HandleReply(seq, thinkStart, question);
            return;
        }

        m_ChatHistory.Add(question);
        displayText.text += $"\n\n<color={COLOR_VISITOR}><b>访客</b></color>　{question}\n\n";
        m_PendingAiPrefix = displayText.text + $"<color={COLOR_LINGYU}><b>灵雨</b></color>　";
        displayText.text = m_PendingAiPrefix + $"<color={COLOR_THINKING}>正在翻阅典籍……</color>";
        DeepSeekDialogueManager.GetInstance().SendMessage(question, response => HandleReply(seq, thinkStart, response));
    }

    private void HandleReply(int seq, float thinkStart, string _response)
    {
        if (this == null || seq != replySequence) return;
        waitingForReply = false;
        bool isError = string.IsNullOrEmpty(_response);
        string finalText = isError ? "背景问答服务暂时未返回结果。" : _response.Trim();
        m_ChatHistory.Add(finalText);
        if (!isError) UnityEngine.Debug.Log("收到AI回复：" + finalText);
        typing = StartCoroutine(ThinkThenReplyRoutine(finalText, thinkStart, isError));
    }

    private IEnumerator ThinkThenReplyRoutine(string _response, float thinkStart, bool isError)
    {
        SetAnimator("state", 1);
        while (Time.realtimeSinceStartup - thinkStart < MinThinkDuration)
            yield return null;

        if (isError)
        {
            displayText.text = m_PendingAiPrefix + _response;
            m_PendingAiPrefix = "";
            typing = null;
            SetAnimator("state", 0);
            yield break;
        }

        // 先切到回答动作再逐字输出，并持续到全部文字输出结束后才恢复待机。
        displayText.text = m_PendingAiPrefix;
        SetAnimator("state", 2);
        SpeakText(_response);
        yield return SetTextPerWord(_response);
    }

    private void RegistButtonEvent()
    {
        if (m_VoiceInputBotton == null)
            return;

        EventTrigger _trigger = m_VoiceInputBotton.GetComponent<EventTrigger>();
        if (_trigger == null) _trigger = m_VoiceInputBotton.gameObject.AddComponent<EventTrigger>();

        EventTrigger.Entry _pointDown_entry = new EventTrigger.Entry();
        _pointDown_entry.eventID = EventTriggerType.PointerDown;
        _pointDown_entry.callback = new EventTrigger.TriggerEvent();
        _pointDown_entry.callback.AddListener((data) =>
        {
            OnVoiceButtonDown();
        });

        EventTrigger.Entry _pointUp_entry = new EventTrigger.Entry();
        _pointUp_entry.eventID = EventTriggerType.PointerUp;
        _pointUp_entry.callback = new EventTrigger.TriggerEvent();
        _pointUp_entry.callback.AddListener((data) =>
        {
            OnVoiceButtonUp();
        });

        _trigger.triggers.Add(_pointDown_entry);
        _trigger.triggers.Add(_pointUp_entry);
    }

    private void OnVoiceButtonDown()
    {
        if (recordingVoice || recognizingVoice || waitingForReply) return;
        recordingVoice = m_VoiceInputs != null && m_VoiceInputs.StartRecordAudio();
        if (!recordingVoice)
        {
            if (m_RecordTips != null) m_RecordTips.text = m_VoiceInputs != null ? m_VoiceInputs.LastError : "录音组件未绑定。";
            return;
        }
        if (m_VoiceBottonText != null)
            m_VoiceBottonText.text = "录音中...";
        if (m_RecordTips != null)
            m_RecordTips.text = "请说话...";
    }

    private void OnVoiceButtonUp()
    {
        if (!recordingVoice) return;
        recordingVoice = false;
        if (m_VoiceBottonText != null)
            m_VoiceBottonText.text = VoicePrompt;
        if (m_RecordTips != null)
            m_RecordTips.text = "";

        m_VoiceInputs.StopRecordAudio(clip =>
        {
            if (clip == null)
            {
                if (m_RecordTips != null) m_RecordTips.text = m_VoiceInputs.LastError;
                return;
            }
            if (speech == null)
            {
                Destroy(clip);
                if (m_RecordTips != null) m_RecordTips.text = "语音识别组件未绑定。";
                return;
            }
            recognizingVoice = true;
            pendingVoiceClip = clip;
            m_VoiceInputBotton.interactable = false;
            if (m_RecordTips != null) m_RecordTips.text = "识别中...";
            SetAnimator("state", 1);
            speech.RecognizeAudio(clip, recognizedText =>
            {
                Destroy(clip);
                pendingVoiceClip = null;
                if (this == null) return;
                recognizingVoice = false;
                m_VoiceInputBotton.interactable = true;
                if (!string.IsNullOrEmpty(recognizedText))
                {
                    if (m_RecordTips != null) m_RecordTips.text = "";
                    inputField.text = recognizedText;
                    if (m_AutoSend) SendData(recognizedText);
                    else SetAnimator("state", 0);
                }
                else
                {
                    SetAnimator("state", 0);
                    if (m_RecordTips != null) m_RecordTips.text = speech.LastError ?? "没有听清，请重试。";
                }
            });
        });
    }

    private IEnumerator SetTextPerWord(string _msg)
    {
        displayText.text = m_PendingAiPrefix;
        if (string.IsNullOrEmpty(_msg))
        {
            typing = null;
            m_PendingAiPrefix = "";
            SetAnimator("state", 0);
            yield break;
        }

        for (int currentPos = 1; currentPos <= _msg.Length; currentPos++)
        {
            yield return new WaitForSecondsRealtime(Mathf.Min(m_WordWaitTime, .035f));
            displayText.text = m_PendingAiPrefix + _msg.Substring(0, currentPos);
            conversationScroll.verticalNormalizedPosition = 0;
        }

        typing = null;
        m_PendingAiPrefix = "";
        SetAnimator("state", 0);
    }

    public void OpenAndGetHistory()
    {
        if (m_ChatPanel != null) m_ChatPanel.SetActive(false);
        if (m_HistoryPanel != null) m_HistoryPanel.SetActive(true);
        ClearChatBox();
        PopulateHistory();
    }

    public void BackChatMode()
    {
        if (m_ChatPanel != null) m_ChatPanel.SetActive(true);
        if (m_HistoryPanel != null) m_HistoryPanel.SetActive(false);
    }

    private void ClearChatBox()
    {
        foreach (var box in m_TempChatBox) if (box != null) Destroy(box);
        m_TempChatBox.Clear();
    }

    private void PopulateHistory()
    {
        m_UserIndexToRobotIndex.Clear();
        m_CurrentExpandedIndex = -1;
        for (int i = 0; i < m_ChatHistory.Count; i += 2)
        {
            int userIndex = i, robotIndex = i + 1;
            var sendChat = Instantiate(m_PostChatPrefab, m_rootTrans);
            StyleHistoryEntry(sendChat, true);
            sendChat.SetText(m_ChatHistory[userIndex]);
            sendChat.SetUserIndex(userIndex);
            sendChat.SetOnClickAction(OnPostChatClicked);
            sendChat.gameObject.SetActive(true);
            m_TempChatBox.Add(sendChat.gameObject);
            if (robotIndex >= m_ChatHistory.Count) continue;
            m_UserIndexToRobotIndex[userIndex] = robotIndex;
            var reChat = Instantiate(m_RobotChatPrefab, m_rootTrans);
            StyleHistoryEntry(reChat, false);
            reChat.SetText(m_ChatHistory[robotIndex]);
            reChat.SetUserIndex(robotIndex);
            reChat.gameObject.SetActive(false);
            m_TempChatBox.Add(reChat.gameObject);
        }
        RefreshHistoryLayout(true);
    }

    private void StyleHistoryEntry(ChatPrefab entry, bool visitor)
    {
        entry.transform.localScale = Vector3.one;
        foreach (var label in entry.GetComponentsInChildren<TMP_Text>(true))
        {
            label.font = journalFont;
            label.fontSharedMaterial = journalFont.material;
            label.fontSize = 20;
            label.lineSpacing = 5;
            label.alignment = TextAlignmentOptions.TopLeft;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.margin = Vector4.zero;
            label.color = visitor ? GameplayOverlay.Cinnabar : GameplayOverlay.Ink;
        }
        foreach (var image in entry.GetComponentsInChildren<Image>(true))
            image.color = visitor ? new Color(.58f, .24f, .18f, .08f) : new Color(.18f, .42f, .37f, .08f);
    }

    private void OnPostChatClicked(int userIndex)
    {
        bool collapse = m_CurrentExpandedIndex == userIndex;
        if (m_CurrentExpandedIndex != -1 && m_UserIndexToRobotIndex.TryGetValue(m_CurrentExpandedIndex, out int prev))
            SetRobotChatVisible(prev, false);
        m_CurrentExpandedIndex = !collapse && m_UserIndexToRobotIndex.TryGetValue(userIndex, out int next) ? userIndex : -1;
        if (m_CurrentExpandedIndex != -1) SetRobotChatVisible(m_UserIndexToRobotIndex[m_CurrentExpandedIndex], true);
        RefreshHistoryLayout(false);
    }

    private void SetRobotChatVisible(int robotIndex, bool visible)
    {
        foreach (var obj in m_TempChatBox)
        {
            var prefab = obj.GetComponent<ChatPrefab>();
            if (prefab != null && prefab.GetUserIndex() == robotIndex) { obj.SetActive(visible); break; }
        }
    }

    private void RefreshHistoryLayout(bool scrollToBottom)
    {
        if (m_rootTrans == null) return;
        // First rebuild sets horizontal width; second pass recalculates TMP wrapped height.
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(m_rootTrans);
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(m_rootTrans);
        if (scrollToBottom && m_ScroTectObject != null) m_ScroTectObject.verticalNormalizedPosition = 0;
    }

    private void SetAnimator(string _para, int _value)
    {
        if (m_Animator == null)
            return;
        m_Animator.SetInteger(_para, _value);
    }

    public void SpeakText(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        StopSpeaking();

        if (speech != null)
        {
            speech.Speak(text);
        }
    }

    public void StopSpeaking()
    {
        if (speech != null)
        {
            speech.StopSpeaking();
        }
    }

    void OnDestroy()
    {
        StopSpeaking();
        GameplayOverlay.ReleaseFont(journalFont);
        if (pendingVoiceClip != null) Destroy(pendingVoiceClip);
    }
}
