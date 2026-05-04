using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.Networking;

public class ChatManager : MonoBehaviour
{
    #region UI组件
    [SerializeField] private GameObject m_ChatPanel;
    public TMP_InputField inputField;
    [SerializeField] private TMP_Text displayText;
    [SerializeField] private AudioSource m_AudioSource;
    [SerializeField] private Button m_CommitMsgBtn;
    #endregion

    #region 动画控制
    [SerializeField] private Animator m_Animator;
    [SerializeField] private bool m_IsVoiceMode = true;
    [SerializeField] private bool m_CreateVoiceMode = false;
    #endregion

    #region 语音识别
    [SerializeField] private bool m_AutoSend = true;
    [SerializeField] private Button m_VoiceInputBotton;
    [SerializeField] private TMP_Text m_VoiceBottonText;
    [SerializeField] private TMP_Text m_RecordTips;
    [SerializeField] private VoiceInputs m_VoiceInputs;
    [SerializeField] private AliyunSTT m_AliyunSTT;
    [SerializeField] private AliyunTTS m_AliyunTTS;
    #endregion

    #region 打字效果
    [SerializeField] private float m_WordWaitTime = 0.2f;
    [SerializeField] private bool m_WriteState = false;
    #endregion

    #region 消息显示
    private const string COLOR_VISITOR = "blue";
    private const string COLOR_LINGYU = "green";
    private const string COLOR_THINKING = "#808080";
    private string m_PendingAiPrefix = "";
    private string m_CurrentAiResponse = "";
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

    public ScrollRect scrollRect;

    private string backendUrl = "http://localhost:5000/api/chat";

    public System.Action OnRequestClose;
    public System.Action OnRequestShowHistory;

    private void Awake()
    {
        if (m_CommitMsgBtn != null)
            m_CommitMsgBtn.onClick.AddListener(delegate { SendData(); });
        if (inputField != null)
            inputField.onSubmit.AddListener(delegate { SendData(); });
        RegistButtonEvent();
    }

    public void SendData()
    {
        SetAnimator("state", 1);
        if (inputField.text.Equals(""))
            return;

        if (m_CreateVoiceMode)
        {
            CallBack(inputField.text);
            inputField.text = "";
            return;
        }

        m_ChatHistory.Add(inputField.text);
        string _msg = inputField.text;

        inputField.text = "";
        displayText.text += $"\n<color={COLOR_VISITOR}>访客:</color> {_msg}\n";
        m_PendingAiPrefix = $"<color={COLOR_LINGYU}>灵雨:</color> ";
        m_CurrentAiResponse = "";
        displayText.text += $"<color={COLOR_THINKING}>灵雨: 思考中...</color>";

        DeepSeekDialogueManager.GetInstance().SendMessageToDeepSeek(_msg, CallBack);
    }

    public void SendData(string _postWord)
    {
        if (_postWord.Equals(""))
            return;

        if (m_CreateVoiceMode)
        {
            CallBack(_postWord);
            inputField.text = "";
            return;
        }

        m_ChatHistory.Add(_postWord);
        string _msg = _postWord;

        inputField.text = "";
        displayText.text += $"\n<color={COLOR_VISITOR}>访客:</color> {_msg}\n";
        m_PendingAiPrefix = $"<color={COLOR_LINGYU}>灵雨:</color> ";
        m_CurrentAiResponse = "";
        displayText.text += $"<color={COLOR_THINKING}>灵雨: 思考中...</color>";

        SetAnimator("state", 1);

        DeepSeekDialogueManager.GetInstance().SendMessageToDeepSeek(_msg, CallBack);
    }

