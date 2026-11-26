using System;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Restores the pre-storm atmosphere without replacing the current district layout.</summary>
[DefaultExecutionOrder(-100)]
public sealed class TourWeatherTransition : MonoBehaviour
{
    [Serializable]
    public struct SurfaceChange
    {
        public Renderer target;
        public Material[] clearMaterials;
    }

    public Terrain terrain;
    public Material clearSky, clearTerrainMaterial;
    public TerrainLayer[] clearTerrainLayers;
    public SurfaceChange[] surfaces;
    public Light[] directionalLights;
    public GameObject mist;
    [Header("Gemini 更新前 MainScene 的实际配置")]
    public Color clearFogColor = new(.7411765f, .7647059f, .7137255f);
    public float clearFogDensity = .0033f;
    public Color clearAmbientSky = new(.212f, .227f, .259f);
    public Color clearAmbientEquator = new(.114f, .125f, .133f);
    public Color clearAmbientGround = new(.047f, .043f, .035f);
    public Color clearSunColor = new(1f, .95686275f, .8392157f);
    public Vector3 clearSunEuler = new(50f, -30f, 0f);

    private static readonly int ClearBlend = Shader.PropertyToID("_ClearBlend");
    private Material stormSky, blendedSky, stormTerrainMaterial;
    private TerrainData originalTerrainData, runtimeTerrainData;
    private Material[][] stormMaterials;
    private Color fogColor, skyColor, equatorColor, groundColor;
    private Color[] lightColors;
    private float[] lightIntensities;
    private Quaternion sunRotation;
    private float fogDensity, reflectionIntensity;
    private AmbientMode ambientMode;
    private DefaultReflectionMode reflectionMode;
    private Texture reflection;
    private bool clearSurfaces;

    public float Restoration { get; private set; }

    private void Awake()
    {
        stormSky = RenderSettings.skybox;
        blendedSky = new Material(stormSky);
        fogColor = RenderSettings.fogColor;
        fogDensity = RenderSettings.fogDensity;
        skyColor = RenderSettings.ambientSkyColor;
        equatorColor = RenderSettings.ambientEquatorColor;
        groundColor = RenderSettings.ambientGroundColor;
        ambientMode = RenderSettings.ambientMode;
        reflectionMode = RenderSettings.defaultReflectionMode;
        reflection = RenderSettings.customReflectionTexture;
        reflectionIntensity = RenderSettings.reflectionIntensity;
        sunRotation = RenderSettings.sun.transform.rotation;
        lightColors = new Color[directionalLights.Length];
        lightIntensities = new float[directionalLights.Length];
        for (int i = 0; i < directionalLights.Length; i++)
        {
            lightColors[i] = directionalLights[i].color;
            lightIntensities[i] = directionalLights[i].intensity;
        }
        originalTerrainData = terrain.terrainData;
        stormTerrainMaterial = terrain.materialTemplate;
        stormMaterials = new Material[surfaces.Length][];
        for (int i = 0; i < surfaces.Length; i++) stormMaterials[i] = surfaces[i].target.sharedMaterials;
    }

    public void SetClearAmount(float amount)
    {
        amount = Mathf.Clamp01(amount);
        if (Mathf.Approximately(Restoration, amount)) return;
        Restoration = amount;
        blendedSky.SetFloat(ClearBlend, Restoration);
        RenderSettings.skybox = Restoration == 1f ? clearSky : blendedSky;
        RenderSettings.fogColor = Color.Lerp(fogColor, clearFogColor, Restoration);
        RenderSettings.fogDensity = Mathf.Lerp(fogDensity, clearFogDensity, Restoration);
        RenderSettings.ambientMode = Restoration == 1f ? AmbientMode.Skybox : ambientMode;
        RenderSettings.ambientSkyColor = Color.Lerp(skyColor, clearAmbientSky, Restoration);
        RenderSettings.ambientEquatorColor = Color.Lerp(equatorColor, clearAmbientEquator, Restoration);
        RenderSettings.ambientGroundColor = Color.Lerp(groundColor, clearAmbientGround, Restoration);
        RenderSettings.reflectionIntensity = Mathf.Lerp(reflectionIntensity, 1f, Restoration);
        RenderSettings.sun.transform.rotation = Quaternion.Slerp(sunRotation, Quaternion.Euler(clearSunEuler), Restoration);
        for (int i = 0; i < directionalLights.Length; i++)
        {
            directionalLights[i].color = Color.Lerp(lightColors[i], clearSunColor, Restoration);
            directionalLights[i].intensity = Mathf.Lerp(lightIntensities[i], 1f, Restoration);
        }

        bool restore = Restoration >= .5f;
        if (restore != clearSurfaces)
        {
            clearSurfaces = restore;
            for (int i = 0; i < surfaces.Length; i++)
                surfaces[i].target.sharedMaterials = restore ? surfaces[i].clearMaterials : stormMaterials[i];
            if (restore && runtimeTerrainData == null)
            {
                runtimeTerrainData = Instantiate(originalTerrainData);
                runtimeTerrainData.terrainLayers = clearTerrainLayers;
            }
            var data = restore ? runtimeTerrainData : originalTerrainData;
            terrain.terrainData = data;
            terrain.GetComponent<TerrainCollider>().terrainData = data;
            terrain.materialTemplate = restore ? clearTerrainMaterial : stormTerrainMaterial;
            terrain.Flush();
            mist.SetActive(!restore);
            RenderSettings.defaultReflectionMode = restore ? DefaultReflectionMode.Skybox : reflectionMode;
            RenderSettings.customReflectionTexture = restore ? null : reflection;
        }
        if (Restoration == 0f || Restoration == 1f) DynamicGI.UpdateEnvironment();
    }

    private void OnDestroy()
    {
        if (RenderSettings.skybox == blendedSky) RenderSettings.skybox = stormSky;
        Destroy(blendedSky);
        if (runtimeTerrainData != null)
        {
            if (terrain != null)
            {
                terrain.terrainData = originalTerrainData;
                terrain.GetComponent<TerrainCollider>().terrainData = originalTerrainData;
                terrain.materialTemplate = stormTerrainMaterial;
            }
            Destroy(runtimeTerrainData);
        }
    }
}
