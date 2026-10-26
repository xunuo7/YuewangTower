using UnityEngine;

public class BrushSystemActivator : MonoBehaviour
{
    [Header("笔业系统引用")]
    public BrushGameManager brushGameManager;

    void Awake()
    {
        if (brushGameManager == null)
            brushGameManager = FindFirstObjectByType<BrushGameManager>();

        if (brushGameManager == null)
            Debug.LogError("[Brush] BrushGameManager not found in scene");
    }
}
