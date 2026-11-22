using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class PotteryWorkshopTests
{
    private const string PotteryScene = "ChinaScene";
    private MonoBehaviour pottery, paint, kiln, result, scenes, saves;
    private string slot;
    private Mouse mouse;
    private InputSettings.BackgroundBehavior background;
    private InputSettings.EditorInputBehaviorInPlayMode editorInput;
    private T Field<T>(object o, string name) => PlayModeTestUtilities.GetPrivateField<T>(o, name);
    private T Value<T>(object o, string name) => PlayModeTestUtilities.GetProperty<T>(o, name);
    private void Call(object o, string method, params object[] args) => PlayModeTestUtilities.InvokePublicMethod(o, method, args);

    private IEnumerator Open(bool keepCrack)
    {
        yield return PlayModeTestUtilities.LoadFreshMainScene();
        saves = PlayModeTestUtilities.FindComponent("NPCGameStateManager");
        slot = "YuewangTower.PotteryTests." + Guid.NewGuid().ToString("N");
        PlayModeTestUtilities.SetPrivateField(saves, "saveKey", slot);
        var menu = PlayModeTestUtilities.FindComponent("MenuButtonManager");
        PlayModeTestUtilities.SetPrivateField(menu, "useTransition", false);
        Call(menu, "OnStartButtonClick");
        StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.POTTERY_CHOICE_MADE, true);
        StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.POTTERY_KEEP_CRACK, keepCrack);
        scenes = PlayModeTestUtilities.FindComponent("OptimizedSceneManager");
        Call(scenes, "LoadSubScene", PotteryScene);
        yield return PlayModeTestUtilities.WaitForCondition(() => Value<string>(scenes, "CurrentSubScene") == PotteryScene && !Value<bool>(scenes, "IsTransitioning"), 25, "制陶场景未就绪");
        yield return PlayModeTestUtilities.WaitForCondition(() => !Value<bool>(PlayModeTestUtilities.FindComponent("SceneTransitionManager"), "IsFading"), 5, "淡入未结束");
        pottery = PlayModeTestUtilities.FindComponent("China_CTR"); paint = PlayModeTestUtilities.FindComponent("Print_Button");
        kiln = PlayModeTestUtilities.FindComponent("Fire"); result = PlayModeTestUtilities.FindComponent("Compelete_End");
        background = InputSystem.settings.backgroundBehavior; editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        mouse = InputSystem.AddDevice<Mouse>();
    }

    [UnityTest]
    public IEnumerator KeptCrack_MouseSculptGlazeKilnRewardAndReturn()
    {
        yield return Open(true);
        var bones = Field<Transform[]>(pottery, "ListBones");
        var vessel = Field<SkinnedMeshRenderer>(pottery, "vessel");
        Assert.That(vessel.sharedMesh.vertexCount, Is.LessThan(5000));
        Assert.That(Value<bool>(pottery, "KeepCrack"), Is.True);
        Assert.That(bones.All(b => b.localScale.y == 1), Is.True);
        var block = new MaterialPropertyBlock(); vessel.GetPropertyBlock(block);
        Assert.That(block.GetFloat("_KeepCrack"), Is.EqualTo(1));
        Call(pottery, "BeginFire"); Call(pottery, "BeginGlaze"); Call(result, "OnEnd");
        Assert.That(Value<object>(pottery, "State").ToString(), Is.EqualTo("shape"));
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.CHINA_SCENE_COMPLETED), Is.False);
        InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(-100, -100), buttons = 1 });
        yield return new WaitForSeconds(.15f);
        Assert.That(Value<float>(pottery, "ShapeProgress"), Is.Zero);
        var ui = PlayModeTestUtilities.FindComponent("button_cmd");
        Vector2 buttonPoint = RectTransformUtility.WorldToScreenPoint(null, Field<Button>(ui, "shapedButton").transform.position);
        InputSystem.QueueStateEvent(mouse, new MouseState { position = buttonPoint, buttons = 1 });
        yield return new WaitForSeconds(.15f);
        InputSystem.QueueStateEvent(mouse, new MouseState()); yield return null;
        Assert.That(Value<float>(pottery, "ShapeProgress"), Is.Zero, "点击工序按钮不能同时塑形");
        Assert.That(Cursor.lockState, Is.EqualTo(CursorLockMode.None));
        var camera = Field<Camera>(pottery, "workCamera");
        float until = Time.time + 1.6f;
        while (Time.time < until)
        {
            Vector2 pointer = camera.WorldToScreenPoint(Vector3.Lerp(bones[4].position, bones[15].position, Mathf.PingPong(Time.time * 2, 1)));
            InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer, buttons = 1 });
            yield return null;

        }
        InputSystem.QueueStateEvent(mouse, new MouseState()); yield return null;
        Assert.That(Value<bool>(pottery, "CanGlaze"), Is.True, "真实鼠标输入没有塑形成型");
        Assert.That(bones.Any(b => b.localScale.x > 1.01f), Is.True);
        Assert.That(bones.All(b => b.localScale.y == 1 && b.localScale.x <= 1.1201f), Is.True);
        float priorRadius = bones[8].localScale.x;
        InputSystem.QueueStateEvent(mouse, new MouseState { position = camera.WorldToScreenPoint(bones[8].position), buttons = 2 });
        yield return new WaitForSeconds(.2f);
        InputSystem.QueueStateEvent(mouse, new MouseState()); yield return null;
        Assert.That(bones[8].localScale.x, Is.LessThan(priorRadius), "鼠标右键应收拢陶坯");
        Call(pottery, "BeginGlaze");
        Assert.That(Value<bool>(pottery, "CanFire"), Is.False);
        foreach (int index in new[] { 0, 1, 2 })
        {
            Field<Button[]>(paint, "choices")[index].onClick.Invoke();
            yield return new WaitForSeconds(.45f);
            vessel.GetPropertyBlock(block);
            Assert.That(block.GetFloat("_Glazed"), Is.EqualTo(1));
            Assert.That(vessel.sharedMaterial.shader.name, Is.EqualTo("YuewangTower/PotteryCeramic"));
        }
        Call(pottery, "BeginShape");
        Assert.That(Value<bool>(paint, "HasSelection"), Is.False);
        Call(pottery, "BeginGlaze"); Field<Button[]>(paint, "choices")[1].onClick.Invoke();
        Call(pottery, "BeginFire");
        Assert.That(Field<GameObject>(kiln, "kilnStage").activeSelf, Is.True);
        Assert.That(Vector3.Distance(pottery.transform.position, Field<Transform>(kiln, "kilnAnchor").position), Is.LessThan(.001f));
        var scales = bones.Select(b => b.localScale).ToArray();
        Call(pottery, "BeginShape"); Call(paint, "SelectGlaze", 2); Call(kiln, "OnFire");
        Assert.That(Value<int>(paint, "SelectedIndex"), Is.EqualTo(1));
        yield return new WaitForSeconds(.4f);
        Assert.That(Value<float>(kiln, "Progress"), Is.InRange(.01f, .3f), "重复烧制不能重启协程");
        CollectionAssert.AreEqual(scales, bones.Select(b => b.localScale).ToArray());
        yield return PlayModeTestUtilities.WaitForCondition(() => Field<GameObject>(result, "End").activeSelf, 10, "烧制未进入结算");
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.CHINA_SCENE_COMPLETED), Is.True);
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.POTTERY_CUTSCENE_PENDING), Is.True);
        Assert.That(Time.timeScale, Is.Zero);
        Assert.That(EventSystem.current.GetComponent<BaseInputModule>().enabled, Is.True);
        Assert.That(Field<Button>(result, "end_Button").interactable, Is.True);
        Field<Button>(result, "end_Button").onClick.Invoke();
        yield return PlayModeTestUtilities.WaitForCondition(() => Value<string>(scenes, "CurrentSubScene") == "" && !Value<bool>(scenes, "IsTransitioning"), 25, "结算按钮未返回主场景");
        Assert.That(Time.timeScale, Is.EqualTo(1));
        Assert.That(PlayerPrefs.GetString(slot), Does.Contain(StoryFlagKeys.CHINA_SCENE_COMPLETED));
    }

    [UnityTest]
    public IEnumerator NewCup_AbandonAndReenterResetsUnfinishedWork()
    {
        yield return Open(false);
        var block = new MaterialPropertyBlock(); Field<SkinnedMeshRenderer>(pottery, "vessel").GetPropertyBlock(block);
        Assert.That(block.GetFloat("_KeepCrack"), Is.Zero);
        Call(result, "OnEnd");
        Call(scenes, "ReturnToMainScene");
        yield return PlayModeTestUtilities.WaitForCondition(() => Value<string>(scenes, "CurrentSubScene") == "" && !Value<bool>(scenes, "IsTransitioning"), 25, "中途离开未成功");
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.CHINA_SCENE_COMPLETED), Is.False);
        Call(scenes, "LoadSubScene", PotteryScene);
        yield return PlayModeTestUtilities.WaitForCondition(() => Value<string>(scenes, "CurrentSubScene") == PotteryScene && !Value<bool>(scenes, "IsTransitioning"), 25, "重进失败");
        pottery = PlayModeTestUtilities.FindComponent("China_CTR");
        Assert.That(Value<object>(pottery, "State").ToString(), Is.EqualTo("shape"));
        Assert.That(Value<float>(pottery, "ShapeProgress"), Is.Zero);
        yield return PlayModeTestUtilities.CompletePottery();
        result = PlayModeTestUtilities.FindComponent("Compelete_End");
        Field<Button>(result, "retryButton").onClick.Invoke();
        yield return PlayModeTestUtilities.WaitForCondition(() => !Value<bool>(scenes, "IsTransitioning") && PlayModeTestUtilities.FindComponent("China_CTR") != pottery, 25, "再制一盏未重新加载");
        pottery = PlayModeTestUtilities.FindComponent("China_CTR");
        Assert.That(Value<float>(pottery, "ShapeProgress"), Is.Zero);
        Assert.That(Time.timeScale, Is.EqualTo(1));
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.CHINA_SCENE_COMPLETED), Is.True, "重玩不撤回已完成剧情");
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (mouse != null) InputSystem.RemoveDevice(mouse);
        InputSystem.settings.backgroundBehavior = background;
        InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
        if (saves != null) UnityEngine.Object.Destroy(saves.gameObject);
        yield return null;
        if (slot != null) { PlayerPrefs.DeleteKey(slot); PlayerPrefs.Save(); }
        Time.timeScale = 1; PlayerControlGate.Reset();
    }
}
