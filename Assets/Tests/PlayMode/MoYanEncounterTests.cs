using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using YuewangTower.Input;
using Object = UnityEngine.Object;

public class MoYanEncounterTests
{
    private MonoBehaviour boss, saves, brush, handler;
    private PlayerHealth player;
    private string slot;
    private Keyboard keyboard;
    private InputSettings.BackgroundBehavior background;
    private InputSettings.EditorInputBehaviorInPlayMode editorInput;
    private T Field<T>(string name) => PlayModeTestUtilities.GetPrivateField<T>(boss, name);
    private T Value<T>(string name) => PlayModeTestUtilities.GetProperty<T>(boss, name);
    private string Stage => Field<object>("stage").ToString();
    private void Click(string path)
    {
        Assert.That(EventSystem.current.GetComponent<BaseInputModule>().enabled, Is.True, "演出按钮必须保留 UI 输入");
        var hud = PlayModeTestUtilities.FindComponent("MoYanBossHUD");
        PlayModeTestUtilities.GetPrivateField<RectTransform>(hud, "overlay").Find(path).GetComponent<Button>().onClick.Invoke();
    }
    private IEnumerator Wait(Func<bool> condition, string message, float timeout = 16) => PlayModeTestUtilities.WaitForCondition(condition, timeout, message);