    private void CallBack(string _response)
    {
        if (string.IsNullOrEmpty(_response))
        {
            displayText.text = displayText.text.Replace($"<color={COLOR_THINKING}>灵雨: 思考中...</color>", $"<color={COLOR_LINGYU}>灵雨:</color> 抱歉，未收到回复");
            SetAnimator("state", 0);
            return;
        }

        _response = _response.Trim();
        displayText.text = displayText.text.Replace($"<color={COLOR_THINKING}>灵雨: 思考中...</color>", m_PendingAiPrefix);
        SetAnimator("state", 2);

        UnityEngine.Debug.Log("收到AI回复：" + _response);

        m_ChatHistory.Add(_response);

        SpeakText(_response);

        m_CurrentAiResponse = _response;

        if (!m_IsVoiceMode)
        {
            StartTypeWords(_response);
            return;
        }

        StartTypeWords(_response);
    }

    private void RegistButtonEvent()
    {
        if (m_VoiceInputBotton == null || m_VoiceInputBotton.GetComponent<EventTrigger>())
            return;

        EventTrigger _trigger = m_VoiceInputBotton.gameObject.AddComponent<EventTrigger>();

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
        if (m_VoiceBottonText != null)
            m_VoiceBottonText.text = "录音中...";
        if (m_RecordTips != null)
            m_RecordTips.text = "请说话...";
        if (m_VoiceInputs != null)
            m_VoiceInputs.StartRecordAudio();
    }

    private void OnVoiceButtonUp()
    {
        if (m_VoiceBottonText != null)
            m_VoiceBottonText.text = "按住说话";
        if (m_RecordTips != null)
            m_RecordTips.text = "";

        if (m_VoiceInputs != null)
        {
            m_VoiceInputs.StopRecordAudio((clip) =>
            {
                if (m_AutoSend && clip != null)
                {
                    if (m_RecordTips != null)
                        m_RecordTips.text = "识别中...";

                    if (m_AliyunSTT != null)
                    {
                        m_AliyunSTT.RecognizeAudio(clip, (recognizedText) =>
                        {
                            if (!string.IsNullOrEmpty(recognizedText))
                            {
                                if (m_RecordTips != null)
                                    m_RecordTips.text = "";
                                inputField.text = recognizedText;
                                SendData(recognizedText);
                            }
                            else
                            {
                                if (m_RecordTips != null)
                                    m_RecordTips.text = "识别失败，请重试";
                            }
                        });
                    }
                }
            });
        }
    }

    private void PlayVoice(AudioClip _clip, string _response)
    {
        if (m_AudioSource != null && _clip != null)
        {
            m_AudioSource.clip = _clip;
            m_AudioSource.Play();
            UnityEngine.Debug.Log("音频时长：" + _clip.length);
        }
        StartTypeWords(_response);
        SetAnimator("state", 2);
    }

    private void StartTypeWords(string _msg)
    {
        if (_msg == "")
            return;

        m_WriteState = true;
        StartCoroutine(SetTextPerWord(_msg));
    }

    private IEnumerator SetTextPerWord(string _msg)
    {
        int currentPos = 0;
        displayText.text = m_PendingAiPrefix;

        while (m_WriteState)
        {
            yield return new WaitForSeconds(m_WordWaitTime);
            currentPos++;
            if (currentPos <= _msg.Length)
            {
                displayText.text = m_PendingAiPrefix + _msg.Substring(0, currentPos);
            }
            m_WriteState = currentPos < _msg.Length;
        }

        m_PendingAiPrefix = "";
        m_CurrentAiResponse = "";
        SetAnimator("state", 0);
    }

    public void OpenAndGetHistory()
    {
        if (m_ChatPanel != null)
            m_ChatPanel.SetActive(false);
        if (m_HistoryPanel != null)
            m_HistoryPanel.SetActive(true);

        ClearChatBox();
        StartCoroutine(GetHistoryChatInfo());

        OnRequestShowHistory?.Invoke();
    }

    public void BackChatMode()
    {
        if (m_ChatPanel != null)
            m_ChatPanel.SetActive(true);
        if (m_HistoryPanel != null)
            m_HistoryPanel.SetActive(false);

        OnRequestClose?.Invoke();
    }

    private void ClearChatBox()
    {
        while (m_TempChatBox.Count != 0)
        {
            if (m_TempChatBox[0])
            {
                Destroy(m_TempChatBox[0].gameObject);
                m_TempChatBox.RemoveAt(0);
            }
        }
        m_TempChatBox.Clear();
    }

