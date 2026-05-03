using UnityEngine;

public class ChatSceneVisibilityManager : MonoBehaviour
{
    [Header("AI按钮引用")]
    [SerializeField] private GameObject aiButton;

    [Header("自动查找设置")]
    [SerializeField] private bool autoFindAIButton = true;

    private void Start()
    {
        if (autoFindAIButton && aiButton == null)
        {
            aiButton = GameObject.Find("AIButton");
        }

        if (aiButton != null)
        {
            aiButton.SetActive(true);
        }

        SubscribeToSceneEvents();
    }

    private void OnDestroy()
    {
        UnsubscribeFromSceneEvents();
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

    private void OnSubSceneLoaded(string sceneName)
    {
        if (aiButton != null)
        {
            aiButton.SetActive(false);
        }
    }

    private void OnReturnedToMain()
    {
        if (aiButton != null)
        {
            aiButton.SetActive(true);
        }
    }
}