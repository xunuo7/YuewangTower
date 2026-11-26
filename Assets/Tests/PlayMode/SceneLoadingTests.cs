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

                var ai = PlayModeTestUtilities.FindComponent("DeepSeekDialogueManager");
                var knowledge = PlayModeTestUtilities.GetPrivateField<object>(ai, "knowledge");
                var lookup = knowledge.GetType().GetMethod("Lookup");
                (string reply, string background) Ask(string question) =>
                    ((string, string))lookup.Invoke(knowledge, new object[] { question });
                var story = StoryProgressionManager.Instance;
                var snapshot = story.CaptureSnapshot();
                var saves = PlayModeTestUtilities.FindComponent("NPCGameStateManager");
                string originalSlot = PlayModeTestUtilities.GetPrivateField<string>(saves, "saveKey");
                string testSlot = "YuewangTower.KnowledgeTests." + Guid.NewGuid().ToString("N");
                PlayModeTestUtilities.SetPrivateField(saves, "saveKey", testSlot);
                try
                {
                    story.RestoreSnapshot(new StoryProgressSnapshot());
                    Assert.That(Ask("故事背景是什么？").background, Does.Contain("架空剧情"));
                    Assert.That(Ask("故事背景是什么？").background, Does.Not.Contain("往事皆忘"));
                    Assert.That(Ask("墨魇的来历？").background, Is.Null);
                    Assert.That(Ask("阿禾是谁？").background, Is.Null);
                    Assert.That(Ask("灯的状态").background, Is.Null, "尚未选择时不应把默认 false 当作等待分支");
                    story.SetFlag(StoryFlagKeys.YUEWANG_TRUTH_HEARD, true);
                    Assert.That(Ask("墨魇的来历？").background, Does.Contain("往事皆忘"));
                    Assert.That(Ask("墨魇的来历？").background, Does.Not.Contain("墨魇已被击退"));
                    story.SetFlag(StoryFlagKeys.LETTER_DELIVERED, true);
                    Assert.That(Ask("旧信的收信人是谁？").background, Does.Contain("陈渡"));
                    story.SetFlag(StoryFlagKeys.POTTER_MEMORY_HEARD, true);
                    Assert.That(Ask("阿禾是谁？").background, Does.Contain("晚饭前点陶灯"));
                    story.SetFlag(StoryFlagKeys.LAMP_RESOLVED, true);
                    Assert.That(Ask("灯的状态").background, Does.Contain("陶灯仍暗着"));
                    Assert.That(Ask("灯的状态").background, Does.Not.Contain("选择陪制陶师"));
                    story.SetFlag(StoryFlagKeys.LAMP_LIT, true);
                    Assert.That(Ask("灯的状态").background, Does.Contain("选择陪制陶师"));
                    Assert.That(Ask("灯的状态").background, Does.Not.Contain("陶灯仍暗着"));
                    story.SetFlag(StoryFlagKeys.MOYAN_DEFEATED, true);
                    Assert.That(Ask("墨魇消失后的天气？").background, Does.Contain("先在大雨中"));
                    Assert.That(Ask("墨魇消失后的天气？").background, Does.Contain("恢复晴天"));
                }
                finally
                {
                    story.RestoreSnapshot(snapshot);
                    PlayModeTestUtilities.SetPrivateField(saves, "saveKey", originalSlot);
                    PlayerPrefs.DeleteKey(testSlot);
                    PlayerPrefs.Save();
                }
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
