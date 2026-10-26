using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using YuewangTower.Input;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public class InteractionGate : MonoBehaviour
{
    public enum GateMode
    {
        FlagBased,
        ProgressBased,
        SceneBased,
        Manual
    }

    [Header("门控配置")]
    [SerializeField] private string gateId;
    [SerializeField] private GateMode gateMode = GateMode.FlagBased;

    [Header("标志位条件")]
    [SerializeField] private List<FlagCondition> requiredFlags = new List<FlagCondition>();
    [SerializeField] private bool requireAllFlags = true;

    [Header("进度条件")]
    [SerializeField] private string progressKey;
    [SerializeField] private int requiredProgress = 1;
    [SerializeField] private bool checkProgress = false;

    [Header("场景条件")]
    [SerializeField] private string requiredScene;
    [SerializeField] private bool checkScene = false;

    [Header("交互设置")]
    [SerializeField] private bool showInteractPrompt = true;
    [SerializeField] private string interactPromptText = "按E交互";

    [Header("成功交互")]
    [SerializeField] private List<PostInteractionAction> successActions = new();

    [Header("失败交互")]
    [SerializeField] private bool showFailUI = true;
    [SerializeField] private string failMessage = "条件未满足";
    [SerializeField] private List<PostInteractionAction> failActions = new ();

    [Header("事件")]
    public UnityEvent OnInteractionAllowed;
    public UnityEvent OnInteractionBlocked;
    public UnityEvent OnInteractionSuccess;

    [Header("UI引用")]
    [SerializeField] private GameObject promptUI;
    [SerializeField] private GameObject failMessageUI;

    private bool isPlayerInRange = false;
    private bool canInteract = false;

    [System.Serializable]
    public class FlagCondition
    {
        public string flagKey;
        public bool requiredValue;
        public string description;
    }

    [System.Serializable]
    public class PostInteractionAction
    {
        public enum ActionType
        {
            SetFlag,
            AdvanceAct,
            TriggerEvent,
            PlayCutscene,
            LoadScene,
            UnloadScene,
            ShowDialogue,
            OpenPanel,
            Teleport
        }

        public ActionType type;
        public string target;
        public string value;
        public float delay;
    }

    private void Start()
    {
        CheckConditions();
    }

    private void Update()
    {
        if (isPlayerInRange && GameInput.Interact.WasPressedThisFrame())
        {
            TryInteract();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = true;
            CheckConditions();

            if (showInteractPrompt && canInteract)
            {
                ShowPrompt();
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = false;
            HidePrompt();
        }
    }

    public void TryInteract()
    {
        CheckConditions();

        if (canInteract)
        {
            OnInteractionAllowed?.Invoke();
            ExecuteSuccessActions();
            OnInteractionSuccess?.Invoke();
            Debug.Log($"[InteractionGate] {gateId} 交互成功");
        }
        else
        {
            OnInteractionBlocked?.Invoke();
            ExecuteFailActions();
            Debug.Log($"[InteractionGate] {gateId} 交互被阻止");
        }
    }

    private void CheckConditions()
    {
        canInteract = EvaluateConditions();
    }

    private bool EvaluateConditions()
    {
        if (gateMode == GateMode.Manual)
        {
            return canInteract;
        }

        bool shouldCheckProgress = gateMode == GateMode.ProgressBased || checkProgress;
        bool shouldCheckScene = gateMode == GateMode.SceneBased || checkScene;

        if (shouldCheckScene && !string.IsNullOrEmpty(requiredScene))
        {
            Scene scene = SceneManager.GetSceneByName(requiredScene);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                return false;
            }
        }

        if (shouldCheckProgress && StoryProgressionManager.Instance == null)
        {
            Debug.LogWarning("[InteractionGate] StoryProgressionManager未找到");
            return true;
        }

        if (shouldCheckProgress && !string.IsNullOrEmpty(progressKey))
        {
            int currentProgress = StoryProgressionManager.Instance.GetProgress(progressKey);
            if (currentProgress < requiredProgress)
            {
                return false;
            }
        }

        if (gateMode != GateMode.FlagBased)
        {
            return true;
        }

        if (StoryProgressionManager.Instance == null)
        {
            Debug.LogWarning("[InteractionGate] StoryProgressionManager未找到");
            return true;
        }

        if (requiredFlags == null || requiredFlags.Count == 0)
        {
            return true;
        }

        if (requireAllFlags)
        {
            foreach (var flagCondition in requiredFlags)
            {
                bool currentValue = StoryProgressionManager.Instance.GetFlag(flagCondition.flagKey);
                if (currentValue != flagCondition.requiredValue)
                {
                    return false;
                }
            }
            return true;
        }
        else
        {
            foreach (var flagCondition in requiredFlags)
            {
                bool currentValue = StoryProgressionManager.Instance.GetFlag(flagCondition.flagKey);
                if (currentValue == flagCondition.requiredValue)
                {
                    return true;
                }
            }
            return false;
        }
    }

    private void ExecuteSuccessActions()
    {
        ExecuteActions(successActions);
    }

    private void ExecuteFailActions()
    {
        if (showFailUI)
        {
            ShowFailMessage();
        }
        ExecuteActions(failActions);
    }

    private void ExecuteActions(List<PostInteractionAction> actions)
    {
        if (actions == null) return;

        foreach (var action in actions)
        {
            if (action.delay > 0)
            {
                StartCoroutine(ExecuteActionWithDelay(action, action.delay));
            }
            else
            {
                ExecuteAction(action);
            }
        }
    }

    private IEnumerator ExecuteActionWithDelay(PostInteractionAction action, float delay)
    {
        yield return new WaitForSeconds(delay);
        ExecuteAction(action);
    }

    private void ExecuteAction(PostInteractionAction action)
    {
        switch (action.type)
        {
            case PostInteractionAction.ActionType.SetFlag:
                bool boolValue = action.value.Equals("true", StringComparison.OrdinalIgnoreCase);
                StoryProgressionManager.Instance.SetFlag(action.target, boolValue);
                break;

            case PostInteractionAction.ActionType.AdvanceAct:
                if (int.TryParse(action.value, out int act))
                {
                    StoryProgressionManager.Instance.AdvanceToAct(act);
                }
                break;

            case PostInteractionAction.ActionType.TriggerEvent:
                StoryProgressionManager.Instance.TriggerEvent(action.target);
                break;

            case PostInteractionAction.ActionType.PlayCutscene:
                if (VideoManager.Instance != null)
                {
                    VideoManager.Instance.Play(action.target);
                }
                break;

            case PostInteractionAction.ActionType.LoadScene:
                if (OptimizedSceneManager.Instance != null)
                {
                    OptimizedSceneManager.Instance.LoadSubScene(action.target);
                }
                break;

            case PostInteractionAction.ActionType.UnloadScene:
                if (OptimizedSceneManager.Instance != null)
                {
                    OptimizedSceneManager.Instance.ReturnToMainScene();
                }
                break;

            case PostInteractionAction.ActionType.Teleport:
                if (TowerTeleportManager.Instance != null)
                {
                    if (int.TryParse(action.target, out int floor))
                    {
                        TowerTeleportManager.Instance.TeleportToFloor(floor);
                    }
                    else
                    {
                        Debug.LogWarning($"[InteractionGate] 无效的传送目标: {action.target}，请输入有效的楼层数字(1-3)");
                    }
                }
                else
                {
                    Debug.LogWarning("[InteractionGate] TowerTeleportManager实例未找到");
                }
                break;
        }
    }

    private void ShowPrompt()
    {
        if (promptUI != null)
        {
            SetUIText(promptUI, interactPromptText);
            promptUI.SetActive(true);
        }
    }

    private void HidePrompt()
    {
        if (promptUI != null)
        {
            promptUI.SetActive(false);
        }
    }

    private void ShowFailMessage()
    {
        if (failMessageUI != null)
        {
            SetUIText(failMessageUI, failMessage);
            StartCoroutine(ShowFailMessageCoroutine());
        }
    }

    private static void SetUIText(GameObject target, string message)
    {
        if (target == null || string.IsNullOrEmpty(message))
            return;

        TMP_Text textComponent = target.GetComponentInChildren<TMP_Text>(true);
        if (textComponent != null)
        {
            textComponent.text = message;
        }
    }

    private IEnumerator ShowFailMessageCoroutine()
    {
        failMessageUI.SetActive(true);
        yield return new WaitForSeconds(2f);
        failMessageUI.SetActive(false);
    }

    public bool IsInteractionAllowed()
    {
        CheckConditions();
        return canInteract;
    }

    public void ForceUnlock()
    {
        canInteract = true;
        OnInteractionAllowed?.Invoke();
    }

    public void ForceLock()
    {
        canInteract = false;
    }

    public string GetGateId()
    {
        return gateId;
    }
}
