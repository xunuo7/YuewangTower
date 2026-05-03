using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;

public class ChatPrefab : MonoBehaviour
{
    [SerializeField] private TMP_Text m_Text;

    private int m_UserIndex = -1;
    private System.Action<int> m_OnClickAction;

    public void SetText(string _text)
    {
        if (m_Text != null)
        {
            m_Text.text = _text;
        }
    }

    public void SetUserIndex(int _index)
    {
        m_UserIndex = _index;
    }

    public int GetUserIndex()
    {
        return m_UserIndex;
    }

    public void SetOnClickAction(System.Action<int> _action)
    {
        m_OnClickAction = _action;

        EventTrigger trigger = GetComponent<EventTrigger>();
        if (trigger == null)
            trigger = gameObject.AddComponent<EventTrigger>();

        trigger.triggers.Clear();

        EventTrigger.Entry entry = new EventTrigger.Entry();
        entry.eventID = EventTriggerType.PointerClick;
        entry.callback = new EventTrigger.TriggerEvent();
        entry.callback.AddListener((data) =>
        {
            if (m_OnClickAction != null)
            {
                m_OnClickAction(m_UserIndex);
            }
        });

        trigger.triggers.Add(entry);
    }
}
