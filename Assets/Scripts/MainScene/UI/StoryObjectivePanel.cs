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
    private RectTransform leftTassel;
    private RectTransform rightTassel;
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
        var panelBg = panel.GetComponent<Image>();
        var brocade = GameplayOverlay.Ornate("ScrollBrocadeFrame");
        panelBg.sprite = brocade != null ? brocade : GameplayOverlay.Theme.paper;
        panelBg.type = panelBg.sprite != null && panelBg.sprite.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
        panelBg.color = Color.white;

        BuildScrollOrnaments();

        objectivesText.color = GameplayOverlay.Ink;
        saveText.color = GameplayOverlay.Muted;
        objectivesText.fontSize = 18.5f;
        saveText.fontSize = 12.5f;
        objectivesText.rectTransform.anchorMin = objectivesText.rectTransform.anchorMax = objectivesText.rectTransform.pivot = Vector2.up;
        objectivesText.rectTransform.anchoredPosition = new Vector2(26, -62);
        objectivesText.rectTransform.sizeDelta = new Vector2(268, 226);
        saveText.rectTransform.anchorMin = saveText.rectTransform.anchorMax = saveText.rectTransform.pivot = Vector2.up;
        saveText.rectTransform.anchoredPosition = new Vector2(22, -294);
        saveText.rectTransform.sizeDelta = new Vector2(276, 30);

        toggleRect = GameplayOverlay.Rect(panel.transform.parent, "ObjectiveToggle", 0, 0, 38, 108);
        toggleRect.anchorMin = toggleRect.anchorMax = toggleRect.pivot = Vector2.one;
        var toggleBg = GameplayOverlay.Fill(toggleRect, Color.white, GameplayOverlay.Ornate("NameplatePlaque") ?? GameplayOverlay.Theme.paper);
        var toggle = toggleRect.gameObject.AddComponent<Button>();
        toggle.targetGraphic = toggleBg;
        toggle.onClick.AddListener(ToggleExpanded);
        toggleLabel = GameplayOverlay.Label(GameplayOverlay.Rect(toggleRect, "Label", 0, 0, 38, 108),
            objectivesText.font, 17, GameplayOverlay.GoldBright, TextAlignmentOptions.Center, "");
        toggleRect.gameObject.SetActive(false);
    }

    private void BuildScrollOrnaments()
    {
        float width = panelRect.rect.width > 10 ? panelRect.rect.width : 320f;
        var topRoller = GameplayOverlay.OrnateImage(panelRect, "TopRoller", new Vector2(.5f, 1f), new Vector2(.5f, .5f), 0, 4, width + 22, 22, "ScrollRoller", Color.white);
        var crown = GameplayOverlay.OrnateImage(topRoller.rectTransform, "CrownPlaque", new Vector2(.5f, .5f), new Vector2(.5f, .5f), 0, 4, 118, 24, "NameplatePlaque", Color.white);
        GameplayOverlay.Label(GameplayOverlay.AnchoredRect(crown.rectTransform, "CrownText", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), 0, 0, 110, 22),
            objectivesText.font, 13, GameplayOverlay.GoldBright, TextAlignmentOptions.Center, "御览行程");

        var bottomRoller = GameplayOverlay.OrnateImage(panelRect, "BottomRoller", new Vector2(.5f, 0f), new Vector2(.5f, .5f), 0, -4, width + 22, 22, "ScrollRoller", Color.white);
        leftTassel = GameplayOverlay.OrnateImage(bottomRoller.rectTransform, "LeftTassel", new Vector2(0f, .5f), new Vector2(.5f, 1f), 26, -6, 18, 46, "RedTassel", Color.white).rectTransform;
        rightTassel = GameplayOverlay.OrnateImage(bottomRoller.rectTransform, "RightTassel", new Vector2(1f, .5f), new Vector2(.5f, 1f), -26, -6, 18, 46, "RedTassel", Color.white).rectTransform;

        var seal = GameplayOverlay.OrnateImage(panelRect, "SealBadge", Vector2.up, Vector2.up, 24, -20, 32, 32, "SealBadge", Color.white);
        GameplayOverlay.Label(GameplayOverlay.AnchoredRect(seal.rectTransform, "SealChar", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), 0, 0, 30, 30),
            objectivesText.font, 17, GameplayOverlay.Paper, TextAlignmentOptions.Center, "程");
        GameplayOverlay.Label(GameplayOverlay.AnchoredRect(panelRect, "HeaderTitle", Vector2.up, Vector2.up, Vector2.up, 64, -21, 180, 30),
            objectivesText.font, 20, GameplayOverlay.Ink, TextAlignmentOptions.Left, "<b>行程导览</b>");
        var rule = GameplayOverlay.Fill(GameplayOverlay.AnchoredRect(panelRect, "HeaderRule", Vector2.up, Vector2.up, Vector2.up, 24, -56, width - 48, 2),
            new Color(0.55f, 0.42f, 0.24f, 0.45f));
        rule.raycastTarget = false;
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
        toggleLabel.text = collapsed ? "行\n程\n‹" : "收\n卷\n›";
        float sway = Mathf.Sin(Time.unscaledTime * 2.1f) * 3f;
        if (leftTassel != null) leftTassel.localEulerAngles = new Vector3(0, 0, sway);
        if (rightTassel != null) rightTassel.localEulerAngles = new Vector3(0, 0, -sway);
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
        text.Append("<color=#7A6144><size=85%>").Append(story.GetActName(story.CurrentAct)).Append("</size></color>\n\n");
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
                string tagColor = objective.optional ? "#8F5E15" : "#8E392B";
                text.Append("<color=").Append(tagColor).Append("><b>").Append(objective.optional ? "【支线】" : "【主线】")
                    .Append(objective.title).Append("</b></color>\n<size=86%>")
                    .Append(objective.instruction).Append("</size>\n\n");
            }
            if (tracked.main == null && tracked.side == null)
                text.Append("<color=#526547>当前旅程目标均已完成</color>");
        }
        objectivesText.text = text.ToString().TrimEnd();
    }
}
