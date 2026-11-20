using System.Collections.Generic;
using UnityEngine;

public class BombAction : MonoBehaviour, IBrushAction
{
    public BrushInkEffect.BombStyle effectStyle = BrushInkEffect.BombStyle.InkCloud;
    [Min(0f)] public float explosionRadius = 3f;
    public LayerMask targetLayers = Physics.DefaultRaycastLayers;
    [Min(0.1f)] public float maxDistance = 30f;
    [Min(0f)] public float surfaceOffset = 1f;
    public LayerMask placementLayers = Physics.DefaultRaycastLayers;

    public bool Execute(BrushGesture gesture)
    {
        Ray ray = gesture.Camera.ViewportPointToRay(gesture.Center);
        if (!Physics.Raycast(ray, out RaycastHit hit, maxDistance, placementLayers, QueryTriggerInteraction.Ignore))
            return false;

        Vector3 point = hit.point + hit.normal * surfaceOffset;
        BrushInkEffect.Play(BrushTechnique.Bomb, point, explosionRadius, Vector3.up, effectStyle);
        var targets = new HashSet<BrushCombatTarget>();
        foreach (Collider collider in Physics.OverlapSphere(point, explosionRadius,
                     targetLayers, QueryTriggerInteraction.Ignore))
        {
            BrushCombatTarget target = collider.GetComponentInParent<BrushCombatTarget>();
            if (target != null && targets.Add(target))
                target.ReceiveHit(BrushTechnique.Bomb, collider.ClosestPoint(point));
        }
        CameraShake.Shake(duration: .3f, strength: .5f);
        return true;
    }
}