    [UnityTest]
    public IEnumerator MainSceneEncounter_FreezeSkillsDefeatRetryVictoryAndContinue()
    {
        yield return PlayModeTestUtilities.LoadFreshMainScene();
        boss = PlayModeTestUtilities.FindComponent("MoYanBossController");
        saves = PlayModeTestUtilities.FindComponent("NPCGameStateManager");
        Assert.That(boss, Is.Not.Null, "正式 MainScene 缺少战斗根");
        slot = "YuewangTower.MoYanTests." + Guid.NewGuid().ToString("N");
        PlayModeTestUtilities.SetPrivateField(saves, "saveKey", slot);
        var menu = PlayModeTestUtilities.FindComponent("MenuButtonManager");
        PlayModeTestUtilities.SetPrivateField(menu, "useTransition", false);
        PlayModeTestUtilities.InvokePublicMethod(menu, "OnStartButtonClick");
        player = PlayerRigService.Active.Root.GetComponent<PlayerHealth>();
        PlayerRigService.Active.Root.GetComponent<Rigidbody>().constraints = RigidbodyConstraints.FreezeAll;
        brush = PlayModeTestUtilities.FindComponent("BrushGameManager");
        handler = PlayModeTestUtilities.FindComponent("BrushGestureHandler");
        Assert.That(Value<bool>("IsEncounterRunning"), Is.False);
        // 关卡集成夹具从祈雨已结束的合法检查点进入；不直接调用 BOSS 初始化。
        StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.TOWER_STORY_COMPLETED, true);
        PlayerRigService.Active.SetPose(Field<Transform>("playerSpawn").position, Quaternion.identity);
        yield return Wait(() => Stage == "Entrance", "剧情结束后没有自动接入战斗");
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Draw), Is.True);
        Click("Skip");
        yield return null;
        Assert.That(Value<int>("Health"), Is.EqualTo(300));
        Assert.That(player.Current, Is.EqualTo(100));
        Assert.That(PlayerControlGate.IsBlocked(PlayerControlChannel.Draw), Is.False);
        var body = Field<BrushCombatTarget>("bodyTarget");
        var shakeType = Type.GetType("CameraShake, Assembly-CSharp", true);
        bool damageShook = false, hitShook = false;
        Action damaged = () => damageShook = (bool)shakeType.GetMethod("IsShaking").Invoke(null, new object[] { PlayerRigService.Active.ViewCamera });
        UnityEngine.Events.UnityAction<BrushTechnique, Vector3> hitFeedback = (technique, point) =>
            hitShook = (bool)shakeType.GetMethod("IsShaking").Invoke(null, new object[] { PlayerRigService.Active.ViewCamera });
        player.Damaged += damaged;
        body.onHit.AddListener(hitFeedback);
        Assert.That(body.ReceiveHit(BrushTechnique.Slash, Field<Transform>("actorRoot").position), Is.False, "闭壳阶段应免疫");
        yield return Wait(() => Field<Transform>("attacksRoot").childCount > 0, "墨弹未生成");

        Assert.That(GameInput.DrawMode.bindings[0].effectivePath, Is.EqualTo("<Keyboard>/c"));
        background = InputSystem.settings.backgroundBehavior;
        editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        keyboard = InputSystem.AddDevice<Keyboard>();
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.C));
        yield return null;
        yield return Wait(() => (bool)brush.GetType().GetProperty("IsDrawing").GetValue(null), "C 未进入画境");
        yield return Wait(() => PlayModeTestUtilities.GetPrivateField<bool>(handler, "sessionActive"), "画境快照未就绪");
        var actor = Field<Transform>("actorRoot");
        var animator = Field<Animator>("actorAnimator");
        var bone = animator.GetComponentInChildren<SkinnedMeshRenderer>().bones[3];
        var projectile = Field<Transform>("attacksRoot").GetChild(0);
        Vector3 actorPosition = actor.position, bonePosition = bone.position, projectilePosition = projectile.position;
        Quaternion rotation = bone.rotation;
        float normalized = animator.GetCurrentAnimatorStateInfo(0).normalizedTime, remaining = Field<float>("remaining");
        int hp = player.Current;
        Assert.That(player.ReceiveDamage(15), Is.False);
        var hints = PlayModeTestUtilities.GetPrivateField<RectTransform>(brush, "skillHints");
        Assert.That(hints.gameObject.activeInHierarchy, Is.True);
        yield return new WaitForSecondsRealtime(2);
        Assert.That(actor.position, Is.EqualTo(actorPosition));
        Assert.That(bone.position, Is.EqualTo(bonePosition));
        Assert.That(bone.rotation, Is.EqualTo(rotation));
        Assert.That(projectile.position, Is.EqualTo(projectilePosition));
        Assert.That(animator.GetCurrentAnimatorStateInfo(0).normalizedTime, Is.EqualTo(normalized));
        Assert.That(Field<float>("remaining"), Is.EqualTo(remaining));
        Assert.That(player.Current, Is.EqualTo(hp));
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null;
        Assert.That(Time.timeScale, Is.EqualTo(1));
        Assert.That(hints.gameObject.activeSelf, Is.False);
        yield return new WaitForSeconds(.25f);
        Assert.That(projectile.position, Is.Not.EqualTo(projectilePosition));
        yield return Wait(() => player.Current == 85, "墨弹应实际命中并造成 15 点伤害", 5);
        player.Damaged -= damaged;
        Assert.That(damageShook, Is.True, "受伤时没有对主场景相机震屏");

        yield return Wait(() => body.vulnerable, "反击窗口未打开");
        yield return DrawBody(false);
        Assert.That(Value<int>("Health"), Is.EqualTo(285), "实际线条经识别派发应造成一次一闪伤害");
        body.onHit.RemoveListener(hitFeedback);
        Assert.That(hitShook, Is.True, "一闪命中时没有震屏反馈");
        var follow = PlayModeTestUtilities.FindComponent("PlayerCameraController");
        follow.GetType().GetProperty("IsFirstPerson").SetValue(follow, true);
        PlayModeTestUtilities.InvokePublicMethod(follow, "RestoreGameplayView");
        yield return DrawBody(true);
        Assert.That(Value<int>("Health"), Is.EqualTo(260), "实际圆形经识别派发应造成一次墨爆伤害");
        while (Value<int>("Health") > 150) body.ReceiveHit(BrushTechnique.Slash, actor.position);
        Assert.That(Value<bool>("IsSecondPhase"), Is.True);
        yield return Wait(() => Stage == "Dive", "未执行俯冲");
        int beforeDive = player.Current;
        yield return Wait(() => Stage == "Recovery", "俯冲未恢复");
        Assert.That(player.Current, Is.EqualTo(beforeDive - 25), "一次俯冲只应扣除 25 点气血");
        yield return Wait(() => Stage == "WeakPoint", "第二阶段未开放复笔", 30);
        var repair = Field<BrushRepairTarget>("repairTarget");
        Assert.That(repair.HitTarget.ReceiveHit(BrushTechnique.Bomb, repair.transform.position), Is.False);
        int beforeRepair = Value<int>("Health");
        Assert.That(player.ReceiveDamage(15), Is.True);
        int beforeHealing = player.Current;
        yield return DrawRepair(repair);
        Assert.That(Value<int>("Health"), Is.EqualTo(beforeRepair - 35));
        Assert.That(Stage, Is.EqualTo("Hit"));
        Assert.That(player.Current, Is.EqualTo(Mathf.Min(player.Maximum, beforeHealing + 15)));
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.BRUSH_REPAIR_USED), Is.True);

        yield return new WaitForSeconds(3.05f);
        Assert.That(Stage, Is.EqualTo("Orbit"), "同一次攻击的复笔窗口不能反复开启");
        int beforePool = player.Current;
        yield return Wait(() => player.Current < beforePool, "第二阶段墨池未生效");
        Assert.That(player.Current, Is.EqualTo(beforePool - 10));
        PlayerRigService.Active.Root.position += Vector3.right * 4;
        yield return new WaitForSeconds(1.05f);
        Assert.That(player.Current, Is.EqualTo(beforePool - 10), "离开墨池后不应持续受伤");
        Assert.That(player.ReceiveDamage(100), Is.True);
        yield return new WaitForSeconds(1.6f);
        Assert.That(Stage, Is.EqualTo("Defeat"));
        Assert.That(Value<bool>("ResultReady"), Is.True);
        Assert.That(Field<Transform>("attacksRoot").childCount, Is.Zero);
        Assert.That(player.ReceiveDamage(1), Is.False);
        Click("Result/Primary");
        Assert.That(Stage, Is.EqualTo("Entrance"));
        Assert.That(player.Current, Is.EqualTo(100));
        Assert.That(Value<int>("Health"), Is.EqualTo(300));
        Click("Skip");
        Vector3 safePosition = Field<Transform>("playerSpawn").position;
        PlayerRigService.Active.Root.position += Vector3.right * 4;
        PlayModeTestUtilities.InvokePublicMethod(saves, "CaptureCheckpoint");
        PlayModeTestUtilities.InvokePublicMethod(saves, "SaveNow");
        PlayModeTestUtilities.InvokePublicMethod(saves, "ContinueGame");
        Assert.That(Vector3.Distance(PlayerRigService.Active.Root.position, safePosition), Is.LessThan(.1f), "战斗存档应回到战前检查点");
        yield return Wait(() => Stage == "Entrance", "继续战斗存档应重新入场");
        Assert.That(player.Current, Is.EqualTo(100));
        Click("Skip");
        yield return Wait(() => body.vulnerable, "重试后无反击窗口");
        while (Value<int>("Health") > 0) body.ReceiveHit(BrushTechnique.Bomb, actor.position);
        Assert.That(Stage, Is.EqualTo("Victory"));
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.MOYAN_DEFEATED), Is.True);
        Assert.That(player.IsInCombat, Is.False);
        Assert.That(body.ReceiveHit(BrushTechnique.Slash, actor.position), Is.False);
        var inventory = PlayModeTestUtilities.FindComponent("InventoryMenu");
        var reward = PlayModeTestUtilities.GetPrivateField<RectTransform>(inventory, "rewardOverlay");
        yield return null;
        Assert.That(reward.gameObject.activeSelf, Is.False, "通关演出期间奖励应延后");
        Click("Skip");
        yield return null;
        Click("Result/Primary");
        yield return null;
        Assert.That(Value<bool>("IsEncounterRunning"), Is.False);
        Assert.That(reward.gameObject.activeInHierarchy, Is.True);
        PlayModeTestUtilities.InvokePublicMethod(saves, "ContinueGame");
        yield return null;
        Assert.That(reward.gameObject.activeSelf, Is.False);
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.MOYAN_DEFEATED), Is.True);
        Assert.That(actor.gameObject.activeSelf, Is.False);
        Assert.That(Value<bool>("IsEncounterRunning"), Is.False);
        PlayModeTestUtilities.InvokePublicMethod(menu, "ReturnToMenu");
        Assert.That(PlayModeTestUtilities.GetProperty<bool>(PlayModeTestUtilities.FindComponent("GameFlowManager"), "IsGameActive"), Is.False);
        PlayModeTestUtilities.InvokePublicMethod(menu, "OnStartButtonClick");
        yield return null;
        Assert.That(PlayModeTestUtilities.GetProperty<bool>(PlayModeTestUtilities.FindComponent("GameFlowManager"), "IsGameActive"), Is.True);
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.MOYAN_DEFEATED), Is.True);
        PlayModeTestUtilities.InvokePublicMethod(saves, "StartNewGame");
        yield return null;
        Assert.That(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.MOYAN_DEFEATED), Is.False);
        Assert.That(Value<bool>("IsEncounterRunning"), Is.False);
        Debug.Log("MOYAN_ENCOUNTER_OK auto-entry C-freeze bone-animation-projectile-timer real-line-circle-repair defeat-retry victory-reward-save-continue");
    }

    private IEnumerator BeginDrawing()
    {
        PlayModeTestUtilities.InvokePublicMethod(brush, "EnterDrawMode");
        yield return Wait(() => PlayModeTestUtilities.GetPrivateField<bool>(handler, "sessionActive"), "笔业会话未开始");
    }

    private Vector3 PaperPoint(Vector2 viewport)
    {
        var surface = (Transform)handler.GetType().GetField("drawingSurface").GetValue(handler);
        var bounds = surface.GetComponent<MeshFilter>().sharedMesh.bounds;
        return surface.TransformPoint(new Vector3(bounds.max.x - viewport.x * bounds.size.x, 0, bounds.max.z - viewport.y * bounds.size.z));
    }

    private IEnumerator DrawBody(bool circle)
    {
        yield return BeginDrawing();
        var capture = PlayModeTestUtilities.GetPrivateField<Camera>(brush, "snapshotCamera");
        var actor = Field<Transform>("actorRoot");
        var colliders = actor.GetComponentsInChildren<CapsuleCollider>();
        Vector2 center = default;
        bool found = false;
        Physics.SyncTransforms();
        foreach (var collider in colliders.OrderBy(c => Vector3.Distance(c.bounds.center, capture.transform.position)))
        {
            Vector3 v = capture.WorldToViewportPoint(collider.bounds.center);
            if (v.z <= 0 || v.x < .15f || v.x > .85f || v.y < .15f || v.y > .85f) continue;
            if (!Physics.Raycast(capture.ViewportPointToRay(v), out var hit, 15, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                !hit.transform.IsChildOf(actor)) continue;
            center = v; found = true; break;
        }
        Assert.That(found, Is.True, "玩家画境内没有可命中的墨魇身体");
        for (int i = 0; i <= 64; i++)
        {
            float t = i / 64f;
            Vector2 p = circle ? center + new Vector2(Mathf.Cos(t * Mathf.PI * 2) * .018f, Mathf.Sin(t * Mathf.PI * 2) * .032f) :
                center + Vector2.right * Mathf.Lerp(-.04f, .04f, t);
            PlayModeTestUtilities.InvokePublicMethod(handler, i == 0 ? "BeginStroke" : "AppendPoint", PaperPoint(p));
        }
        PlayModeTestUtilities.InvokePublicMethod(handler, "EndStroke");
        PlayModeTestUtilities.InvokePublicMethod(brush, "ExitDrawModeAndRecognize");
        yield return null;
    }

    private IEnumerator DrawRepair(BrushRepairTarget target)
    {
        yield return BeginDrawing();
        var capture = PlayModeTestUtilities.GetPrivateField<Camera>(brush, "snapshotCamera");
        for (int i = 0; i <= 20; i++)
            PlayModeTestUtilities.InvokePublicMethod(handler, i == 0 ? "BeginStroke" : "AppendPoint",
                PaperPoint(capture.WorldToViewportPoint(Vector3.Lerp(target.WorldStart, target.WorldEnd, i / 20f))));
        PlayModeTestUtilities.InvokePublicMethod(handler, "EndStroke");
        PlayModeTestUtilities.InvokePublicMethod(brush, "ExitDrawModeAndRecognize");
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
        foreach (string type in new[] { "MoYanBossController", "InventoryMenu", "StoryObjectivePanel" })
        {
            var component = PlayModeTestUtilities.FindComponent(type);
            if (component != null) Object.Destroy(type == "MoYanBossController" ? component.gameObject : component);
        }
        if (saves != null) Object.Destroy(saves.gameObject);
        yield return null;
        if (slot != null) { PlayerPrefs.DeleteKey(slot); PlayerPrefs.Save(); }
        Time.timeScale = 1;
        PlayerControlGate.Reset();
    }
}
