using System;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// StoryProgressionManager 的 EditMode 基础回归测试。
/// 这些测试不依赖具体场景，只验证当前脚本已经提供的公共 API。
/// </summary>
public class StoryProgressionManagerTests
{
    private GameObject testObject;
    private StoryProgressionManager manager;

    [SetUp]
    public void SetUp()
    {
        testObject = new GameObject("StoryProgressionManager_EditMode_Test");
        manager = testObject.AddComponent<StoryProgressionManager>();
    }

    [TearDown]
    public void TearDown()
    {
        if (testObject != null)
        {
            UnityEngine.Object.DestroyImmediate(testObject);
        }
    }

    [Test]
    public void DialogueCommit_ObserversSeeFinalChoicesInOneProgressUpdate()
    {
        const string resolved = "lamp_resolved";
        const string lit = "lamp_lit";
        int notifications = 0;
        void Inspect()
        {
            notifications++;
            Assert.That(manager.GetFlag(resolved), Is.True);
            Assert.That(manager.GetFlag(lit), Is.True);
        }

        StoryProgressionManager.OnProgressChanged += Inspect;
        try
        {
            manager.CommitDialogueFlags(
                new[] { new StoryFlagChange { key = lit, value = false } },
                new[]
                {
                    new StoryFlagChange { key = resolved, value = true },
                    new StoryFlagChange { key = lit, value = true }
                });
            Assert.That(notifications, Is.EqualTo(1));
        }
        finally
        {
            StoryProgressionManager.OnProgressChanged -= Inspect;
        }
    }

    [Test]
    public void SetFlag_ThenGetFlag_ReturnsUpdatedValue()
    {
        manager.SetFlag("test_flag", true);

        Assert.That(manager.GetFlag("test_flag"), Is.True);
    }

    [Test]
    public void SetProgress_ThenGetProgress_ReturnsUpdatedValue()
    {
        manager.SetProgress("test_progress", 3);

        Assert.That(manager.GetProgress("test_progress"), Is.EqualTo(3));
    }

    [Test]
    public void AdvanceToAct_UpdatesCurrentAct()
    {
        manager.AdvanceToAct(2);

        Assert.That(manager.CurrentAct, Is.EqualTo(2));
    }

    [Test]
    public void AddProgress_AccumulatesFromCurrentValue()
    {
        manager.SetProgress("collectibles", 2);

        manager.AddProgress("collectibles", 3);

        Assert.That(manager.GetProgress("collectibles"), Is.EqualTo(5));
    }

    [Test]
    public void SetFlag_RaisesEventOnlyWhenValueChanges()
    {
        int eventCount = 0;
        string changedKey = null;
        bool changedValue = false;
        Action<string, bool> handler = (key, value) =>
        {
            eventCount++;
            changedKey = key;
            changedValue = value;
        };

        StoryProgressionManager.OnFlagChanged += handler;
        try
        {
            manager.SetFlag("event_flag", true);
            manager.SetFlag("event_flag", true);

            Assert.That(eventCount, Is.EqualTo(1));
            Assert.That(changedKey, Is.EqualTo("event_flag"));
            Assert.That(changedValue, Is.True);
        }
        finally
        {
            StoryProgressionManager.OnFlagChanged -= handler;
        }
    }

    [Test]
    public void TriggerEvent_RaisesStoryEventWithMatchingId()
    {
        string receivedEventId = null;
        Action<string> handler = eventId => receivedEventId = eventId;

        StoryProgressionManager.OnStoryEventTriggered += handler;
        try
        {
            manager.TriggerEvent("test_story_event");

            Assert.That(receivedEventId, Is.EqualTo("test_story_event"));
        }
        finally
        {
            StoryProgressionManager.OnStoryEventTriggered -= handler;
        }
    }

    [Test]
    public void Snapshot_RoundTripRestoresAllValuesWithoutReplayingTriggers()
    {
        manager.SetFlag("saved_flag", true);
        manager.SetProgress("saved_progress", 7);
        manager.AdvanceToAct(3);
        var snapshot = JsonUtility.FromJson<StoryProgressSnapshot>(JsonUtility.ToJson(manager.CaptureSnapshot()));
        manager.SetFlag("temporary_flag", true);
        manager.SetProgress("saved_progress", 1);
        int triggers = 0;
        int refreshes = 0;
        Action<string, bool> flagHandler = (_, __) => triggers++;
        Action refreshHandler = () => refreshes++;
        StoryProgressionManager.OnFlagChanged += flagHandler;
        StoryProgressionManager.OnProgressChanged += refreshHandler;
        try
        {
            manager.RestoreSnapshot(snapshot);
            Assert.That(manager.CurrentAct, Is.EqualTo(3));
            Assert.That(manager.GetFlag("saved_flag"), Is.True);
            Assert.That(manager.GetFlag("temporary_flag"), Is.False);
            Assert.That(manager.GetProgress("saved_progress"), Is.EqualTo(7));
            Assert.That(triggers, Is.Zero, "读档不应重新触发剧情动作");
            Assert.That(refreshes, Is.EqualTo(1));
        }
        finally
        {
            StoryProgressionManager.OnFlagChanged -= flagHandler;
            StoryProgressionManager.OnProgressChanged -= refreshHandler;
        }
    }

    [Test]
    public void Snapshot_DoesNotChangeWhenLiveProgressChanges()
    {
        manager.SetFlag("snapshot_flag", true);
        var snapshot = manager.CaptureSnapshot();
        manager.SetFlag("snapshot_flag", false);
        Assert.That(snapshot.flags[0].value, Is.True);
    }

    [Test]
    public void ProgressChange_NotifiesOnceForEachActualChange()
    {
        int count = 0;
        Action handler = () => count++;
        StoryProgressionManager.OnProgressChanged += handler;
        try
        {
            manager.SetProgress("steps", 1);
            manager.SetProgress("steps", 1);
            manager.AddProgress("steps");
            Assert.That(count, Is.EqualTo(2));
        }
        finally { StoryProgressionManager.OnProgressChanged -= handler; }
    }
}
