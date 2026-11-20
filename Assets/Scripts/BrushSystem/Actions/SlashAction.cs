using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public class SlashAction : MonoBehaviour, IBrushAction
{
    [FormerlySerializedAs("sphereCastDistance"), Min(0.1f)]
    public float maxDistance = 15f;
    [Min(1f)] public float sampleSpacingPixels = 4f;
    [Min(0f)] public float halfWidthPixels = 3f;
    public LayerMask slashableLayers = Physics.DefaultRaycastLayers;

    public bool Execute(BrushGesture gesture)
    {
        Camera camera = gesture.Camera;
        var hitTargets = new HashSet<BrushCombatTarget>();
        var targetsByCollider = new Dictionary<Collider, BrushCombatTarget>();
        Vector2 resolution = new Vector2(camera.pixelWidth, camera.pixelHeight);
        bool accepted = false;
        for (int i = 1; i < gesture.Points.Count; i++)
        {
            BrushStrokePoint previous = gesture.Points[i - 1];
            BrushStrokePoint current = gesture.Points[i];
            if (previous.StrokeId != current.StrokeId) continue;

            Vector2 from = Vector2.Scale(previous.Viewport, resolution);
            Vector2 to = Vector2.Scale(current.Viewport, resolution);
            Vector2 direction = to - from;
            Vector2 normal = new Vector2(-direction.y, direction.x).normalized * halfWidthPixels;
            int steps = Mathf.Max(1, Mathf.CeilToInt(direction.magnitude / sampleSpacingPixels));
            for (int step = 0; step <= steps; step++)
            {
                Vector2 center = Vector2.Lerp(from, to, step / (float)steps);
                for (int offset = -1; offset <= 1; offset++)
                {
                    Vector2 pixel = center + normal * offset;
                    Ray ray = camera.ViewportPointToRay(new Vector2(pixel.x / resolution.x, pixel.y / resolution.y));
                    // 最近的实体表面阻挡斩击，不能透过墙壁切中后面的弱点。
                    if (!Physics.Raycast(ray, out RaycastHit hit, maxDistance,
                            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                        (slashableLayers.value & (1 << hit.collider.gameObject.layer)) == 0)
                        continue;
                    if (!targetsByCollider.TryGetValue(hit.collider, out BrushCombatTarget target))
                    {
                        target = hit.collider.GetComponentInParent<BrushCombatTarget>();
                        targetsByCollider.Add(hit.collider, target);
                    }
                    if (target != null && hitTargets.Add(target) && target.ReceiveHit(BrushTechnique.Slash, hit.point))
                    {
                        accepted = true;
                        BrushInkEffect.Play(BrushTechnique.Slash, hit.point, .8f,
                            camera.transform.right * direction.x + camera.transform.up * direction.y);
                    }
                }
            }
        }
        return accepted;
    }
}
