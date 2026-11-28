using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>御马场景使用 4ca6250 的渲染配置，退出时恢复主场景。</summary>
[DisallowMultipleComponent]
public sealed class YuSceneRendering : MonoBehaviour
{
    [SerializeField] private RenderPipelineAsset renderPipeline;
    private RenderPipelineAsset previousPipeline;
    private readonly List<Light> mainLights = new();

    private void OnEnable()
    {
        previousPipeline = QualitySettings.renderPipeline;
        QualitySettings.renderPipeline = renderPipeline;
        Scene main = SceneManager.GetSceneByName(SceneNames.MAIN);
        if (!main.isLoaded) return;
        foreach (var root in main.GetRootGameObjects())
        foreach (var light in root.GetComponentsInChildren<Light>())
        {
            if (!light.enabled) continue;
            mainLights.Add(light);
            light.enabled = false;
        }
    }

    private void OnDisable()
    {
        QualitySettings.renderPipeline = previousPipeline;
        foreach (var light in mainLights)
            if (light != null) light.enabled = true;
        mainLights.Clear();
    }
}
