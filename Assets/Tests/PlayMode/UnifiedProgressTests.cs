using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class UnifiedProgressTests
{
    private const string HorseScene = "YuScene";
    private const string PotteryScene = "ChinaScene";
    private const string ChatScene = "ChatScene";
    private const string BrushProgress = "test_brush_progress";
    private string slot;
    private MonoBehaviour saves;
    private MonoBehaviour menu;
    private Transform player;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        slot = "YuewangTower.Tests." + Guid.NewGuid().ToString("N");
        yield return Reload();
    }

    private IEnumerator Reload()
    {
        yield return PlayModeTestUtilities.LoadFreshMainScene();
        saves = PlayModeTestUtilities.FindComponent("NPCGameStateManager");
        PlayModeTestUtilities.SetPrivateField(saves, "saveKey", slot);
        menu = PlayModeTestUtilities.FindComponent("MenuButtonManager");
        PlayModeTestUtilities.SetPrivateField(menu, "useTransition", false);
        player = PlayerRigService.Active.Root;
        player.GetComponent<Rigidbody>().isKinematic = true;
    }

    private void ClickStart() => PlayModeTestUtilities.InvokePublicMethod(menu, "OnStartButtonClick");
    private bool Active => PlayModeTestUtilities.GetProperty<bool>(saves, "IsSessionActive");

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        var hud = PlayModeTestUtilities.FindComponent("StoryObjectivePanel");
        if (hud != null) UnityEngine.Object.Destroy(hud);
        if (saves != null) UnityEngine.Object.Destroy(saves.gameObject);
        yield return null;
        PlayerPrefs.DeleteKey(slot);
        PlayerPrefs.Save();
        Time.timeScale = 1f;
    }

    [UnityTest]
    public IEnumerator Continue_OldTowerCoordinatesUseRelocatedFloorSpawn()
    {
        ClickStart();
        var tower = PlayModeTestUtilities.FindComponent("TowerTeleportManager");
        PlayModeTestUtilities.InvokePublicMethod(tower, "RestoreLevel", 3);
        player.position = Vector3.zero;
        PlayModeTestUtilities.InvokePublicMethod(saves, "CaptureCheckpoint");
        PlayModeTestUtilities.InvokePublicMethod(saves, "SaveNow");
        PlayerPrefs.SetString(slot, PlayerPrefs.GetString(slot).Replace(",\"towerLayoutRevision\":1", ""));
        yield return Reload();
        ClickStart();
        yield return null;

        tower = PlayModeTestUtilities.FindComponent("TowerTeleportManager");
        var home = PlayModeTestUtilities.GetPrivateField<Transform>(tower, "tower3SpawnPoint");
        Assert.That(Vector3.Distance(player.position, home.position), Is.LessThan(.05f));
    }

    [UnityTest]
    public IEnumerator Continue_RestoresStoryPositionViewAndTowerLevel()
    {
        ClickStart();
        Assert.That(Active, Is.True);
        Vector3 position = new Vector3(12f, 2f, 18f);
        player.SetPositionAndRotation(position, Quaternion.Euler(0, 75f, 0));
        var camera = PlayerRigService.Active.ViewCamera.GetComponents<MonoBehaviour>().Single(item => item.GetType().Name == "PlayerCameraController");
        camera.GetType().GetField("xRotation").SetValue(camera, 23f);
        PlayModeTestUtilities.InvokePublicMethod(PlayModeTestUtilities.FindComponent("TowerTeleportManager"), "RestoreLevel", 3);
        var story = StoryProgressionManager.Instance;
        const string legacyInTowerFlag = "inYueWangTower";
        story.SetFlag(legacyInTowerFlag, false);
        story.SetFlag(StoryFlagKeys.YU_SCENE_COMPLETED, true);
        story.SetFlag(StoryFlagKeys.FIRST_INSCRIPTION_RESTORED, true);
        story.SetFlag(StoryFlagKeys.CHINA_SCENE_COMPLETED, true);
        story.SetFlag(StoryFlagKeys.POTTER_MEMORY_HEARD, true);
        story.SetProgress(BrushProgress, 4);
        story.AdvanceToAct(2);
        PlayModeTestUtilities.InvokePublicMethod(saves, "CaptureCheckpoint");
        PlayModeTestUtilities.InvokePublicMethod(saves, "SaveNow");
        yield return Reload();
        ClickStart();
        yield return null;
        Assert.That(Active, Is.True);
        Assert.That(Vector3.Distance(player.position, position), Is.LessThan(.01f));
        Assert.That(Quaternion.Angle(player.rotation, Quaternion.Euler(0, 75f, 0)), Is.LessThan(.1f));
        Assert.That(PlayModeTestUtilities.GetProperty<int>(PlayModeTestUtilities.FindComponent("TowerTeleportManager"), "CurrentTowerLevel"), Is.EqualTo(3));
        StringAssert.DoesNotContain(legacyInTowerFlag, PlayerPrefs.GetString(slot));
        Assert.That(StoryProgressionManager.Instance.CurrentAct, Is.EqualTo(2));
        Assert.That(StoryProgressionManager.Instance.GetProgress(BrushProgress), Is.EqualTo(4));
        Assert.That(Objective(StoryFlagKeys.YU_SCENE_COMPLETED).IsCompleted, Is.True);
        var hud = PlayModeTestUtilities.FindComponent("StoryObjectivePanel");
        var label = PlayModeTestUtilities.GetPrivateField<Component>(hud, "objectivesText");
        StringAssert.Contains("已完成 · 完成御马训练", (string)label.GetType().GetProperty("text").GetValue(label));
        StringAssert.Contains("沿楼梯前往三层", (string)label.GetType().GetProperty("text").GetValue(label));
        camera = PlayerRigService.Active.ViewCamera.GetComponents<MonoBehaviour>().Single(item => item.GetType().Name == "PlayerCameraController");
        Assert.That((float)camera.GetType().GetField("xRotation").GetValue(camera), Is.EqualTo(23f).Within(.01f));
    }

    private IEnumerator EnterTraining(string scene)
    {
        var scenes = PlayModeTestUtilities.FindComponent("OptimizedSceneManager");
        PlayModeTestUtilities.SetPrivateField(scenes, "useSceneTransition", false);
        PlayModeTestUtilities.SetPrivateField(scenes, "minLoadDelay", .01f);
        PlayModeTestUtilities.InvokePublicMethod(scenes, "LoadSubScene", scene);
        yield return PlayModeTestUtilities.WaitForCondition(() =>
            PlayModeTestUtilities.GetProperty<string>(scenes, "CurrentSubScene") == scene &&
            !PlayModeTestUtilities.GetProperty<bool>(scenes, "IsTransitioning"), 20f, "训练场景未完成加载");
    }

    [UnityTest]
    public IEnumerator ChatEntry_FollowsStartContinueAndTrainingScenes()
    {
        GameObject entry = ChatEntry();
        Assert.That(entry.activeInHierarchy, Is.False, "开场菜单应隐藏书本入口。");

        PlayModeTestUtilities.GetPrivateField<Button>(menu, "startButton").onClick.Invoke();
        yield return PlayModeTestUtilities.WaitForCondition(() => entry.activeInHierarchy, 5f, "开始游戏后应显示书本入口。");

        var scenes = PlayModeTestUtilities.FindComponent("OptimizedSceneManager");
        foreach (string scene in new[] { HorseScene, PotteryScene })
        {
            yield return EnterTraining(scene);
            Assert.That(entry.activeInHierarchy, Is.False, $"{scene} 中应隐藏书本入口。");

            PlayModeTestUtilities.InvokePublicMethod(scenes, "ReturnToMainScene");
            yield return PlayModeTestUtilities.WaitForCondition(() => entry.activeInHierarchy, 20f, "返回主场景后应显示书本入口。");
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(SceneNames.MAIN));
        }

        yield return Reload();
        entry = ChatEntry();
        Assert.That(PlayerPrefs.HasKey(slot), Is.True);
        Assert.That(entry.activeInHierarchy, Is.False, "有存档时，点击继续前也应隐藏书本入口。");

        PlayModeTestUtilities.GetPrivateField<Button>(menu, "startButton").onClick.Invoke();
        yield return PlayModeTestUtilities.WaitForCondition(() => entry.activeInHierarchy, 5f, "继续游戏后应显示书本入口。");

        entry.GetComponent<Button>().onClick.Invoke();
        yield return PlayModeTestUtilities.WaitForCondition(
            () => SceneManager.GetActiveScene().name == ChatScene && !entry.activeInHierarchy,
            20f,
            "书本按钮应打开 ChatScene，并在子场景中隐藏。");

        static GameObject ChatEntry() => PlayModeTestUtilities.GetPrivateField<GameObject>(
            PlayModeTestUtilities.FindComponent("ChatSceneVisibilityManager"), "aiButton");
    }

    [UnityTest]
    public IEnumerator InterruptedTraining_ContinuesAtNpcWithoutLoadingTraining()
    {
        ClickStart();
        var npc = GameObject.Find("NPC-HourseMaster");
        Vector3 position = npc.transform.position + Vector3.back * 2f;
        player.position = position;
        yield return EnterTraining(HorseScene);
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.YU_SCENE_COMPLETED), Is.False);
        PlayModeTestUtilities.InvokePublicMethod(saves, "SaveNow");
        yield return Reload();
        ClickStart();
        yield return null;
        Assert.That(Vector3.Distance(player.position, position), Is.LessThan(.01f));
        Assert.That(SceneManager.GetSceneByName(HorseScene).isLoaded, Is.False);
        Assert.That(PlayModeTestUtilities.GetProperty<string>(PlayModeTestUtilities.FindComponent("OptimizedSceneManager"), "CurrentSubScene"), Is.Empty);
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.YU_SCENE_COMPLETED), Is.False);
        Assert.That(Objective(StoryFlagKeys.YU_SCENE_COMPLETED).IsCompleted, Is.False);
        yield return EnterTraining(HorseScene);
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.YU_SCENE_COMPLETED), Is.False);
    }

    [UnityTest]
    public IEnumerator PotteryCompletion_AutosavesAndSurvivesReload()
    {
        ClickStart();
        yield return EnterTraining(PotteryScene);
        PlayModeTestUtilities.InvokePublicMethod(PlayModeTestUtilities.FindComponent("Compelete_End"), "OnEnd");
        yield return new WaitForSecondsRealtime(1f);
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.CHINA_SCENE_COMPLETED), Is.True);
        Assert.That(PlayerPrefs.GetString(slot), Does.Contain(StoryFlagKeys.CHINA_SCENE_COMPLETED));
        yield return Reload();
        ClickStart();
        Assert.That(Objective(StoryFlagKeys.CHINA_SCENE_COMPLETED).IsCompleted, Is.True);
        Assert.That(SceneManager.GetSceneByName(PotteryScene).isLoaded, Is.False);
    }

    [UnityTest]
    public IEnumerator InvalidSave_RemainsUntouchedAndMenuStaysOpen()
    {
        const string invalid = "{not a valid save}";
        PlayerPrefs.SetString(slot, invalid);
        ClickStart();
        yield return null;
        Assert.That(Active, Is.False);
        Assert.That(PlayerPrefs.GetString(slot), Is.EqualTo(invalid));
        Assert.That(PlayModeTestUtilities.GetPrivateField<GameObject>(menu, "menuPanel").activeSelf, Is.True);
        StringAssert.Contains("原存档已保留", PlayModeTestUtilities.GetProperty<string>(saves, "LastError"));
    }

    [UnityTest]
    public IEnumerator NewGame_RequiresConfirmationAndResetsCompletedTasks()
    {
        ClickStart();
        StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.YU_SCENE_COMPLETED, true);
        yield return null;
        yield return Reload();
        string previous = PlayerPrefs.GetString(slot);
        PlayModeTestUtilities.GetPrivateField<Button>(menu, "newGameButton").onClick.Invoke();
        Assert.That(PlayModeTestUtilities.GetPrivateField<GameObject>(menu, "confirmationPanel").activeSelf, Is.True);
        PlayModeTestUtilities.GetPrivateField<Button>(menu, "cancelNewGameButton").onClick.Invoke();
        Assert.That(PlayerPrefs.GetString(slot), Is.EqualTo(previous));
        PlayModeTestUtilities.GetPrivateField<Button>(menu, "newGameButton").onClick.Invoke();
        PlayModeTestUtilities.GetPrivateField<Button>(menu, "confirmNewGameButton").onClick.Invoke();
        yield return null;
        Assert.That(Active, Is.True);
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.YU_SCENE_COMPLETED), Is.False);
        Assert.That(Objective(StoryFlagKeys.YU_SCENE_COMPLETED).IsCompleted, Is.False);
    }

    [UnityTest]
    public IEnumerator InterruptedEnding_ResumesSequenceAndRecordsCompletion()
    {
        ClickStart();
        StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.YUEWANG_TALKED, true);
        StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.CUTSCENE2_TRIGGERED, true);
        PlayModeTestUtilities.InvokePublicMethod(saves, "SaveNow");
        yield return Reload();
        var tower = PlayModeTestUtilities.FindComponent("YueWangTowerInteraction");
        PlayModeTestUtilities.SetPrivateField(tower, "rainDuration", .05f);
        ClickStart();
        yield return PlayModeTestUtilities.WaitForCondition(() =>
            StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.TOWER_STORY_COMPLETED), 8f, "中断的祈雨剧情未恢复完成");
        Assert.That(Objective(StoryFlagKeys.TOWER_STORY_COMPLETED).IsCompleted, Is.True);
    }

    private static StoryObjective Objective(string key) => StoryProgressionManager.Instance.Objectives.Single(
        item => item.completion.Any(condition => condition.key == key));
}
