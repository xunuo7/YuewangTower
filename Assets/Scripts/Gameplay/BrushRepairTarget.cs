using UnityEngine;

/// <summary>需要连续一笔连接的缺口；坐标相对本物体，可用于纹样、器物或封印。</summary>
[RequireComponent(typeof(BrushCombatTarget))]
public class BrushRepairTarget : MonoBehaviour
{
    public Vector3 localStart = new Vector3(-.75f, 0, 0);
    public Vector3 localEnd = new Vector3(.75f, 0, 0);
    public BrushCombatTarget HitTarget { get; private set; }
    public Vector3 WorldStart => transform.TransformPoint(localStart);
    public Vector3 WorldEnd => transform.TransformPoint(localEnd);

    private void Awake() => HitTarget = GetComponent<BrushCombatTarget>();
}
