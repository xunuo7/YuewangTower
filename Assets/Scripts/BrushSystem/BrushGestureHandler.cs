using System.Collections.Generic;
using System.IO;
using DG.Tweening;
using PDollarGestureRecognizer;
using UnityEngine;
using YuewangTower.Input;

public class BrushGestureHandler : MonoBehaviour
{
    [Header("画线预制体")]
    public LineRenderer gestureLinePrefab;

    [Header("绘制区域")]
    [Tooltip("指定 DrawingBoard 下的 PaperPlane。为空时允许在整个屏幕绘制。")]
    public Transform drawingSurface;

    [Header("手势动作事件")]
    public UnityEngine.Events.UnityEvent<string, Vector3> OnGestureRecognized;
    public UnityEngine.Events.UnityEvent OnGestureFailed;

    [Header("识别参数")]
    public float recognitionThreshold = 0.75f;

    [Header("模板录制")]
    public string recordingGestureClass = "new_gesture";

    private List<Gesture> trainingSet = new List<Gesture>();
    private Gesture[] trainingArray;
    private List<Point> currentPoints = new List<Point>();
    private int strokeId = -1;
    private int vertexCount = 0;
    private List<LineRenderer> gestureLines = new List<LineRenderer>();
    private LineRenderer currentLine;
    private bool recognized;
    private Point[] lastRecordedPoints;
    private Camera mainCamera;
    private int lineLayer = -1;

    void Start()
    {
        mainCamera = Camera.main;
        lineLayer = LayerMask.NameToLayer("BrushLine");

        TextAsset[] gestureXmls = Resources.LoadAll<TextAsset>("GestureSet/brush");
        foreach (TextAsset xml in gestureXmls)
        {
            Gesture g = GestureIO.ReadGestureFromXML(xml.text);
            if (g != null)
                trainingSet.Add(g);
        }
        trainingArray = trainingSet.ToArray();
    }

    void Update()
    {
        if (!BrushGameManager.IsDrawing) return;

        Vector3 mousePos = (Vector3)GameInput.Pointer.ReadValue<Vector2>();

        if (GameInput.Primary.WasPressedThisFrame())
        {
            if (!IsPointerOverDrawingSurface(mousePos))
                return;

            if (recognized)
                ClearLines();

            recognized = false;
            strokeId++;

            if (gestureLinePrefab != null)
            {
                currentLine = Instantiate(gestureLinePrefab, transform.position, transform.rotation);
                if (lineLayer >= 0)
                    currentLine.gameObject.layer = lineLayer;
                gestureLines.Add(currentLine);
            }

            vertexCount = 0;
        }

        if (GameInput.Primary.IsPressed() && currentLine != null && IsPointerOverDrawingSurface(mousePos))
        {
            currentPoints.Add(new Point(mousePos.x, -mousePos.y, strokeId));

            if (currentLine != null)
            {
                if (mainCamera == null) mainCamera = Camera.main;
                if (mainCamera == null) return;
                vertexCount++;
                currentLine.positionCount = vertexCount;
                currentLine.SetPosition(vertexCount - 1, mainCamera.ScreenToWorldPoint(new Vector3(mousePos.x, mousePos.y, 10)));
            }
        }
    }

    public void TryRecognize()
    {
        if (currentPoints.Count <= 0)
            return;

        if (!HasDrawableStroke())
        {
            ClearLines();
            return;
        }

        if (recognized)
            ClearLines();

        recognized = true;

        lastRecordedPoints = currentPoints.ToArray();

        Gesture candidate = new Gesture(lastRecordedPoints);
        Result result = PointCloudRecognizer.Classify(candidate, trainingArray);

        if (result.Score < recognitionThreshold)
        {
            ClearLines();
            OnGestureFailed?.Invoke();
            return;
        }

        Vector3 worldPos = gestureLines.Count > 0 && gestureLines[0] != null
            ? gestureLines[0].bounds.center
            : Vector3.zero;

        OnGestureRecognized?.Invoke(result.GestureClass, worldPos);

        CameraShake.Shake();

        ClearLines();
    }

    private bool HasDrawableStroke()
    {
        for (int i = 1; i < currentPoints.Count; i++)
        {
            Point previous = currentPoints[i - 1];
            Point current = currentPoints[i];
            if (previous.StrokeID != current.StrokeID)
                continue;

            float dx = current.X - previous.X;
            float dy = current.Y - previous.Y;
            if (dx * dx + dy * dy >= 1f)
                return true;
        }

        return false;
    }

    public void AddTrainingGesture(Gesture gesture)
    {
        if (gesture != null)
        {
            trainingSet.Add(gesture);
            trainingArray = trainingSet.ToArray();
        }
    }

    public void ClearLines()
    {
        recognized = false;
        strokeId = -1;
        currentPoints.Clear();

        foreach (LineRenderer line in gestureLines)
        {
            if (line != null)
            {
                line.positionCount = 0;
                Destroy(line.gameObject);
            }
        }
        gestureLines.Clear();
        currentLine = null;
    }

    private bool IsPointerOverDrawingSurface(Vector3 screenPosition)
    {
        if (drawingSurface == null)
            return true;

        if (mainCamera == null)
            mainCamera = Camera.main;
        if (mainCamera == null)
            return false;

        MeshFilter meshFilter = drawingSurface.GetComponent<MeshFilter>();
        if (meshFilter == null || meshFilter.sharedMesh == null)
        {
            Debug.LogWarning("[Brush] Drawing Surface requires a MeshFilter with a valid mesh.");
            return false;
        }

        Ray ray = mainCamera.ScreenPointToRay(screenPosition);
        Plane surfacePlane = new Plane(drawingSurface.up, drawingSurface.position);
        if (!surfacePlane.Raycast(ray, out float distance))
            return false;

        Vector3 localPoint = drawingSurface.InverseTransformPoint(ray.GetPoint(distance));
        Bounds bounds = meshFilter.sharedMesh.bounds;
        return localPoint.x >= bounds.min.x && localPoint.x <= bounds.max.x &&
               localPoint.z >= bounds.min.z && localPoint.z <= bounds.max.z;
    }

    [ContextMenu("Save Last Gesture as Template")]
    public void SaveLastGestureTemplate()
    {
        if (lastRecordedPoints == null || lastRecordedPoints.Length == 0)
        {
            Debug.LogWarning("[Brush] No recorded points to save. Draw and recognize a gesture first.");
            return;
        }

        string dir = Application.dataPath + "/Resources/GestureSet/brush";
        Directory.CreateDirectory(dir);

        int variant = 1;
        string fileName;
        do
        {
            fileName = $"{dir}/{recordingGestureClass}~{variant:D2}.xml";
            variant++;
        } while (File.Exists(fileName));

        GestureIO.WriteGesture(lastRecordedPoints, recordingGestureClass, fileName);
        Debug.Log($"[Brush] Template saved: {fileName}");

#if UNITY_EDITOR
        UnityEditor.AssetDatabase.Refresh();
#endif
    }
}
