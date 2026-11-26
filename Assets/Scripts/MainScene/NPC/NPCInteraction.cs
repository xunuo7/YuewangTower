using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using YuewangTower.Input;

public class NPCInteraction : MonoBehaviour
{
    private static readonly int DialogueSpeaking = Animator.StringToHash("DialogueSpeaking");

    [Header("NPC设置")]
    public string npcID = "";
    [SerializeField] private string displayName;
    public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? gameObject.name : displayName;
    public DialoguesModern dialoguesModern;
    public Transform cameraFocusPoint;
    public float targetDistance = 3.0f;
    [SerializeField] private Animator dialogueAnimator;

    [Header("靠近交互")]
    [Min(0f)] public float interactionDistance = 3f;

    [Header("对话桥接器（可选）")]
    [SerializeField] private MonoBehaviour dialogueBridgeComponent;
    private NPCDialogueStoryBridge dialogueBridge;

    [Header("场景设置")]
    [SerializeField] private string miniGameSceneName = "MiniGameScene"; // 小游戏场景名称

    // 私有变量
    private Camera mainCamera;
    private PlayerCameraController cameraController;
    private Collider interactionCollider;
    private Canvas nameCanvas;
    private bool nameCanvasWasEnabled;

    // 状态变量
    private Vector3 originalCamPosition;
    private Quaternion originalCamRotation;
    private bool isInteracting = false;
    private bool isMiniGameLoading = false;
    private bool dialogueBlocked = false;
    private Coroutine interactionCoroutine;
    private static readonly List<NPCInteraction> activeNpcs = new List<NPCInteraction>();

    public string UnavailableReason => dialogueBridge != null ? dialogueBridge.UnavailableReason :
        dialoguesModern == null ? "暂无可用对话" : null;

    public void SetDialogueSpeaking(bool speaking)
    {
        if (dialogueAnimator != null)
            dialogueAnimator.SetBool(DialogueSpeaking, speaking);
    }

    private void Awake()
    {
        interactionCollider = GetComponent<Collider>();
        nameCanvas = GetComponentInChildren<Canvas>(true);
    }

    private void OnEnable() => activeNpcs.Add(this);

    private void Start()
    {
        mainCamera = ResolveMainCamera();

        if (mainCamera != null)
        {
            cameraController = mainCamera.GetComponent<PlayerCameraController>();
        }

        if (string.IsNullOrEmpty(npcID))
        {
            npcID = $"npc_{gameObject.name}_{GetInstanceID()}";
        }

        // 初始化对话桥接器引用
        if (dialogueBridgeComponent != null)
        {
            dialogueBridge = dialogueBridgeComponent as NPCDialogueStoryBridge;
        }
        else
        {
            // 尝试从自身获取
            dialogueBridge = GetComponent<NPCDialogueStoryBridge>();
        }

        // 订阅场景事件
        SubscribeToSceneEvents();
    }

    private void SubscribeToSceneEvents()
    {
        // 订阅OptimizedSceneManager事件
        if (OptimizedSceneManager.Instance != null)
        {
            OptimizedSceneManager.Instance.OnSceneLoaded += OnSceneLoaded;
            OptimizedSceneManager.Instance.OnSceneUnloaded += OnSceneUnloaded;
            OptimizedSceneManager.Instance.OnReturnedToMain += OnReturnedToMain;
        }
    }

    private void OnDisable()
    {
        activeNpcs.Remove(this);
        ReleaseDialogueBlock();
    }

    private void OnDestroy()
    {
        ReleaseDialogueBlock();

        // 取消订阅事件
        if (OptimizedSceneManager.Instance != null)
        {
            OptimizedSceneManager.Instance.OnSceneLoaded -= OnSceneLoaded;
            OptimizedSceneManager.Instance.OnSceneUnloaded -= OnSceneUnloaded;
            OptimizedSceneManager.Instance.OnReturnedToMain -= OnReturnedToMain;
        }
    }

