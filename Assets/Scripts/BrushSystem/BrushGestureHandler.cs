using System;
using System.Collections.Generic;
using System.IO;
using PDollarGestureRecognizer;
using UnityEngine;
using YuewangTower.Input;

public class BrushGestureHandler : MonoBehaviour
{
    private const string TemplateResourcesPath = "GestureSet/brush";
    private const string TemplateAssetDirectory = "Resources/GestureSet/brush";
    private const string LineLayerName = "BrushLine";
    private const int MaxPoints = 2048;
    private const float PointSpacingPixels = 4f;

    public LineRenderer gestureLinePrefab;
    [Tooltip("当前项目的 DrawingBoard/PaperPlane，使用 Unity Plane 的 UV。为空时允许全屏绘制。")]
    public Transform drawingSurface;
    [Range(0f, 1f)] public float recognitionThreshold = 0.75f;
    [Min(1f)] public float lineWidthPixels = 4f;
    public string recordingGestureClass = "new_gesture";
    public event Action<BrushGesture> GestureSubmitted;

    private Gesture[] templates;
    private readonly List<Point> recognitionPoints = new List<Point>();
    private readonly List<BrushStrokePoint> strokePoints = new List<BrushStrokePoint>();
    private readonly List<LineRenderer> lines = new List<LineRenderer>();
    private LineRenderer currentLine;
    private Point[] lastRecordedPoints;
    private Camera viewCamera;
    private Camera captureCamera;
    private Bounds surfaceBounds;
    private int lineLayer;
    private int strokeId;
    private bool sessionActive;
    private bool penDown;

    private void Awake()
    {
        lineLayer = LayerMask.NameToLayer(LineLayerName);
        var loaded = new List<Gesture>();
        foreach (TextAsset xml in Resources.LoadAll<TextAsset>(TemplateResourcesPath))
        {
            Gesture template = GestureIO.ReadGestureFromXML(xml.text);
            if (template != null) loaded.Add(template);
        }
        templates = loaded.ToArray();
    }

