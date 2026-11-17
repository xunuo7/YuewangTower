using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BrushGestureHandler))]
public class BrushGestureDispatch : MonoBehaviour
{
    private const string UsedFlagPrefix = "brush_";
    private const string UsedFlagSuffix = "_used";

    [Serializable]
    public class GestureBinding
    {
        public string gestureClass;
        public MonoBehaviour action;
    }

    public GestureBinding[] bindings = Array.Empty<GestureBinding>();
    [SerializeField] private RepairAction repairAction;
    private readonly Dictionary<string, IBrushAction> actions =
        new Dictionary<string, IBrushAction>(StringComparer.OrdinalIgnoreCase);
    private BrushGestureHandler handler;

    private void Awake()
    {
        handler = GetComponent<BrushGestureHandler>();
        foreach (GestureBinding binding in bindings)
        {
            if (string.IsNullOrWhiteSpace(binding.gestureClass) || !(binding.action is IBrushAction action))
            {
                Debug.LogError("[Brush] 手势绑定需要有效的名称和 IBrushAction 组件。", this);
                continue;
            }
            actions.Add(binding.gestureClass.Trim(), action);
        }
    }

    private void OnEnable() => handler.GestureSubmitted += OnGesture;
    private void OnDisable() => handler.GestureSubmitted -= OnGesture;

    private void OnGesture(BrushGesture gesture)
    {
        if (repairAction != null && repairAction.Execute(gesture))
        {
            StoryProgressionManager.Instance?.SetFlag(StoryFlagKeys.BRUSH_REPAIR_USED, true);
            return;
        }
        if (string.IsNullOrEmpty(gesture.GestureClass)) return;
        if (!actions.TryGetValue(gesture.GestureClass, out IBrushAction action))
        {
            Debug.LogWarning($"[Brush] 手势 {gesture.GestureClass} 未配置技能。", this);
            return;
        }
        if (!action.Execute(gesture)) return;
        StoryProgressionManager.Instance?.SetFlag(UsedFlagPrefix + gesture.GestureClass + UsedFlagSuffix, true);
        CameraShake.Shake();
    }
}
