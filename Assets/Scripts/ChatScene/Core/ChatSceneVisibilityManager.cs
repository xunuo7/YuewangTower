using UnityEngine;

/// <summary>仅在已开始的主场景游玩期间显示书本入口。</summary>
public class ChatSceneVisibilityManager : MonoBehaviour
{
    [SerializeField] private GameObject aiButton;

    private void LateUpdate()
    {
        var flow = GameFlowManager.Instance;
        var scenes = OptimizedSceneManager.Instance;
        bool shouldShow = flow != null && flow.IsGameActive &&
            scenes != null && !scenes.IsTransitioning && string.IsNullOrEmpty(scenes.CurrentSubScene);
        if (aiButton != null && aiButton.activeSelf != shouldShow)
            aiButton.SetActive(shouldShow);
    }
}
