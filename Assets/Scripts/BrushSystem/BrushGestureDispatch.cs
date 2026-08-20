using UnityEngine;
using UnityEngine.Events;

public class BrushGestureDispatch : MonoBehaviour
{
    [System.Serializable]
    public class GestureBinding
    {
        public string gestureClass;
        public UnityEvent<Vector3> onRecognized;
    }

    public GestureBinding[] bindings;

    void OnEnable()
    {
        BrushGestureHandler handler = GetComponent<BrushGestureHandler>();
        if (handler != null)
        {
            handler.OnGestureRecognized.AddListener(OnGesture);
        }
    }

    void OnDisable()
    {
        BrushGestureHandler handler = GetComponent<BrushGestureHandler>();
        if (handler != null)
        {
            handler.OnGestureRecognized.RemoveListener(OnGesture);
        }
    }

    void OnGesture(string gestureClass, Vector3 worldPos)
    {
        StoryProgressionManager.Instance?.SetFlag($"brush_{gestureClass}_used", true);

        foreach (var binding in bindings)
        {
            if (string.Equals(binding.gestureClass?.Trim(), gestureClass?.Trim(), System.StringComparison.OrdinalIgnoreCase))
            {
                binding.onRecognized?.Invoke(worldPos);
                return;
            }
        }

        Debug.LogWarning($"[Brush] No action binding configured for gesture '{gestureClass}'.");
    }
}
