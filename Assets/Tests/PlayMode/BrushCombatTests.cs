using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class BrushCombatTests
{
    private readonly List<GameObject> objects = new List<GameObject>();
    private Camera camera;

    private GameObject Create(string name)
    {
        var go = new GameObject(name);
        objects.Add(go);
        return go;
    }

    private Component Add(GameObject go, string typeName) => go.AddComponent(Type.GetType(typeName + ", Assembly-CSharp", true));

    private static void Set(Component component, string field, object value) =>
        component.GetType().GetField(field, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(component, value);

    private static object Call(Component component, string method, params object[] args) =>
        component.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public).Invoke(component, args);

    private static Object[] FindInkEffects() =>
        Object.FindObjectsByType(Type.GetType("BrushInkEffect, Assembly-CSharp", true), FindObjectsSortMode.None);

    [SetUp]
    public void SetUp()
    {
        PlayerControlGate.Reset();
        Time.timeScale = 1f;
        camera = Create("BrushTestCamera").AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.aspect = 1f;
        camera.fieldOfView = 60f;
    }

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in objects)
            if (go != null) Object.DestroyImmediate(go);
        foreach (var effect in FindInkEffects()) Object.DestroyImmediate(((Component)effect).gameObject);
        objects.Clear();
        PlayerControlGate.Reset();
        Time.timeScale = 1f;
    }

    private BrushCombatTarget Target(Vector3 position, Action onHit)
    {
        GameObject go = Create("WeakPoint");
        go.transform.position = position;
        go.AddComponent<BoxCollider>().size = Vector3.one * 0.4f;
        BrushCombatTarget target = go.AddComponent<BrushCombatTarget>();
        target.onHit.AddListener((_, __) => onHit());
        return target;
    }

    private BrushGesture Stroke(params Vector3[] positions)
    {
        var points = new BrushStrokePoint[positions.Length];
        for (int i = 0; i < positions.Length; i++)
            points[i] = new BrushStrokePoint(camera.WorldToViewportPoint(positions[i]), 0);
        return new BrushGesture("Line", camera, points);
    }

    [Test]
    public void Slash_FollowsStrokeAndHitsEachCompoundTargetOnce()
    {
        int first = 0, second = 0, offStroke = 0;
        BrushCombatTarget target = Target(new Vector3(-1f, 0f, 5f), () => first++);
        target.gameObject.AddComponent<SphereCollider>().radius = 0.3f;
        Target(new Vector3(1f, 0f, 5f), () => second++);
        Target(new Vector3(0f, 1f, 5f), () => offStroke++);
        Component slash = Add(Create("Slash"), "SlashAction");
        Physics.SyncTransforms();

        bool accepted = (bool)Call(slash, "Execute", Stroke(new Vector3(-2f, 0f, 5f), new Vector3(2f, 0f, 5f)));

        Assert.That(accepted, Is.True);
        Assert.That(first, Is.EqualTo(1));
        Assert.That(second, Is.EqualTo(1));
        Assert.That(offStroke, Is.Zero);
        Assert.That(FindInkEffects(), Has.Length.EqualTo(1), "同一次施放只生成一道斩击特效。");
    }

    [Test]
    public void Slash_PlaysImmediatelyWithoutAnySurfaceOrTarget()
    {
        Component slash = Add(Create("Slash"), "SlashAction");
        BrushGesture stroke = Stroke(new Vector3(0f, -1f, 5f), new Vector3(0f, 1f, 5f));

        Assert.That(Call(slash, "Execute", stroke), Is.True);
        var effects = FindInkEffects();
        Assert.That(effects, Has.Length.EqualTo(1));
        var visual = ((Component)effects[0]).transform.Find("InkSlash(Clone)");
        Assert.That(visual, Is.Not.Null);
        Assert.That(Vector3.Angle(visual.right, camera.transform.up), Is.LessThan(.1f));
    }

    [Test]
    public void Slash_DoesNotBridgePenUpOrPassThroughWalls()
    {
        int hits = 0;
        Target(new Vector3(0f, 0f, 5f), () => hits++);
        Component slash = Add(Create("Slash"), "SlashAction");
        Physics.SyncTransforms();
        var separated = new BrushGesture("Line", camera, new[]
        {
            new BrushStrokePoint(new Vector2(0.1f, 0.5f), 0),
            new BrushStrokePoint(new Vector2(0.3f, 0.5f), 0),
            new BrushStrokePoint(new Vector2(0.7f, 0.5f), 1),
            new BrushStrokePoint(new Vector2(0.9f, 0.5f), 1)
        });
        Assert.That(Call(slash, "Execute", separated), Is.True);

        GameObject wall = Create("Wall");
        wall.transform.position = new Vector3(0f, 0f, 3f);
        wall.AddComponent<BoxCollider>().size = new Vector3(3f, 3f, 0.2f);
        Physics.SyncTransforms();
        Assert.That(Call(slash, "Execute", Stroke(new Vector3(-1f, 0f, 5f), new Vector3(1f, 0f, 5f))), Is.True);
        Assert.That(hits, Is.Zero);
    }

    [Test]
    public void WeakPoint_RejectsClosedWindowAndWrongTechnique()
    {
        int hits = 0;
        BrushCombatTarget target = Target(Vector3.forward * 5f, () => hits++);
        target.vulnerable = false;
        Assert.That(target.ReceiveHit(BrushTechnique.Slash, Vector3.zero), Is.False);
        target.vulnerable = true;
        target.acceptedTechniques = BrushTechnique.Bomb;
        Assert.That(target.ReceiveHit(BrushTechnique.Slash, Vector3.zero), Is.False);
        Assert.That(target.ReceiveHit(BrushTechnique.Bomb, Vector3.zero), Is.True);
        Assert.That(hits, Is.EqualTo(1));
    }

    [Test]
    public void Handler_RecordsWithoutLinePrefabAndMapsPaperUV()
    {
        Component handler = Add(Create("Handler"), "BrushGestureHandler");
        GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        objects.Add(plane);
        Set(handler, "drawingSurface", plane.transform);
        Set(handler, "recognitionThreshold", 0f);
        BrushGesture recognized = null;
        Action<BrushGesture> listener = value => recognized = value;
        handler.GetType().GetEvent("GestureSubmitted").AddEventHandler(handler, listener);
        PlayerControlGate.Acquire(PlayerControlSource.Brush, PlayerControlChannel.Draw);
        Call(handler, "BeginSession", camera, camera);
        Call(handler, "BeginStroke", new Vector3(4f, 0f, 1f));
        Call(handler, "AppendPoint", new Vector3(-4f, 0f, 1f));
        Call(handler, "EndSession", true);

        Assert.That(recognized, Is.Not.Null, "视觉预制体缺失不能阻止记录或识别。");
        Assert.That(recognized.Points.Count, Is.EqualTo(2));
        Assert.That(recognized.Points[0].Viewport.x, Is.EqualTo(0.1f).Within(0.001f));
        Assert.That(recognized.Points[1].Viewport.x, Is.EqualTo(0.9f).Within(0.001f));
        Assert.That(recognized.Center.y, Is.EqualTo(0.4f).Within(0.001f));
    }

    [Test]
    public void Handler_ExternalDrawLockPreventsSkill()
    {
        Component handler = Add(Create("Handler"), "BrushGestureHandler");
        BrushGesture recognized = null;
        Action<BrushGesture> listener = value => recognized = value;
        handler.GetType().GetEvent("GestureSubmitted").AddEventHandler(handler, listener);
        Call(handler, "BeginSession", camera, camera);
        PlayerControlGate.Acquire(PlayerControlSource.Dialogue, PlayerControlChannel.Draw);
        Call(handler, "BeginStroke", new Vector3(-1f, 0f, 5f));
        Call(handler, "AppendPoint", new Vector3(1f, 0f, 5f));
        Call(handler, "EndSession", true);
        Assert.That(recognized, Is.Null);
    }

    [UnityTest]
    public IEnumerator Brush_DisableCancelsCaptureAndKeepsOtherPause()
    {
        Component scenes = Add(Create("SceneFlow"), "OptimizedSceneManager");
        Set(scenes, "mainSceneName", UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        Component flow = Add(Create("GameFlow"), "GameFlowManager");
        yield return null;
        Call(flow, "StartGame");
        Component manager = Add(Create("Brush"), "BrushGameManager");
        int cullingMask = camera.cullingMask;
        Call(manager, "EnterDrawMode");
        Assert.That(Time.timeScale, Is.Zero);
        Call(flow, "PauseGame", PlayerControlSource.GamePause);
        ((Behaviour)manager).enabled = false;
        yield return null;

        Assert.That(Time.timeScale, Is.Zero, "退出笔业不能解除菜单暂停。");
        Assert.That(camera.cullingMask, Is.EqualTo(cullingMask));
        Assert.That((bool)manager.GetType().GetProperty("IsDrawing").GetValue(null), Is.False);
        Call(flow, "ResumeGame", PlayerControlSource.GamePause);
        Assert.That(Time.timeScale, Is.EqualTo(1f));
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.All), Is.False);
    }

    [UnityTest]
    public IEnumerator Bomb_PlacementUsesCapturedViewSurface()
    {
        GameObject wall = Create("PlacementSurface");
        wall.transform.position = new Vector3(0f, 0f, 5f);
        wall.AddComponent<BoxCollider>().size = new Vector3(3f, 3f, 0.2f);
        Component action = Add(Create("BombAction"), "BombAction");
        Physics.SyncTransforms();
        BrushGesture gesture = Stroke(new Vector3(-1f, 0f, 5f), new Vector3(1f, 0f, 5f));
        Assert.That(Call(action, "Execute", gesture), Is.True);
        GameObject spawned = GameObject.Find("BrushInkImpact");
        Assert.That(spawned, Is.Not.Null);
        objects.Add(spawned);
        Assert.That(spawned.transform.position.x, Is.EqualTo(0f).Within(0.01f));
        Assert.That(spawned.transform.position.z, Is.EqualTo(3.9f).Within(0.01f));
        wall.GetComponent<Collider>().enabled = false;
        Assert.That(Call(action, "Execute", gesture), Is.False, "没有场景表面时不应在任意深度生成炸弹。");
        yield return null;
    }

    [UnityTest]
    public IEnumerator Bomb_ExplodesImmediatelyAndDeduplicatesColliders()
    {
        int hits = 0, excludedHits = 0;
        GameObject wall = Create("PlacementSurface");
        wall.transform.position = new Vector3(0f, 0f, 5f);
        wall.AddComponent<BoxCollider>().size = new Vector3(3f, 3f, .2f);
        BrushCombatTarget target = Target(new Vector3(0f, 0f, 3.9f), () => hits++);
        target.gameObject.layer = 29;
        target.gameObject.AddComponent<SphereCollider>().radius = .3f;
        Target(new Vector3(.4f, 0f, 3.9f), () => excludedHits++).gameObject.layer = 28;
        Component action = Add(Create("BombAction"), "BombAction");
        Set(action, "targetLayers", (LayerMask)(1 << 29));
        Set(action, "placementLayers", (LayerMask)1);
        Physics.SyncTransforms();
        Assert.That(Call(action, "Execute", Stroke(new Vector3(-1f, 0f, 5f),
            new Vector3(1f, 0f, 5f))), Is.True);
        Assert.That(hits, Is.EqualTo(1), "Resume and submit must hit immediately, without a fuse or tween.");
        Assert.That(excludedHits, Is.Zero);
        yield return new WaitForSeconds(.15f);
        Assert.That(hits, Is.EqualTo(1), "Compound colliders must not schedule a second explosion.");
    }

    [Test]
    public void Bomb_HitsExposedTargetButCannotExplodeThroughWall()
    {
        int exposed = 0, concealed = 0;
        var wall = Create("OccludingWall");
        wall.transform.position = new Vector3(0, 0, 5);
        wall.AddComponent<BoxCollider>().size = new Vector3(4, 4, .2f);
        Target(new Vector3(.3f, 0, 3.5f), () => exposed++).gameObject.layer = 29;
        Target(new Vector3(0, 0, 5.6f), () => concealed++).gameObject.layer = 29;
        var action = Add(Create("BombAction"), "BombAction");
        Set(action, "placementLayers", (LayerMask)1);
        Set(action, "targetLayers", (LayerMask)(1 << 29));
        Physics.SyncTransforms();
        Assert.That(Call(action, "Execute", Stroke(new Vector3(-.5f, 0, 5), new Vector3(.5f, 0, 5))), Is.True);
        Assert.That(exposed, Is.EqualTo(1));
        Assert.That(concealed, Is.Zero);
    }
}

