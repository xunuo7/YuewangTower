using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class BrushRepairIntegrationTests
{
    private string slot;
    private MonoBehaviour saves;
    private MonoBehaviour manager;
    private MonoBehaviour handler;
    private BrushRepairTarget target;
    private Camera capture;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        slot = "YuewangTower.RepairTests." + Guid.NewGuid().ToString("N");
        yield return Load();
    }
    private IEnumerator Load()
    {
        yield return PlayModeTestUtilities.LoadFreshMainScene();
        saves = PlayModeTestUtilities.FindComponent("NPCGameStateManager");
        PlayModeTestUtilities.SetPrivateField(saves, "saveKey", slot);
        var menu = PlayModeTestUtilities.FindComponent("MenuButtonManager");
        PlayModeTestUtilities.SetPrivateField(menu, "useTransition", false);
        PlayModeTestUtilities.InvokePublicMethod(menu, "OnStartButtonClick");
        target = UnityEngine.Object.FindObjectsByType<BrushRepairTarget>(FindObjectsSortMode.None).Single(item => item.name == "PrayerPattern_Repair");
        manager = PlayModeTestUtilities.FindComponent("BrushGameManager");
        handler = PlayModeTestUtilities.FindComponent("BrushGestureHandler");
        capture = PlayModeTestUtilities.GetPrivateField<Camera>(manager, "snapshotCamera");
        var rig = PlayerRigService.Active;
        rig.Root.GetComponent<Rigidbody>().isKinematic = true;
        rig.Root.position = target.transform.position + new Vector3(0, 0, 6);
        rig.ViewCamera.GetComponents<MonoBehaviour>().Single(item => item.GetType().Name == "PlayerCameraController").enabled = false;
        rig.ViewCamera.orthographic = false;
        rig.ViewCamera.transform.position = target.transform.position + new Vector3(0, .5f, 6);
        rig.ViewCamera.transform.LookAt((target.WorldStart + target.WorldEnd) * .5f);
        Physics.SyncTransforms();
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        var hud = PlayModeTestUtilities.FindComponent("StoryObjectivePanel");
        if (hud != null) UnityEngine.Object.Destroy(hud);
        if (saves != null) UnityEngine.Object.Destroy(saves.gameObject);
        yield return null;
        PlayerPrefs.DeleteKey(slot);
        PlayerPrefs.Save();
        Time.timeScale = 1;
    }

    private IEnumerator DrawConnection()
    {
        PlayModeTestUtilities.InvokePublicMethod(manager, "EnterDrawMode");
        yield return PlayModeTestUtilities.WaitForCondition(() =>
            PlayModeTestUtilities.GetPrivateField<bool>(handler, "sessionActive"), 5, "绘画快照未就绪");
        var templates = handler.GetType().GetField("templates", BindingFlags.NonPublic | BindingFlags.Instance);
        templates.SetValue(handler, Array.CreateInstance(templates.FieldType.GetElementType(), 0));
        var surface = (Transform)handler.GetType().GetField("drawingSurface").GetValue(handler);
        var bounds = surface.GetComponent<MeshFilter>().sharedMesh.bounds;
        Vector3 PaperPoint(Vector3 world)
        {
            Vector3 view = capture.WorldToViewportPoint(world);
            return surface.TransformPoint(new Vector3(bounds.max.x - view.x * bounds.size.x, 0, bounds.max.z - view.y * bounds.size.z));
        }
        PlayModeTestUtilities.InvokePublicMethod(handler, "BeginStroke", PaperPoint(target.WorldStart));
        PlayModeTestUtilities.InvokePublicMethod(handler, "AppendPoint", PaperPoint((target.WorldStart + target.WorldEnd) * .5f + Vector3.up * .03f));
        PlayModeTestUtilities.InvokePublicMethod(handler, "AppendPoint", PaperPoint(target.WorldEnd));
        PlayModeTestUtilities.InvokePublicMethod(handler, "EndStroke");
    }

    [UnityTest]
    public IEnumerator BrushSession_RepairsPatternAndPersistsWorldState()
    {
        Assert.That(target.HitTarget.ReceiveHit(BrushTechnique.Slash, target.transform.position), Is.False);
        Assert.That(target.HitTarget.ReceiveHit(BrushTechnique.Bomb, target.transform.position), Is.False);
        yield return DrawConnection();
        PlayModeTestUtilities.InvokePublicMethod(manager, "ExitDrawModeAndRecognize");
        yield return null;
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.REPAIR_PATTERN_COMPLETED), Is.True);
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.BRUSH_REPAIR_USED), Is.True);
        Assert.That(target.HitTarget.vulnerable, Is.False);
        Assert.That(target.transform.Find("BrokenPattern").gameObject.activeSelf, Is.False);
        Assert.That(target.transform.Find("RestoredPattern").gameObject.activeSelf, Is.True);
        Assert.That(Time.timeScale, Is.EqualTo(1));
        PlayModeTestUtilities.InvokePublicMethod(saves, "CaptureCheckpoint");
        PlayModeTestUtilities.InvokePublicMethod(saves, "SaveNow");
        yield return Load();
        Assert.That(target.transform.Find("RestoredPattern").gameObject.activeSelf, Is.True);
        Assert.That(target.transform.Find("BrokenPattern").gameObject.activeSelf, Is.False);
        Assert.That(target.HitTarget.vulnerable, Is.False);
        Assert.That(StoryProgressionManager.Instance.Objectives.Single(item => item.completion.Any(condition =>
            condition.key == StoryFlagKeys.REPAIR_PATTERN_COMPLETED)).IsCompleted, Is.True);
    }

    [UnityTest]
    public IEnumerator CancelledBrushSession_DoesNotRepairOrLeavePauseLock()
    {
        yield return DrawConnection();
        manager.gameObject.SetActive(false);
        yield return null;
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.REPAIR_PATTERN_COMPLETED), Is.False);
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.BRUSH_REPAIR_USED), Is.False);
        Assert.That(target.HitTarget.vulnerable, Is.True);
        Assert.That(target.transform.Find("BrokenPattern").gameObject.activeSelf, Is.True);
        Assert.That(Time.timeScale, Is.EqualTo(1));
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Draw), Is.False);
    }
}
