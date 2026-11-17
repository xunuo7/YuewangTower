using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>世界中的碑文和灯直接响应已存档的剧情条件；碑文复用笔业命中接口。</summary>
public class StoryWorldState : MonoBehaviour
{
    [SerializeField] private List<StoryCondition> conditions = new List<StoryCondition>();
    [SerializeField] private TMP_Text label;
    [SerializeField, TextArea] private string beforeText;
    [SerializeField, TextArea] private string afterText;
    [SerializeField] private GameObject revealedObject;
    [SerializeField] private GameObject unrestoredObject;
    [SerializeField] private string repairFlagKey;
    private BrushCombatTarget target;

    private void Awake() => target = GetComponent<BrushCombatTarget>();
    private void OnEnable()
    {
        StoryProgressionManager.OnProgressChanged += Refresh;
        if (target != null) target.onHit.AddListener(Repair);
    }
    private void Start() => Refresh();
    private void OnDisable()
    {
        StoryProgressionManager.OnProgressChanged -= Refresh;
        if (target != null) target.onHit.RemoveListener(Repair);
    }
    private void Repair(BrushTechnique technique, Vector3 point) => StoryProgressionManager.Instance.SetFlag(repairFlagKey, true);
    private void Refresh()
    {
        bool restored = StoryConditionEvaluator.AreMet(conditions, true);
        if (label != null) label.text = restored ? afterText : beforeText;
        if (revealedObject != null) revealedObject.SetActive(restored);
        if (unrestoredObject != null) unrestoredObject.SetActive(!restored);
        if (target != null) target.vulnerable = !restored;
    }
}
