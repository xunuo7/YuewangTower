using UnityEngine;

/// <summary>
/// Chat场景可见性管理器 - 控制AI聊天按钮的显示逻辑
///
/// 显示条件：主场景游玩时（MenuPanel隐藏，非子场景）
/// 隐藏条件：MenuPanel显示时、子场景加载时
/// </summary>
public class ChatSceneVisibilityManager : MonoBehaviour
{
    [Header("AI按钮引用")]
    [SerializeField] private GameObject aiButton;

    [Header("菜单面板引用")]
    [SerializeField] private GameObject menuPanel;

    [Header("调试")]
    [SerializeField] private bool logVisibilityEvents = true;

    private bool isInSubScene = false;

    private void Start()
    {
        if (aiButton == null)
        {
            aiButton = GameObject.Find("AIButton");
        }

        HideAIButton();
        SubscribeToSceneEvents();
        SubscribeToGameEvents();
    }

    private void OnDestroy()
    {
        UnsubscribeFromSceneEvents();
        UnsubscribeFromGameEvents();
    }

    private void SubscribeToSceneEvents()
    {
        if (OptimizedSceneManager.Instance != null)
        {
            OptimizedSceneManager.Instance.OnSceneLoaded += OnSubSceneLoaded;
            OptimizedSceneManager.Instance.OnReturnedToMain += OnReturnedToMain;
        }
    }

    private void UnsubscribeFromSceneEvents()
    {
        if (OptimizedSceneManager.Instance != null)
        {
            OptimizedSceneManager.Instance.OnSceneLoaded -= OnSubSceneLoaded;
            OptimizedSceneManager.Instance.OnReturnedToMain -= OnReturnedToMain;
        }
    }

    private void SubscribeToGameEvents()
    {
        if (GameFlowManager.Instance != null)
        {
            GameFlowManager.OnGameReset += OnGameReset;
        }
    }

    private void UnsubscribeFromGameEvents()
    {
        if (GameFlowManager.Instance != null)
        {
            GameFlowManager.OnGameReset -= OnGameReset;
        }
    }

    private void Update()
    {
        UpdateAIButtonVisibility();
    }

    private void UpdateAIButtonVisibility()
    {
        bool shouldShow = ShouldShowAIButton();

        if (aiButton != null && aiButton.activeSelf != shouldShow)
        {
            aiButton.SetActive(shouldShow);
            Log($"AIButton {(shouldShow ? "显示" : "隐藏")}");
        }
    }

    private bool ShouldShowAIButton()
    {
        if (isInSubScene)
            return false;

        if (menuPanel != null && menuPanel.activeSelf)
            return false;

        if (GameFlowManager.Instance != null && !GameFlowManager.Instance.IsGameActive)
            return false;

        return true;
    }

    private void OnSubSceneLoaded(string sceneName)
    {
        isInSubScene = true;
        Log($"子场景加载: {sceneName}，隐藏AI按钮");
    }

    private void OnReturnedToMain()
    {
        isInSubScene = false;
        Log("返回主场景");
    }

    private void OnGameReset()
    {
        Log("游戏重置，隐藏AI按钮");
    }

    private void ShowAIButton()
    {
        if (aiButton != null)
            aiButton.SetActive(true);
    }

    private void HideAIButton()
    {
        if (aiButton != null)
            aiButton.SetActive(false);
    }

    private void Log(string message)
    {
        if (logVisibilityEvents)
            Debug.Log($"[ChatSceneVisibility] {message}");
    }
}
