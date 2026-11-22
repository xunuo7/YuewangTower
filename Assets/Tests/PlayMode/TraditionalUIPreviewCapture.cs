using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public class TraditionalUIPreviewCapture
{
    private const string Folder="C:/Users/20586/.codex/previews/ui-rework-20261122";
    private MonoBehaviour saves;
    private string slot;
    private Keyboard keyboard;
    private InputSettings.BackgroundBehavior background;
    private InputSettings.EditorInputBehaviorInPlayMode editorInput;
    private T Field<T>(object o,string name)=>PlayModeTestUtilities.GetPrivateField<T>(o,name);
    private T Value<T>(object o,string name)=>PlayModeTestUtilities.GetProperty<T>(o,name);
    private void Call(object o,string method,params object[] args)=>PlayModeTestUtilities.InvokePublicMethod(o,method,args);
    private IEnumerator Wait(Func<bool> check,string message)=>PlayModeTestUtilities.WaitForCondition(check,25,message);
    [UnityTest]
    public IEnumerator RecordAndClickRuntimeUI()
    {
        Directory.CreateDirectory(Folder);
        yield return PlayModeTestUtilities.LoadFreshMainScene();
        saves=PlayModeTestUtilities.FindComponent("NPCGameStateManager");slot="YuewangTower.UIReview."+Guid.NewGuid().ToString("N");PlayModeTestUtilities.SetPrivateField(saves,"saveKey",slot);
        var menu=PlayModeTestUtilities.FindComponent("MenuButtonManager");PlayModeTestUtilities.SetPrivateField(menu,"useTransition",false);Call(menu,"OnStartButtonClick");
        var rig=PlayerRigService.Active;rig.Root.GetComponent<Rigidbody>().constraints=RigidbodyConstraints.FreezeAll;rig.SetPose(new Vector3(550,11.25f,493),Quaternion.identity);
        yield return new WaitForSeconds(.4f);Capture("01-quest.jpg",rig.ViewCamera);
        var story=StoryProgressionManager.Instance;story.SetFlag(StoryFlagKeys.YU_SCENE_COMPLETED,true);story.SetFlag(StoryFlagKeys.CHINA_SCENE_COMPLETED,true);story.SetFlag(StoryFlagKeys.FIRST_INSCRIPTION_RESTORED,true);
        var inventory=PlayModeTestUtilities.FindComponent("InventoryMenu");var reward=Field<RectTransform>(inventory,"rewardOverlay");
        yield return Wait(()=>reward.gameObject.activeInHierarchy,"道具提示未出现");Capture("02-reward.jpg",rig.ViewCamera);
        for(int i=0;i<12;i++)
        {
            if(reward.gameObject.activeSelf)reward.Find("Backdrop/ItemReward/Paper/Collect").GetComponent<Button>().onClick.Invoke();
            yield return null;
        }
        background=InputSystem.settings.backgroundBehavior;editorInput=InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        keyboard=InputSystem.AddDevice<Keyboard>();InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.B));yield return null;InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
        Assert.That(Value<bool>(inventory,"IsOpen"),Is.True,"B 没有打开行囊");Capture("03-inventory.jpg",rig.ViewCamera);
        var overlay=Field<RectTransform>(inventory,"overlay");var surface=overlay.Find("Backdrop/Inventory/Surface");surface.Find("任务物品").GetComponent<Button>().onClick.Invoke();yield return null;
        Capture("04-inventory-task.jpg",rig.ViewCamera);surface.Find("Close").GetComponent<Button>().onClick.Invoke();Assert.That(Value<bool>(inventory,"IsOpen"),Is.False);
        var boss=PlayModeTestUtilities.FindComponent("MoYanBossController");story.SetFlag(StoryFlagKeys.TOWER_STORY_COMPLETED,true);rig.SetPose(Field<Transform>(boss,"playerSpawn").position,Quaternion.identity);
        yield return Wait(()=>Value<bool>(boss,"IsCinematic"),"未触发战斗出场");Call(boss,"SkipCinematic");yield return new WaitForSeconds(.7f);Capture("05-battle-hud.jpg",rig.ViewCamera);
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.C));yield return null;yield return new WaitForSecondsRealtime(.7f);Capture("06-brush-guide.jpg",rig.ViewCamera);
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return new WaitForSecondsRealtime(.4f);Call(boss,"LeaveBattle");story.SetFlag(StoryFlagKeys.TOWER_STORY_COMPLETED,false);
        var scenes=PlayModeTestUtilities.FindComponent("OptimizedSceneManager");story.SetFlag(StoryFlagKeys.POTTERY_KEEP_CRACK,true);Call(scenes,"LoadSubScene","ChinaScene");
        yield return Wait(()=>Value<string>(scenes,"CurrentSubScene")=="ChinaScene"&&!Value<bool>(scenes,"IsTransitioning"),"制陶未加载");yield return new WaitForSeconds(1.2f);
        var pottery=PlayModeTestUtilities.FindComponent("China_CTR");var camera=Field<Camera>(pottery,"workCamera");Capture("07-pottery-shape.jpg",camera);
        var bones=Field<Transform[]>(pottery,"ListBones");for(int i=0;i<10;i++)Call(pottery,"ShapeAt",(Vector2)camera.WorldToScreenPoint(bones[4+i].position),i%2==0?1f:-1f,.2f);
        Call(pottery,"BeginGlaze");Field<Button[]>(PlayModeTestUtilities.FindComponent("Print_Button"),"choices")[1].onClick.Invoke();yield return new WaitForSeconds(.5f);Capture("08-pottery-glaze.jpg",camera);
        Call(pottery,"BeginFire");yield return new WaitForSeconds(3.5f);Capture("09-pottery-kiln.jpg",camera);
        var end=PlayModeTestUtilities.FindComponent("Compelete_End");yield return Wait(()=>Field<GameObject>(end,"End").activeSelf,"制陶未结算");Capture("10-pottery-result.jpg",camera);
        Debug.Log("TRADITIONAL_UI_PREVIEW_OK "+Folder);
    }
    private void Capture(string filename, Camera camera)
    {
        var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
        var oldCameras = canvases.Select(c => c.worldCamera).ToArray();
        var oldDistances = canvases.Select(c => c.planeDistance).ToArray();
        var uiObjects = canvases.SelectMany(c => c.GetComponentsInChildren<Transform>(true)).Distinct().ToArray();
        var oldLayers = uiObjects.Select(t => t.gameObject.layer).ToArray();
        foreach (var t in uiObjects) t.gameObject.layer = 5;
        var oldTarget = camera.targetTexture;
        var oldActive = RenderTexture.active;
        var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
        rt.Create();
        camera.targetTexture = rt;
        foreach (var canvas in canvases)
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = .35f;
        }
        Canvas.ForceUpdateCanvases();
        RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = rt });
        RenderTexture.active = rt;
        var texture = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        texture.Apply();
        File.WriteAllBytes(Path.Combine(Folder, filename), texture.EncodeToJPG(88));
        for (int i = 0; i < canvases.Length; i++)
        {
            canvases[i].renderMode = RenderMode.ScreenSpaceOverlay;
            canvases[i].worldCamera = oldCameras[i];
            canvases[i].planeDistance = oldDistances[i];
        }
        for (int i = 0; i < uiObjects.Length; i++) uiObjects[i].gameObject.layer = oldLayers[i];
        camera.targetTexture = oldTarget;
        RenderTexture.active = oldActive;
        rt.Release();
        Object.Destroy(rt);
        Object.Destroy(texture);
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if(keyboard!=null)InputSystem.RemoveDevice(keyboard);
        InputSystem.settings.backgroundBehavior=background;InputSystem.settings.editorInputBehaviorInPlayMode=editorInput;
        if(saves!=null)Object.Destroy(saves.gameObject);yield return null;
        if(slot!=null){PlayerPrefs.DeleteKey(slot);PlayerPrefs.Save();}
        Time.timeScale=1;PlayerControlGate.Reset();
    }
}
