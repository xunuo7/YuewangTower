using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using YuewangTower.Input;
using UnityEngine.Events;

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
    [SerializeField] private List<StoryCondition> requiredFlags = new List<StoryCondition>();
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
    [SerializeField] private List<StoryAction> successActions = new();

    [Header("失败交互")]
    [SerializeField] private bool showFailUI = true;
    [SerializeField] private string failMessage = "条件未满足";
    [SerializeField] private List<StoryAction> failActions = new ();

    [Header("事件")]
    public UnityEvent OnInteractionAllowed;
    public UnityEvent OnInteractionBlocked;
    public UnityEvent OnInteractionSuccess;

    [Header("UI引用")]
    [SerializeField] private GameObject promptUI;
    [SerializeField] private GameObject failMessageUI;

    private bool isPlayerInRange = false;
    private bool canInteract = false;

    private void Start()
    {
        CheckConditions();
    }

    private void Update()
    {
        if (PlayerControlGate.IsBlocked(PlayerControlChannel.Interact))
            return;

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
        if (PlayerControlGate.IsBlocked(PlayerControlChannel.Interact))
            return;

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

        if (shouldCheckScene && !StoryConditionEvaluator.IsSceneLoaded(requiredScene))
            return false;

        if (shouldCheckProgress && !StoryConditionEvaluator.HasReachedProgress(progressKey, requiredProgress))
            return false;

        if (gateMode != GateMode.FlagBased)
            return true;

        return StoryConditionEvaluator.AreMet(requiredFlags, requireAllFlags);
    }

    private void ExecuteSuccessActions()
    {
        StoryActionRunner.Execute(successActions, this);
    }

    private void ExecuteFailActions()
    {
        if (showFailUI)
            ShowFailMessage();

        StoryActionRunner.Execute(failActions, this);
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

}
