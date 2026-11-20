using System.Collections.Generic;
using UnityEngine;

/// <summary>按目标缺口判定复笔，不依赖全局形状模板；抬笔分段不会被补接。</summary>
public class RepairAction : MonoBehaviour, IBrushAction
{
    [Min(.1f)] public float maxDistance = 15f;
    [Range(.01f, .08f), Tooltip("端点与笔迹容差，占画面短边的比例。")]
    public float tolerance = .04f;
    [Min(1f)] public float visibilitySamplePixels = 12f;

    public bool Execute(BrushGesture gesture)
    {
        var camera = gesture.Camera;
        Vector2 resolution = new Vector2(camera.pixelWidth, camera.pixelHeight);
        float radius = Mathf.Min(resolution.x, resolution.y) * tolerance;
        float radiusSquared = radius * radius;
        var repaired = new HashSet<BrushRepairTarget>();
        for (int first = 0; first < gesture.Points.Count;)
        {
            int last = first;
            while (last + 1 < gesture.Points.Count && gesture.Points[last + 1].StrokeId == gesture.Points[first].StrokeId) last++;
            int begin = first;
            first = last + 1;
            if (last == begin) continue;
            Vector2 from = Vector2.Scale(gesture.Points[begin].Viewport, resolution);
            Vector2 to = Vector2.Scale(gesture.Points[last].Viewport, resolution);
            Vector2 middle = (gesture.Points[begin].Viewport + gesture.Points[last].Viewport) * .5f;
            if (!Physics.Raycast(camera.ViewportPointToRay(middle), out RaycastHit hit, maxDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
            var target = hit.collider.GetComponentInParent<BrushRepairTarget>();
            if (target == null || !target.isActiveAndEnabled || repaired.Contains(target)) continue;
            Vector3 startView = camera.WorldToViewportPoint(target.WorldStart);
            Vector3 endView = camera.WorldToViewportPoint(target.WorldEnd);
            var viewport = new Rect(0, 0, 1, 1);
            if (startView.z <= 0 || endView.z <= 0 || !viewport.Contains(startView) || !viewport.Contains(endView)) continue;
            Vector2 start = Vector2.Scale(startView, resolution);
            Vector2 end = Vector2.Scale(endView, resolution);
            Vector2 direction = end - start;
            float lengthSquared = direction.sqrMagnitude;
            // 太远的小缺口不能靠一个点或很短的笔迹蒙中两端。
            if (lengthSquared < radiusSquared * 9 || (to - from).sqrMagnitude < lengthSquared * .36f) continue;
            bool forward = (from - start).sqrMagnitude <= radiusSquared && (to - end).sqrMagnitude <= radiusSquared;
            bool reverse = (from - end).sqrMagnitude <= radiusSquared && (to - start).sqrMagnitude <= radiusSquared;
            if (!forward && !reverse) continue;
            bool valid = true;
            for (int i = begin; i <= last; i++)
            {
                Vector2 point = Vector2.Scale(gesture.Points[i].Viewport, resolution);
                float along = Mathf.Clamp01(Vector2.Dot(point - start, direction) / lengthSquared);
                if ((point - (start + direction * along)).sqrMagnitude > radiusSquared) { valid = false; break; }
            }
            if (!valid) continue;
            int samples = Mathf.CeilToInt(Mathf.Sqrt(lengthSquared) / visibilitySamplePixels);
            for (int i = 0; i <= samples; i++)
            {
                Vector2 pixel = Vector2.Lerp(start, end, i / (float)samples);
                if (!Physics.Raycast(camera.ViewportPointToRay(new Vector2(pixel.x / resolution.x, pixel.y / resolution.y)),
                    out RaycastHit visible, maxDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                    visible.collider.GetComponentInParent<BrushRepairTarget>() != target)
                { valid = false; break; }
            }
            if (valid && target.HitTarget.ReceiveHit(BrushTechnique.Repair, (target.WorldStart + target.WorldEnd) * .5f))
            {
                repaired.Add(target);
                BrushInkEffect.Play(BrushTechnique.Repair, (target.WorldStart + target.WorldEnd) * .5f,
                    Vector3.Distance(target.WorldStart, target.WorldEnd) * .5f, target.WorldEnd - target.WorldStart);
            }
        }
        return repaired.Count > 0;
    }
}
