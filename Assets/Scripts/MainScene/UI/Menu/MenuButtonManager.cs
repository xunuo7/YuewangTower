using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YuewangTower.Input;

public class MenuButtonManager : MonoBehaviour
{
    [Header("面板引用")]
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private GameObject startPanel;
    [SerializeField] private GameObject settingPanel;
    [SerializeField] private GameObject confirmationPanel;
    [SerializeField] private TMP_Text menuMessage;

    [Header("按钮引用")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button newGameButton;
    [SerializeField] private Button confirmNewGameButton;
    [SerializeField] private Button cancelNewGameButton;
    [SerializeField] private Button settingButton;
    [SerializeField] private Button leaveButton;
    [SerializeField] private Button settingBackButton;

    [SerializeField] private bool useTransition = true;
    private bool isStarting;

    private void Start()
    {
        var settings = new GameObject("GameSettingsMenu").AddComponent<GameSettingsMenu>();
        settings.transform.SetParent(GameFlowManager.Instance.transform, false);
        settings.Initialize(leaveButton, settingBackButton, OnLeaveButtonClick);
        startButton.onClick.AddListener(OnStartButtonClick);
        newGameButton.onClick.AddListener(OnNewGameButtonClick);
        confirmNewGameButton.onClick.AddListener(OnConfirmNewGame);
        cancelNewGameButton.onClick.AddListener(OnCancelNewGame);
        settingButton.onClick.AddListener(OnSettingButtonClick);
        leaveButton.onClick.AddListener(OnLeaveButtonClick);
        settingBackButton.onClick.AddListener(OnSettingBackButtonClick);
        bool hasSave = NPCGameStateManager.Instance.HasSave;
        startButton.GetComponentInChildren<TMP_Text>().text = hasSave ? "继续游戏" : "开始游戏";
        newGameButton.gameObject.SetActive(hasSave);
        confirmationPanel.SetActive(false);
        menuMessage.text = hasSave ? "继续上次旅程；未完成的训练将从 NPC 处重新开始。" : "任务进度与主场景位置将自动保存。";
    }

    private void OnDestroy()
    {
        startButton.onClick.RemoveListener(OnStartButtonClick);
        newGameButton.onClick.RemoveListener(OnNewGameButtonClick);
        confirmNewGameButton.onClick.RemoveListener(OnConfirmNewGame);
        cancelNewGameButton.onClick.RemoveListener(OnCancelNewGame);
        settingButton.onClick.RemoveListener(OnSettingButtonClick);
        leaveButton.onClick.RemoveListener(OnLeaveButtonClick);
        settingBackButton.onClick.RemoveListener(OnSettingBackButtonClick);
    }

    public void OnStartButtonClick()
    {
        if (!isStarting) StartCoroutine(StartGame(NPCGameStateManager.Instance.HasSave));
    }

    private void OnNewGameButtonClick()
    {
        if (isStarting) return;
        startPanel.SetActive(false);
        confirmationPanel.SetActive(true);
    }

    private void OnCancelNewGame()
    {
        confirmationPanel.SetActive(false);
        startPanel.SetActive(true);
    }

    private void OnConfirmNewGame()
    {
        if (!isStarting) StartCoroutine(StartGame(false));
    }

    private IEnumerator StartGame(bool resume)
    {
        isStarting = true;
        if (useTransition && SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.FadeOut();
            yield return new WaitUntil(() => !SceneTransitionManager.Instance.IsFading);
        }

        var saves = NPCGameStateManager.Instance;
        bool started = true;
        if (resume) started = saves.ContinueGame();
        else saves.StartNewGame();
        if (started)
        {
            menuPanel.SetActive(false);
            GameFlowManager.Instance.StartGame();
        }
        else menuMessage.text = saves.LastError;

        if (useTransition && SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.FadeIn();
            yield return new WaitUntil(() => !SceneTransitionManager.Instance.IsFading);
        }
        if (started && resume) FindFirstObjectByType<YueWangTowerInteraction>()?.ResumeFromCheckpoint();
        isStarting = false;
    }

    public void OnSettingButtonClick()
    {
        startPanel.SetActive(false);
        menuMessage.transform.parent.gameObject.SetActive(false);
        settingPanel.SetActive(true);
    }

    public void OnSettingBackButtonClick()
    {
        settingPanel.SetActive(false);
        menuMessage.transform.parent.gameObject.SetActive(true);
        startPanel.SetActive(true);
    }

    public void OnLeaveButtonClick()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void ReturnToMenu()
    {
        GameFlowManager.Instance.EndGame();
        menuPanel.SetActive(true);
        startPanel.SetActive(true);
        settingPanel.SetActive(false);
        confirmationPanel.SetActive(false);
        menuMessage.transform.parent.gameObject.SetActive(true);
        startButton.GetComponentInChildren<TMP_Text>().text = "继续游戏";
        newGameButton.gameObject.SetActive(true);
        menuMessage.text = "旅程已经保存，可继续游览越王楼。";
        CursorController.SetUIMode(true);
    }
}
