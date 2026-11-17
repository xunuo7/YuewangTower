using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using YuewangTower.Input;

/// <summary>在现有 Canvas 显示当前交谈对象和对话操作，与玩家使用同一个目标。</summary>
public class NpcInteractionPrompt : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text label;

    private void LateUpdate()
    {
        string message = null;
        if (!PlayerControlGate.IsBlocked(PlayerControlChannel.UI) && !(GameFlowManager.Instance?.IsPaused ?? false))
        {
            DialoguesModern dialogue = DialoguesModern.Instance;
            if (dialogue != null && dialogue.IsDialogueActive)
                message = dialogue.InputHint;
            else if (!PlayerControlGate.IsBlocked(PlayerControlChannel.Interact))
            {
                NPCInteraction target = PlayerControl.instance != null ? PlayerControl.instance.InteractionTarget : null;
                if (target != null)
                {
                    string reason = target.UnavailableReason;
                    message = string.IsNullOrEmpty(reason)
                        ? $"[{GameInput.NpcInteract.GetBindingDisplayString()}] 与{target.DisplayName}交谈"
                        : $"{target.DisplayName} · {reason}";
                    if (string.IsNullOrEmpty(reason) && target.dialoguesModern != null && target.dialoguesModern.IsGameCompleted())
                        message += " · 训练已完成";
                }
            }
        }
        bool visible = !string.IsNullOrEmpty(message);
        if (panel.activeSelf != visible) panel.SetActive(visible);
        if (visible && label.text != message) label.text = message;
    }

    private void OnDisable()
    {
        if (panel != null) panel.SetActive(false);
    }
}
