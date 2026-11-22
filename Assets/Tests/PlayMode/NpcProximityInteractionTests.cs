using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using YuewangTower.Input;

public class NpcProximityInteractionTests
{
    private Keyboard keyboard;
    private Mouse mouse;
    private Keyboard previousKeyboard;
    private Mouse previousMouse;
    private InputSettings previousSettings;
    private InputSettings settings;
    private MonoBehaviour[] npcs;
    private MonoBehaviour target;
    private Transform player;
    private GameObject hintPanel;
    private Component hintLabel;
    private const string AvailabilityFlag = "test_npc_availability";

    private string Hint => (string)hintLabel.GetType().GetProperty("text").GetValue(hintLabel);

    private static bool IsInteracting(MonoBehaviour npc) =>
        (bool)npc.GetType().GetField("isInteracting", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(npc);

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        yield return PlayModeTestUtilities.LoadFreshMainScene();
        PlayModeTestUtilities.InvokePublicMethod(PlayModeTestUtilities.FindComponent("GameFlowManager"), "StartGame");
        player = PlayerRigService.Active.Root;
        player.GetComponent<Rigidbody>().isKinematic = true;
        npcs = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
            .Where(component => component.GetType().Name == "NPCInteraction").ToArray();
        target = npcs.Single(npc => (string)npc.GetType().GetField("npcID").GetValue(npc) == "yuewang");
        MonoBehaviour prompt = PlayModeTestUtilities.FindComponent("NpcInteractionPrompt");
        Assert.That(prompt, Is.Not.Null, "MainScene 现有 Canvas 应包含正式交互提示组件。");
        hintPanel = PlayModeTestUtilities.GetPrivateField<GameObject>(prompt, "panel");
        hintLabel = PlayModeTestUtilities.GetPrivateField<Component>(prompt, "label");
        previousSettings = InputSystem.settings;
        settings = Object.Instantiate(previousSettings);
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings = settings;
        GameInput.Shutdown();
        previousKeyboard = Keyboard.current;
        previousMouse = Mouse.current;
        keyboard = InputSystem.AddDevice<Keyboard>();
        mouse = InputSystem.AddDevice<Mouse>();
        Assert.That(GameInput.Move.enabled, Is.True);
    }

    [TearDown]
    public void TearDown()
    {
        GameInput.Shutdown();
        InputSystem.RemoveDevice(keyboard);
        InputSystem.RemoveDevice(mouse);
        previousKeyboard?.MakeCurrent();
        previousMouse?.MakeCurrent();
        InputSystem.settings = previousSettings;
        Object.Destroy(settings);
        CursorController.SetUIMode(false);
        PlayerControlGate.Reset();
    }

    private void PlacePlayer(float gap)
    {
        Collider collider = target.GetComponent<Collider>();
        Vector3 side = collider.ClosestPoint(collider.bounds.center + Vector3.right * (collider.bounds.extents.x + 20f));
        player.position = side + Vector3.right * gap;
        Physics.SyncTransforms();
    }

