using System.Collections;
using UnityEngine;

/// <summary>
/// 菜单按钮管理器 - 统一管理主菜单面板所有按钮点击事件
/// </summary>
public class MenuButtonManager : MonoBehaviour
{
    [Header("面板引用")]
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private GameObject startPanel;
    [SerializeField] private GameObject settingPanel;

    [Header("按钮引用")]
    [SerializeField] private UnityEngine.UI.Button startButton;
    [SerializeField] private UnityEngine.UI.Button settingButton;
    [SerializeField] private UnityEngine.UI.Button leaveButton;
    [SerializeField] private UnityEngine.UI.Button settingBackButton;

    [Header("过渡设置")]
    [SerializeField] private bool useTransition = true;

    private void Start()
    {
        RegisterButtonEvents();
    }

    private void OnDestroy()
    {
        UnregisterButtonEvents();
    }

    private void RegisterButtonEvents()
    {
        if (startButton != null)
            startButton.onClick.AddListener(OnStartButtonClick);

        if (settingButton != null)
            settingButton.onClick.AddListener(OnSettingButtonClick);

        if (leaveButton != null)
            leaveButton.onClick.AddListener(OnLeaveButtonClick);

        if (settingBackButton != null)
            settingBackButton.onClick.AddListener(OnSettingBackButtonClick);
    }

    private void UnregisterButtonEvents()
    {
        if (startButton != null)
            startButton.onClick.RemoveListener(OnStartButtonClick);

        if (settingButton != null)
            settingButton.onClick.RemoveListener(OnSettingButtonClick);

        if (leaveButton != null)
            leaveButton.onClick.RemoveListener(OnLeaveButtonClick);

        if (settingBackButton != null)
            settingBackButton.onClick.RemoveListener(OnSettingBackButtonClick);
    }

    /// <summary>
    /// 开始游戏按钮点击 - 带淡入淡出过渡
    /// </summary>
    public void OnStartButtonClick()
    {
        if (useTransition && SceneTransitionManager.Instance != null)
        {
            StartCoroutine(StartGameWithTransition());
        }
        else
        {
            StartGameImmediate();
        }
    }

    private IEnumerator StartGameWithTransition()
    {
        if (SceneTransitionManager.Instance != null)
        {
            bool fadeComplete = false;
            SceneTransitionManager.Instance.FadeOut(() => { fadeComplete = true; });
            yield return new WaitUntil(() => fadeComplete);
        }

        StartGameImmediate();

        if (SceneTransitionManager.Instance != null)
        {
            bool fadeComplete = false;
            SceneTransitionManager.Instance.FadeIn(() => { fadeComplete = true; });
            yield return new WaitUntil(() => fadeComplete);
        }
    }

    private void StartGameImmediate()
    {
        if (menuPanel != null)
            menuPanel.SetActive(false);

        if (GameFlowManager.Instance != null)
        {
            GameFlowManager.Instance.StartGame();
        }
        else
        {
            Debug.LogWarning("[MenuButtonManager] GameFlowManager not found, enabling player directly");
            PlayerControl.iscanplay = true;
        }
    }

    /// <summary>
    /// 设置按钮点击 - 隐藏开始面板，显示设置面板
    /// </summary>
    public void OnSettingButtonClick()
    {
        if (startPanel != null)
            startPanel.SetActive(false);

        if (settingPanel != null)
            settingPanel.SetActive(true);
    }

    /// <summary>
    /// 设置面板返回按钮点击 - 隐藏设置面板，显示开始面板
    /// </summary>
    public void OnSettingBackButtonClick()
    {
        if (settingPanel != null)
            settingPanel.SetActive(false);

        if (startPanel != null)
            startPanel.SetActive(true);
    }

    /// <summary>
    /// 离开按钮点击 - 退出游戏
    /// </summary>
    public void OnLeaveButtonClick()
    {
        Debug.Log("[MenuButtonManager] 退出游戏");
        Application.Quit();
    }

    /// <summary>
    /// 隐藏所有面板
    /// </summary>
    private void HideAllPanels()
    {
        if (menuPanel != null)
            menuPanel.SetActive(false);

        if (startPanel != null)
            startPanel.SetActive(false);

        if (settingPanel != null)
            settingPanel.SetActive(false);
    }
}
