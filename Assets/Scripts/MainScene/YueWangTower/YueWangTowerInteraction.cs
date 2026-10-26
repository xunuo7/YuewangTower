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
    [Header("调试跳过模式（设为1则直接下雨跳过视频）")]
    public int skipCutsceneMode = 0;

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

    [Header("传送触发器")]
    [SerializeField] private Collider towerEnterTrigger;
    [SerializeField] private Collider floor1ExitTrigger;
    [SerializeField] private Collider floor1EnterTrigger;
    [SerializeField] private Collider floor2ExitTrigger;
    [SerializeField] private Collider floor2EnterTrigger;
    [SerializeField] private Collider floor3ExitTrigger;

    private GameObject tipPanelInstance;
    private bool IsInTower => TowerTeleportManager.Instance != null
        && TowerTeleportManager.Instance.CurrentTowerLevel > 0;
    private bool hasTriggeredExitDialogue = false;
    private bool isInDialogue = false;
    private bool isPlayingCutscene = false;
    private bool hasCompletedCutscene2 = false;

    [Header("触发器检测配置")]
    [SerializeField] private float triggerDetectionRadius = 1.5f;
    [SerializeField] private float teleportProtectionDuration = 2f;
    [SerializeField] private bool logProximityEachFrame = false;

    private bool towerEnterTriggered = false;
    private bool floor1ExitTriggered = false;
    private bool floor1EnterTriggered = false;
    private bool floor2ExitTriggered = false;
    private bool floor2EnterTriggered = false;
    private bool floor3ExitTriggered = false;
    private float timeOfLastTeleport = -999f;

    private void Start() => Initialize();

    private void Update()
    {
        if (TowerTeleportManager.Instance != null && TowerTeleportManager.Instance.IsTeleporting) return;

        CheckTriggerProximity();
    }

    private void CheckTriggerProximity()
    {
        Transform player = FindPlayer();
        if (player == null) return;

        Vector3 playerPos = player.position;
        bool isInProtection = Time.time - timeOfLastTeleport < teleportProtectionDuration;

        if (logProximityEachFrame)
            Debug.Log($"[YueWangTower][ProximityDebug] playerPos={playerPos}, IsInTower={IsInTower}, isInProtection={isInProtection}, towerLevel={TowerTeleportManager.Instance?.CurrentTowerLevel}");

        int towerLevel = TowerTeleportManager.Instance != null ? TowerTeleportManager.Instance.CurrentTowerLevel : 0;

        if (towerEnterTrigger != null && !towerEnterTriggered && Vector3.Distance(playerPos, towerEnterTrigger.transform.position) < triggerDetectionRadius)
        {
            towerEnterTriggered = true;
            Debug.Log("[YueWangTower] Proximity: Hit towerEnterTrigger");
            TryEnterTower();
            StartCoroutine(ResetTriggerCooldown(() => towerEnterTriggered = false, 1f));
        }

        if (!isInProtection && floor1ExitTrigger != null && !floor1ExitTriggered && IsInTower && towerLevel == 1 && Vector3.Distance(playerPos, floor1ExitTrigger.transform.position) < triggerDetectionRadius)
        {
            floor1ExitTriggered = true;
            Debug.Log("[YueWangTower] Proximity: Hit floor1ExitTrigger");
            LeaveFloor(1);
            StartCoroutine(ResetTriggerCooldown(() => floor1ExitTriggered = false, 1f));
        }

        if (!isInProtection && floor1EnterTrigger != null && !floor1EnterTriggered && IsInTower && towerLevel == 1 && Vector3.Distance(playerPos, floor1EnterTrigger.transform.position) < triggerDetectionRadius)
        {
            floor1EnterTriggered = true;
            Debug.Log("[YueWangTower] Proximity: Hit floor1EnterTrigger - going to Floor 2!");
            EnterFloor(2);
            StartCoroutine(ResetTriggerCooldown(() => floor1EnterTriggered = false, 1f));
        }

        if (!isInProtection && floor2ExitTrigger != null && !floor2ExitTriggered && IsInTower && towerLevel == 2 && Vector3.Distance(playerPos, floor2ExitTrigger.transform.position) < triggerDetectionRadius)
        {
            floor2ExitTriggered = true;
            Debug.Log("[YueWangTower] Proximity: Hit floor2ExitTrigger");
            LeaveFloor(2);
            StartCoroutine(ResetTriggerCooldown(() => floor2ExitTriggered = false, 1f));
        }

        if (!isInProtection && floor2EnterTrigger != null && !floor2EnterTriggered && IsInTower && towerLevel == 2 && Vector3.Distance(playerPos, floor2EnterTrigger.transform.position) < triggerDetectionRadius)
        {
            floor2EnterTriggered = true;
            Debug.Log("[YueWangTower] Proximity: Hit floor2EnterTrigger");
            EnterFloor(3);
            StartCoroutine(ResetTriggerCooldown(() => floor2EnterTriggered = false, 1f));
        }

        // 第三层离开：此前未接线 floor3ExitTrigger，导致 Proximity / Bridge / OnTriggerEnter 均无法触发
        if (!isInProtection && floor3ExitTrigger != null && !floor3ExitTriggered && IsInTower && towerLevel == 3 && Vector3.Distance(playerPos, floor3ExitTrigger.transform.position) < triggerDetectionRadius)
        {
            floor3ExitTriggered = true;
            Debug.Log("[YueWangTower] Proximity: Hit floor3ExitTrigger");
            LeaveFloor(3);
            StartCoroutine(ResetTriggerCooldown(() => floor3ExitTriggered = false, 1f));
        }
    }

    private System.Collections.IEnumerator ResetTriggerCooldown(System.Action resetAction, float delay)
    {
        yield return new WaitForSeconds(delay);
        resetAction?.Invoke();
    }

    private Transform FindPlayer()
    {
        PlayerControl pc = FindFirstObjectByType<PlayerControl>();
        return pc?.transform;
    }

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
            hasTriggeredExitDialogue = StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.YUEWANG_TALKED);
            hasCompletedCutscene2 = StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.CUTSCENE2_TRIGGERED);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (TowerTeleportManager.Instance != null && TowerTeleportManager.Instance.IsTeleporting) return;

        // 注意：other 一般为「玩家」碰撞体。仅当本 GameObject 上挂有触发器 Collider，且引用指向该 Collider 时下列分支才成立。
        // 子物体上的触发器不会把消息派发到本脚本，那种情况请用 Proximity 检测或 TriggerBridge→OnTriggerHit。
        var ownTrigger = GetComponent<Collider>();
        if (ownTrigger == null || !ownTrigger.isTrigger)
            return;

        if (towerEnterTrigger == ownTrigger)
        {
            Debug.Log("[YueWangTower] Hit towerEnterTrigger (self collider)");
            TryEnterTower();
        }
        else if (floor1ExitTrigger == ownTrigger)
        {
            Debug.Log("[YueWangTower] Hit floor1ExitTrigger (self collider)");
            LeaveFloor(1);
        }
        else if (floor1EnterTrigger == ownTrigger)
        {
            Debug.Log("[YueWangTower] Hit floor1EnterTrigger (self collider)");
            EnterFloor(2);
        }
        else if (floor2ExitTrigger == ownTrigger)
        {
            Debug.Log("[YueWangTower] Hit floor2ExitTrigger (self collider)");
            LeaveFloor(2);
        }
        else if (floor2EnterTrigger == ownTrigger)
        {
            Debug.Log("[YueWangTower] Hit floor2EnterTrigger (self collider)");
            EnterFloor(3);
        }
        else if (floor3ExitTrigger == ownTrigger)
        {
            Debug.Log("[YueWangTower] Hit floor3ExitTrigger (self collider)");
            LeaveFloor(3);
        }
    }

    public void OnTriggerHit(GameObject triggerObject)
    {
        Debug.Log($"[YueWangTower] OnTriggerHit from {triggerObject.name}");

        if (TowerTeleportManager.Instance != null && TowerTeleportManager.Instance.IsTeleporting) return;

        if (towerEnterTrigger != null && triggerObject == towerEnterTrigger.gameObject)
        {
            Debug.Log("[YueWangTower] Bridge: Hit towerEnterTrigger");
            TryEnterTower();
        }
        else if (floor1ExitTrigger != null && triggerObject == floor1ExitTrigger.gameObject)
        {
            Debug.Log("[YueWangTower] Bridge: Hit floor1ExitTrigger");
            LeaveFloor(1);
        }
        else if (floor1EnterTrigger != null && triggerObject == floor1EnterTrigger.gameObject)
        {
            Debug.Log("[YueWangTower] Bridge: Hit floor1EnterTrigger - going to Floor 2!");
            EnterFloor(2);
        }
        else if (floor2ExitTrigger != null && triggerObject == floor2ExitTrigger.gameObject)
        {
            Debug.Log("[YueWangTower] Bridge: Hit floor2ExitTrigger");
            LeaveFloor(2);
        }
        else if (floor2EnterTrigger != null && triggerObject == floor2EnterTrigger.gameObject)
        {
            Debug.Log("[YueWangTower] Bridge: Hit floor2EnterTrigger");
            EnterFloor(3);
        }
        else if (floor3ExitTrigger != null && triggerObject == floor3ExitTrigger.gameObject)
        {
            Debug.Log("[YueWangTower] Bridge: Hit floor3ExitTrigger");
            LeaveFloor(3);
        }
        else
        {
            Debug.Log($"[YueWangTower] Bridge: Unknown trigger hit: {triggerObject.name}");
        }
    }

    private void TryEnterTower()
    {
        if (isInDialogue || isPlayingCutscene) return;

        if (StoryProgressionManager.Instance == null)
        {
            Debug.LogWarning("[YueWangTower] StoryProgressionManager未找到");
            EnterFloor(1);
            return;
        }

        if (StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.YU_SCENE_COMPLETED))
            EnterFloor(1);
        else
            ShowTip(yuSceneNotCompletedTip);
    }

    private void EnterFloor(int floor)
    {
        if (floor < 1 || floor > 3) return;

        if (StoryProgressionManager.Instance != null)
            StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.IN_YUEWANG_TOWER, true);

        timeOfLastTeleport = Time.time;
        TowerTeleportManager.Instance.TeleportToFloor(floor);
        OnEnterTower?.Invoke();
        Debug.Log($"[YueWangTower] 进入第 {floor} 层");
    }

    private void LeaveFloor(int currentFloor)
    {
        Debug.Log($"[YueWangTower][LeaveFloor] called | currentFloor={currentFloor}, isInDialogue={isInDialogue}, isPlayingCutscene={isPlayingCutscene}");
        if (isInDialogue || isPlayingCutscene) return;

        if (currentFloor == 3 && !hasTriggeredExitDialogue)
        {
            TriggerYueWangDialogue();
            return;
        }

        ExitFloor(currentFloor);
    }

    private void ExitFloor(int currentFloor)
    {
        int destinationFloor = currentFloor - 1;
        Debug.Log($"[YueWangTower][ExitFloor] called | currentFloor={currentFloor}, destinationFloor={destinationFloor}, TowerTeleportManager={(TowerTeleportManager.Instance != null)}");

        if (destinationFloor <= 0)
        {
            ExitTower();
        }
        else
        {
            timeOfLastTeleport = Time.time;
            TowerTeleportManager.Instance.TeleportToFloor(destinationFloor);
            Debug.Log($"[YueWangTower] 离开第 {currentFloor} 层，前往第 {destinationFloor} 层");
        }
    }

    private void ExitTower()
    {
        if (StoryProgressionManager.Instance != null)
            StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.IN_YUEWANG_TOWER, false);

        timeOfLastTeleport = Time.time;
        TowerTeleportManager.Instance.TeleportToExit();
        OnExitTower?.Invoke();
        Debug.Log("[YueWangTower] 离开越王楼");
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
            yueWangDialogues.OnDialogueFinished += ExitTowerFromFloor3;
        }
        else
        {
            ExitTowerFromFloor3();
        }
    }

    private void LoadYueWangDialogue()
    {
        if (yueWangDialogues != null && !string.IsNullOrEmpty(yueWangDialogueFile))
            yueWangDialogues.LoadDialoguesFromFile(yueWangDialogueFile);
    }

    public void ExitTowerFromFloor3()
    {
        isInDialogue = false;
        hasTriggeredExitDialogue = true;

        if (StoryProgressionManager.Instance != null)
        {
            StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.YUEWANG_TALKED, true);
            StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.IN_YUEWANG_TOWER, false);
        }

        if (TowerTeleportManager.Instance != null)
        {
            timeOfLastTeleport = Time.time;
            TowerTeleportManager.Instance.TeleportToExit();
        }

        OnYueWangDialogueEnd?.Invoke();
        Debug.Log("[YueWangTower] 越王对话结束，传送到塔外");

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
            isPlayingCutscene = false;
            return;
        }

        if (skipCutsceneMode == 1)
        {
            Debug.Log("[YueWangTower][跳过模式] skipCutsceneMode=1，直接触发下雨");
            isPlayingCutscene = false;
            OnVideoFinished();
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

    private void ShowTip(string message)
    {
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
        Canvas canvas = FindFirstObjectByType<Canvas>();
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

    public bool IsInTowerState() => IsInTower;
    public bool HasTriggeredYueWangDialogue() => hasTriggeredExitDialogue;
    public bool IsYuSceneCompleted()
        => StoryProgressionManager.Instance?.GetFlag(StoryFlagKeys.YU_SCENE_COMPLETED) ?? false;

    [ContextMenu("测试进入越王楼")]
    public void TestEnterTower() => TryEnterTower();

    [ContextMenu("测试越王对话")]
    public void TestYueWangDialogue() => TriggerYueWangDialogue();

    [ContextMenu("测试下雨")]
    public void TestRain()
    {
        if (RainEffectController.Instance != null)
            RainEffectController.Instance.StartRain(0.7f, 5f, () => Debug.Log("下雨测试完成"));
    }
}