    private IEnumerator Tap(Key key)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null;
    }

    private IEnumerator OpenTargetDialogue()
    {
        foreach (MonoBehaviour npc in npcs)
            if (npc != target) npc.enabled = false;
        PlacePlayer(2f);
        yield return Tap(Key.F);
        MonoBehaviour dialogue = (MonoBehaviour)target.GetType().GetField("dialoguesModern").GetValue(target);
        yield return PlayModeTestUtilities.WaitForCondition(
            () => PlayModeTestUtilities.GetProperty<bool>(dialogue, "IsDialogueActive"), 5f, "NPC 对话未打开。");
        yield return null;
    }

    [UnityTest]
    public IEnumerator PerspectiveKey_ReusesMainCameraAndRestoresFollowViewAfterDialogue()
    {
        var camera = PlayerRigService.Active.ViewCamera;
        var model = player.Find("PlayerScholar").GetComponentInChildren<SkinnedMeshRenderer>();
        Assert.That(camera.transform.parent, Is.EqualTo(player));
        Assert.That(camera.orthographic, Is.False);
        Vector3 offset = player.InverseTransformPoint(camera.transform.position);
        Assert.That(offset.y, Is.InRange(.7f, 1.5f));
        Assert.That(offset.z, Is.InRange(-3f, -2f));
        Assert.That(Vector3.Dot(camera.transform.forward, Vector3.down), Is.InRange(.1f, .3f));
        Vector3 viewport = camera.WorldToViewportPoint(model.bounds.center);
        Assert.That(viewport.x, Is.InRange(0.25f, 0.75f));
        Assert.That(viewport.y, Is.InRange(0.25f, 0.75f));
        Assert.That(viewport.z, Is.GreaterThan(camera.nearClipPlane));
        Assert.That(model.forceRenderingOff, Is.False);

        CursorController.SetUIMode(false);
        Quaternion followRotation = camera.transform.rotation;
        yield return Tap(Key.V);
        Assert.That(PlayerRigService.Active.ViewCamera, Is.SameAs(camera));
        Assert.That(camera.orthographic, Is.False);
        Assert.That(model.forceRenderingOff, Is.True);

        yield return Tap(Key.V);
        Assert.That(camera.orthographic, Is.False);
        Assert.That(model.forceRenderingOff, Is.False);
        Assert.That(Quaternion.Angle(camera.transform.rotation, followRotation), Is.LessThan(0.1f));

        yield return OpenTargetDialogue();
        Assert.That(camera.orthographic, Is.False);
        yield return Tap(Key.V);
        yield return Tap(Key.Escape);
        yield return PlayModeTestUtilities.WaitForCondition(
            () => !PlayerControlGate.IsBlocked(PlayerControlChannel.Look), 5f, "退出对话后未恢复看向控制。");
        Assert.That(camera.orthographic, Is.False);
        Assert.That(model.forceRenderingOff, Is.False);
        Assert.That(Quaternion.Angle(camera.transform.rotation, followRotation), Is.LessThan(0.1f));
    }

    [UnityTest]
    public IEnumerator FollowCamera_AvoidsCourtyardPillarsAndKeepsShedRoofsSolid()
    {
        var camera = PlayerRigService.Active.ViewCamera;
        var courtyards = GameObject.Find("游览区地编").transform.Find("制陶坊与御马院");
        foreach (string path in new[] { "制陶作坊/陶器棚", "御马院/马厩" })
        {
            Transform shed = courtyards.Find(path);
            var pillar = shed.GetComponentsInChildren<BoxCollider>().Where(collider => collider.name == "木柱")
                .OrderBy(collider => collider.bounds.center.z)
                .ThenByDescending(collider => collider.bounds.center.x).First();
            var roof = shed.GetComponentInChildren<MeshCollider>();
            var underside = roof.transform.parent.Find("檐下梁").GetComponent<BoxCollider>();
            Assert.That(roof.Raycast(new Ray(roof.bounds.center + Vector3.up * 8f, Vector3.down), out _, 12f), Is.True);
            Assert.That(underside.Raycast(new Ray(underside.bounds.center - Vector3.up * 5f, Vector3.up), out _, 7f), Is.True);

            Vector3 nearPillar = pillar.bounds.center + Vector3.forward * 2.5f;
            nearPillar.y = pillar.bounds.max.y - 1.8f;
            player.SetPositionAndRotation(nearPillar, Quaternion.identity);
            Physics.SyncTransforms();
            yield return null;
            yield return null;
            Assert.That(camera.transform.position.z, Is.GreaterThan(pillar.bounds.max.z));
            Assert.That(camera.transform.position.z, Is.LessThan(player.position.z - 1f));
        }

        player.position += Vector3.right * 150f;
        yield return PlayModeTestUtilities.WaitForCondition(
            () => camera.transform.localPosition.z < -2.55f, 3f, "相机离开障碍后未恢复跟随距离。");
    }

    [UnityTest]
    public IEnumerator NearF_SelectsNearestNpcWithoutMouseAimAndOpensExistingDialogue()
    {
        Vector3 origin = new Vector3(10000f, 100f, 10000f);
        player.position = origin;
        int index = 0;
        foreach (MonoBehaviour npc in npcs)
        {
            Collider collider = npc.GetComponent<Collider>();
            float gap = npc == target ? 2f : 2.7f + index++ * 10f;
            Vector3 center = origin + Vector3.right * (collider.bounds.extents.x + gap);
            npc.transform.position += center - collider.bounds.center;
        }
        Physics.SyncTransforms();
        yield return null;
        yield return null;
        Assert.That(hintPanel.activeSelf, Is.True);
        StringAssert.Contains("越王", Hint);
        Camera.main.transform.rotation = Quaternion.LookRotation(Vector3.left);
        InputSystem.QueueStateEvent(mouse, new MouseState { position = Vector2.zero });
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
        yield return null;

        Assert.That(IsInteracting(target), Is.True);
        Assert.That(npcs.Count(IsInteracting), Is.EqualTo(1), "一次 F 只能启动最近的 NPC。");
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Interact), Is.True);
        MonoBehaviour dialogue = (MonoBehaviour)target.GetType().GetField("dialoguesModern").GetValue(target);
        yield return PlayModeTestUtilities.WaitForCondition(
            () => PlayModeTestUtilities.GetProperty<bool>(dialogue, "IsDialogueActive"), 5f,
            "F 交互后，既有对话和相机流程没有打开对话面板。");
    }

    [UnityTest]
    public IEnumerator RangeAndLegacyInputs_OnlyNearbyFStartsInteraction()
    {
        foreach (MonoBehaviour npc in npcs)
            if (npc != target) npc.enabled = false;
        PlacePlayer(3.1f);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
        yield return null;
        Assert.That(IsInteracting(target), Is.False, "超过 3 米不能启动 NPC。");

        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null;
        PlacePlayer(2.9f);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
        yield return null;
        Assert.That(GameInput.Interact.IsPressed(), Is.True, "通用 E 交互绑定应保留。");
        Assert.That(IsInteracting(target), Is.False);

        Camera camera = Camera.main;
        var cameraController = camera.GetComponents<MonoBehaviour>().Single(component => component.GetType().Name == "PlayerCameraController");
        cameraController.enabled = false;
        Collider collider = target.GetComponent<Collider>();
        camera.transform.position = collider.bounds.center + Vector3.right * (collider.bounds.extents.x + 2f);
        camera.transform.LookAt(collider.bounds.center);
        yield return new WaitForSeconds(0.6f);
        InputSystem.QueueStateEvent(mouse, new MouseState
        {
            position = new Vector2(camera.pixelWidth * 0.5f, camera.pixelHeight * 0.5f)
        }.WithButton(MouseButton.Left));
        yield return null;
        Assert.That(IsInteracting(target), Is.False, "鼠标点击不再启动 NPC 对话。");

        InputSystem.QueueStateEvent(mouse, new MouseState());
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
        yield return null;
        Assert.That(IsInteracting(target), Is.True, "3 米内应能按 F 交互。");
    }

    [UnityTest]
    public IEnumerator InteractionLocks_BlockFAndHoldingKeyDoesNotAutoStartAfterUnlock()
    {
        foreach (MonoBehaviour npc in npcs)
            if (npc != target) npc.enabled = false;
        PlacePlayer(2f);
        foreach (PlayerControlSource source in new[]
                 { PlayerControlSource.Brush, PlayerControlSource.GamePause, PlayerControlSource.Dialogue, PlayerControlSource.SceneLoading })
        {
            PlayerControlGate.Acquire(source, PlayerControlChannel.Interact);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
            yield return null;
            Assert.That(IsInteracting(target), Is.False, source.ToString());
            PlayerControlGate.Release(source);
            yield return null;
            Assert.That(IsInteracting(target), Is.False, "解锁后应等待重新按 F。");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
        yield return null;
        Assert.That(IsInteracting(target), Is.True);
    }

    [UnityTest]
    public IEnumerator TargetHint_HidesOutOfRangeAndDuringControlLocks()
    {
        foreach (MonoBehaviour npc in npcs)
            if (npc != target) npc.enabled = false;
        PlacePlayer(2f);
        yield return null;
        yield return null;
        StringAssert.Contains("越王", Hint);
        Assert.That(hintPanel.activeSelf, Is.True);
        PlacePlayer(3.1f);
        yield return null;
        yield return null;
        Assert.That(hintPanel.activeSelf, Is.False);
        PlacePlayer(2f);
        PlayerControlGate.Acquire(PlayerControlSource.Brush, PlayerControlChannel.Move | PlayerControlChannel.Interact);
        yield return null;
        yield return null;
        Assert.That(hintPanel.activeSelf, Is.False);
        PlayerControlGate.Release(PlayerControlSource.Brush);
        yield return null;
        yield return null;
        Assert.That(hintPanel.activeSelf, Is.True);
        target.enabled = false;
        yield return null;
        yield return null;
        Assert.That(hintPanel.activeSelf, Is.False);
    }

    [UnityTest]
    public IEnumerator KeyboardDialogue_SkipsTextAdvancesOnceAndEscapeRestoresControl()
    {
        bool navigationWasEnabled = EventSystem.current.sendNavigationEvents;
        yield return OpenTargetDialogue();
        Canvas nameCanvas = target.GetComponentInChildren<Canvas>(true);
        Assert.That(nameCanvas.enabled, Is.False, "交谈中应隐藏会遮挡镜头的头顶名牌。");
        MonoBehaviour dialogue = (MonoBehaviour)target.GetType().GetField("dialoguesModern").GetValue(target);
        int completions = 0;
        System.Action listener = () => completions++;
        dialogue.GetType().GetEvent("OnDialogueFinished").AddEventHandler(dialogue, listener);
        Assert.That(PlayModeTestUtilities.GetPrivateField<int>(dialogue, "currentIndex"), Is.Zero);
        Assert.That(hintPanel.activeSelf, Is.False, "对话中不显示 Enter 和 Esc 操作提示。");
        yield return Tap(Key.F);
        yield return Tap(Key.Space);
        Assert.That(PlayModeTestUtilities.GetPrivateField<int>(dialogue, "currentIndex"), Is.Zero);
        Assert.That(PlayModeTestUtilities.GetPrivateField<bool>(dialogue, "isTyping"), Is.True,
            "F 和空格不能补字或推进对话。");
        EventSystem.current.SetSelectedGameObject(PlayModeTestUtilities.GetPrivateField<GameObject>(dialogue, "nextLineButton"));
        yield return Tap(Key.Enter);
        Assert.That(PlayModeTestUtilities.GetPrivateField<bool>(dialogue, "isTyping"), Is.False);
        Assert.That(PlayModeTestUtilities.GetPrivateField<int>(dialogue, "currentIndex"), Is.Zero);
        yield return Tap(Key.Enter);
        Assert.That(PlayModeTestUtilities.GetPrivateField<int>(dialogue, "currentIndex"), Is.EqualTo(1));
        Assert.That(PlayModeTestUtilities.GetPrivateField<bool>(dialogue, "isTyping"), Is.True,
            "Enter 不应同时触发默认 UI Submit 导致重复推进。");
        yield return Tap(Key.Escape);
        Assert.That(dialogue.gameObject.activeSelf, Is.False);
        Assert.That(completions, Is.Zero, "提前离开不能当作读完剧情。");
        yield return PlayModeTestUtilities.WaitForCondition(
            () => !PlayerControlGate.IsBlocked(PlayerControlChannel.Move), 5f, "Esc 离开后玩家控制未恢复。");
        Assert.That(IsInteracting(target), Is.False);
        Assert.That(CursorController.SystemUIMode, Is.False);
        Assert.That(nameCanvas.enabled, Is.True, "结束交谈后应恢复名牌。");
        Assert.That(EventSystem.current.sendNavigationEvents, Is.EqualTo(navigationWasEnabled));
    }

    [UnityTest]
    public IEnumerator KeyboardDialogue_FinalLineCompletesOnceAndCanReopen()
    {
        yield return OpenTargetDialogue();
        MonoBehaviour dialogue = (MonoBehaviour)target.GetType().GetField("dialoguesModern").GetValue(target);
        int completions = 0;
        System.Action listener = () => completions++;
        dialogue.GetType().GetEvent("OnDialogueFinished").AddEventHandler(dialogue, listener);
        int limit = PlayModeTestUtilities.GetPrivateField<IList>(dialogue, "dialogueEntries").Count * 2 + 2;
        int lastIndex = PlayModeTestUtilities.GetPrivateField<IList>(dialogue, "dialogueEntries").Count - 1;
        for (int i = 0; i < limit; i++)
        {
            if (PlayModeTestUtilities.GetPrivateField<int>(dialogue, "currentIndex") == lastIndex &&
                !PlayModeTestUtilities.GetPrivateField<bool>(dialogue, "isTyping")) break;
            yield return Tap(Key.Enter);
        }
        Assert.That(completions, Is.Zero);
        yield return Tap(Key.Enter);
        Assert.That(PlayModeTestUtilities.GetProperty<bool>(dialogue, "IsDialogueActive"), Is.True,
            "最后一句读完后 Enter 不能结束对话。");
        Assert.That(completions, Is.Zero);
        yield return Tap(Key.Escape);
        Assert.That(completions, Is.EqualTo(1));
        Assert.That(dialogue.gameObject.activeSelf, Is.False);
        yield return PlayModeTestUtilities.WaitForCondition(
            () => !PlayerControlGate.IsBlocked(PlayerControlChannel.Move), 5f, "完整对话结束后未恢复控制。");
        yield return Tap(Key.F);
        Assert.That(IsInteracting(target), Is.True, "结束对话后应能重新交谈。");
    }

    [UnityTest]
    public IEnumerator MiniGameKey_UsesExistingButtonAndReturnsToNpc()
    {
        StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.HORSE_CUTSCENE_SEEN, true);
        target = npcs.Single(npc => (string)npc.GetType().GetField("npcID").GetValue(npc) == "guide_npc");
        yield return OpenTargetDialogue();
        MonoBehaviour dialogue = (MonoBehaviour)target.GetType().GetField("dialoguesModern").GetValue(target);
        int count = PlayModeTestUtilities.GetPrivateField<IList>(dialogue, "dialogueEntries").Count;
        for (int i = 0; i < count * 2; i++)
        {
            if (PlayModeTestUtilities.GetPrivateField<int>(dialogue, "currentIndex") == count - 1 &&
                !PlayModeTestUtilities.GetPrivateField<bool>(dialogue, "isTyping")) break;
            yield return Tap(Key.Enter);
        }
        yield return null;
        Assert.That(hintPanel.activeSelf, Is.False, "对话末尾应使用原有按钮，隐藏额外按键提示。");
        StringAssert.DoesNotContain("Enter", Hint);
        StringAssert.DoesNotContain("Esc", Hint);
        Assert.That(PlayModeTestUtilities.GetPrivateField<GameObject>(dialogue, "GameButton").activeInHierarchy, Is.True);
        Assert.That(PlayModeTestUtilities.GetPrivateField<GameObject>(dialogue, "returnButton").activeInHierarchy, Is.True);
        yield return Tap(Key.E);
        MonoBehaviour sceneManager = PlayModeTestUtilities.FindComponent("OptimizedSceneManager");
        yield return PlayModeTestUtilities.WaitForCondition(
            () => SceneManager.GetSceneByName("YuScene").isLoaded &&
                  !PlayModeTestUtilities.GetProperty<bool>(sceneManager, "IsTransitioning"), 20f, "E 未通过现有按钮进入御马场景。");
        yield return null;
        Assert.That(hintPanel.activeSelf, Is.False, "御马游戏中不应显示主场景的 NPC 交谈提示。");
        var terrain = Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None)
            .Single(t => t.gameObject.scene == SceneManager.GetSceneByName("YuScene"));
        Assert.That(terrain.terrainData, Is.Not.Null);
        Assert.That(terrain.GetComponent<TerrainCollider>().terrainData, Is.SameAs(terrain.terrainData));
        Assert.That(terrain.terrainData.terrainLayers[0].diffuseTexture, Is.Not.Null);
        Assert.That(terrain.materialTemplate.shader.name, Is.EqualTo("Universal Render Pipeline/Terrain/Lit"));
        PlayModeTestUtilities.InvokePublicMethod(sceneManager, "ReturnToMainScene");
        yield return PlayModeTestUtilities.WaitForCondition(
            () => !SceneManager.GetSceneByName("YuScene").isLoaded &&
                  !PlayModeTestUtilities.GetProperty<bool>(sceneManager, "IsTransitioning") &&
                  !PlayerControlGate.IsBlocked(PlayerControlChannel.Move), 20f, "小游戏返回后控制未恢复。");
        yield return new WaitForSeconds(.4f);
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.HORSE_INTRO_HEARD), Is.True);
        yield return OpenTargetDialogue();
        yield return Tap(Key.Enter);
        var detail = PlayModeTestUtilities.GetPrivateField<Component>(dialogue, "detailText");
        StringAssert.Contains("豆包已经认得你了", (string)detail.GetType().GetProperty("text").GetValue(detail),
            "未完成训练返回后，应使用简短提醒，避免重复完整身世对白。");
    }

    [UnityTest]
    public IEnumerator DialogueAdvance_UsesInputActionOverrideWithoutShowingKeyHints()
    {
        GameInput.DialogueAdvance.ApplyBindingOverride(0, "<Keyboard>/g");
        yield return OpenTargetDialogue();
        MonoBehaviour dialogue = (MonoBehaviour)target.GetType().GetField("dialoguesModern").GetValue(target);
        yield return Tap(Key.Enter);
        Assert.That(PlayModeTestUtilities.GetPrivateField<int>(dialogue, "currentIndex"), Is.Zero);
        Assert.That(PlayModeTestUtilities.GetPrivateField<bool>(dialogue, "isTyping"), Is.True);
        yield return Tap(Key.G);
        Assert.That(PlayModeTestUtilities.GetPrivateField<bool>(dialogue, "isTyping"), Is.False);
        yield return Tap(Key.G);
        Assert.That(PlayModeTestUtilities.GetPrivateField<int>(dialogue, "currentIndex"), Is.EqualTo(1));
        Assert.That(hintPanel.activeSelf, Is.False);
    }

    [UnityTest]
    public IEnumerator CompletionFlags_DoNotHideOtherNpcActivities()
    {
        MonoBehaviour story = PlayModeTestUtilities.FindComponent("StoryProgressionManager");
        PlayModeTestUtilities.InvokePublicMethod(story, "SetFlag", StoryFlagKeys.YU_SCENE_COMPLETED, true);
        foreach (MonoBehaviour npc in npcs)
        {
            MonoBehaviour dialogue = (MonoBehaviour)npc.GetType().GetField("dialoguesModern").GetValue(npc);
            bool isHorseMaster = (string)npc.GetType().GetField("npcID").GetValue(npc) == "guide_npc";
            Assert.That((bool)dialogue.GetType().GetMethod("IsGameCompleted").Invoke(dialogue, null), Is.EqualTo(isHorseMaster));
            if (isHorseMaster) target = npc;
        }
        foreach (MonoBehaviour npc in npcs)
            if (npc != target) npc.enabled = false;
        PlacePlayer(2f);
        yield return null;
        yield return null;
        StringAssert.Contains("训练已完成", Hint);
    }

    [UnityTest]
    public IEnumerator NpcWithoutStoryBridge_StillOpensDialogueAndRestoresControl()
    {
        PlayModeTestUtilities.SetPrivateField<MonoBehaviour>(target, "dialogueBridge", null);
        yield return OpenTargetDialogue();
        MonoBehaviour dialogue = (MonoBehaviour)target.GetType().GetField("dialoguesModern").GetValue(target);
        Assert.That(PlayModeTestUtilities.GetProperty<bool>(dialogue, "IsDialogueActive"), Is.True);
        yield return Tap(Key.Escape);
        yield return PlayModeTestUtilities.WaitForCondition(
            () => !PlayerControlGate.IsBlocked(PlayerControlChannel.Move), 5f, "普通 NPC 退出后未恢复控制。");
    }

    [UnityTest]
    public IEnumerator UnavailableCondition_ShowsReasonWithoutMovingCameraOrTakingControl()
    {
        MonoBehaviour bridge = target.GetComponents<MonoBehaviour>().Single(component => component.GetType().Name == "NPCDialogueStoryBridge");
        PlayModeTestUtilities.SetPrivateField(bridge, "preConditions", new List<StoryCondition>
        {
            new StoryCondition { mode = StoryConditionMode.Flag, key = AvailabilityFlag, requiredValue = true }
        });
        PlayModeTestUtilities.SetPrivateField<string>(bridge, "conditionsFailedDialogueFile", null);
        foreach (MonoBehaviour npc in npcs)
            if (npc != target) npc.enabled = false;
        PlacePlayer(2f);
        yield return null;
        yield return null;
        StringAssert.Contains("尚未满足交谈条件", Hint);
        Vector3 cameraPosition = Camera.main.transform.position;
        yield return Tap(Key.F);
        Assert.That(IsInteracting(target), Is.False);
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Move), Is.False);
        Assert.That(Vector3.Distance(Camera.main.transform.position, cameraPosition), Is.LessThan(0.01f));
        PlayModeTestUtilities.InvokePublicMethod(PlayModeTestUtilities.FindComponent("StoryProgressionManager"), "SetFlag", AvailabilityFlag, true);
        yield return null;
        yield return null;
        StringAssert.Contains("交谈", Hint);
        yield return Tap(Key.F);
        Assert.That(IsInteracting(target), Is.True);
    }
}