    private void OnSceneLoaded(string sceneName)
    {
        Debug.Log($"[NPCInteraction] 场景加载: {sceneName}, miniGameSceneName={miniGameSceneName}, 是否匹配={sceneName == miniGameSceneName}");

        if (sceneName == miniGameSceneName)
        {
            isMiniGameLoading = true;
            if (dialoguesModern != null)
            {
                Debug.Log($"[NPCInteraction] 调用 ManualClose()");
                dialoguesModern.ManualClose();
            }
        }
    }

    private void OnSceneUnloaded(string sceneName)
    {
        Debug.Log($"[NPCInteraction] 场景卸载: {sceneName}");
    }

    private void OnReturnedToMain()
    {
        Debug.Log("[NPCInteraction] 返回主场景");

        if (isMiniGameLoading)
        {
            // 小游戏返回，重置状态
            isMiniGameLoading = false;

            // 延迟恢复NPC交互状态
            StartCoroutine(DelayedStateRecovery());
        }
    }

    private IEnumerator DelayedStateRecovery()
    {
        Debug.Log("[DelayedStateRecovery] 开始等待 0.3 秒");
        yield return new WaitForSeconds(0.3f);

        Debug.Log("[DelayedStateRecovery] 开始恢复状态");

        isInteracting = false;

        mainCamera = ResolveMainCamera();
        if (mainCamera != null)
        {
            cameraController = mainCamera.GetComponent<PlayerCameraController>();
        }

        if (cameraController != null) cameraController.ForceReset(true);

        CursorController.SetUIMode(false);

        Debug.Log("[DelayedStateRecovery] 状态已恢复");
    }

    public static NPCInteraction FindNearest(Vector3 playerPosition)
    {
        NPCInteraction nearest = null;
        float nearestDistanceSquared = float.PositiveInfinity;
        foreach (NPCInteraction npc in activeNpcs)
        {
            if (!npc.isActiveAndEnabled) continue;
            Collider collider = npc.interactionCollider;
            if (collider != null && !collider.enabled) continue;

            Vector3 point = collider != null ? collider.ClosestPoint(playerPosition) : npc.transform.position;
            float distanceSquared = (point - playerPosition).sqrMagnitude;
            if (distanceSquared <= npc.interactionDistance * npc.interactionDistance &&
                distanceSquared < nearestDistanceSquared)
            {
                nearest = npc;
                nearestDistanceSquared = distanceSquared;
            }
        }

        return nearest;
    }

    public void Interact()
    {
        if (isInteracting || isMiniGameLoading) return;
        if (PlayerControlGate.IsBlocked(PlayerControlChannel.Interact)) return;
        if (dialoguesModern != null && dialoguesModern.IsDialogueActive) return;
        if (!string.IsNullOrEmpty(UnavailableReason)) return;

        interactionCoroutine = StartCoroutine(InteractionRoutine());
    }

