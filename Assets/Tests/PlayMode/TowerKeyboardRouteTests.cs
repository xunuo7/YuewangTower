using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;
using YuewangTower.Input;
using Object = UnityEngine.Object;

public class TowerKeyboardRouteTests
{
    private MonoBehaviour saves, tower;
    private Keyboard keyboard;
    private string slot;
    private InputSettings.BackgroundBehavior background;
    private InputSettings.EditorInputBehaviorInPlayMode editorInput;
    private int Level => PlayModeTestUtilities.GetProperty<int>(tower, "CurrentTowerLevel");

    [UnityTest]
    public IEnumerator DirectAudience_AutomaticallyReturnsOutsideAfterDialogueCloses()
    {
        yield return PlayModeTestUtilities.LoadFreshMainScene();
        saves = PlayModeTestUtilities.FindComponent("NPCGameStateManager");
        slot = "YuewangTower.RouteTests." + Guid.NewGuid().ToString("N");
        PlayModeTestUtilities.SetPrivateField(saves, "saveKey", slot);
        var menu = PlayModeTestUtilities.FindComponent("MenuButtonManager");
        PlayModeTestUtilities.SetPrivateField(menu, "useTransition", false);
        PlayModeTestUtilities.InvokePublicMethod(menu, "OnStartButtonClick");
        PlayerRigService.Active.Root.GetComponent<Rigidbody>().constraints = RigidbodyConstraints.FreezeAll;
        PlayModeTestUtilities.FindComponent("MoYanBossController").enabled = false;
        tower = PlayModeTestUtilities.FindComponent("TowerTeleportManager");
        PlayModeTestUtilities.SetPrivateField(tower, "teleportFadeDuration", .01f);
        var ritual = PlayModeTestUtilities.FindComponent("YueWangTowerInteraction");
        PlayModeTestUtilities.SetPrivateField(ritual, "enableRainAfterCutscene2", false);
        StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.CUTSCENE2_TRIGGERED, true);
        var audience = PlayModeTestUtilities.GetPrivateField<MonoBehaviour>(ritual, "yueWangDialogues");
        // 覆盖首次交谈及主线完成后再次交谈，均不经过三层出口触发器。
        foreach (bool completed in new[] { false, true })
        {
            StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.TOWER_STORY_COMPLETED, completed);
            PlayModeTestUtilities.InvokePublicMethod(tower, "RestoreLevel", 3);
            PlayerRigService.Active.Root.position = PlayModeTestUtilities.GetPrivateField<Transform>(tower, "tower3SpawnPoint").position;
            audience.gameObject.SetActive(true);
            PlayModeTestUtilities.InvokePublicMethod(audience, "LoadDialoguesFromFile", "dialogues-yuewang");
            audience.GetType().GetMethod("FinishDialogue", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(audience, null);
            yield return PlayModeTestUtilities.WaitForCondition(() => Level == 0 &&
                !PlayModeTestUtilities.GetProperty<bool>(tower, "IsTeleporting"), 8, "越王对话结束后未自动离楼");
            Assert.That(Vector3.Distance(PlayerRigService.Active.Root.position,
                PlayModeTestUtilities.GetPrivateField<Transform>(tower, "towerExitPoint").position), Is.LessThan(.15f));
            Assert.That(PlayModeTestUtilities.GetProperty<bool>(audience, "IsDialogueActive"), Is.False);
            Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Teleport), Is.False);
        }
        Assert.That(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Any(t => t.name == "上楼" || t.name == "下楼"), Is.False, "楼层文字 UI 未移除");
    }

    [UnityTest]
    public IEnumerator E_EntersTowerAndTraversesAllFloorsWithoutAutomaticTeleport()
    {
        yield return PlayModeTestUtilities.LoadFreshMainScene();
        saves = PlayModeTestUtilities.FindComponent("NPCGameStateManager");
        slot = "YuewangTower.RouteTests." + Guid.NewGuid().ToString("N");
        PlayModeTestUtilities.SetPrivateField(saves, "saveKey", slot);
        var menu = PlayModeTestUtilities.FindComponent("MenuButtonManager");
        PlayModeTestUtilities.SetPrivateField(menu, "useTransition", false);
        PlayModeTestUtilities.InvokePublicMethod(menu, "OnStartButtonClick");
        PlayerRigService.Active.Root.GetComponent<Rigidbody>().constraints = RigidbodyConstraints.FreezeAll;
        PlayModeTestUtilities.FindComponent("MoYanBossController").enabled = false;
        tower = PlayModeTestUtilities.FindComponent("TowerTeleportManager");
        PlayModeTestUtilities.SetPrivateField(tower, "teleportFadeDuration", .01f);
        background = InputSystem.settings.backgroundBehavior;
        editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        keyboard = InputSystem.AddDevice<Keyboard>();
        Assert.That(GameInput.Interact.bindings[0].effectivePath, Is.EqualTo("<Keyboard>/e"));

        StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.YU_SCENE_COMPLETED, true);
        var inventory = PlayModeTestUtilities.FindComponent("InventoryMenu");
        var reward = PlayModeTestUtilities.GetPrivateField<RectTransform>(inventory, "rewardOverlay");
        yield return PlayModeTestUtilities.WaitForCondition(() => reward.gameObject.activeInHierarchy, 5, "训练奖励未出现");
        reward.Find("Backdrop/ItemReward/Paper/Close").GetComponent<Button>().onClick.Invoke();
        yield return null;
        var gate = PlayModeTestUtilities.FindComponent("InteractionGate");
        var entryCollider = gate.GetComponent<Collider>();
        PlayerRigService.Active.Root.position = entryCollider.bounds.center;
        Physics.SyncTransforms();
        yield return PlayModeTestUtilities.WaitForCondition(() => PlayModeTestUtilities.GetPrivateField<bool>(gate, "isPlayerInRange"), 5, "塔门触发范围未识别玩家");
        Assert.That(Level, Is.Zero);
        yield return PressE(1);
        var bridges = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(c => c.GetType().Name == "TriggerBridge").ToArray();
        foreach (var route in new[] { (from: 1, to: 2), (from: 2, to: 3), (from: 3, to: 2), (from: 2, to: 1), (from: 1, to: 0) })
        {
            // 三层剧情已完成的存档可正常下楼，不在传送测试中重播祈雨视频。
            if (route.from == 3) StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.TOWER_STORY_COMPLETED, true);
            var bridge = bridges.Single(b => PlayModeTestUtilities.GetPrivateField<int>(b, "fromFloor") == route.from &&
                PlayModeTestUtilities.GetPrivateField<int>(b, "destinationFloor") == route.to);
            PlayerRigService.Active.Root.position = bridge.transform.position;
            Physics.SyncTransforms();
            yield return new WaitForSeconds(.25f);
            Assert.That(Level, Is.EqualTo(route.from), "靠近楼梯不应自动传送");
            var control = PlayModeTestUtilities.FindComponent("PlayerControl");
            Assert.That(PlayModeTestUtilities.GetProperty<MonoBehaviour>(control, "TowerInteractionTarget"), Is.SameAs(bridge));
            PlayerControlGate.Acquire(PlayerControlSource.Exhibit, PlayerControlChannel.Teleport);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Assert.That(Level, Is.EqualTo(route.from), "传送锁存在时 E 不应生效");
            PlayerControlGate.Release(PlayerControlSource.Exhibit);
            yield return null;
            yield return PressE(route.to);
            Debug.Log($"TOWER_E_ROUTE_OK {route.from}->{route.to} position={PlayerRigService.Active.Root.position}");
        }
    }

    private IEnumerator PressE(int expected)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
        yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return PlayModeTestUtilities.WaitForCondition(() => Level == expected &&
            !PlayModeTestUtilities.GetProperty<bool>(tower, "IsTeleporting"), 8, $"E 未传送到 {expected} 层");
        string field = expected == 0 ? "towerExitPoint" : $"tower{expected}SpawnPoint";
        var point = PlayModeTestUtilities.GetPrivateField<Transform>(tower, field);
        Assert.That(Vector3.Distance(PlayerRigService.Active.Root.position, point.position), Is.LessThan(.15f));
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
        foreach (string type in new[] { "MoYanBossController", "MoYanBossHUD", "StoryObjectivePanel", "InventoryMenu" })
        {
            var c = PlayModeTestUtilities.FindComponent(type);
            if (c != null) Object.Destroy(c);
        }
        if (saves != null) Object.Destroy(saves.gameObject);
        yield return null;
        if (slot != null) { PlayerPrefs.DeleteKey(slot); PlayerPrefs.Save(); }
        Time.timeScale = 1;
        PlayerControlGate.Reset();
    }
}
