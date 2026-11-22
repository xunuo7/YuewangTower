using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;
using YuewangTower.Input;

public class StoryExpansionTests
{
    private const string Potter = "ChinaMaster_npc";
    private const string Horse = "guide_npc";
    private const string PotteryScene = "ChinaScene";
    private string slot;
    private MonoBehaviour saves;
    private MonoBehaviour dialogue;
    private Keyboard keyboard;
    private Keyboard previousKeyboard;
    private InputSettings previousSettings;
    private InputSettings settings;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        slot = "YuewangTower.StoryTests." + Guid.NewGuid().ToString("N");
        yield return Reload();
        previousSettings = InputSystem.settings;
        settings = UnityEngine.Object.Instantiate(previousSettings);
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings = settings;
        GameInput.Shutdown();
        previousKeyboard = Keyboard.current;
        keyboard = InputSystem.AddDevice<Keyboard>();
        Assert.That(GameInput.DialogueAdvance.enabled, Is.True);
    }

    private IEnumerator Reload()
    {
        yield return PlayModeTestUtilities.LoadFreshMainScene();
        saves = PlayModeTestUtilities.FindComponent("NPCGameStateManager");
        PlayModeTestUtilities.SetPrivateField(saves, "saveKey", slot);
        var menu = PlayModeTestUtilities.FindComponent("MenuButtonManager");
        PlayModeTestUtilities.SetPrivateField(menu, "useTransition", false);
        PlayModeTestUtilities.InvokePublicMethod(menu, "OnStartButtonClick");
        PlayerRigService.Active.Root.GetComponent<Rigidbody>().isKinematic = true;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        GameInput.Shutdown();
        if (keyboard != null) InputSystem.RemoveDevice(keyboard);
        previousKeyboard?.MakeCurrent();
        InputSystem.settings = previousSettings;
        UnityEngine.Object.Destroy(settings);
        var hud = PlayModeTestUtilities.FindComponent("StoryObjectivePanel");
        if (hud != null) UnityEngine.Object.Destroy(hud);
        if (saves != null) UnityEngine.Object.Destroy(saves.gameObject);
        yield return null;
        PlayerPrefs.DeleteKey(slot);
        PlayerPrefs.Save();
        Time.timeScale = 1;
    }

    private IEnumerator Tap(Key key)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null;
    }

    private IEnumerator Open(string id)
    {
        yield return null;
        var inventory = PlayModeTestUtilities.FindComponent("InventoryMenu");
        var reward = PlayModeTestUtilities.GetPrivateField<RectTransform>(inventory, "rewardOverlay");
        while (reward.gameObject.activeInHierarchy)
        {
            reward.Find("Backdrop/ItemReward/Paper/Collect").GetComponent<Button>().onClick.Invoke();
            yield return null;
        }
        var npcs = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(item => item != null && item.GetType().Name == "NPCInteraction").ToArray();
        var target = npcs.Single(item => (string)item.GetType().GetField("npcID").GetValue(item) == id);
        foreach (var npc in npcs) npc.enabled = npc == target;
        var bounds = target.GetComponent<Collider>().bounds;
        var position = bounds.center + Vector3.right * (bounds.extents.x + 2);
        position.y = 11.5f;
        PlayerRigService.Active.Root.position = position;
        Physics.SyncTransforms();
        PlayModeTestUtilities.InvokePublicMethod(target, "Interact");
        dialogue = (MonoBehaviour)target.GetType().GetField("dialoguesModern").GetValue(target);
        yield return PlayModeTestUtilities.WaitForCondition(() => PlayModeTestUtilities.GetProperty<bool>(dialogue, "IsDialogueActive"), 5, "故事对话未打开");
    }

    private IEnumerator ReadUntilStop()
    {
        for (int i = 0; i < 100; i++)
        {
            bool typing = PlayModeTestUtilities.GetPrivateField<bool>(dialogue, "isTyping");
            if (!typing && PlayModeTestUtilities.GetPrivateField<GameObject>(dialogue, "choicesPanel").activeSelf) yield break;
            var entries = PlayModeTestUtilities.GetPrivateField<IList>(dialogue, "dialogueEntries");
            if (!typing && PlayModeTestUtilities.GetPrivateField<int>(dialogue, "currentIndex") == entries.Count - 1) yield break;
            PlayModeTestUtilities.InvokePublicMethod(dialogue, "NextLine");
            yield return null;
        }
        Assert.Fail("对话未在选项或末句停止");
    }

    private IEnumerator Finish()
    {
        yield return ReadUntilStop();
        yield return Tap(Key.Escape);
        yield return new WaitForSeconds(1.2f);
    }

    [UnityTest]
    public IEnumerator TowerGate_RealInputAndWalkReachAllFloors()
    {
        var story = StoryProgressionManager.Instance;
        story.SetFlag(StoryFlagKeys.YU_SCENE_COMPLETED, true);
        var rig = PlayerRigService.Active;
        var body = rig.Root.GetComponent<Rigidbody>();
        var gate = PlayModeTestUtilities.FindComponent("InteractionGate");
        var tower = PlayModeTestUtilities.FindComponent("TowerTeleportManager");
        var map = PlayModeTestUtilities.FindComponent("TourDistrictMap").GetComponent<Canvas>();
        yield return null;
        Assert.That(map.enabled, Is.True, "室外游览时应显示小地图。");
        PlayModeTestUtilities.SetPrivateField(tower, "teleportFadeDuration", .025f);
        rig.Root.position = gate.transform.position + Vector3.back;
        body.isKinematic = false;
        Physics.SyncTransforms();
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        yield return Tap(Key.E);
        yield return ArriveAt(1);
        yield return null;
        Assert.That(map.enabled, Is.False, "塔内不应继续显示室外舆图。");

        yield return WalkUpTo(2);
        yield return WalkUpTo(3);
        Assert.That(Vector3.Distance(rig.Root.position, gate.transform.position), Is.GreaterThan(500f));

        IEnumerator ArriveAt(int floor)
        {
            yield return PlayModeTestUtilities.WaitForCondition(() =>
                PlayModeTestUtilities.GetProperty<int>(tower, "CurrentTowerLevel") == floor &&
                !PlayModeTestUtilities.GetProperty<bool>(tower, "IsTeleporting"), 8f,
                $"未通过现有传送流程抵达 {floor} 层，玩家位置 {rig.Root.position}。");
        }

        IEnumerator WalkUpTo(int floor)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            yield return ArriveAt(floor);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }
    }

    [UnityTest]
    public IEnumerator TowerRitual_WaitsForExitTeleportBeforeAdvancing()
    {
        var tower = PlayModeTestUtilities.FindComponent("TowerTeleportManager");
        var ritual = PlayModeTestUtilities.FindComponent("YueWangTowerInteraction");
        var trigger = GameObject.Find("Trigger_Floor3Exit").transform;
        PlayModeTestUtilities.SetPrivateField(ritual, "enableRainAfterCutscene2", false);
        PlayModeTestUtilities.SetPrivateField(tower, "teleportFadeDuration", 0.6f);
        PlayModeTestUtilities.InvokePublicMethod(tower, "RestoreLevel", 3);
        PlayerRigService.Active.Root.position = trigger.position;
        dialogue = PlayModeTestUtilities.GetPrivateField<MonoBehaviour>(ritual, "yueWangDialogues");
        yield return PlayModeTestUtilities.WaitForCondition(
            () => PlayModeTestUtilities.GetProperty<bool>(dialogue, "IsDialogueActive"), 5f, "三层出口未开启对话。");

        yield return ReadUntilStop();
        yield return Tap(Key.Escape);
        var story = StoryProgressionManager.Instance;
        Assert.That(story.GetFlag(StoryFlagKeys.YUEWANG_TALKED), Is.True);
        Assert.That(PlayModeTestUtilities.GetProperty<bool>(tower, "IsTeleporting"), Is.True);
        Assert.That(story.GetFlag(StoryFlagKeys.CUTSCENE2_TRIGGERED), Is.False);
        yield return new WaitForSeconds(0.55f);
        Assert.That(PlayModeTestUtilities.GetProperty<bool>(tower, "IsTeleporting"), Is.True);
        Assert.That(story.GetFlag(StoryFlagKeys.CUTSCENE2_TRIGGERED), Is.False);

        var cutscene = PlayModeTestUtilities.FindComponent("CutsceneService");
        yield return PlayModeTestUtilities.WaitForCondition(
            () => PlayModeTestUtilities.GetProperty<bool>(cutscene, "IsPlaying"), 5f, "离楼后未开始祈雨过场。");
        Assert.That(story.GetFlag(StoryFlagKeys.TOWER_STORY_COMPLETED), Is.False);
        yield return Tap(Key.Escape);
        yield return PlayModeTestUtilities.WaitForCondition(
            () => story.GetFlag(StoryFlagKeys.TOWER_STORY_COMPLETED), 5f, "离楼后祈丰流程未完成。");
        Assert.That(PlayModeTestUtilities.GetProperty<int>(tower, "CurrentTowerLevel"), Is.Zero);
        Assert.That(PlayModeTestUtilities.GetProperty<bool>(tower, "IsTeleporting"), Is.False);
    }

    [UnityTest]
    public IEnumerator ChoiceCancellation_DoesNotCommitStoryOrUnlockTraining()
    {
        yield return Open(Potter);
        yield return ReadUntilStop();
        Assert.That(PlayModeTestUtilities.GetPrivateField<GameObject>(dialogue, "GameButton").activeSelf, Is.False);
        PlayModeTestUtilities.GetPrivateField<Button[]>(dialogue, "choiceButtons")[0].onClick.Invoke();
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.POTTERY_CHOICE_MADE), Is.False);
        yield return Tap(Key.Escape);
        yield return new WaitForSeconds(1.2f);
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.POTTERY_CHOICE_MADE), Is.False);
        yield return Open(Potter);
        yield return ReadUntilStop();
        Assert.That(PlayModeTestUtilities.GetPrivateField<GameObject>(dialogue, "choicesPanel").activeSelf, Is.True);
    }

    [UnityTest]
    public IEnumerator KeyboardChoice_UsesNavigationAndEnter_PersistsAfterReload()
    {
        yield return Open(Potter);
        yield return ReadUntilStop();
        yield return Tap(Key.DownArrow);
        Assert.That(PlayModeTestUtilities.GetPrivateField<int>(dialogue, "selectedChoice"), Is.EqualTo(1));
        yield return Tap(Key.Enter);
        yield return Finish();
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.POTTERY_CHOICE_MADE), Is.True);
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.POTTERY_KEEP_CRACK), Is.False);
        yield return Reload();
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.POTTERY_CHOICE_MADE), Is.True);
        yield return Open(Potter);
        Assert.That((string)dialogue.GetType().GetField("currentDialogueFile").GetValue(dialogue), Is.EqualTo("dialogues-potter-before-selected"));
    }

    [UnityTest]
    public IEnumerator OldLetter_CanBeKeptThenDeliveredWithoutBlockingPottery()
    {
        StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.YU_SCENE_COMPLETED, true);
        yield return Open(Horse);
        yield return Finish();
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.LETTER_RECEIVED), Is.True);
        yield return Open(Potter);
        yield return ReadUntilStop();
        PlayModeTestUtilities.GetPrivateField<Button[]>(dialogue, "choiceButtons")[1].onClick.Invoke();
        yield return ReadUntilStop();
        PlayModeTestUtilities.GetPrivateField<Button[]>(dialogue, "choiceButtons")[0].onClick.Invoke();
        yield return ReadUntilStop();
        Assert.That(PlayModeTestUtilities.GetPrivateField<GameObject>(dialogue, "GameButton").activeSelf, Is.True,
            "暂时保管旧信也应能继续制陶");
        yield return Finish();
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.LETTER_DELIVERED), Is.False);
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.POTTERY_CHOICE_MADE), Is.True);
        StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.CHINA_SCENE_COMPLETED, true);
        yield return Open(Potter);
        Assert.That((string)dialogue.GetType().GetField("currentDialogueFile").GetValue(dialogue), Is.EqualTo("dialogues-potter-memory"),
            "持有旧信不能挡住制陶完成后的主线对白");
        yield return ReadUntilStop();
        PlayModeTestUtilities.GetPrivateField<Button[]>(dialogue, "choiceButtons")[0].onClick.Invoke();
        yield return Finish();
        StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.FIRST_INSCRIPTION_RESTORED, true);
        yield return null;
        var hud = PlayModeTestUtilities.FindComponent("StoryObjectivePanel");
        var objectivesText = PlayModeTestUtilities.GetPrivateField<Component>(hud, "objectivesText");
        var rect = objectivesText.GetComponent<RectTransform>();
        Assert.That(PlayModeTestUtilities.GetProperty<float>(objectivesText, "preferredHeight"), Is.LessThanOrEqualTo(rect.rect.height),
            "主线和支线并行时，目标文字不能溢出面板或遮挡存档状态");
        yield return Open(Potter);
        yield return ReadUntilStop();
        PlayModeTestUtilities.GetPrivateField<Button[]>(dialogue, "choiceButtons")[0].onClick.Invoke();
        yield return Finish();
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.LETTER_DELIVERED), Is.True);
        yield return Open(Potter);
        Assert.That((string)dialogue.GetType().GetField("currentDialogueFile").GetValue(dialogue), Is.EqualTo("dialogues-potter-remembered"));
    }

    [UnityTest]
    public IEnumerator RainConversation_DoesNotHideUnfinishedSideQuest()
    {
        StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.LETTER_RECEIVED, true);
        StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.TOWER_STORY_COMPLETED, true);
        yield return Open(Potter);
        Assert.That((string)dialogue.GetType().GetField("currentDialogueFile").GetValue(dialogue), Is.EqualTo("dialogues-potter-rain"));
        yield return Finish();
        yield return Open(Potter);
        Assert.That((string)dialogue.GetType().GetField("currentDialogueFile").GetValue(dialogue), Is.EqualTo("dialogues-potter-letter"));
    }

    [UnityTest]
    public IEnumerator Inscription_UsesSlashHit_AndWorldStateRestoresFromSnapshot()
    {
        var target = UnityEngine.Object.FindObjectsByType<BrushCombatTarget>(FindObjectsSortMode.None)
            .Single(item => item.name == "MemoryInscription_Pottery");
        Assert.That(target.ReceiveHit(BrushTechnique.Bomb, target.transform.position), Is.False);
        var camera = PlayerRigService.Active.ViewCamera;
        var controller = camera.GetComponents<MonoBehaviour>().Single(item => item.GetType().Name == "PlayerCameraController");
        controller.enabled = false;
        camera.transform.position = target.transform.position + Vector3.forward * 6;
        camera.transform.LookAt(target.transform.position);
        Physics.SyncTransforms();
        var slash = PlayModeTestUtilities.FindComponent("SlashAction");
        var gesture = new BrushGesture("Line", camera, new[] { new BrushStrokePoint(new Vector2(.4f, .5f), 0), new BrushStrokePoint(new Vector2(.6f, .5f), 0) });
        Assert.That((bool)slash.GetType().GetMethod("Execute").Invoke(slash, new object[] { gesture }), Is.True);
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.FIRST_INSCRIPTION_RESTORED), Is.True);
        Assert.That(StoryProgressionManager.Instance.CurrentAct, Is.EqualTo(2));
        StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.LAMP_LIT, true);
        StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.WITNESSES_RECORDED, true);
        var snapshot = StoryProgressionManager.Instance.CaptureSnapshot();
        StoryProgressionManager.Instance.ResetProgress();
        Assert.That(target.vulnerable, Is.True);
        StoryProgressionManager.Instance.RestoreSnapshot(snapshot);
        Assert.That(target.vulnerable, Is.False);
        var light = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(item => item.name == "Lamplight");
        Assert.That(light.gameObject.activeSelf, Is.True);
        var state = target.GetComponents<MonoBehaviour>().Single(item => item.GetType().Name == "StoryWorldState");
        var label = PlayModeTestUtilities.GetPrivateField<Component>(state, "label");
        StringAssert.Contains("字补回来了", (string)label.GetType().GetProperty("text").GetValue(label));
        yield return null;
    }

    [UnityTest]
    public IEnumerator LampChoice_RecordsConsentAndChangesLaterDialogue()
    {
        StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.CHINA_SCENE_COMPLETED, true);
        yield return Open(Potter);
        yield return ReadUntilStop();
        PlayModeTestUtilities.GetPrivateField<Button[]>(dialogue, "choiceButtons")[1].onClick.Invoke();
        yield return Finish();
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.LAMP_RESOLVED), Is.True);
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.LAMP_LIT), Is.True);
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.POTTER_MEMORY_HEARD), Is.True);
        yield return Open(Potter);
        Assert.That((string)dialogue.GetType().GetField("currentDialogueFile").GetValue(dialogue), Is.EqualTo("dialogues-potter-remembered"));
        yield return ReadUntilStop();
        var label = PlayModeTestUtilities.GetPrivateField<Component>(dialogue, "detailText");
        StringAssert.DoesNotContain("还暗着", (string)label.GetType().GetProperty("text").GetValue(label));
    }

    [UnityTest]
    public IEnumerator KeptCrack_TrainingUnlitLampAndMemorialStayConsistent()
    {
        yield return Open(Potter);
        yield return ReadUntilStop();
        PlayModeTestUtilities.GetPrivateField<Button[]>(dialogue, "choiceButtons")[0].onClick.Invoke();
        yield return ReadUntilStop();
        yield return Tap(Key.E);
        var scenes = PlayModeTestUtilities.FindComponent("OptimizedSceneManager");
        yield return PlayModeTestUtilities.WaitForCondition(() =>
            PlayModeTestUtilities.GetProperty<string>(scenes, "CurrentSubScene") == PotteryScene &&
            !PlayModeTestUtilities.GetProperty<bool>(scenes, "IsTransitioning"), 20, "陶盏选择后未进入制陶");
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.POTTERY_KEEP_CRACK), Is.True);
        yield return PlayModeTestUtilities.CompletePottery();
        yield return new WaitForSecondsRealtime(.7f);
        PlayModeTestUtilities.InvokePublicMethod(scenes, "ReturnToMainScene");
        yield return PlayModeTestUtilities.WaitForCondition(() =>
            string.IsNullOrEmpty(PlayModeTestUtilities.GetProperty<string>(scenes, "CurrentSubScene")) &&
            !PlayModeTestUtilities.GetProperty<bool>(scenes, "IsTransitioning"), 20, "制陶后未返回主场景");
        // 真实出窑后先收下任务道具并等既有过场播放结束，再继续 NPC 对话。
        var inventory = PlayModeTestUtilities.FindComponent("InventoryMenu");
        var reward = PlayModeTestUtilities.GetPrivateField<RectTransform>(inventory, "rewardOverlay");
        float presentationDeadline = Time.realtimeSinceStartup + 18;
        while (Time.realtimeSinceStartup < presentationDeadline)
        {
            if (reward.gameObject.activeInHierarchy)
                reward.Find("Backdrop/ItemReward/Paper/Collect").GetComponent<Button>().onClick.Invoke();
            if (!StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.POTTERY_CUTSCENE_PENDING) &&
                !PlayerControlGate.IsBlocked(PlayerControlChannel.Interact)) break;
            yield return null;
        }
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.POTTERY_CUTSCENE_PENDING), Is.False);
        yield return Open(Potter);
        yield return ReadUntilStop();
        PlayModeTestUtilities.GetPrivateField<Button[]>(dialogue, "choiceButtons")[0].onClick.Invoke();
        yield return Finish();
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.LAMP_RESOLVED), Is.True);
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.LAMP_LIT), Is.False);
        StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.LETTER_DELIVERED, true);
        StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.FIRST_INSCRIPTION_RESTORED, true);
        yield return Open(Horse);
        Assert.That((string)dialogue.GetType().GetField("currentDialogueFile").GetValue(dialogue), Is.EqualTo("dialogues-horse-letter-delivered"));
        yield return Finish();
        StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.SECOND_INSCRIPTION_RESTORED, true);
        yield return Open(Horse);
        Assert.That((string)dialogue.GetType().GetField("currentDialogueFile").GetValue(dialogue), Is.EqualTo("dialogues-horse-record"));
        yield return Finish();
        yield return Reload();
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.WITNESSES_RECORDED), Is.True);
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.POTTERY_KEEP_CRACK), Is.True);
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.LAMP_LIT), Is.False);
    }
}
