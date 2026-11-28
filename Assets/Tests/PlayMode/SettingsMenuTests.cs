using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.Rendering;
using UnityEngine.UI;
using YuewangTower.Input;
using Object = UnityEngine.Object;

public class SettingsMenuTests
{
    private const string PreviewEnvironmentVariable = "YUEWANG_SETTINGS_PREVIEW";
    private Keyboard keyboard;
    private InputSettings.BackgroundBehavior background;
    private InputSettings.EditorInputBehaviorInPlayMode editorInput;
    private MonoBehaviour saves;
    private string slot;

    [UnityTest]
    public IEnumerator EscapeUsesTitleButtonsPausesAndPreservesOtherModalOwners()
    {
        yield return PlayModeTestUtilities.LoadFreshMainScene();
        saves = PlayModeTestUtilities.FindComponent("NPCGameStateManager");
        slot = "YuewangTower.SettingsTests." + Guid.NewGuid().ToString("N");
        PlayModeTestUtilities.SetPrivateField(saves, "saveKey", slot);
        var menu = PlayModeTestUtilities.FindComponent("MenuButtonManager");
        PlayModeTestUtilities.SetPrivateField(menu, "useTransition", false);
        PlayModeTestUtilities.InvokePublicMethod(menu, "OnStartButtonClick");
        PlayModeTestUtilities.FindComponent("MoYanBossController").enabled = false;
        background = InputSystem.settings.backgroundBehavior;
        editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        keyboard = InputSystem.AddDevice<Keyboard>();
        var settings = PlayModeTestUtilities.FindComponent("GameSettingsMenu");
        Assert.That(settings, Is.Not.Null);
        Assert.That(GameInput.ToggleSettings.bindings[0].effectivePath, Is.EqualTo("<Keyboard>/escape"));
        yield return Escape();
        Assert.That(PlayModeTestUtilities.GetProperty<bool>(settings, "IsOpen"), Is.True);
        Assert.That(Time.timeScale, Is.Zero);
        Assert.That(PlayerControlGate.IsHeld(PlayerControlSource.Settings), Is.True);
        Assert.That(CursorController.IsUIMode, Is.True);
        var quit = GameObject.Find("SettingsOverlay/Settings/QuitGame").GetComponent<Button>();
        Assert.That(quit.image.sprite, Is.SameAs(PlayModeTestUtilities.GetPrivateField<Button>(menu, "leaveButton").image.sprite));
        Assert.That(GameObject.Find("SettingsOverlay/Settings").GetComponentsInChildren<Selectable>().Length,
            Is.EqualTo(2), "只有返回和退出应为可操作控件，其余设置仅展示");
        string previewPath = Environment.GetEnvironmentVariable(PreviewEnvironmentVariable);
        if (!string.IsNullOrEmpty(previewPath))
        {
            var canvas = GameObject.Find("SettingsOverlay").GetComponent<Canvas>();
            var capture = new GameObject("SettingsPreviewCamera").AddComponent<Camera>();
            var view = PlayerRigService.Active.ViewCamera;
            capture.CopyFrom(view);
            capture.enabled = false;
            capture.transform.SetPositionAndRotation(view.transform.position, view.transform.rotation);
            var target = new RenderTexture(1600, 900, 24);
            capture.targetTexture = target;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = capture;
            canvas.planeDistance = 1;
            Canvas.ForceUpdateCanvases();
            RenderPipeline.SubmitRenderRequest(capture, new RenderPipeline.StandardRequest { destination = target });
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var picture = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            picture.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(previewPath, picture.EncodeToPNG());
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.worldCamera = null;
            capture.targetTexture = null;
            target.Release();
            Object.Destroy(picture); Object.Destroy(target); Object.Destroy(capture.gameObject);
            }
        yield return Escape();
        Assert.That(PlayModeTestUtilities.GetProperty<bool>(settings, "IsOpen"), Is.False);
        Assert.That(Time.timeScale, Is.EqualTo(1));
        Assert.That(PlayerControlGate.IsHeld(PlayerControlSource.Settings), Is.False);

        var flow = PlayModeTestUtilities.FindComponent("GameFlowManager");
        PlayModeTestUtilities.InvokePublicMethod(flow, "PauseGame", PlayerControlSource.GamePause);
        yield return Escape();
        Assert.That(PlayModeTestUtilities.GetProperty<bool>(settings, "IsOpen"), Is.True);
        GameObject.Find("SettingsOverlay/Settings/CloseSettings").GetComponent<Button>().onClick.Invoke();
        Assert.That(Time.timeScale, Is.Zero, "关闭设置不应解除其他系统的暂停");
        PlayModeTestUtilities.InvokePublicMethod(flow, "ResumeGame", PlayerControlSource.GamePause);

        var inventory = PlayModeTestUtilities.FindComponent("InventoryMenu");
        inventory.GetType().GetMethod("SetOpen", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(inventory, new object[] { true });
        yield return Escape();
        Assert.That(PlayModeTestUtilities.GetProperty<bool>(inventory, "IsOpen"), Is.False);
        Assert.That(PlayModeTestUtilities.GetProperty<bool>(settings, "IsOpen"), Is.False, "同一次 ESC 应只关闭行囊");
        Debug.Log("SETTINGS_MAIN_INPUT_PAUSE_STYLE_OK");

        var scenes = PlayModeTestUtilities.FindComponent("OptimizedSceneManager");
        PlayModeTestUtilities.SetPrivateField(scenes, "useSceneTransition", false);
        PlayModeTestUtilities.SetPrivateField(scenes, "showLoadingScreen", false);
        PlayModeTestUtilities.SetPrivateField(scenes, "minLoadDelay", 0f);
        PlayModeTestUtilities.InvokePublicMethod(scenes, "LoadSubScene", "ChatScene");
        yield return PlayModeTestUtilities.WaitForCondition(() =>
            !PlayModeTestUtilities.GetProperty<bool>(scenes, "IsTransitioning") &&
            PlayModeTestUtilities.GetProperty<string>(scenes, "CurrentSubScene") == "ChatScene", 60, "ChatScene 未加载");
        bool chatCursorMode = CursorController.SystemUIMode;
        yield return Escape();
        Assert.That(PlayModeTestUtilities.GetProperty<bool>(settings, "IsOpen"), Is.True, "子场景中也应能打开设置");
        Assert.That(CursorController.IsUIMode, Is.True, "设置打开时必须显示鼠标");
        yield return Escape();
        Assert.That(Time.timeScale, Is.EqualTo(1));
        Assert.That(CursorController.SystemUIMode, Is.EqualTo(chatCursorMode), "关闭设置应恢复打开前的光标模式");
        Debug.Log("SETTINGS_CHAT_INPUT_CURSOR_OK");
    }

    private IEnumerator Escape()
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
        yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (keyboard != null)
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
        }
        var settings = PlayModeTestUtilities.FindComponent("GameSettingsMenu");
        if (settings != null) PlayModeTestUtilities.InvokePublicMethod(settings, "SetOpen", false);
        if (saves != null) Object.Destroy(saves.gameObject);
        yield return null;
        if (slot != null) { PlayerPrefs.DeleteKey(slot); PlayerPrefs.Save(); }
        Time.timeScale = 1;
        PlayerControlGate.Reset();
    }
}
