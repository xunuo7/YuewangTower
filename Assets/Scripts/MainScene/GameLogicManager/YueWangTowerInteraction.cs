using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 越王楼交互逻辑 - 控制整个越王楼剧情流程
/// 流程：进入越王楼 → 第一次离开触发越王对话 → 播放视频 → 下雨 → 结束
///
/// 使用StoryConstants中的常量定义确保键名一致性
/// </summary>
public class YueWangTowerInteraction : MonoBehaviour
{
    [Header("场景配置")]
    [SerializeField] private string yueWangTowerSceneName = SceneNames.YUEWANG_TOWER;

    [Header("越王对话配置")]
    [SerializeField] private DialoguesModern yueWangDialogues;
    [SerializeField] private string yueWangDialogueFile = "dialogues_yuewang";

    [Header("视频配置")]
    [SerializeField] private string yueWangVideoKey = VideoKeys.YUEWANG_FAREWELL;
    [SerializeField] private string endingVideoKey = VideoKeys.ENDING;

    [Header("提示UI")]
    [SerializeField] private GameObject tipPanelPrefab;
    [SerializeField] private Transform tipPanelPosition;
    [SerializeField] private string yuSceneNotCompletedTip = "请先完成御马游戏";
    [SerializeField] private float tipDisplayDuration = 3f;

    [Header("下雨配置")]
    [SerializeField] private bool enableRainAfterCutscene2 = true;
    [SerializeField] private float rainDuration = 5f;
    [SerializeField] private bool useRandomRainParams = true;
    [SerializeField] private float fixedRainIntensity = 0.7f;

    [Header("事件")]
    public UnityEvent OnEnterTower;
    public UnityEvent OnExitTower;
    public UnityEvent OnYueWangDialogueStart;
    public UnityEvent OnYueWangDialogueEnd;
    public UnityEvent OnCutscene2Start;
    public UnityEvent OnCutscene2End;
    public UnityEvent OnRainStart;
    public UnityEvent OnRainEnd;
    public UnityEvent OnEndingStart;

    private GameObject tipPanelInstance;
    private bool isInTower = false;
    private bool hasTriggeredExitDialogue = false;
    private bool isInDialogue = false;
    private bool isPlayingCutscene = false;
    private bool hasCompletedCutscene2 = false;

    private void Start() => Initialize();

    private void Initialize()
    {
        RegisterFlags();
        SubscribeToEvents();
        CheckInitialState();
    }

    private void RegisterFlags()
    {
        if (StoryProgressionManager.Instance != null)
        {
            StoryProgressionManager.Instance.RegisterFlag(StoryFlagKeys.YU_SCENE_COMPLETED, false);
            StoryProgressionManager.Instance.RegisterFlag(StoryFlagKeys.YUEWANG_TALKED, false);
            StoryProgressionManager.Instance.RegisterFlag(StoryFlagKeys.IN_YUEWANG_TOWER, false);
            StoryProgressionManager.Instance.RegisterFlag(StoryFlagKeys.CUTSCENE2_TRIGGERED, false);
        }
    }

    private void SubscribeToEvents()
    {
        StoryProgressionManager.OnActChanged += OnActChanged;
    }

    private void OnDestroy()
    {
        StoryProgressionManager.OnActChanged -= OnActChanged;
    }

    private void OnActChanged(int newAct)
    {
        Debug.Log($"[YueWangTower] 剧情进入 Act {newAct}");
    }

