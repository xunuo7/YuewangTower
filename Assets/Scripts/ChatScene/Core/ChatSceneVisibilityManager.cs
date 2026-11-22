using UnityEngine;

/// <summary>仅在已开始的主场景游玩期间显示书本入口。</summary>
public class ChatSceneVisibilityManager : MonoBehaviour
{
    [SerializeField] private GameObject aiButton;

    private void LateUpdate()
    {
        var flow = GameFlowManager.Instance;
        bool shouldShow = GameplayOverlay.IsMainSceneVisible && !flow.IsPaused &&
            !(MoYanBossController.Instance?.IsEncounterRunning ?? false) &&
            !PlayerControlGate.IsBlocked(PlayerControlChannel.UI) &&
            !PlayerControlGate.IsBlocked(PlayerControlChannel.Move);
        if (aiButton != null && aiButton.activeSelf != shouldShow)
            aiButton.SetActive(shouldShow);
    }
}
