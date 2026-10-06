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
    public void CheckCondition_SupportsBooleanAndIntegerValues()
    {
        manager.SetFlag("door_open", true);
        manager.SetProgress("horse_game_score", 2);

        Assert.That(manager.CheckCondition("door_open=true"), Is.True);
        Assert.That(manager.CheckCondition("door_open=false"), Is.False);
        Assert.That(manager.CheckCondition("horse_game_score=2"), Is.True);
        Assert.That(manager.CheckCondition("horse_game_score=1"), Is.False);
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
}
