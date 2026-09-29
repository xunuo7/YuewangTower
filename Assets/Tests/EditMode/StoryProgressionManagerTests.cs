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
            Object.DestroyImmediate(testObject);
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
}
