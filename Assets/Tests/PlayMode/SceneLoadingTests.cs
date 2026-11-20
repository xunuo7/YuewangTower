using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using YuewangTower.Input;

public class SceneLoadingTests
{
    private string loadedSceneEvent;
    private string unloadedSceneEvent;
    private bool returnedToMainEvent;

    [UnityTest]
    public IEnumerator LoadChatScene_ThenReturn_UnloadsSubSceneAndRaisesEvents()
    {
        yield return PlayModeTestUtilities.LoadFreshMainScene();

        MonoBehaviour manager = PlayModeTestUtilities.FindComponent("OptimizedSceneManager");
        Assert.That(manager, Is.Not.Null, "MainScene 未找到 OptimizedSceneManager。");

        PlayModeTestUtilities.SetPrivateField(manager, "useSceneTransition", false);
        PlayModeTestUtilities.SetPrivateField(manager, "showLoadingScreen", false);
        PlayModeTestUtilities.SetPrivateField(manager, "minLoadDelay", 0f);

        loadedSceneEvent = null;
        unloadedSceneEvent = null;
        returnedToMainEvent = false;

        EventInfo loadedEvent = manager.GetType().GetEvent("OnSceneLoaded");
        EventInfo unloadedEvent = manager.GetType().GetEvent("OnSceneUnloaded");
        EventInfo returnedEvent = manager.GetType().GetEvent("OnReturnedToMain");
        Assert.That(loadedEvent, Is.Not.Null);
        Assert.That(unloadedEvent, Is.Not.Null);
        Assert.That(returnedEvent, Is.Not.Null);

        Delegate loadedHandler = CreateHandler(loadedEvent, nameof(RecordLoadedScene));
        Delegate unloadedHandler = CreateHandler(unloadedEvent, nameof(RecordUnloadedScene));
        Delegate returnedHandler = CreateHandler(returnedEvent, nameof(RecordReturnedToMain));

        loadedEvent.AddEventHandler(manager, loadedHandler);
        unloadedEvent.AddEventHandler(manager, unloadedHandler);
        returnedEvent.AddEventHandler(manager, returnedHandler);

        try
        {
            PlayModeTestUtilities.InvokePublicMethod(manager, "LoadSubScene", "ChatScene");
            yield return PlayModeTestUtilities.WaitForCondition(
                () => SceneManager.GetSceneByName("ChatScene").isLoaded &&
                      !PlayModeTestUtilities.GetProperty<bool>(manager, "IsTransitioning"),
                60f,
                "ChatScene 加载流程超时。");

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("ChatScene"));
            Assert.That(PlayModeTestUtilities.GetProperty<string>(manager, "CurrentSubScene"), Is.EqualTo("ChatScene"));
            Assert.That(PlayModeTestUtilities.GetProperty<int>(manager, "LoadedSceneCount"), Is.EqualTo(2));
            Assert.That(loadedSceneEvent, Is.EqualTo("ChatScene"));

            var chat = PlayModeTestUtilities.FindComponent("ChatManager");
            Assert.That(chat.isActiveAndEnabled, Is.True);
            PlayModeTestUtilities.SetPrivateField<MonoBehaviour>(chat, "m_AliyunTTS", null);
            var input = chat.GetType().GetField("inputField").GetValue(chat);
            var text = input.GetType().GetProperty("text");
            var sendButton = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                .Single(button => Enumerable.Range(0, button.onClick.GetPersistentEventCount())
                    .Any(i => button.onClick.GetPersistentTarget(i) == chat &&
                        button.onClick.GetPersistentMethodName(i) == "SendData"));
            var history = PlayModeTestUtilities.GetPrivateField<List<string>>(chat, "m_ChatHistory");

            var jump = GameInput.Jump;
            jump.ApplyBindingOverride(0, "<Keyboard>/k");
            try
            {
                text.SetValue(input, "怎么跳？");
                sendButton.onClick.Invoke();
                Assert.That(history, Is.EqualTo(new[] { "怎么跳？", $"跳跃：按 {jump.GetBindingDisplayString()}。" }));
                text.SetValue(input, "阿禾是谁？");
                var submit = (UnityEvent<string>)input.GetType().GetProperty("onSubmit").GetValue(input);
                submit.Invoke("阿禾是谁？");
                Assert.That(history, Has.Count.EqualTo(4));
                Assert.That(history[3], Is.EqualTo("这部分游戏背景资料暂未开放。"));
            }
            finally
            {
                jump.RemoveBindingOverride(0);
            }

            PlayModeTestUtilities.InvokePublicMethod(manager, "ReturnToMainScene");
            yield return PlayModeTestUtilities.WaitForCondition(
                () => !SceneManager.GetSceneByName("ChatScene").isLoaded &&
                      !PlayModeTestUtilities.GetProperty<bool>(manager, "IsTransitioning"),
                60f,
                "ChatScene 卸载并返回 MainScene 的流程超时。");

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainScene"));
            Assert.That(PlayModeTestUtilities.GetProperty<string>(manager, "CurrentSubScene"), Is.Empty);
            Assert.That(PlayModeTestUtilities.GetProperty<int>(manager, "LoadedSceneCount"), Is.EqualTo(1));
            Assert.That(unloadedSceneEvent, Is.EqualTo("ChatScene"));
            Assert.That(returnedToMainEvent, Is.True);
        }
        finally
        {
            loadedEvent.RemoveEventHandler(manager, loadedHandler);
            unloadedEvent.RemoveEventHandler(manager, unloadedHandler);
            returnedEvent.RemoveEventHandler(manager, returnedHandler);
        }
    }

    private Delegate CreateHandler(EventInfo eventInfo, string methodName)
    {
        MethodInfo method = GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
        return Delegate.CreateDelegate(eventInfo.EventHandlerType, this, method);
    }

    private void RecordLoadedScene(string sceneName)
    {
        loadedSceneEvent = sceneName;
    }

    private void RecordUnloadedScene(string sceneName)
    {
        unloadedSceneEvent = sceneName;
    }

    private void RecordReturnedToMain()
    {
        returnedToMainEvent = true;
    }
}
