using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class MainSceneTowerTeleportTests
{
    [UnityTest]
    public IEnumerator FloorThree_InvalidFloor_AndExit_FollowConfiguredTargets()
    {
        yield return PlayModeTestUtilities.LoadFreshMainScene();

        MonoBehaviour manager = PlayModeTestUtilities.FindComponent("TowerTeleportManager");
        MonoBehaviour player = PlayModeTestUtilities.FindComponent("PlayerControl");
        Assert.That(manager, Is.Not.Null, "MainScene 未找到 TowerTeleportManager。");
        Assert.That(player, Is.Not.Null, "MainScene 未找到 PlayerControl。");

        Transform floorThreeTarget = PlayModeTestUtilities.GetPrivateField<Transform>(manager, "tower3SpawnPoint");
        Transform exitTarget = PlayModeTestUtilities.GetPrivateField<Transform>(manager, "towerExitPoint");
        Assert.That(floorThreeTarget, Is.Not.Null, "tower3SpawnPoint 尚未配置。");
        Assert.That(exitTarget, Is.Not.Null, "towerExitPoint 尚未配置。");

        PlayModeTestUtilities.SetPrivateField(manager, "teleportFadeDuration", 0.01f);
        SimulationMode originalSimulationMode = Physics.simulationMode;
        Physics.simulationMode = SimulationMode.Script;

        try
        {
            Vector3 expectedFloorPosition = floorThreeTarget.position;
            PlayModeTestUtilities.InvokePublicMethod(manager, "TeleportToFloor", 3);
            yield return PlayModeTestUtilities.WaitForCondition(
                () => !PlayModeTestUtilities.GetProperty<bool>(manager, "IsTeleporting"),
                5f,
                "传送到三层超时。");

            Assert.That(PlayModeTestUtilities.GetProperty<int>(manager, "CurrentTowerLevel"), Is.EqualTo(3));
            Assert.That(Vector3.Distance(player.transform.position, expectedFloorPosition), Is.LessThan(0.2f));

            LogAssert.Expect(LogType.Error, "[TowerTeleport] 无效的楼层: 0");
            PlayModeTestUtilities.InvokePublicMethod(manager, "TeleportToFloor", 0);
            Assert.That(PlayModeTestUtilities.GetProperty<int>(manager, "CurrentTowerLevel"), Is.EqualTo(3));

            Vector3 expectedExitPosition = exitTarget.position;
            PlayModeTestUtilities.InvokePublicMethod(manager, "TeleportToExit");
            yield return PlayModeTestUtilities.WaitForCondition(
                () => !PlayModeTestUtilities.GetProperty<bool>(manager, "IsTeleporting"),
                5f,
                "传送到塔外超时。");

            Assert.That(PlayModeTestUtilities.GetProperty<int>(manager, "CurrentTowerLevel"), Is.EqualTo(0));
            Assert.That(Vector3.Distance(player.transform.position, expectedExitPosition), Is.LessThan(0.2f));
        }
        finally
        {
            Physics.simulationMode = originalSimulationMode;
        }
    }
}
