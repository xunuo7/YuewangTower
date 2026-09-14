using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class NPCInteraction : MonoBehaviour
{
    [Header("NPC设置")]
    public string npcID = "";
    public DialoguesModern dialoguesModern;
    public Transform cameraFocusPoint;
    public float targetDistance = 3.0f;
    public float clickCooldown = 0.5f;

    [Header("对话桥接器（可选）")]
    [SerializeField] private MonoBehaviour dialogueBridgeComponent;
    private NPCDialogueStoryBridge dialogueBridge;

    [Header("场景设置")]
    [SerializeField] private string miniGameSceneName = "MiniGameScene"; // 小游戏场景名称

    // 私有变量
    private Camera mainCamera;
    private PlayerCameraController cameraController;
    private Collider npcCollider;

    // 状态变量
    private Vector3 originalCamPosition;
    private Quaternion originalCamRotation;
    private float lastClickTime = 0f;
    private bool isInteracting = false;
    private bool isMiniGameLoading = false;

    private void Start()
    {
        mainCamera = Camera.main;

        if (mainCamera != null)
        {
            cameraController = mainCamera.GetComponent<PlayerCameraController>();
        }

        npcCollider = GetComponent<Collider>();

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

    private void OnDestroy()
    {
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

        mainCamera = Camera.main;
        if (mainCamera != null)
        {
            cameraController = mainCamera.GetComponent<PlayerCameraController>();
        }

        if (cameraController != null)
        {
            cameraController.enabled = true;
            cameraController.ForceReset(true, false);

            mainCamera.transform.localPosition = new Vector3(0f, 1f, 0f);
            Debug.Log($"[DelayedStateRecovery] 强制设置摄像机位置为 (0, 1, 0)");
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        Debug.Log("[DelayedStateRecovery] 状态已恢复");
    }

    private void OnMouseDown()
    {
        if (BrushGameManager.Instance != null && BrushGameManager.IsDrawing) return;

        if (Time.time - lastClickTime < clickCooldown) return;

        lastClickTime = Time.time;
        Interact();
    }

    public void Interact()
    {
        if (isInteracting || isMiniGameLoading) return;

        StartCoroutine(InteractionRoutine());
    }

    private IEnumerator InteractionRoutine()
    {
        isInteracting = true;

        // 禁用玩家控制
        if (PlayerControl.instance != null)
        {
            PlayerControl.iscanplay = false;
        }

        // 避免把未结束的笔业震动偏移保存为对话返回位置
        CameraShake.Stop(mainCamera);

        // 保存原始摄像机位置
        originalCamPosition = mainCamera.transform.position;
        originalCamRotation = mainCamera.transform.rotation;
        Debug.Log($"[InteractionRoutine] 保存原始摄像机 | pos={originalCamPosition}, rot={originalCamRotation.eulerAngles}");

        // 禁用摄像机控制器
        if (cameraController) cameraController.enabled = false;

        // 计算目标位置
        Transform focus = cameraFocusPoint ? cameraFocusPoint : transform;
        Vector3 targetPos = focus.position - focus.forward * targetDistance;
        Vector3 lookAtPos = focus.position;
        Debug.Log($"[InteractionRoutine] 目标位置 | focus={focus.name}, targetDistance={targetDistance}, targetPos={targetPos}");

        // 移动摄像机
        yield return StartCoroutine(MoveCamera(targetPos, lookAtPos));

        // 通过对话桥接器触发对话（支持Flag分支）
        if (dialogueBridge != null)
        {
            if (dialoguesModern != null)
            {
                dialoguesModern.SetNPCID(npcID);
                dialoguesModern.SetNPCInteraction(this);
            }
            dialogueBridge.TriggerDialogue();
        }
        // 如果没有桥接器，使用直接方式
        else if (dialoguesModern != null)
        {
            dialoguesModern.SetNPCID(npcID);
            dialoguesModern.SetNPCInteraction(this);
            dialoguesModern.gameObject.SetActive(true);

            // 保存NPC会话状态
            if (NPCGameStateManager.Instance != null)
            {
                NPCGameStateManager.Instance.SaveNPCSession(npcID, null, "dialogues_modern");
            }
        }

        // 解锁鼠标
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        isInteracting = false;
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

        if (dialogueBridge != null)
        {
            dialogueBridge.ResetTrigger();
        }

        isInteracting = true;
        StartCoroutine(EndInteractionRoutine(fromMiniGameReturn));
    }

    private IEnumerator EndInteractionRoutine(bool fromMiniGameReturn = false)
    {
        Debug.Log($"[EndInteractionRoutine] 开始返回 | fromMiniGameReturn={fromMiniGameReturn}");

        mainCamera = Camera.main;
        if (mainCamera != null)
        {
            cameraController = mainCamera.GetComponent<PlayerCameraController>();
            Debug.Log($"[EndInteractionRoutine] 已刷新 cameraController: {(cameraController != null)}");
        }

        if (!fromMiniGameReturn)
        {
            Vector3 lookAtTarget = originalCamPosition + originalCamRotation * Vector3.forward;
            Debug.Log($"[EndInteractionRoutine] lookAtTarget={lookAtTarget}");
            yield return StartCoroutine(MoveCamera(originalCamPosition, lookAtTarget));
        }

        Debug.Log($"[EndInteractionRoutine] MoveCamera完成 | 当前camera world rotation={mainCamera?.transform.rotation.eulerAngles}, localRotation={mainCamera?.transform.localRotation.eulerAngles}");

        if (cameraController) cameraController.enabled = true;
        Debug.Log($"[EndInteractionRoutine] cameraController.enabled = true | camera world rotation={mainCamera?.transform.rotation.eulerAngles}");

        if (PlayerControl.instance != null)
        {
            PlayerControl.iscanplay = true;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        isInteracting = false;
    }

    private IEnumerator MoveCamera(Vector3 targetPosition, Vector3 lookAtPosition)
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
        Quaternion targetRotation = Quaternion.LookRotation(lookAtPosition - targetPosition);

        Debug.Log($"[MoveCamera] 开始 | startPos={startPosition}, startRot={startRotation.eulerAngles}");
        Debug.Log($"[MoveCamera] 目标 | targetPos={targetPosition}, targetRot={targetRotation.eulerAngles}, lookAtPos={lookAtPosition}");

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
        if (isMiniGameLoading) return;

        Debug.Log($"[OnMiniGameButtonClick] dialoguesModern={(dialoguesModern != null)}, gameObject.name={dialoguesModern?.gameObject.name}, activeSelf={dialoguesModern?.gameObject.activeSelf}, activeInHierarchy={dialoguesModern?.gameObject.activeInHierarchy}");

        if (dialoguesModern != null)
        {
            Debug.Log($"[OnMiniGameButtonClick] 正在隐藏对话框: {dialoguesModern.gameObject.name}");
            dialoguesModern.gameObject.SetActive(false);
            Debug.Log($"[OnMiniGameButtonClick] 隐藏后 activeSelf={dialoguesModern.gameObject.activeSelf}");
            dialoguesModern.ManualClose();
        }
        else
        {
            Debug.LogError("[OnMiniGameButtonClick] dialoguesModern 为空！请检查 Inspector 中的赋值");
        }

        if (OptimizedSceneManager.Instance != null)
        {
            OptimizedSceneManager.Instance.SetOverrideCameraPosition(originalCamPosition);
        }

        LoadMiniGame();
    }

    /// <summary>
    /// 加载小游戏场景
    /// </summary>
    private void LoadMiniGame()
    {
        isMiniGameLoading = true;

        if (OptimizedSceneManager.Instance != null)
        {
            Debug.Log($"[NPCInteraction] 通过OptimizedSceneManager加载小游戏: {miniGameSceneName}");
            OptimizedSceneManager.Instance.LoadSubScene(miniGameSceneName);
        }
        else
        {
            Debug.LogWarning("[NPCInteraction] OptimizedSceneManager未找到，使用NPCGameStateManager加载");

            // 备用方案：使用NPCGameStateManager加载
            if (NPCGameStateManager.Instance != null)
            {
                NPCGameStateManager.Instance.LoadMiniGame();
            }
            else
            {
                Debug.LogError("[NPCInteraction] NPCGameStateManager实例未找到");
            }
        }
    }

    /// <summary>
    /// 返回主场景按钮（可用于小游戏场景中的返回按钮）
    /// </summary>
    public void OnReturnToMainButtonClick()
    {
        ReturnToMainScene();
    }

    /// <summary>
    /// 返回主场景
    /// </summary>
    public void ReturnToMainScene()
    {
        if (OptimizedSceneManager.Instance != null)
        {
            Debug.Log("[NPCInteraction] 通过OptimizedSceneManager返回主场景");
            OptimizedSceneManager.Instance.ReturnToMainScene();
        }
        else
        {
            Debug.LogWarning("[NPCInteraction] OptimizedSceneManager未找到，使用NPCGameStateManager返回");

            // 备用方案
            if (NPCGameStateManager.Instance != null)
            {
                NPCGameStateManager.Instance.ReturnFromMiniGame();
            }
        }
    }

    /// <summary>
    /// 检查当前是否正在交互
    /// </summary>
    public bool IsInteracting()
    {
        return isInteracting;
    }

    /// <summary>
    /// 检查是否正在加载小游戏
    /// </summary>
    public bool IsMiniGameLoading()
    {
        return isMiniGameLoading;
    }
}
