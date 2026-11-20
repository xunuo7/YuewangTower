using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// MainScene 的 PlayMode 启动冒烟测试。
/// 这里只验证场景和现有管理器是否在运行时初始化，不覆盖完整通关流程。
/// </summary>
public class MainSceneSmokeTests
{
    private static bool HasManagerComponent(string typeName)
    {
        foreach (var component in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
        {
            if (component != null && component.GetType().Name == typeName)
                return true;
        }

        return false;
    }

    [UnityTest]
    public IEnumerator MainScene_InitializesExpectedManagers()
    {
        yield return PlayModeTestUtilities.LoadFreshMainScene();

        float timeoutAt = Time.realtimeSinceStartup + 5f;
        while (Time.realtimeSinceStartup < timeoutAt &&
               (!HasManagerComponent("GameFlowManager") ||
                !HasManagerComponent("StoryProgressionManager") ||
                !HasManagerComponent("NPCGameStateManager") ||
                !HasManagerComponent("OptimizedSceneManager") ||
                !HasManagerComponent("SceneTransitionManager")))
        {
            yield return null;
        }

        Assert.That(HasManagerComponent("GameFlowManager"), Is.True, "MainScene 未找到 GameFlowManager。");
        Assert.That(HasManagerComponent("StoryProgressionManager"), Is.True, "MainScene 未找到 StoryProgressionManager。");
        Assert.That(HasManagerComponent("NPCGameStateManager"), Is.True, "MainScene 未找到 NPCGameStateManager。");
        Assert.That(HasManagerComponent("OptimizedSceneManager"), Is.True, "MainScene 未找到 OptimizedSceneManager。");
        Assert.That(HasManagerComponent("SceneTransitionManager"), Is.True, "MainScene 未找到 SceneTransitionManager。");
    }

    [UnityTest]
    public IEnumerator MainScene_InteractionGateKeepsSerializedStoryData()
    {
        yield return PlayModeTestUtilities.LoadFreshMainScene();

        MonoBehaviour gate = PlayModeTestUtilities.FindComponent("InteractionGate");
        Assert.That(gate, Is.Not.Null, "MainScene 未找到 InteractionGate。");

        var conditions = PlayModeTestUtilities.GetPrivateField<System.Collections.IList>(gate, "conditions");
        Assert.That(conditions, Is.Not.Null, "conditions 未序列化。");
        Assert.That(conditions.Count, Is.EqualTo(1), "conditions 数据丢失。");
        StoryCondition condition = (StoryCondition)conditions[0];
        Assert.That(condition.key, Is.EqualTo("yuScene_completed"));
        Assert.That(condition.requiredValue, Is.True);

        var actions = PlayModeTestUtilities.GetPrivateField<System.Collections.IList>(gate, "successActions");
        Assert.That(actions, Is.Not.Null, "successActions 未序列化。");
        Assert.That(actions.Count, Is.EqualTo(1), "successActions 数据丢失。");
        var teleport = (StoryAction)actions[0];
        Assert.That(teleport.type, Is.EqualTo(StoryActionType.Teleport));
        Assert.That(teleport.number, Is.EqualTo(1));
    }

    [UnityTest]
    public IEnumerator Conditions_UseTheSameEvaluatorForFlagsAndProgress()
    {
        yield return PlayModeTestUtilities.LoadFreshMainScene();
        var manager = StoryProgressionManager.Instance;
        manager.SetFlag("door_open", true);
        manager.SetProgress("horse_game_score", 2);
        var flag = new StoryCondition { key = "door_open", requiredValue = true };
        var progress = new StoryCondition
        {
            mode = StoryConditionMode.Progress,
            key = "horse_game_score",
            requiredProgress = 2
        };

        Assert.That(StoryConditionEvaluator.AreMet(new[] { flag, progress }, true), Is.True);
        progress.requiredProgress = 3;
        Assert.That(StoryConditionEvaluator.AreMet(new[] { flag, progress }, true), Is.False);
        Assert.That(StoryConditionEvaluator.AreMet(new[] { flag, progress }, false), Is.True);
    }

    [UnityTest]
    public IEnumerator MainScene_PlayerControlGateBlocksUntilGameStarts()
    {
        yield return PlayModeTestUtilities.LoadFreshMainScene();

        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Move), Is.True,
            "未开始游戏时玩家移动应被阻塞。");
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Look), Is.True,
            "未开始游戏时视角应被阻塞。");

        MonoBehaviour flow = PlayModeTestUtilities.FindComponent("GameFlowManager");
        Assert.That(flow, Is.Not.Null, "MainScene 未找到 GameFlowManager。");
        PlayModeTestUtilities.InvokePublicMethod(flow, "StartGame");

        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Move), Is.False,
            "开始游戏后玩家移动应恢复。");
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Look), Is.False,
            "开始游戏后视角应恢复。");
    }
}