    public void BeginSession(Camera view, Camera capture)
    {
        EndSession(false);
        if (view == null || capture == null) return;
        if (drawingSurface != null)
        {
            MeshFilter filter = drawingSurface.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null)
            {
                Debug.LogError("[Brush] Drawing Surface 缺少平面 MeshFilter。", this);
                return;
            }
            surfaceBounds = filter.sharedMesh.bounds;
        }
        viewCamera = view;
        captureCamera = capture;
        strokeId = -1;
        sessionActive = true;
    }

    private void Update()
    {
        if (!sessionActive) return;
        if (PlayerControlGate.IsBlocked(PlayerControlChannel.Draw, PlayerControlSource.Brush))
        {
            EndStroke();
            return;
        }
        if (!GameInput.Primary.IsPressed())
        {
            EndStroke();
            return;
        }

        Ray ray = viewCamera.ScreenPointToRay(GameInput.Pointer.ReadValue<Vector2>());
        Plane plane = drawingSurface != null
            ? new Plane(drawingSurface.up, drawingSurface.position)
            : new Plane(-viewCamera.transform.forward, viewCamera.transform.position + viewCamera.transform.forward * 10f);
        if (!plane.Raycast(ray, out float distance))
        {
            EndStroke();
            return;
        }
        Vector3 point = ray.GetPoint(distance);
        if (penDown) AppendPoint(point);
        else BeginStroke(point);
    }

    public void BeginStroke(Vector3 worldPoint)
    {
        EndStroke();
        if (!sessionActive) return;
        strokeId++;
        penDown = true;
        AppendPoint(worldPoint);
    }

    public void AppendPoint(Vector3 worldPoint)
    {
        if (!sessionActive || !penDown ||
            PlayerControlGate.IsBlocked(PlayerControlChannel.Draw, PlayerControlSource.Brush)) return;
        Vector2 viewport;
        if (drawingSurface != null)
        {
            Vector3 local = drawingSurface.InverseTransformPoint(worldPoint);
            if (local.x < surfaceBounds.min.x || local.x > surfaceBounds.max.x ||
                local.z < surfaceBounds.min.z || local.z > surfaceBounds.max.z)
            {
                EndStroke();
                return;
            }
            // 已核对 PaperPlane：Unity Plane 的 X、Z 与 UV0 两个轴方向相反。
            viewport = new Vector2((surfaceBounds.max.x - local.x) / surfaceBounds.size.x,
                (surfaceBounds.max.z - local.z) / surfaceBounds.size.z);
        }
        else viewport = viewCamera.WorldToViewportPoint(worldPoint);

        if (!float.IsFinite(viewport.x) || !float.IsFinite(viewport.y) ||
            viewport.x < 0f || viewport.x > 1f || viewport.y < 0f || viewport.y > 1f)
        {
            EndStroke();
            return;
        }
        Vector2 pixels = Vector2.Scale(viewport, new Vector2(captureCamera.pixelWidth, captureCamera.pixelHeight));
        if (recognitionPoints.Count > 0)
        {
            Point previous = recognitionPoints[recognitionPoints.Count - 1];
            if (previous.StrokeID == strokeId &&
                (new Vector2(previous.X, -previous.Y) - pixels).sqrMagnitude < PointSpacingPixels * PointSpacingPixels)
                return;
        }
        if (strokePoints.Count == MaxPoints)
        {
            EndStroke();
            return;
        }
        recognitionPoints.Add(new Point(pixels.x, -pixels.y, strokeId));
        strokePoints.Add(new BrushStrokePoint(viewport, strokeId));

        if (currentLine == null && gestureLinePrefab != null)
        {
            currentLine = Instantiate(gestureLinePrefab, drawingSurface != null ? drawingSurface : transform);
            currentLine.useWorldSpace = false;
            currentLine.positionCount = 0;
            if (lineLayer >= 0) currentLine.gameObject.layer = lineLayer;
            float depth = viewCamera.WorldToViewportPoint(worldPoint).z;
            float height = viewCamera.orthographic ? 2f * viewCamera.orthographicSize :
                2f * depth * Mathf.Tan(viewCamera.fieldOfView * Mathf.Deg2Rad * 0.5f);
            currentLine.widthCurve = new AnimationCurve(new Keyframe(0f, .25f),
                new Keyframe(.18f, 1f), new Keyframe(.72f, .85f), new Keyframe(1f, .08f));
            currentLine.numCapVertices = 3;
            currentLine.numCornerVertices = 3;
            currentLine.textureMode = LineTextureMode.Stretch;
            currentLine.widthMultiplier = height * lineWidthPixels / viewCamera.pixelHeight;
            lines.Add(currentLine);
        }
        if (currentLine != null)
        {
            int index = currentLine.positionCount++;
            currentLine.SetPosition(index, currentLine.transform.InverseTransformPoint(
                worldPoint + (drawingSurface != null ? drawingSurface.up : -viewCamera.transform.forward) * 0.002f));
        }
    }

    public void EndStroke()
    {
        penDown = false;
        currentLine = null;
    }

    public void EndSession(bool recognize)
    {
        EndStroke();
        sessionActive = false;
        BrushGesture gesture = null;
        if (recognize &&
            !PlayerControlGate.IsBlocked(PlayerControlChannel.Draw, PlayerControlSource.Brush))
        {
            for (int i = 1; i < recognitionPoints.Count; i++)
            {
                if (recognitionPoints[i].StrokeID != recognitionPoints[i - 1].StrokeID) continue;
                lastRecordedPoints = recognitionPoints.ToArray();
                string gestureClass = string.Empty;
                if (templates.Length > 0)
                {
                    Result result = PointCloudRecognizer.Classify(new Gesture(lastRecordedPoints), templates);
                    if (result.Score >= recognitionThreshold) gestureClass = result.GestureClass;
                }
                gesture = new BrushGesture(gestureClass, captureCamera, strokePoints.ToArray());
                break;
            }
        }
        recognitionPoints.Clear();
        strokePoints.Clear();
        foreach (LineRenderer line in lines)
            if (line != null) Destroy(line.gameObject);
        lines.Clear();
        if (gesture != null) GestureSubmitted?.Invoke(gesture);
    }

    private void OnDisable() => EndSession(false);

#if UNITY_EDITOR
    [ContextMenu("Save Last Gesture as Template")]
    public void SaveLastGestureTemplate()
    {
        if (lastRecordedPoints == null || lastRecordedPoints.Length == 0)
        {
            Debug.LogWarning("[Brush] 请先绘制并识别一个手势。", this);
            return;
        }
        if (string.IsNullOrWhiteSpace(recordingGestureClass) ||
            recordingGestureClass.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            Debug.LogError("[Brush] 模板名称不是有效文件名。", this);
            return;
        }
        string directory = Path.Combine(Application.dataPath, TemplateAssetDirectory);
        Directory.CreateDirectory(directory);
        int variant = 1;
        string path;
        do { path = Path.Combine(directory, $"{recordingGestureClass}~{variant++:D2}.xml"); }
        while (File.Exists(path));
        GestureIO.WriteGesture(lastRecordedPoints, recordingGestureClass, path);
        UnityEditor.AssetDatabase.Refresh();
    }
#endif
}
