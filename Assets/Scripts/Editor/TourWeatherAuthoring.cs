using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class TourWeatherAuthoring
{
    private const string MainScenePath = "Assets/Scenes/MainScene.unity";
    private const string ArtPath = "Assets/Art/TourPreview";
    private const string GeometryPath = ArtPath + "/TourDistrictGeometry.asset";
    private const string ClearSurfacesPath = ArtPath + "/TourClearSurfaces_4ca6250.asset";
    private const string ClearSkyPath = "Assets/Art/Materials/Environment/QianliJiangshanSky.mat";
    private const string ClearTerrainPath = "Assets/Art/Materials/Terrain/New Terrain Material.mat";
    private const string RainMaterialPath = "Assets/Resources/BrushVfx/InkParticle.mat";
    private const string UiFontPath = "Assets/Fonts/STXINWEI.TTF";

    [MenuItem("Tools/YuewangTower/Update Post Battle Weather")]
    public static void Refresh()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (Application.isBatchMode && scene.path != MainScenePath) scene = EditorSceneManager.OpenScene(MainScenePath);
        if (scene.path != MainScenePath) throw new InvalidOperationException("请先打开 MainScene。");
        Configure();
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    public static void Configure()
    {
        var boss = UnityEngine.Object.FindFirstObjectByType<MoYanBossController>();
        var weather = boss.GetComponent<TourWeatherTransition>();
        if (weather == null) weather = boss.gameObject.AddComponent<TourWeatherTransition>();
        var district = GameObject.Find("游览区地编").transform;
        weather.terrain = GameObject.Find("Terrain").GetComponent<Terrain>();
        weather.clearSky = AssetDatabase.LoadAssetAtPath<Material>(ClearSkyPath);
        weather.clearTerrainMaterial = AssetDatabase.LoadAssetAtPath<Material>(ClearTerrainPath);
        weather.mist = district.Find("园景与沿岸植被/山岚薄雾与飘叶").gameObject;
        weather.directionalLights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(light => light.type == LightType.Directional).ToArray();
        var geometry = AssetDatabase.LoadAllAssetsAtPath(GeometryPath);
        var clearSurfaces = AssetDatabase.LoadAllAssetsAtPath(ClearSurfacesPath);
        weather.clearTerrainLayers = (TerrainLayer[])weather.terrain.terrainData.terrainLayers.Clone();
        // 直接引用 4ca6250 的独立历史资源，不能从仍会被地编更新的共享资源重建晴天材质。
        foreach (var layer in clearSurfaces.OfType<TerrainLayer>())
        {
            int index = Array.FindIndex(weather.clearTerrainLayers, candidate => candidate.name == layer.name);
            weather.clearTerrainLayers[index] = layer;
        }
        var replacements = new System.Collections.Generic.Dictionary<string, Material>
        {
            ["StormPaving"] = clearSurfaces.OfType<Material>().Single(),
            ["StormEarth"] = geometry.OfType<Material>().Single(material => material.name == "夯土"),
            ["StormWater"] = geometry.OfType<Material>().Single(material => material.name == "浅青水面")
        };
        weather.surfaces = district.GetComponentsInChildren<MeshRenderer>()
            .Where(renderer => renderer.sharedMaterials.Any(material => replacements.ContainsKey(material.name)))
            .Select(renderer => new TourWeatherTransition.SurfaceChange
            {
                target = renderer,
                clearMaterials = renderer.sharedMaterials.Select(material =>
                    replacements.TryGetValue(material.name, out var clear) ? clear : material).ToArray()
            }).ToArray();
        if (weather.clearSky == null || weather.clearTerrainMaterial == null || weather.surfaces.Length == 0)
            throw new InvalidOperationException("晴天资源或当前水墨场景绑定不完整。");
        var data = new SerializedObject(boss);
        data.FindProperty("weather").objectReferenceValue = weather;
        data.FindProperty("victoryDuration").floatValue = 16f;
        data.ApplyModifiedPropertiesWithoutUndo();
        var rain = new SerializedObject(UnityEngine.Object.FindFirstObjectByType<RainEffectController>());
        rain.FindProperty("cinematicRainMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(RainMaterialPath);
        if (rain.FindProperty("rainSplashEffect").objectReferenceValue == rain.FindProperty("rainParticleSystem").objectReferenceValue)
            rain.FindProperty("rainSplashEffect").objectReferenceValue = null;
        rain.ApplyModifiedPropertiesWithoutUndo();
        var uiFont = AssetDatabase.LoadAssetAtPath<Font>(UiFontPath);
        var hud = new SerializedObject(boss.GetComponent<MoYanBossHUD>());
        hud.FindProperty("bodyFont").objectReferenceValue = uiFont;
        hud.ApplyModifiedPropertiesWithoutUndo();
        var films = new SerializedObject(UnityEngine.Object.FindFirstObjectByType<CutsceneService>());
        films.FindProperty("font").objectReferenceValue = uiFont;
        films.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(weather);
    }
}
