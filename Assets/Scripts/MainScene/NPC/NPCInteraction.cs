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
    private CameraController cameraController;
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
            cameraController = mainCamera.GetComponent<CameraController>();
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
        Debug.Log($"[NPCInteraction] 场景加载: {sceneName}");

        if (sceneName == miniGameSceneName)
        {
            isMiniGameLoading = true;
            // 小游戏场景加载，关闭对话UI
            if (dialoguesModern != null)
            {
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
        yield return new WaitForSeconds(0.3f);

        // 重置交互状态
        isInteracting = false;

        // 刷新摄像机引用
        mainCamera = Camera.main;
        if (mainCamera != null)
        {
            cameraController = mainCamera.GetComponent<CameraController>();
        }

        // 确保摄像机控制器启用
        if (cameraController != null)
        {
            cameraController.enabled = true;
            cameraController.ForceReset(true);
        }

        // 重置鼠标状态
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        Debug.Log("[NPCInteraction] 状态已恢复");
    }

    private void OnMouseDown()
    {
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

        // 保存原始摄像机位置
        originalCamPosition = mainCamera.transform.position;
        originalCamRotation = mainCamera.transform.rotation;

        // 禁用摄像机控制器
        if (cameraController) cameraController.enabled = false;

        // 计算目标位置
        Transform focus = cameraFocusPoint ? cameraFocusPoint : transform;
        Vector3 targetPos = focus.position - focus.forward * targetDistance;
        Vector3 lookAtPos = focus.position;

        // 移动摄像机
        yield return StartCoroutine(MoveCamera(targetPos, lookAtPos));

        // 通过对话桥接器触发对话（支持Flag分支）
        if (dialogueBridge != null)
        {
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

    public void EndInteraction()
    {
        // 隐藏对话框面板
        if (dialoguesModern != null && dialoguesModern.gameObject.activeSelf)
        {
            dialoguesModern.gameObject.SetActive(false);
        }

        // 重置对话桥接器的触发状态（允许下次重新触发）
        if (dialogueBridge != null)
        {
            dialogueBridge.ResetTrigger();
        }

        if (!isInteracting)
        {
            StartCoroutine(EndInteractionRoutine());
        }
    }

    private IEnumerator EndInteractionRoutine()
    {
        isInteracting = true;

        // 移动摄像机回原始位置
        Vector3 lookAtTarget = originalCamPosition + originalCamRotation * Vector3.forward;
        yield return StartCoroutine(MoveCamera(originalCamPosition, lookAtTarget));

        // 启用摄像机控制器
        if (cameraController) cameraController.enabled = true;

        // 恢复玩家控制
        if (PlayerControl.instance != null)
        {
            PlayerControl.iscanplay = true;
        }

        // 锁定鼠标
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
    }

    /// <summary>
    /// 小游戏按钮点击
    /// </summary>
    public void OnMiniGameButtonClick()
    {
        if (isMiniGameLoading) return;

        // 隐藏对话框面板
        if (dialoguesModern != null)
        {
            dialoguesModern.gameObject.SetActive(false);
        }

        // 直接使用 originalCamPosition（点击NPC后、相机移动前保存的位置）
        // 来设置 OptimizedSceneManager 的保存数据
        if (OptimizedSceneManager.Instance != null)
        {
            OptimizedSceneManager.Instance.SetOverrideCameraPosition(originalCamPosition);
        }

        // 加载小游戏场景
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