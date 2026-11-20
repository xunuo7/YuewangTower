using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class PlayerControlGateIntegrationTests
{
    private static void StartGame()
    {
        MonoBehaviour flow = PlayModeTestUtilities.FindComponent("GameFlowManager");
        Assert.That(flow, Is.Not.Null, "MainScene 未找到 GameFlowManager。");
        PlayModeTestUtilities.InvokePublicMethod(flow, "StartGame");
    }

    private static MonoBehaviour FindNpcWithDialogue()
    {
        foreach (MonoBehaviour component in Object.FindObjectsByType<MonoBehaviour>(
                     FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
        {
            if (component == null || component.GetType().Name != "NPCInteraction")
                continue;

            FieldInfo field = component.GetType().GetField("dialoguesModern");
            if (field != null && field.GetValue(component) != null)
                return component;
        }

        return null;
    }

    private static bool IsInteracting(MonoBehaviour npc)
    {
        FieldInfo field = npc.GetType().GetField("isInteracting", BindingFlags.Instance | BindingFlags.NonPublic);
        return field != null && (bool)field.GetValue(npc);
    }

    [UnityTest]
    public IEnumerator DialogueAndSceneLoading_KeepMoveBlockedUntilDialogueEnds()
    {
        yield return PlayModeTestUtilities.LoadFreshMainScene();
        StartGame();

        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Move), Is.False);

        MonoBehaviour npc = FindNpcWithDialogue();
        Assert.That(npc, Is.Not.Null, "MainScene 未找到带对话面板的 NPCInteraction。");
        PlayModeTestUtilities.InvokePublicMethod(npc, "Interact");

        yield return PlayModeTestUtilities.WaitForCondition(
            () => PlayerControlGate.IsBlocked(PlayerControlChannel.Move), 10f,
            "NPC 交互未申请 Move 通道锁。");

        yield return PlayModeTestUtilities.WaitForCondition(
            () => !IsInteracting(npc), 10f, "NPC 相机移动未结束。");

        MonoBehaviour sceneManager = PlayModeTestUtilities.FindComponent("OptimizedSceneManager");
        PlayModeTestUtilities.InvokePublicMethod(sceneManager, "LoadSubScene", "ChatScene");

        yield return PlayModeTestUtilities.WaitForCondition(
            () => SceneManager.GetSceneByName("ChatScene").isLoaded &&
                  !PlayModeTestUtilities.GetProperty<bool>(sceneManager, "IsTransitioning"),
            20f, "ChatScene 未完成加载。");

        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Move), Is.True,
            "场景加载完成后对话锁不应被释放。");

        PlayModeTestUtilities.InvokePublicMethod(sceneManager, "ReturnToMainScene");
        yield return PlayModeTestUtilities.WaitForCondition(
            () => !SceneManager.GetSceneByName("ChatScene").isLoaded &&
                  !PlayModeTestUtilities.GetProperty<bool>(sceneManager, "IsTransitioning"),
            20f, "未能返回主场景。");

        yield return PlayModeTestUtilities.WaitForCondition(
            () => !IsInteracting(npc), 10f, "NPC 交互协程未结束。");

        PlayModeTestUtilities.InvokePublicMethod(npc, "EndInteraction", false);
        yield return PlayModeTestUtilities.WaitForCondition(
            () => !PlayerControlGate.IsBlocked(PlayerControlChannel.Move), 10f,
            "对话结束后 Move 通道锁未释放。");
    }

    [UnityTest]
    public IEnumerator BrushAndPause_ReleaseLocksOnExit()
    {
        yield return PlayModeTestUtilities.LoadFreshMainScene();
        StartGame();

        MonoBehaviour brush = PlayModeTestUtilities.FindComponent("BrushGameManager");
        Assert.That(brush, Is.Not.Null, "MainScene 未找到 BrushGameManager。");

        Camera view = PlayerRigService.Active.ViewCamera;
        Vector3 followPosition = view.transform.localPosition;
        PlayModeTestUtilities.InvokePublicMethod(brush, "EnterDrawMode");
        Assert.That(view.orthographic, Is.False, "笔业画板应使用近距离透视取景。");
        Assert.That(view.transform.localPosition.z, Is.EqualTo(0f).Within(.01f));
        Assert.That(PlayModeTestUtilities.GetPrivateField<Camera>(brush, "snapshotCamera").orthographic, Is.False);
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Move), Is.True,
            "进入画笔后 Move 应被阻塞。");
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Draw), Is.True,
            "进入画笔后 Draw 应被阻塞。");

        MonoBehaviour flow = PlayModeTestUtilities.FindComponent("GameFlowManager");
        Assert.That(PlayModeTestUtilities.GetProperty<bool>(flow, "IsPaused"), Is.True,
            "进入画笔后游戏应暂停。");

        PlayModeTestUtilities.InvokePublicMethod(brush, "ExitDrawModeAndRecognize");
        Assert.That(Vector3.Distance(view.transform.localPosition, followPosition), Is.LessThan(.01f),
            "退出笔业应恢复第三人称跟随位置。");

        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Move), Is.False,
            "退出画笔后 Move 锁未释放。");
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Draw), Is.False,
            "退出画笔后 Draw 锁未释放。");
        Assert.That(PlayModeTestUtilities.GetProperty<bool>(flow, "IsPaused"), Is.False,
            "退出画笔后游戏应恢复。");
    }

    [UnityTest]
    public IEnumerator InteractGate_BlocksNpcInteraction()
    {
        yield return PlayModeTestUtilities.LoadFreshMainScene();
        StartGame();

        MonoBehaviour npc = FindNpcWithDialogue();
        Assert.That(npc, Is.Not.Null, "MainScene 未找到带对话面板的 NPCInteraction。");

        PlayerControlGate.Acquire(PlayerControlSource.SceneLoading, PlayerControlChannel.Interact);
        PlayModeTestUtilities.InvokePublicMethod(npc, "Interact");
        yield return null;

        Assert.That(IsInteracting(npc), Is.False, "Interact 锁定时不应开始 NPC 交互。");
        PlayerControlGate.Release(PlayerControlSource.SceneLoading);
    }

    [UnityTest]
    public IEnumerator UIGate_DisablesAndRestoresInputModule()
    {
        yield return PlayModeTestUtilities.LoadFreshMainScene();

        EventSystem eventSystem = EventSystem.current;
        Assert.That(eventSystem, Is.Not.Null, "MainScene 未找到 EventSystem。");
        BaseInputModule module = eventSystem.currentInputModule;
        Assert.That(module, Is.Not.Null, "EventSystem 没有输入模块。");
        Assert.That(module.enabled, Is.True, "UI 未锁定时输入模块应启用。");

        PlayerControlGate.Acquire(PlayerControlSource.SceneLoading, PlayerControlChannel.UI);
        yield return PlayModeTestUtilities.WaitForCondition(
            () => !module.enabled, 5f, "UI 锁定时输入模块未停用。");

        PlayerControlGate.Release(PlayerControlSource.SceneLoading);
        yield return PlayModeTestUtilities.WaitForCondition(
            () => module.enabled, 5f, "UI 解锁后输入模块未恢复。");
    }

    [UnityTest]
    public IEnumerator ExhibitAndTeleport_KeepMoveBlockedUntilExhibitReleases()
    {
        yield return PlayModeTestUtilities.LoadFreshMainScene();
        StartGame();

        PlayerControlGate.Acquire(
            PlayerControlSource.Exhibit,
            PlayerControlChannel.Move | PlayerControlChannel.Look |
            PlayerControlChannel.Interact | PlayerControlChannel.UI);

        MonoBehaviour tower = PlayModeTestUtilities.FindComponent("TowerTeleportManager");
        Assert.That(tower, Is.Not.Null, "MainScene 未找到 TowerTeleportManager。");
        PlayModeTestUtilities.SetPrivateField(tower, "teleportFadeDuration", 0.01f);
        PlayModeTestUtilities.InvokePublicMethod(tower, "TeleportToFloor", 3);

        yield return PlayModeTestUtilities.WaitForCondition(
            () => !PlayModeTestUtilities.GetProperty<bool>(tower, "IsTeleporting"), 10f,
            "楼层传送未完成。");

        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Move), Is.True,
            "展品锁不应被传送流程覆盖。");
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Teleport), Is.False,
            "传送结束后 Teleport 通道未释放。");

        PlayerControlGate.Release(PlayerControlSource.Exhibit);
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Move), Is.False,
            "关闭展品后 Move 锁未释放。");
    }
}
