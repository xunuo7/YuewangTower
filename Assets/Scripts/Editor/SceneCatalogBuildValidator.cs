using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// 构建前校验 SceneCatalog 与 Build Settings 一致。
/// 编辑器菜单：Tools/YuewangTower/Validate Scene Catalog。
/// </summary>
public sealed class SceneCatalogBuildValidator : IPreprocessBuildWithReport
{
    private const string CatalogPath = "Assets/Resources/SceneCatalog.asset";

    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        List<string> errors = Validate();
        if (errors.Count > 0)
            throw new BuildFailedException("SceneCatalog 校验失败: " + string.Join("; ", errors));
    }

    [MenuItem("Tools/YuewangTower/Validate Scene Catalog")]
    private static void ValidateFromMenu()
    {
        List<string> errors = Validate();
        if (errors.Count == 0)
        {
            Debug.Log("[SceneCatalog] 校验通过");
            return;
        }

        foreach (string error in errors)
            Debug.LogError("[SceneCatalog] " + error);
    }

    private static List<string> Validate()
    {
        var errors = new List<string>();
        SceneCatalog catalog = AssetDatabase.LoadAssetAtPath<SceneCatalog>(CatalogPath);
        if (catalog == null)
        {
            errors.Add("未找到 " + CatalogPath);
            return errors;
        }

        var buildScenes = new HashSet<string>(
            EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => Path.GetFileNameWithoutExtension(scene.path)));

        if (!buildScenes.Contains(catalog.MainSceneName))
            errors.Add("主场景未加入 Build Settings: " + catalog.MainSceneName);

        var keys = new HashSet<string>();
        var scenes = new HashSet<string>();
        foreach (SceneCatalog.Entry entry in catalog.Entries)
        {
            if (entry == null || string.IsNullOrWhiteSpace(entry.sceneName))
            {
                errors.Add("存在缺少 sceneName 的条目");
                continue;
            }

            if (!string.IsNullOrWhiteSpace(entry.key) && !keys.Add(entry.key))
                errors.Add("重复 key: " + entry.key);
            if (!scenes.Add(entry.sceneName))
                errors.Add("重复 sceneName: " + entry.sceneName);
            if (!buildScenes.Contains(entry.sceneName))
                errors.Add("场景未加入 Build Settings: " + entry.sceneName);
        }

        return errors;
    }
}
