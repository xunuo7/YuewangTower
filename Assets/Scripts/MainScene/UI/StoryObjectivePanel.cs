using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using YuewangTower.Input;

public class StoryObjectivePanel : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text objectivesText;
    [SerializeField] private TMP_Text saveText;

    private readonly Dictionary<StoryObjective, bool> previousStates = new();
    private readonly Queue<StoryObjective> completed = new();
    private RectTransform panelRect;
    private RectTransform toggleRect;
    private TMP_Text toggleLabel;
    private CanvasGroup textFade;
    private Vector2 expandedPosition;
    private bool collapsed;
    private bool dirty = true;
    private float slide;
    private float completionTime;
    private const float CompletionDuration = 1.4f;

    private void Awake()
    {
        panelRect = (RectTransform)panel.transform;
        expandedPosition = panelRect.anchoredPosition;
        textFade = objectivesText.gameObject.AddComponent<CanvasGroup>();
        panel.GetComponent<Image>().sprite = GameplayOverlay.Theme.paper;
        panel.GetComponent<Image>().color = Color.white;
        objectivesText.color = GameplayOverlay.Ink;
        saveText.color = GameplayOverlay.Muted;
        objectivesText.fontSize = 20;
        saveText.fontSize = 16;
        toggleRect = GameplayOverlay.Rect(panel.transform.parent, "ObjectiveToggle", 0, 0, 36, 96);
        toggleRect.anchorMin = toggleRect.anchorMax = toggleRect.pivot = Vector2.one;
        var background = GameplayOverlay.Fill(toggleRect, Color.white, GameplayOverlay.Theme.paper);
        var toggle = toggleRect.gameObject.AddComponent<Button>();
        toggle.targetGraphic = background;
        toggle.onClick.AddListener(ToggleExpanded);
        toggleLabel = GameplayOverlay.Label(GameplayOverlay.Rect(toggleRect, "Label", 0, 0, 36, 96),
            objectivesText.font, 18, GameplayOverlay.Cinnabar, TextAlignmentOptions.Center, "");
        toggleRect.gameObject.SetActive(false);
    }

    private void OnEnable() => StoryProgressionManager.OnProgressChanged += Refresh;

    private void OnDisable()
    {
        StoryProgressionManager.OnProgressChanged -= Refresh;
        panel.SetActive(false);
        if (toggleRect != null) toggleRect.gameObject.SetActive(false);
        completed.Clear();
        previousStates.Clear();
        completionTime = 0;
        dirty = true;
    }

    private void OnDestroy()
    {
        if (toggleRect != null) Destroy(toggleRect.gameObject);
    }

    private void ToggleExpanded() => collapsed = !collapsed;

    private void Refresh()
    {
        dirty = true;
        var story = StoryProgressionManager.Instance;
        if (story == null) return;
        bool restoring = !(NPCGameStateManager.Instance?.IsSessionActive ?? false);
        if (restoring)
        {
            completed.Clear();
            completionTime = 0;
        }
        foreach (var objective in story.Objectives)
        {
            bool done = objective.IsCompleted;
            if (!restoring && done && previousStates.TryGetValue(objective, out bool wasDone) && !wasDone)
                completed.Enqueue(objective);
            previousStates[objective] = done;
        }
    }

    private void LateUpdate()
    {
        var story = StoryProgressionManager.Instance;
        if (story != null && previousStates.Count == 0) Refresh();
        bool visible = story != null && GameplayOverlay.IsMainSceneVisible &&
            !(MoYanBossController.Instance?.IsEncounterRunning ?? false) &&
            !(GameFlowManager.Instance?.IsPaused ?? false) &&
            !PlayerControlGate.IsBlocked(PlayerControlChannel.UI) &&
            !PlayerControlGate.IsBlocked(PlayerControlChannel.Move) &&
            !(DialoguesModern.Instance != null && DialoguesModern.Instance.IsDialogueActive);
        if (panel.activeSelf != visible) panel.SetActive(visible);
        toggleRect.gameObject.SetActive(visible);
        if (!visible) return;

        slide = Mathf.MoveTowards(slide, collapsed ? 1 : 0, Time.unscaledDeltaTime / .22f);
        panelRect.anchoredPosition = expandedPosition + Vector2.right * ((panelRect.rect.width - expandedPosition.x) * slide);
        toggleRect.anchoredPosition = expandedPosition + Vector2.left * (panelRect.rect.width * (1 - slide));
        toggleLabel.text = collapsed ? "任\n务\n‹" : "收\n起\n›";
        saveText.text = (NPCGameStateManager.Instance?.SaveStatus ?? "") + " · 按住 " +
            GameInput.ToggleCursor.GetBindingDisplayString() + " 操作导览";
        if (dirty)
        {
            dirty = false;
            RenderObjectives(story);
        }
        textFade.alpha = 1;
        if (completed.Count == 0 || collapsed || slide > .01f) return;
        completionTime += Time.unscaledDeltaTime;
        textFade.alpha = 1 - Mathf.Clamp01((completionTime - .65f) / .75f);
        if (completionTime < CompletionDuration) return;
        completed.Dequeue();
        completionTime = 0;
        textFade.alpha = 1;
        dirty = true;
    }

    private void RenderObjectives(StoryProgressionManager story)
    {
        var text = new StringBuilder();
        text.Append("<b>行程</b>　<size=80%>").Append(story.GetActName(story.CurrentAct)).Append("</size>\n\n");
        if (completed.Count > 0)
        {
            text.Append("<color=#526547>已完成 · ").Append(completed.Peek().title).Append("</color>\n");
        }
        else
        {
            var tracked = story.GetTrackedObjectives();
            foreach (var objective in new[] { tracked.main, tracked.side })
            {
                if (objective == null) continue;
                text.Append("<color=#8E392B>").Append(objective.optional ? "支线 · " : "主线 · ")
                    .Append(objective.title).Append("</color>\n<size=85%>")
                    .Append(objective.instruction).Append("</size>\n\n");
            }
            if (tracked.main == null && tracked.side == null)
                text.Append("<color=#526547>当前旅程目标均已完成</color>");
        }
        objectivesText.text = text.ToString().TrimEnd();
    }
}
