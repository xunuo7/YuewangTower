using System.Collections.Generic;
using UnityEngine;

public readonly struct BrushStrokePoint
{
    public readonly Vector2 Viewport;
    public readonly int StrokeId;

    public BrushStrokePoint(Vector2 viewport, int strokeId)
    {
        Viewport = viewport;
        StrokeId = strokeId;
    }
}

/// <summary>坐标对应定格画面的相机视口，抬笔后的点不会与上一笔相连。</summary>
public sealed class BrushGesture
{
    public string GestureClass { get; }
    public Camera Camera { get; }
    public IReadOnlyList<BrushStrokePoint> Points { get; }
    public Vector2 Center { get; }

    public BrushGesture(string gestureClass, Camera camera, BrushStrokePoint[] points)
    {
        GestureClass = gestureClass;
        Camera = camera;
        Points = System.Array.AsReadOnly(points);
        Vector2 min = points[0].Viewport;
        Vector2 max = min;
        foreach (BrushStrokePoint point in points)
        {
            min = Vector2.Min(min, point.Viewport);
            max = Vector2.Max(max, point.Viewport);
        }
        Center = (min + max) * 0.5f;
    }
}