    private IEnumerator GetHistoryChatInfo()
    {
        yield return new WaitForEndOfFrame();

        m_UserIndexToRobotIndex.Clear();
        m_CurrentExpandedIndex = -1;

        for (int i = 0; i < m_ChatHistory.Count; i++)
        {
            if (i % 2 == 0)
            {
                int userIndex = i;
                int robotIndex = i + 1;

                ChatPrefab _sendChat = Instantiate(m_PostChatPrefab, m_rootTrans.transform);
                _sendChat.SetText(m_ChatHistory[userIndex]);
                _sendChat.SetUserIndex(userIndex);
                _sendChat.SetOnClickAction(OnPostChatClicked);
                _sendChat.gameObject.SetActive(true);
                m_TempChatBox.Add(_sendChat.gameObject);

                if (robotIndex < m_ChatHistory.Count)
                {
                    m_UserIndexToRobotIndex[userIndex] = robotIndex;
                }

                if (robotIndex < m_ChatHistory.Count)
                {
                    ChatPrefab _reChat = Instantiate(m_RobotChatPrefab, m_rootTrans.transform);
                    _reChat.SetText(m_ChatHistory[robotIndex]);
                    _reChat.SetUserIndex(robotIndex);
                    _reChat.gameObject.SetActive(false);
                    m_TempChatBox.Add(_reChat.gameObject);
                }
            }
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(m_rootTrans);
        StartCoroutine(TurnToLastLine());
    }

    private void OnPostChatClicked(int userIndex)
    {
        if (m_CurrentExpandedIndex == userIndex)
        {
            int robotIndex;
            if (m_UserIndexToRobotIndex.TryGetValue(userIndex, out robotIndex))
            {
                SetRobotChatVisible(robotIndex, false);
            }
            m_CurrentExpandedIndex = -1;
            return;
        }

        if (m_CurrentExpandedIndex != -1)
        {
            int prevRobotIndex;
            if (m_UserIndexToRobotIndex.TryGetValue(m_CurrentExpandedIndex, out prevRobotIndex))
            {
                SetRobotChatVisible(prevRobotIndex, false);
            }
        }

        int newRobotIndex;
        if (m_UserIndexToRobotIndex.TryGetValue(userIndex, out newRobotIndex))
        {
            SetRobotChatVisible(newRobotIndex, true);
        }

        m_CurrentExpandedIndex = userIndex;
    }

    private void SetRobotChatVisible(int robotIndex, bool visible)
    {
        foreach (GameObject obj in m_TempChatBox)
        {
            ChatPrefab prefab = obj.GetComponent<ChatPrefab>();
            if (prefab != null && prefab.GetUserIndex() == robotIndex)
            {
                obj.SetActive(visible);
                break;
            }
        }
    }

    private IEnumerator TurnToLastLine()
    {
        yield return new WaitForEndOfFrame();
        if (m_ScroTectObject != null)
            m_ScroTectObject.verticalNormalizedPosition = 0;
    }

    private void SetAnimator(string _para, int _value)
    {
        if (m_Animator == null)
            return;
        m_Animator.SetInteger(_para, _value);
    }

    public void ShowChat()
    {
        if (m_ChatPanel != null)
            m_ChatPanel.SetActive(true);
        if (m_HistoryPanel != null)
            m_HistoryPanel.SetActive(false);
        gameObject.SetActive(true);
    }

    public void HideChat()
    {
        gameObject.SetActive(false);
    }

    public bool IsChatVisible()
    {
        return gameObject.activeSelf && (m_ChatPanel == null || m_ChatPanel.activeSelf);
    }

    public void SpeakText(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        StopSpeaking();

        if (m_AliyunTTS != null)
        {
            m_AliyunTTS.Speak(text);
        }
    }

    public void StopSpeaking()
    {
        if (m_AliyunTTS != null)
        {
            m_AliyunTTS.Stop();
        }
    }

    void OnDestroy()
    {
        StopSpeaking();
    }
}