public class BrushSceneIntegrationTests
{
    [UnityTest]
    public IEnumerator MainScene_PaperStrokeDispatchesSlashAndRestoresMode()
    {
        yield return PlayModeTestUtilities.LoadFreshMainScene();
        MonoBehaviour flow = PlayModeTestUtilities.FindComponent("GameFlowManager");
        PlayModeTestUtilities.InvokePublicMethod(flow, "StartGame");
        MonoBehaviour manager = PlayModeTestUtilities.FindComponent("BrushGameManager");
        MonoBehaviour handler = PlayModeTestUtilities.FindComponent("BrushGestureHandler");
        Camera camera = Camera.main;
        var targetObject = new GameObject("BrushIntegrationTarget");
        targetObject.AddComponent<BoxCollider>().size = Vector3.one * 0.3f;
        BrushCombatTarget target = targetObject.AddComponent<BrushCombatTarget>();
        int hits = 0;
        target.onHit.AddListener((_, __) => hits++);
        int mask = camera.cullingMask;
        try
        {
            handler.GetType().GetField("recognitionThreshold").SetValue(handler, 0f);
            Transform paper = (Transform)handler.GetType().GetField("drawingSurface").GetValue(handler);
            PlayModeTestUtilities.InvokePublicMethod(manager, "EnterDrawMode");
            Camera snapshot = PlayModeTestUtilities.GetPrivateField<Camera>(manager, "snapshotCamera");
            targetObject.transform.position = snapshot.ViewportPointToRay(new Vector2(.5f, .5f)).GetPoint(2f);
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.That(Time.timeScale, Is.Zero);
            Physics.SyncTransforms();
            PlayModeTestUtilities.InvokePublicMethod(handler, "BeginStroke", paper.TransformPoint(new Vector3(4f, 0f, 0f)));
            PlayModeTestUtilities.InvokePublicMethod(handler, "AppendPoint", paper.TransformPoint(new Vector3(-4f, 0f, 0f)));
            PlayModeTestUtilities.InvokePublicMethod(manager, "ExitDrawModeAndRecognize");
            Assert.That(hits, Is.EqualTo(1), "纸面坐标应通过 MainScene 既有绑定命中定格画面中心的目标。");
            Assert.That(camera.cullingMask, Is.EqualTo(mask));
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.All), Is.False);
            yield return new WaitForSecondsRealtime(0.6f);
            Transform board = (Transform)manager.GetType().GetField("drawingBoard").GetValue(manager);
            Assert.That(board.gameObject.activeSelf, Is.False);
        }
        finally
        {
            PlayModeTestUtilities.InvokePublicMethod(manager, "ExitDrawModeAndRecognize");
            Object.Destroy(targetObject);
        }
    }
}
