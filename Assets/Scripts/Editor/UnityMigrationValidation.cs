using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Checks the project's existing build scenes after an editor upgrade.</summary>
public static class UnityMigrationValidation
{
    [Serializable]
    private sealed class SceneReport
    {
        public string path;
        public int rootObjects;
        public int cameras;
        public int canvases;
        public List<string> missingScripts = new List<string>();
        public List<string> shaderProblems = new List<string>();
    }

    [Serializable]
    private sealed class ValidationReport
    {
        public string editorVersion;
        public string renderPipeline;
        public bool renderGraphEnabled;
        public List<SceneReport> scenes = new List<SceneReport>();
    }

    [MenuItem("Tools/Validation/Validate Build Scenes")]
    public static void ValidateBuildScenes()
    {
        SceneSetup[] previousSetup = EditorSceneManager.GetSceneManagerSetup();
        var report = new ValidationReport
        {
            editorVersion = Application.unityVersion,
            renderPipeline = UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline != null
                ? UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline.name
                : "Built-in",
            renderGraphEnabled = !UnityEngine.Rendering.GraphicsSettings
                .GetRenderPipelineSettings<UnityEngine.Rendering.Universal.RenderGraphSettings>()
                .enableRenderCompatibilityMode
        };
        bool resave = Environment.GetCommandLineArgs().Contains("-migrationResaveScenes");

        try
        {
            foreach (EditorBuildSettingsScene entry in EditorBuildSettings.scenes.Where(item => item.enabled))
            {
                Scene scene = EditorSceneManager.OpenScene(entry.path, OpenSceneMode.Single);
                GameObject[] roots = scene.GetRootGameObjects();
                var sceneReport = new SceneReport { path = entry.path, rootObjects = roots.Length };
                var checkedMaterials = new HashSet<Material>();

                foreach (GameObject root in roots)
                {
                    sceneReport.cameras += root.GetComponentsInChildren<Camera>(true).Length;
                    sceneReport.canvases += root.GetComponentsInChildren<Canvas>(true).Length;

                    foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                    {
                        int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject);
                        if (missing > 0)
                            sceneReport.missingScripts.Add(GetHierarchyPath(child) + " (" + missing +
                                "), prefab=" + PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(child.gameObject));
                    }

                    foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
                    {
                        foreach (Material material in renderer.sharedMaterials)
                        {
                            if (material == null || !checkedMaterials.Add(material))
                                continue;

                            Shader shader = material.shader;
                            if (shader == null || shader.name == "Hidden/InternalErrorShader" ||
                                !shader.isSupported || ShaderUtil.ShaderHasError(shader))
                            {
                                sceneReport.shaderProblems.Add(AssetDatabase.GetAssetPath(material) +
                                    " [" + (shader != null ? shader.name : "missing shader") + "]");
                            }
                        }
                    }
                }

                report.scenes.Add(sceneReport);
                if (resave && !EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("Could not save migrated scene: " + entry.path);

                Debug.Log("Migration validation: " + entry.path + "; missing scripts=" +
                    sceneReport.missingScripts.Count + "; shader problems=" + sceneReport.shaderProblems.Count);
            }

            AssetDatabase.SaveAssets();
            string output = "Logs/Unity6Migration/scene-validation.json";
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            File.WriteAllText(output, JsonUtility.ToJson(report, true));
            Debug.Log("Migration scene report: " + Path.GetFullPath(output));
        }
        finally
        {
            if (previousSetup.Length > 0)
                EditorSceneManager.RestoreSceneManagerSetup(previousSetup);
        }
    }

    public static void BuildWindows()
    {
        ValidateBuildScenes();
        string output = "Logs/Unity6Migration/WindowsBuild/YuewangTower.exe";
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(item => item.enabled).Select(item => item.path).ToArray(),
            locationPathName = output,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.Development
        });
        Debug.Log("Migration build result: " + report.summary.result + "; errors=" + report.summary.totalErrors);
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Migration Windows build failed: " + report.summary.result);
    }

    private static string GetHierarchyPath(Transform transform)
    {
        string path = transform.name;
        while (transform.parent != null)
        {
            transform = transform.parent;
            path = transform.name + "/" + path;
        }
        return path;
    }
}
