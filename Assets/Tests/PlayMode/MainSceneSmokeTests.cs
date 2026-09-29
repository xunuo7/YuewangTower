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
        foreach (var component in Object.FindObjectsOfType<MonoBehaviour>(true))
        {
            if (component != null && component.GetType().Name == typeName)
                return true;
        }

        return false;
    }

    [UnityTest]
    public IEnumerator MainScene_InitializesExpectedManagers()
    {
        if (SceneManager.GetActiveScene().name != "MainScene")
        {
            AsyncOperation loadOperation = SceneManager.LoadSceneAsync("MainScene", LoadSceneMode.Single);
            Assert.That(loadOperation, Is.Not.Null, "无法开始加载 MainScene。");
            yield return loadOperation;
        }

        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainScene"));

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
}
