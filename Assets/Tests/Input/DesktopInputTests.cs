using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.TestTools;
using YuewangTower.Input;

public class DesktopInputTests
{
    private Keyboard keyboard;
    private Mouse mouse;
    private Keyboard previousKeyboard;
    private Mouse previousMouse;
    private InputSettings previousSettings;
    private InputSettings testSettings;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        // Game actions consume player-loop input, not Editor-only input updates.
        yield return new EnterPlayMode();
        previousSettings = InputSystem.settings;
        testSettings = Object.Instantiate(previousSettings);
        InputSystem.settings = testSettings;
        testSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        testSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        GameInput.Shutdown();
        previousKeyboard = Keyboard.current;
        previousMouse = Mouse.current;
        keyboard = InputSystem.AddDevice<Keyboard>();
        mouse = InputSystem.AddDevice<Mouse>();
        // Enable before submitting events so press/release edges are observable.
        Assert.That(GameInput.Move.enabled, Is.True);
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        GameInput.Shutdown();
        InputSystem.RemoveDevice(keyboard);
        InputSystem.RemoveDevice(mouse);
        previousKeyboard?.MakeCurrent();
        previousMouse?.MakeCurrent();
        InputSystem.settings = previousSettings;
        Object.Destroy(testSettings);
        yield return new ExitPlayMode();
    }

    [Test]
    public void KeyboardActions_KeepPressHoldAndReleaseSemantics()
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.D, Key.Space,
            Key.LeftShift, Key.E, Key.C, Key.Z, Key.LeftAlt, Key.Enter));
        InputSystem.Update();
        Assert.That(GameInput.Move.ReadValue<Vector2>(), Is.EqualTo(Vector2.one));
        foreach (var action in new[] { GameInput.Jump, GameInput.Sprint, GameInput.Interact,
            GameInput.DrawMode, GameInput.ZoomIn, GameInput.ToggleCursor, GameInput.CloseExhibit, GameInput.Pause })
            Assert.That(action.WasPressedThisFrame(), Is.True, action.name);

        InputSystem.Update();
        Assert.That(GameInput.DrawMode.IsPressed(), Is.True);
        Assert.That(GameInput.DrawMode.WasPressedThisFrame(), Is.False);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        InputSystem.Update();
        Assert.That(GameInput.DrawMode.WasReleasedThisFrame(), Is.True);
        Assert.That(GameInput.Sprint.WasReleasedThisFrame(), Is.True);
        Assert.That(GameInput.Jump.IsPressed(), Is.False);
    }

    [Test]
    public void MouseActions_PreservePositionAndLegacySensitivity()
    {
        InputSystem.QueueStateEvent(mouse, new MouseState
        {
            position = new Vector2(320, 240), delta = new Vector2(20, -10), scroll = new Vector2(0, 1)
        }.WithButton(MouseButton.Left).WithButton(MouseButton.Right));
        InputSystem.Update();
        Assert.That(GameInput.Pointer.ReadValue<Vector2>(), Is.EqualTo(new Vector2(320, 240)));
        Assert.That(GameInput.Look.ReadValue<Vector2>(), Is.EqualTo(new Vector2(2, -1)));
        Assert.That(GameInput.Scroll.ReadValue<float>(), Is.EqualTo(0.1f).Within(0.0001f));
        Assert.That(GameInput.Primary.WasPressedThisFrame(), Is.True);
        Assert.That(GameInput.Secondary.IsPressed(), Is.True);
        InputSystem.QueueStateEvent(mouse, new MouseState());
        InputSystem.Update();
        Assert.That(GameInput.Primary.WasReleasedThisFrame(), Is.True);
    }

    [Test]
    public void ArrowKeys_OperateInspectionWithoutMovingMainPlayer()
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftArrow, Key.UpArrow, Key.RightCtrl));
        InputSystem.Update();
        Assert.That(GameInput.InspectMove.ReadValue<Vector2>(), Is.EqualTo(new Vector2(-1, 1)));
        Assert.That(GameInput.Move.ReadValue<Vector2>(), Is.EqualTo(Vector2.zero));
        Assert.That(GameInput.OrbitModifier.IsPressed(), Is.True);
    }

    [Test]
    public void BrushKeyOverride_PreservesExistingInspectorCustomization()
    {
        GameInput.ConfigureDrawModeKey(KeyCode.B);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.C));
        InputSystem.Update();
        Assert.That(GameInput.DrawMode.IsPressed(), Is.False);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.B));
        InputSystem.Update();
        Assert.That(GameInput.DrawMode.WasPressedThisFrame(), Is.True);
    }

}

public class SceneInputTests
{
    [Test]
    public void BuildSceneEventSystems_UseNewUIInputWithPersistentActionReferences()
    {
        var previousSetup = EditorSceneManager.GetSceneManagerSetup();
        int count = 0;
        try
        {
            foreach (var entry in EditorBuildSettings.scenes.Where(scene => scene.enabled))
            {
                var scene = EditorSceneManager.OpenScene(entry.path, OpenSceneMode.Single);
                foreach (var root in scene.GetRootGameObjects())
                foreach (var eventSystem in root.GetComponentsInChildren<EventSystem>(true))
                {
                    count++;
                    Assert.That(eventSystem.GetComponent<StandaloneInputModule>(), Is.Null, entry.path);
                    var module = eventSystem.GetComponent<InputSystemUIInputModule>();
                    Assert.That(module, Is.Not.Null, entry.path);
                    Assert.That(AssetDatabase.Contains(module.actionsAsset), Is.True, entry.path);
                    foreach (var reference in new[] { module.point, module.leftClick, module.move, module.submit, module.cancel })
                    {
                        Assert.That(reference, Is.Not.Null, entry.path);
                        Assert.That(reference.action, Is.Not.Null, entry.path);
                        Assert.That(AssetDatabase.Contains(reference), Is.True, entry.path);
                    }
                }
            }
            Assert.That(count, Is.EqualTo(4));
        }
        finally
        {
            if (previousSetup.Any(scene => scene.isLoaded))
                EditorSceneManager.RestoreSceneManagerSetup(previousSetup);
        }
    }
}
