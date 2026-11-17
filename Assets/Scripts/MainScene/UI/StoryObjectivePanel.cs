using System.Text;
using TMPro;
using UnityEngine;

public class StoryObjectivePanel : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text objectivesText;
    [SerializeField] private TMP_Text saveText;
    private bool dirty = true;

    private void OnEnable() => StoryProgressionManager.OnProgressChanged += Refresh;
    private void OnDisable()
    {
        StoryProgressionManager.OnProgressChanged -= Refresh;
        panel.SetActive(false);
    }
    private void Refresh() => dirty = true;

    private void LateUpdate()
    {
        bool visible = (GameFlowManager.Instance?.IsGameActive ?? false) &&
            string.IsNullOrEmpty(OptimizedSceneManager.Instance?.CurrentSubScene) &&
            !(OptimizedSceneManager.Instance?.IsTransitioning ?? false) &&
            !(DialoguesModern.Instance != null && DialoguesModern.Instance.IsDialogueActive);
        if (panel.activeSelf != visible) panel.SetActive(visible);
        if (!visible) return;
        saveText.text = NPCGameStateManager.Instance.SaveStatus;
        if (!dirty) return;
        dirty = false;
        var story = StoryProgressionManager.Instance;
        var objectives = story.Objectives;
        var text = new StringBuilder();
        int completed = 0;
        foreach (var objective in objectives) if (objective.IsCompleted) completed++;
        text.Append("<b>旅程目标</b>  ").Append(completed).Append('/').Append(objectives.Count).Append('\n');
        text.Append(story.GetActName(story.CurrentAct)).Append('\n');
        bool trackingMain = false;
        bool trackingSide = false;
        foreach (var objective in objectives)
        {
            bool done = objective.IsCompleted;
            bool current = !done && objective.IsAvailable && (objective.optional ? !trackingSide : !trackingMain);
            if (!done && !current) continue;
            if (current && !objective.optional) trackingMain = true;
            if (current && objective.optional) trackingSide = true;
            if (done) text.Append("<size=75%>");
            text.Append(done ? "<color=#A6C9A1>已完成 · " : "<color=#E5C77C>进行中 · ");
            if (objective.optional) text.Append("支线：");
            text.Append(objective.title).Append("</color>\n");
            if (done) text.Append("</size>");
            if (current) text.Append("<size=85%>").Append(objective.instruction).Append("</size>\n");
        }
        objectivesText.text = text.ToString().TrimEnd();
    }
}
