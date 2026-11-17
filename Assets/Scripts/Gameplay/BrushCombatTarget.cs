using System;
using UnityEngine;
using UnityEngine.Events;

[Flags]
public enum BrushTechnique
{
    Slash = 1,
    Bomb = 2,
    Repair = 4
}

/// <summary>放在受击碰撞体或其父物体上；阶段逻辑控制 vulnerable，受击事件驱动战斗反馈。</summary>
public class BrushCombatTarget : MonoBehaviour
{
    public bool vulnerable = true;
    public BrushTechnique acceptedTechniques = BrushTechnique.Slash | BrushTechnique.Bomb;
    public UnityEvent<BrushTechnique, Vector3> onHit = new UnityEvent<BrushTechnique, Vector3>();

    public bool ReceiveHit(BrushTechnique technique, Vector3 point)
    {
        if (!isActiveAndEnabled || !vulnerable || (acceptedTechniques & technique) == 0)
            return false;

        onHit.Invoke(technique, point);
        return true;
    }
}
