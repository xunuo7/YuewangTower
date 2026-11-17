using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

public class BrushRepairTests
{
    private readonly List<GameObject> objects = new List<GameObject>();
    private Camera camera;
    private RenderTexture texture;
    private Component action;
    private BrushRepairTarget target;
    private int hits;

    private GameObject Create(string name)
    {
        var item = new GameObject(name);
        objects.Add(item);
        return item;
    }
    private static Component Add(GameObject item, string type) => item.AddComponent(Type.GetType(type + ", Assembly-CSharp", true));
    private bool Execute(BrushGesture gesture) => (bool)action.GetType().GetMethod("Execute").Invoke(action, new object[] { gesture });
    private BrushGesture Stroke(params Vector3[] positions)
    {
        var points = new BrushStrokePoint[positions.Length];
        for (int i = 0; i < positions.Length; i++) points[i] = new BrushStrokePoint(camera.WorldToViewportPoint(positions[i]), 0);
        return new BrushGesture(string.Empty, camera, points);
    }

    [SetUp]
    public void SetUp()
    {
        hits = 0;
        PlayerControlGate.Reset();
        camera = Create("RepairTestCamera").AddComponent<Camera>();
        texture = new RenderTexture(800, 600, 24);
        camera.targetTexture = texture;
        camera.fieldOfView = 60;
        action = Add(Create("RepairAction"), "RepairAction");
        var item = Create("RepairableGap");
        item.transform.position = Vector3.forward * 5;
        item.AddComponent<BoxCollider>().size = new Vector3(2.4f, 1.8f, .4f);
        var hit = item.AddComponent<BrushCombatTarget>();
        hit.acceptedTechniques = BrushTechnique.Repair;
        hit.onHit.AddListener((technique, _) => { Assert.That(technique, Is.EqualTo(BrushTechnique.Repair)); hits++; });
        target = item.AddComponent<BrushRepairTarget>();
        target.localStart = new Vector3(-.8f, 0, -.21f);
        target.localEnd = new Vector3(.8f, 0, -.21f);
        Physics.SyncTransforms();
    }

    [TearDown]
    public void TearDown()
    {
        foreach (var item in objects) if (item != null) Object.DestroyImmediate(item);
        objects.Clear();
        Object.DestroyImmediate(texture);
        PlayerControlGate.Reset();
    }

    [Test]
    public void Repair_AcceptsTolerantConnectionInEitherDirectionAndDeduplicates()
    {
        Assert.That(Execute(Stroke(target.WorldStart + Vector3.up * .05f, target.transform.position + Vector3.up * .08f,
            target.WorldEnd - Vector3.up * .04f)), Is.True);
        Assert.That(hits, Is.EqualTo(1));
        Assert.That(Execute(Stroke(target.WorldEnd, target.WorldStart)), Is.True);
        Assert.That(hits, Is.EqualTo(2));
        var a = (Vector2)camera.WorldToViewportPoint(target.WorldStart);
        var b = (Vector2)camera.WorldToViewportPoint(target.WorldEnd);
        Assert.That(Execute(new BrushGesture(string.Empty, camera, new[]
        {
            new BrushStrokePoint(a, 0), new BrushStrokePoint(b, 0),
            new BrushStrokePoint(b, 1), new BrushStrokePoint(a, 1)
        })), Is.True);
        Assert.That(hits, Is.EqualTo(3), "同一次施法对同一物体只能修复一次");
    }

    [Test]
    public void Repair_RejectsHalfLineDetourAndSeparateDots()
    {
        Assert.That(Execute(Stroke(target.WorldStart, (target.WorldStart + target.WorldEnd) * .5f)), Is.False);
        Assert.That(Execute(Stroke(target.WorldStart, target.transform.position + Vector3.up, target.WorldEnd)), Is.False);
        Assert.That(Execute(new BrushGesture(string.Empty, camera, new[]
        {
            new BrushStrokePoint(camera.WorldToViewportPoint(target.WorldStart), 0),
            new BrushStrokePoint(camera.WorldToViewportPoint(target.WorldEnd), 1)
        })), Is.False);
        Assert.That(hits, Is.Zero);
    }

    [Test]
    public void Repair_RejectsRangeAndPartialOcclusion()
    {
        action.GetType().GetField("maxDistance").SetValue(action, 4f);
        Assert.That(Execute(Stroke(target.WorldStart, target.WorldEnd)), Is.False);
        action.GetType().GetField("maxDistance").SetValue(action, 15f);
        var wall = Create("PartialOccluder");
        wall.transform.position = new Vector3(-.35f, 0, 3);
        wall.AddComponent<BoxCollider>().size = new Vector3(.25f, 2, .2f);
        Physics.SyncTransforms();
        Assert.That(Execute(Stroke(target.WorldStart, target.WorldEnd)), Is.False,
            "即使缺口中央可见，也不能穿过挡住端部的墙修复");
        Assert.That(hits, Is.Zero);
    }

    [Test]
    public void Repair_RespectsTechniqueAndTargetWindow()
    {
        target.HitTarget.vulnerable = false;
        Assert.That(Execute(Stroke(target.WorldStart, target.WorldEnd)), Is.False);
        target.HitTarget.vulnerable = true;
        target.HitTarget.acceptedTechniques = BrushTechnique.Slash;
        Assert.That(Execute(Stroke(target.WorldStart, target.WorldEnd)), Is.False);
        Assert.That(hits, Is.Zero);
    }

    [Test]
    public void SubmittedRawStroke_RepairsWithoutTemplatesAndDoesNotAlsoSlash()
    {
        var item = Create("RepairDispatch");
        item.SetActive(false);
        var handler = Add(item, "BrushGestureHandler");
        var dispatch = Add(item, "BrushGestureDispatch");
        var slash = Add(Create("SlashAction"), "SlashAction");
        var bindingType = dispatch.GetType().GetNestedType("GestureBinding");
        var binding = Activator.CreateInstance(bindingType);
        bindingType.GetField("gestureClass").SetValue(binding, "Line");
        bindingType.GetField("action").SetValue(binding, slash);
        var bindings = Array.CreateInstance(bindingType, 1);
        bindings.SetValue(binding, 0);
        dispatch.GetType().GetField("bindings").SetValue(dispatch, bindings);
        dispatch.GetType().GetField("repairAction", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(dispatch, action);
        item.SetActive(true);
        var templates = handler.GetType().GetField("templates", BindingFlags.NonPublic | BindingFlags.Instance);
        templates.SetValue(handler, Array.CreateInstance(templates.FieldType.GetElementType(), 0));
        void Call(string name, params object[] args) => handler.GetType().GetMethod(name).Invoke(handler, args);
        Call("BeginSession", camera, camera);
        Call("BeginStroke", target.WorldStart);
        Call("AppendPoint", target.WorldEnd);
        Call("EndSession", true);
        Assert.That(hits, Is.EqualTo(1));
        target.HitTarget.acceptedTechniques = BrushTechnique.Repair | BrushTechnique.Slash;
        var submitted = (Action<BrushGesture>)handler.GetType().GetField("GestureSubmitted", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(handler);
        submitted(new BrushGesture("Line", camera, new[]
        {
            new BrushStrokePoint(camera.WorldToViewportPoint(target.WorldStart), 0),
            new BrushStrokePoint(camera.WorldToViewportPoint(target.WorldEnd), 0)
        }));
        Assert.That(hits, Is.EqualTo(2), "识别为直线的复笔成功后，也不能再派发一闪");
    }
}
