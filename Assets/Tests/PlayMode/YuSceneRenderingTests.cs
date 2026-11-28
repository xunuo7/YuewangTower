using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class YuSceneRenderingTests
{
    private MonoBehaviour saves;
    private string slot;

    [UnityTest]
    public IEnumerator RidingUsesHistoricalRenderingAndRestoresMainAfterReloadAndReturn()
    {
        yield return PlayModeTestUtilities.LoadFreshMainScene();
        saves = PlayModeTestUtilities.FindComponent("NPCGameStateManager");
        slot = "YuewangTower.YuRenderingTests." + Guid.NewGuid().ToString("N");
        PlayModeTestUtilities.SetPrivateField(saves, "saveKey", slot);
        var menu = PlayModeTestUtilities.FindComponent("MenuButtonManager");
        PlayModeTestUtilities.SetPrivateField(menu, "useTransition", false);
        PlayModeTestUtilities.InvokePublicMethod(menu, "OnStartButtonClick");
        PlayerRigService.Active.Root.GetComponent<Rigidbody>().constraints = RigidbodyConstraints.FreezeAll;
        yield return new WaitForSecondsRealtime(.5f);
        var mainCamera = PlayerRigService.Active.ViewCamera;
        var sky = RenderSettings.skybox;
        bool fog = RenderSettings.fog;
        Capture(mainCamera, "main-before-yu");
        var manager = PlayModeTestUtilities.FindComponent("OptimizedSceneManager");
        PlayModeTestUtilities.SetPrivateField(manager, "useSceneTransition", false);
        PlayModeTestUtilities.SetPrivateField(manager, "showLoadingScreen", false);
        PlayModeTestUtilities.SetPrivateField(manager, "minLoadDelay", 0f);
        var originalPipeline = QualitySettings.renderPipeline;
        var mainLights = SceneManager.GetSceneByName(SceneNames.MAIN).GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Light>(true)).ToArray();
        bool[] enabled = mainLights.Select(light => light.enabled).ToArray();
        Assert.That(mainLights.Any(light => light.enabled && light.gameObject.activeInHierarchy), Is.True);
        Assert.That(Application.targetFrameRate, Is.EqualTo(60));
        PlayModeTestUtilities.InvokePublicMethod(manager, "LoadSubScene", SceneNames.YU);
        yield return PlayModeTestUtilities.WaitForCondition(
            () => SceneManager.GetSceneByName(SceneNames.YU).isLoaded &&
                  !PlayModeTestUtilities.GetProperty<bool>(manager, "IsTransitioning"), 60, "御马场景加载超时");
        for (int pass = 0; pass < 2; pass++)
        {
            Assert.That(QualitySettings.renderPipeline.name, Is.EqualTo("YuScene_4ca6250_RenderPipeline"));
            var pipeline = QualitySettings.renderPipeline;
            var type = pipeline.GetType();
            Assert.That((float)type.GetProperty("renderScale").GetValue(pipeline), Is.EqualTo(1));
            Assert.That((int)type.GetProperty("msaaSampleCount").GetValue(pipeline), Is.EqualTo(1));
            Assert.That((int)type.GetProperty("shadowCascadeCount").GetValue(pipeline), Is.EqualTo(1));
            Assert.That(mainLights.Where(light => light.gameObject.activeInHierarchy).All(light => !light.enabled), Is.True);
            var scene = SceneManager.GetSceneByName(SceneNames.YU);
            var lights = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Light>()).ToArray();
            Assert.That(lights.Any(light => light.enabled && light.type == LightType.Directional), Is.True);
            var camera = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Camera>()).First(c => c.enabled);
            var data = camera.GetComponents<MonoBehaviour>().Single(c => c.GetType().Name == "UniversalAdditionalCameraData");
            Assert.That((bool)data.GetType().GetProperty("renderPostProcessing").GetValue(data), Is.False);
            Assert.That(RenderSettings.fog, Is.False);
            yield return null;
            yield return null;
            if (pass == 0)
            {
                Capture(camera, "yu-restored");
            }
            if (pass == 0)
            {
                PlayModeTestUtilities.InvokePublicMethod(manager, "ReloadCurrentSubScene");
                yield return PlayModeTestUtilities.WaitForCondition(
                    () => !PlayModeTestUtilities.GetProperty<bool>(manager, "IsTransitioning"), 60, "御马重载超时");
            }
        }
        PlayModeTestUtilities.InvokePublicMethod(manager, "ReturnToMainScene");
        yield return PlayModeTestUtilities.WaitForCondition(
            () => !SceneManager.GetSceneByName(SceneNames.YU).isLoaded &&
                  !PlayModeTestUtilities.GetProperty<bool>(manager, "IsTransitioning"), 60, "返回主场景超时");
        Assert.That(QualitySettings.renderPipeline, Is.SameAs(originalPipeline));
        Assert.That(mainLights.Select(light => light.enabled).ToArray(), Is.EqualTo(enabled));
        Assert.That(RenderSettings.skybox, Is.SameAs(sky));
        Assert.That(RenderSettings.fog, Is.EqualTo(fog));
        Assert.That(Application.targetFrameRate, Is.EqualTo(60));
        yield return new WaitForSecondsRealtime(.5f);
        Capture(mainCamera, "main-after-yu");
        Debug.Log("YU_HISTORICAL_RENDER_OK 4ca6250 Forward scale1 MSAA1 cascade1 noPostProcessing reload-return-light-and-pipeline-restored FPS60");
    }

    private static void Capture(Camera camera, string name)
    {
        string directory = Environment.GetEnvironmentVariable("YUEWANG_YU_ARTIFACTS");
        if (string.IsNullOrEmpty(directory)) return;
        var rt = RenderTexture.GetTemporary(1280, 720, 24);
        RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = rt });
        var previous = RenderTexture.active;
        RenderTexture.active = rt;
        var picture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); picture.Apply();
        RenderTexture.active = previous;
        File.WriteAllBytes(Path.Combine(directory, name + ".png"), picture.EncodeToPNG());
        UnityEngine.Object.Destroy(picture); RenderTexture.ReleaseTemporary(rt);
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (saves != null) UnityEngine.Object.Destroy(saves.gameObject);
        yield return null;
        if (slot != null) { PlayerPrefs.DeleteKey(slot); PlayerPrefs.Save(); }
        Time.timeScale = 1; PlayerControlGate.Reset();
    }
}
