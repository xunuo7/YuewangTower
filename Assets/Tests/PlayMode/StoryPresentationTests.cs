using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public class StoryPresentationTests
{
    private string slot;
    private MonoBehaviour saves;
    private MonoBehaviour inventory;
    private MonoBehaviour hud;

    [UnityTest]
    public IEnumerator ObjectivesAnimateAndRewardsFollowLiveProgress()
    {
        yield return PlayModeTestUtilities.LoadFreshMainScene();
        saves = PlayModeTestUtilities.FindComponent("NPCGameStateManager");
        slot = "YuewangTower.StoryPresentationTests." + Guid.NewGuid().ToString("N");
        PlayModeTestUtilities.SetPrivateField(saves, "saveKey", slot);
        inventory = PlayModeTestUtilities.FindComponent("InventoryMenu");
        hud = PlayModeTestUtilities.FindComponent("StoryObjectivePanel");
        var toggle = PlayModeTestUtilities.GetPrivateField<RectTransform>(hud, "toggleRect");
        var label = PlayModeTestUtilities.GetPrivateField<Component>(hud, "objectivesText");
        var reward = PlayModeTestUtilities.GetPrivateField<RectTransform>(inventory, "rewardOverlay");
        Assert.That(toggle.gameObject.activeInHierarchy, Is.False);
        Assert.That(reward.gameObject.activeSelf, Is.False);
        var menu = PlayModeTestUtilities.FindComponent("MenuButtonManager");
        PlayModeTestUtilities.SetPrivateField(menu, "useTransition", false);
        PlayModeTestUtilities.InvokePublicMethod(menu, "OnStartButtonClick");
        PlayerRigService.Active.Root.GetComponent<Rigidbody>().isKinematic = true;
        yield return null;
        StringAssert.Contains("完成御马训练", Text(label));
        Click(toggle.gameObject);
        yield return new WaitForSecondsRealtime(.3f);
        Assert.That(PlayModeTestUtilities.GetPrivateField<bool>(hud, "collapsed"), Is.True);
        var panel = PlayModeTestUtilities.GetPrivateField<RectTransform>(hud, "panelRect");
        Assert.That(panel.anchoredPosition.x, Is.GreaterThanOrEqualTo(panel.rect.width - 1));
        Assert.That(toggle.gameObject.activeInHierarchy, Is.True);
        Click(toggle.gameObject);
        yield return new WaitForSecondsRealtime(.3f);

        var story = StoryProgressionManager.Instance;
        story.SetFlag(StoryFlagKeys.FIRST_INSCRIPTION_RESTORED, true);
        yield return WaitForReward("画外音");
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Move), Is.True);
        Assert.That(EventSystem.current.GetComponent<BaseInputModule>().enabled, Is.True, "获得道具时必须保留叉号与收下按钮的 UI 输入");
        Click(reward.Find("Backdrop/ItemReward/Paper/Close").gameObject);
        yield return null;
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Move), Is.False);
        StringAssert.Contains("已完成 · 修复褪字石牌", Text(label));
        yield return new WaitForSecondsRealtime(1.6f);
        StringAssert.DoesNotContain("已完成 · 修复褪字石牌", Text(label));
        StringAssert.Contains("完成御马训练", Text(label));
        story.SetFlag(StoryFlagKeys.FIRST_INSCRIPTION_RESTORED, true);
        yield return null;
        Assert.That(reward.gameObject.activeSelf, Is.False);

        var scenes = PlayModeTestUtilities.FindComponent("OptimizedSceneManager");
        PlayModeTestUtilities.SetPrivateField(scenes, "useSceneTransition", false);
        PlayModeTestUtilities.SetPrivateField(scenes, "minLoadDelay", .01f);
        PlayModeTestUtilities.InvokePublicMethod(scenes, "LoadSubScene", "YuScene");
        yield return PlayModeTestUtilities.WaitForCondition(() =>
            PlayModeTestUtilities.GetProperty<string>(scenes, "CurrentSubScene") == "YuScene" &&
            !PlayModeTestUtilities.GetProperty<bool>(scenes, "IsTransitioning"), 25, "御马场景未加载");
        story.SetFlag(StoryFlagKeys.YU_SCENE_COMPLETED, true);
        yield return null;
        Assert.That(reward.gameObject.activeSelf, Is.False, "训练过程中应延后获得弹窗");
        Assert.That(toggle.gameObject.activeInHierarchy, Is.False);
        PlayModeTestUtilities.InvokePublicMethod(scenes, "ReturnToMainScene");
        yield return WaitForReward("小试陶艺");
        Click(reward.Find("Backdrop/ItemReward/Paper/Collect").gameObject);
        yield return new WaitForSecondsRealtime(1.7f);
        StringAssert.Contains("烧成祈雨陶盏", Text(label));
        StringAssert.DoesNotContain("已完成 · 完成御马训练", Text(label));

        story.SetFlag(StoryFlagKeys.CHINA_SCENE_COMPLETED, true);
        yield return WaitForReward("通关文牒");
        Click(reward.Find("Backdrop/ItemReward/Paper/Close").gameObject);
        yield return WaitForReward("奉越王书");
        Click(reward.Find("Backdrop/ItemReward/Paper/Collect").gameObject);
        yield return null;
        var items = PlayModeTestUtilities.GetPrivateField<Object[]>(inventory, "items");
        foreach (string id in new[] { "0003", "0005", "2001" })
        {
            var item = items.Single(i => (string)i.GetType().GetProperty("ItemId").GetValue(i) == id);
            Assert.That((int)item.GetType().GetMethod("GetOwnedCount").Invoke(item, new object[] { story }), Is.EqualTo(1));
        }
        PlayModeTestUtilities.InvokePublicMethod(saves, "SaveNow");
        Assert.That(PlayModeTestUtilities.GetProperty<bool>(saves, "IsSessionActive"), Is.True);
        PlayModeTestUtilities.InvokePublicMethod(saves, "ContinueGame");
        yield return null;
        Assert.That(reward.gameObject.activeSelf, Is.False, "继续存档不能重播已得道具");
        StringAssert.DoesNotContain("已完成 ·", Text(label));
        StringAssert.Contains("拜访越王", Text(label));
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(SceneNames.MAIN));
        Debug.Log("STORY_PRESENTATION_OK completion fade, toggle, queued rewards, close buttons, training return, save restore");
    }

    private IEnumerator WaitForReward(string name)
    {
        var root = PlayModeTestUtilities.GetPrivateField<RectTransform>(inventory, "rewardOverlay");
        var label = PlayModeTestUtilities.GetPrivateField<Component>(inventory, "rewardName");
        yield return PlayModeTestUtilities.WaitForCondition(() => root.gameObject.activeInHierarchy && Text(label) == name,
            25f, "未出现道具获得弹窗 " + name);
    }

    private static string Text(Component label) => (string)label.GetType().GetProperty("text").GetValue(label);
    private static void Click(GameObject button) => ExecuteEvents.Execute(button,
        new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (inventory != null) Object.Destroy(inventory);
        if (hud != null) Object.Destroy(hud);
        if (saves != null) Object.Destroy(saves.gameObject);
        yield return null;
        if (slot != null) PlayerPrefs.DeleteKey(slot);
        PlayerPrefs.Save();
        PlayerControlGate.Reset();
        Time.timeScale = 1;
    }
}