    private void CheckInitialState()
    {
        if (StoryProgressionManager.Instance != null)
        {
            isInTower = StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.IN_YUEWANG_TOWER);
            hasTriggeredExitDialogue = StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.YUEWANG_TALKED);
            hasCompletedCutscene2 = StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.CUTSCENE2_TRIGGERED);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        if (!isInTower)
            TryEnterTower();
        else
            TryExitTower();
    }

    private void TryEnterTower()
    {
        if (StoryProgressionManager.Instance == null)
        {
            Debug.LogWarning("[YueWangTower] StoryProgressionManager未找到");
            EnterTower();
            return;
        }

        if (StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.YU_SCENE_COMPLETED))
            EnterTower();
        else
            ShowTip(yuSceneNotCompletedTip);
    }

    private void EnterTower()
    {
        isInTower = true;

        if (StoryProgressionManager.Instance != null)
            StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.IN_YUEWANG_TOWER, true);

        if (OptimizedSceneManager.Instance != null)
            OptimizedSceneManager.Instance.LoadSubScene(yueWangTowerSceneName);

        OnEnterTower?.Invoke();
        Debug.Log("[YueWangTower] 进入越王楼");
    }

    private void TryExitTower()
    {
        if (isInDialogue || isPlayingCutscene) return;

        if (!hasTriggeredExitDialogue)
            TriggerYueWangDialogue();
        else
            ExitTower();
    }

    private void TriggerYueWangDialogue()
    {
        isInDialogue = true;
        OnYueWangDialogueStart?.Invoke();
        Debug.Log("[YueWangTower] 触发越王对话（越王祈丰）");

        if (yueWangDialogues != null)
        {
            yueWangDialogues.gameObject.SetActive(true);
            LoadYueWangDialogue();
            yueWangDialogues.OnDialogueFinished += OnDialogueFinished;
        }
        else
        {
            CompleteYueWangDialogue();
        }
    }

    private void LoadYueWangDialogue()
    {
        if (yueWangDialogues != null && !string.IsNullOrEmpty(yueWangDialogueFile))
            yueWangDialogues.LoadDialoguesFromFile(yueWangDialogueFile);
    }

    private void OnDialogueFinished()
    {
        if (yueWangDialogues != null)
            yueWangDialogues.OnDialogueFinished -= OnDialogueFinished;

        CompleteYueWangDialogue();
    }

    private void CompleteYueWangDialogue()
    {
        isInDialogue = false;
        hasTriggeredExitDialogue = true;

        if (StoryProgressionManager.Instance != null)
            StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.YUEWANG_TALKED, true);

        OnYueWangDialogueEnd?.Invoke();
        Debug.Log("[YueWangTower] 越王对话结束");

        StartCoroutine(PlayCutscene2AfterDelay(0.5f));
    }

    private IEnumerator PlayCutscene2AfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        PlayCutscene2();
    }

    private void PlayCutscene2()
    {
        if (hasCompletedCutscene2)
        {
            Debug.Log("[YueWangTower] 视频已播放过，跳过");
            return;
        }

        isPlayingCutscene = true;
        OnCutscene2Start?.Invoke();

        if (VideoManager.Instance != null)
        {
            VideoManager.Instance.Play(yueWangVideoKey, OnVideoFinished);
            Debug.Log($"[YueWangTower] 播放视频: {yueWangVideoKey}");
        }
        else
        {
            Debug.LogWarning("[YueWangTower] VideoManager 未找到，直接触发下雨");
            OnVideoFinished();
        }
    }

    private void OnVideoFinished()
    {
        OnCutscene2End?.Invoke();
        hasCompletedCutscene2 = true;

        if (StoryProgressionManager.Instance != null)
            StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.CUTSCENE2_TRIGGERED, true);

        if (enableRainAfterCutscene2)
            StartRainSequence();
        else
            PlayEndingVideo();
    }

    private void StartRainSequence()
    {
        OnRainStart?.Invoke();
        Debug.Log("[YueWangTower] 开始下雨效果");

        if (RainEffectController.Instance != null)
        {
            float intensity = useRandomRainParams
                ? RainEffectController.Instance.GenerateRandomIntensity()
                : fixedRainIntensity;

            RainEffectController.Instance.StartRain(intensity, rainDuration, OnRainFinished);
        }
        else
        {
            StartCoroutine(SimulateRain());
        }
    }

    private IEnumerator SimulateRain()
    {
        yield return new WaitForSeconds(rainDuration);
        OnRainFinished();
    }

    private void OnRainFinished()
    {
        OnRainEnd?.Invoke();
        Debug.Log("[YueWangTower] 下雨结束");
        PlayEndingVideo();
    }

    private void PlayEndingVideo()
    {
        isPlayingCutscene = false;

        if (VideoManager.Instance != null)
        {
            VideoManager.Instance.Play(endingVideoKey, OnEndingVideoFinished);
            Debug.Log($"[YueWangTower] 播放结束视频: {endingVideoKey}");
        }
        else
        {
            Debug.Log("[YueWangTower] VideoManager 未找到，流程结束");
            OnEndingVideoFinished();
        }
    }

    private void OnEndingVideoFinished()
    {
        OnEndingStart?.Invoke();
        Debug.Log("[YueWangTower] 结束视频播放完成");
    }

    private void ExitTower()
    {
        isInTower = false;

        if (StoryProgressionManager.Instance != null)
            StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.IN_YUEWANG_TOWER, false);

        if (OptimizedSceneManager.Instance != null)
            OptimizedSceneManager.Instance.ReturnToMainScene();

        OnExitTower?.Invoke();
        Debug.Log("[YueWangTower] 离开越王楼");
    }

    private void ShowTip(string message)
    {
        Debug.Log($"[提示] {message}");

        if (tipPanelPrefab != null)
        {
            if (tipPanelInstance != null)
                tipPanelInstance.SetActive(true);
            else
            {
                Transform parent = tipPanelPosition != null ? tipPanelPosition : FindCanvasTransform();
                tipPanelInstance = Instantiate(tipPanelPrefab, parent);
            }

            var tipText = tipPanelInstance.GetComponentInChildren<TMPro.TMP_Text>();
            if (tipText != null)
                tipText.text = message;

            StartCoroutine(HideTipAfterDelay());
        }
    }

    private IEnumerator HideTipAfterDelay()
    {
        yield return new WaitForSeconds(tipDisplayDuration);
        if (tipPanelInstance != null)
            tipPanelInstance.SetActive(false);
    }

    private Transform FindCanvasTransform()
    {
        Canvas canvas = FindObjectOfType<Canvas>();
        return canvas != null ? canvas.transform : null;
    }

    public void ForceStartFlow()
    {
        StartCoroutine(FullFlowSequence());
    }

    private IEnumerator FullFlowSequence()
    {
        if (VideoManager.Instance != null)
        {
            VideoManager.Instance.Play(yueWangVideoKey);
            yield return new WaitUntil(() => !VideoManager.Instance.IsPlaying);
        }

        Debug.Log("[YueWangTower] 流程启动完成");
    }

    public bool IsInTower() => isInTower;
    public bool HasTriggeredYueWangDialogue() => hasTriggeredExitDialogue;
    public bool IsYuSceneCompleted()
        => StoryProgressionManager.Instance?.GetFlag(StoryFlagKeys.YU_SCENE_COMPLETED) ?? false;

    [ContextMenu("测试进入越王楼")]
    public void TestEnterTower() => EnterTower();

    [ContextMenu("测试越王对话")]
    public void TestYueWangDialogue() => TriggerYueWangDialogue();

    [ContextMenu("测试下雨")]
    public void TestRain()
    {
        if (RainEffectController.Instance != null)
            RainEffectController.Instance.StartRain(0.7f, 5f, () => Debug.Log("下雨测试完成"));
    }
}
