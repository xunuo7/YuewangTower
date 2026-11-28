using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class TourWeatherTransitionTests
{
    private const string ArtifactEnvironment = "YUEWANG_WEATHER_ARTIFACTS";
    private MonoBehaviour saves;
    private string slot;

    [UnityTest]
    public IEnumerator DefeatedFlagChangesPavingAndTerrainPixelsAndNewGameRestoresStorm()
    {
        yield return PlayModeTestUtilities.LoadFreshMainScene();
        saves = PlayModeTestUtilities.FindComponent("NPCGameStateManager");
        slot = "YuewangTower.WeatherTests." + Guid.NewGuid().ToString("N");
        PlayModeTestUtilities.SetPrivateField(saves, "saveKey", slot);
        var menu = PlayModeTestUtilities.FindComponent("MenuButtonManager");
        PlayModeTestUtilities.SetPrivateField(menu, "useTransition", false);
        PlayModeTestUtilities.InvokePublicMethod(menu, "OnStartButtonClick");
        PlayerRigService.Active.Root.GetComponent<Rigidbody>().constraints = RigidbodyConstraints.FreezeAll;
        var weather = PlayModeTestUtilities.FindComponent("TourWeatherTransition");
        var type = weather.GetType();
        var terrain = (Terrain)type.GetField("terrain").GetValue(weather);
        var surfaces = (Array)type.GetField("surfaces").GetValue(weather);
        Renderer paving = null;
        Material[] clearPaving = null;
        foreach (object surface in surfaces)
        {
            var renderer = (Renderer)surface.GetType().GetField("target").GetValue(surface);
            if (renderer.name != "楼前广场") continue;
            paving = renderer;
            clearPaving = (Material[])surface.GetType().GetField("clearMaterials").GetValue(surface);
        }
        Assert.That(paving, Is.Not.Null);
        Assert.That(paving.GetComponent<MeshFilter>().sharedMesh.HasVertexAttribute(VertexAttribute.TexCoord0),
            Is.True, "打包剔除了晴天石板材质需要的 UV，切换后只能显示纯色");
        var stormPaving = paving.sharedMaterial;
        var stormData = terrain.terrainData;
        var clearLayers = (TerrainLayer[])type.GetField("clearTerrainLayers").GetValue(weather);
        int lawnIndex = Array.FindIndex(clearLayers, l => l.name == "舆图青苔园地");
        Assert.That(lawnIndex, Is.GreaterThanOrEqualTo(0));
        var stormLawn = stormData.terrainLayers[lawnIndex].diffuseTexture;
        Assert.That(clearLayers[lawnIndex].diffuseTexture, Is.Not.SameAs(stormLawn));
        Vector3 pavingPoint = paving.bounds.center;
        Vector3 desiredGrass = pavingPoint + Vector3.right * (paving.bounds.extents.x + 8);
        float[,,] alpha = stormData.GetAlphamaps(0, 0, stormData.alphamapWidth, stormData.alphamapHeight);
        float best = float.PositiveInfinity;
        Vector3 grassPoint = default;
        for (int z = 0; z < stormData.alphamapHeight; z += 2)
        for (int x = 0; x < stormData.alphamapWidth; x += 2)
        {
            if (alpha[z, x, lawnIndex] < .6f) continue;
            var point = terrain.transform.position + new Vector3(x * stormData.size.x / stormData.alphamapWidth, 0, z * stormData.size.z / stormData.alphamapHeight);
            float distance = new Vector2(point.x - desiredGrass.x, point.z - desiredGrass.z).sqrMagnitude;
            if (distance >= best) continue;
            point.y = terrain.SampleHeight(point) + terrain.transform.position.y;
            best = distance; grassPoint = point;
        }
        Assert.That(best, Is.LessThan(float.PositiveInfinity));
        Debug.Log($"WEATHER_PROBE platform={Application.platform} staticPaving={paving.isPartOfStaticBatch} paving={pavingPoint} grass={grassPoint} shader={stormPaving.shader.name} clearShader={clearPaving[0].shader.name}");
        var beforePaving = Capture(pavingPoint, "paving-storm");
        var beforeGrass = Capture(grassPoint, "grass-storm", 1 << terrain.gameObject.layer);
        StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.MOYAN_DEFEATED, true);
        yield return null;
        Assert.That(PlayModeTestUtilities.GetProperty<float>(weather, "Restoration"), Is.EqualTo(1));
        Assert.That(paving.sharedMaterial, Is.SameAs(clearPaving[0]));
        Assert.That(terrain.terrainData.terrainLayers[lawnIndex].diffuseTexture, Is.SameAs(clearLayers[lawnIndex].diffuseTexture));
        Assert.That(terrain.GetComponent<TerrainCollider>().terrainData, Is.SameAs(terrain.terrainData));
        var afterPaving = Capture(pavingPoint, "paving-clear");
        var afterGrass = Capture(grassPoint, "grass-clear", 1 << terrain.gameObject.layer);
        float Difference(Color32[] a, Color32[] b) => a.Zip(b, (x, y) => (Mathf.Abs(x.r - y.r) + Mathf.Abs(x.g - y.g) + Mathf.Abs(x.b - y.b)) / (3f * 255)).Average();
        float pavingDifference = Difference(beforePaving, afterPaving), grassDifference = Difference(beforeGrass, afterGrass);
        Debug.Log($"WEATHER_PIXEL_DIFFERENCE paving={pavingDifference:F5} grass={grassDifference:F5} grassShader={terrain.materialTemplate.shader.name}");
        Assert.That(pavingDifference, Is.GreaterThan(.015f), "石板材质引用虽已切换，实际画面没有明显变化");
        Assert.That(grassDifference, Is.GreaterThan(.015f), "地形图层引用虽已切换，草地实际画面没有明显变化");
        PlayModeTestUtilities.InvokePublicMethod(saves, "StartNewGame");
        yield return null;
        Assert.That(paving.sharedMaterial, Is.SameAs(stormPaving));
        Assert.That(terrain.terrainData, Is.SameAs(stormData));
        Debug.Log("WEATHER_MATERIAL_AND_PIXEL_TRANSITION_OK");
    }

    private Color32[] Capture(Vector3 point, string name, int mask = -1)
    {
        // Fix lighting for both captures so pixel changes measure surface appearance, not the sunny sky.
        RenderSettings.fog = false;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Color.gray;
        foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.type == LightType.Directional))
        {
            light.color = Color.white; light.intensity = 1;
            light.transform.rotation = Quaternion.Euler(80, -30, 0);
        }
        var camera = new GameObject("WeatherCapture").AddComponent<Camera>();
        camera.enabled = false; camera.orthographic = true; camera.orthographicSize = 3;
        camera.cullingMask = mask; camera.nearClipPlane = .1f; camera.farClipPlane = 45;
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black;
        camera.transform.SetPositionAndRotation(point + Vector3.up * 24, Quaternion.Euler(90, 0, 0));
        var rt = RenderTexture.GetTemporary(384, 384, 24);
        RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = rt });
        var previous = RenderTexture.active; RenderTexture.active = rt;
        var picture = new Texture2D(384, 384, TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0, 0, 384, 384), 0, 0); picture.Apply(); RenderTexture.active = previous;
        var pixels = picture.GetPixels32();
        string directory = Environment.GetEnvironmentVariable(ArtifactEnvironment);
        if (!string.IsNullOrEmpty(directory)) File.WriteAllBytes(Path.Combine(directory, name + ".png"), picture.EncodeToPNG());
        Object.Destroy(picture); RenderTexture.ReleaseTemporary(rt); Object.Destroy(camera.gameObject);
        return pixels;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (saves != null) Object.Destroy(saves.gameObject);
        yield return null;
        if (slot != null) { PlayerPrefs.DeleteKey(slot); PlayerPrefs.Save(); }
        Time.timeScale = 1; PlayerControlGate.Reset();
    }
}
