using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using YuewangTower.Input;

/// <summary>NPC 与塔层共用当前交互提示，目标由玩家控制器统一选取。</summary>
public class NpcInteractionPrompt : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text label;

    private void LateUpdate()
    {
        string message = null;
        if (GameplayOverlay.IsMainSceneVisible &&
            !PlayerControlGate.IsBlocked(PlayerControlChannel.UI) && !(GameFlowManager.Instance?.IsPaused ?? false))
        {
            DialoguesModern dialogue = DialoguesModern.Instance;
            if ((dialogue == null || !dialogue.IsDialogueActive) && !PlayerControlGate.IsBlocked(PlayerControlChannel.Interact))
            {
                NPCInteraction target = PlayerControl.instance != null ? PlayerControl.instance.InteractionTarget : null;
                var stairs = PlayerControl.instance != null ? PlayerControl.instance.TowerInteractionTarget : null;
                if (stairs != null) message = stairs.InteractionHint;
                else if (target != null)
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