    private IEnumerator InteractionRoutine()
    {
        mainCamera = ResolveMainCamera();
        if (mainCamera == null)
        {
            Debug.LogError("[NPCInteraction] 未找到主场景 MainCamera，交互中止");
            yield break;
        }

        NPCGameStateManager.Instance?.CaptureCheckpoint();
        NPCGameStateManager.Instance?.SaveNow();
        isInteracting = true;
        AcquireDialogueBlock();

        // 避免把未结束的笔业震动偏移保存为对话返回位置
        CameraShake.Stop(mainCamera);

        // 保存原始摄像机位置
        originalCamPosition = mainCamera.transform.position;
        originalCamRotation = mainCamera.transform.rotation;
        Debug.Log($"[InteractionRoutine] 保存原始摄像机 | pos={originalCamPosition}, rot={originalCamRotation.eulerAngles}");

        if (cameraController) cameraController.UseDialogueView();

        // 距离为 0（或负数）时相机精确落在 focusPoint，正数时沿焦点朝向后退该距离
        Transform focus = cameraFocusPoint ? cameraFocusPoint : transform;
        float distance = Mathf.Max(0f, targetDistance);
        Vector3 targetPos = focus.position - focus.forward * distance;
        Quaternion targetRotation = distance > 0.001f
            ? Quaternion.LookRotation(focus.position - targetPos)
            : focus.localRotation;
        Debug.Log($"[InteractionRoutine] 目标位置 | focus={focus.name}, targetDistance={distance}, targetPos={targetPos}");

        // 移动摄像机
        yield return StartCoroutine(MoveCamera(targetPos, targetRotation));
        interactionCoroutine = null;

        // 相机移动期间可能已进入小游戏或切到子场景，此时不再补触发对话
        if (isMiniGameLoading || IsSubSceneActive())
        {
            ReleaseDialogueBlock();
            isInteracting = false;
            yield break;
        }

        // 通过对话桥接器触发对话（支持Flag分支）
        if (dialogueBridge != null)
        {
            if (dialoguesModern != null)
            {
                dialoguesModern.SetNPCInteraction(this);
            }
            dialogueBridge.TriggerDialogue();
        }
        // 如果没有桥接器，使用直接方式
        else if (dialoguesModern != null)
        {
            dialoguesModern.SetNPCInteraction(this);
            dialoguesModern.gameObject.SetActive(true);
            dialoguesModern.LoadDialoguesFromFile(dialoguesModern.currentDialogueFile);
        }

        interactionCoroutine = null;
        isInteracting = false;
        if (dialoguesModern == null || !dialoguesModern.IsDialogueActive)
        {
            EndInteraction();
            yield break;
        }
        CursorController.SetUIMode(true);
    }

    private static bool IsSubSceneActive()
    {
        return OptimizedSceneManager.Instance != null &&
               !string.IsNullOrEmpty(OptimizedSceneManager.Instance.CurrentSubScene);
    }

    public void EndInteraction(bool fromMiniGameReturn = false)
    {
        if (isInteracting)
        {
            Debug.Log("[EndInteraction] 已在交互中，跳过重复调用");
            return;
        }

        Debug.Log($"[EndInteraction] called | dialoguesModern={(dialoguesModern != null)}, gameObject.activeSelf={dialoguesModern?.gameObject.activeSelf}");
        if (dialoguesModern != null)
        {
            dialoguesModern.gameObject.SetActive(false);
            Debug.Log($"[EndInteraction] 对话框已隐藏");
        }

        isInteracting = true;
        StartCoroutine(EndInteractionRoutine(fromMiniGameReturn));
    }

    private IEnumerator EndInteractionRoutine(bool fromMiniGameReturn = false)
    {
        Debug.Log($"[EndInteractionRoutine] 开始返回 | fromMiniGameReturn={fromMiniGameReturn}");

        mainCamera = ResolveMainCamera();
        if (mainCamera != null)
        {
            cameraController = mainCamera.GetComponent<PlayerCameraController>();
            Debug.Log($"[EndInteractionRoutine] 已刷新 cameraController: {(cameraController != null)}");
        }

        if (!fromMiniGameReturn)
        {
            yield return StartCoroutine(MoveCamera(originalCamPosition, originalCamRotation));
        }

        Debug.Log($"[EndInteractionRoutine] MoveCamera完成 | 当前camera world rotation={mainCamera?.transform.rotation.eulerAngles}, localRotation={mainCamera?.transform.localRotation.eulerAngles}");

        if (cameraController) cameraController.RestoreGameplayView();

        ReleaseDialogueBlock();

        CursorController.SetUIMode(false);

        isInteracting = false;
    }

    private void AcquireDialogueBlock()
    {
        if (dialogueBlocked)
            return;

        dialogueBlocked = true;
        if (nameCanvas != null)
        {
            nameCanvasWasEnabled = nameCanvas.enabled;
            nameCanvas.enabled = false;
        }
        PlayerControlGate.Acquire(
            PlayerControlSource.Dialogue,
            PlayerControlChannel.Move | PlayerControlChannel.Look | PlayerControlChannel.Interact);
    }

    private void ReleaseDialogueBlock()
    {
        if (!dialogueBlocked)
            return;

        dialogueBlocked = false;
        if (nameCanvas != null) nameCanvas.enabled = nameCanvasWasEnabled;
        PlayerControlGate.Release(PlayerControlSource.Dialogue);
    }

    private static Camera ResolveMainCamera()
    {
        Camera cam = OptimizedSceneManager.Instance != null ? OptimizedSceneManager.Instance.GetMainSceneCamera() : null;
        if (cam != null) return cam;
        return PlayerRigService.Active != null && PlayerRigService.Active.ViewCamera != null
            ? PlayerRigService.Active.ViewCamera
            : Camera.main;
    }

    private IEnumerator MoveCamera(Vector3 targetPosition, Quaternion targetRotation)
    {
        if (mainCamera == null)
        {
            Debug.LogError("[NPCInteraction] mainCamera 为空，无法移动相机");
            yield break;
        }

        float duration = 1.0f;
        float elapsedTime = 0f;
        Vector3 startPosition = mainCamera.transform.position;
        Quaternion startRotation = mainCamera.transform.rotation;

        Debug.Log($"[MoveCamera] 开始 | startPos={startPosition}, startRot={startRotation.eulerAngles}");
        Debug.Log($"[MoveCamera] 目标 | targetPos={targetPosition}, targetRot={targetRotation.eulerAngles}");

        while (elapsedTime < duration)
        {
            float t = elapsedTime / duration;
            t = t * t * (3f - 2f * t); // 平滑曲线

            mainCamera.transform.position = Vector3.Lerp(startPosition, targetPosition, t);
            mainCamera.transform.rotation = Quaternion.Slerp(startRotation, targetRotation, t);

            elapsedTime += Time.deltaTime;
            yield return null;
        }

        mainCamera.transform.position = targetPosition;
        mainCamera.transform.rotation = targetRotation;
        Debug.Log($"[MoveCamera] 完成 | 最终pos={mainCamera.transform.position}, rot={mainCamera.transform.rotation.eulerAngles}");
    }

    /// <summary>
    /// 小游戏按钮点击
    /// </summary>
    public void OnMiniGameButtonClick()
    {
        if (isMiniGameLoading || PlayerControlGate.IsBlocked(PlayerControlChannel.UI)) return;
        if (dialoguesModern == null || !dialoguesModern.CompleteForTraining()) return;

        Debug.Log($"[OnMiniGameButtonClick] dialoguesModern={(dialoguesModern != null)}, gameObject.name={dialoguesModern?.gameObject.name}, activeSelf={dialoguesModern?.gameObject.activeSelf}, activeInHierarchy={dialoguesModern?.gameObject.activeInHierarchy}");

        if (dialoguesModern != null)
        {
            Debug.Log($"[OnMiniGameButtonClick] 正在隐藏对话框: {dialoguesModern.gameObject.name}");
            dialoguesModern.gameObject.SetActive(false);
            Debug.Log($"[OnMiniGameButtonClick] 隐藏后 activeSelf={dialoguesModern.gameObject.activeSelf}");
        }
        else
        {
            Debug.LogError("[OnMiniGameButtonClick] dialoguesModern 为空！请检查 Inspector 中的赋值");
        }

        isMiniGameLoading = true;
        CutsceneService.PlayBeforeTraining(LoadMiniGame);
    }

    /// <summary>
    /// 加载小游戏场景
    /// </summary>
    private void LoadMiniGame()
    {
        if (interactionCoroutine != null)
        {
            StopCoroutine(interactionCoroutine);
            interactionCoroutine = null;
        }

        ReleaseDialogueBlock();
        isInteracting = false;

        if (OptimizedSceneManager.Instance != null)
        {
            Debug.Log($"[NPCInteraction] 通过OptimizedSceneManager加载小游戏: {miniGameSceneName}");
            OptimizedSceneManager.Instance.LoadSubScene(miniGameSceneName);
        }
        else
        {
            isMiniGameLoading = false;
            EndInteraction();
            Debug.LogError("[NPCInteraction] 缺少 OptimizedSceneManager，无法加载训练场景");
        }
    }

}
