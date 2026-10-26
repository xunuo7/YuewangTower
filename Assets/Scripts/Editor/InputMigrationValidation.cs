using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

public static class InputMigrationValidation
{
    [MenuItem("Tools/Validation/Migrate Build Scene UI Input")]
    public static void MigrateBuildSceneUI()
    {
        SceneSetup[] previousSetup = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            foreach (var entry in EditorBuildSettings.scenes.Where(scene => scene.enabled))
            {
                Scene scene = EditorSceneManager.OpenScene(entry.path, OpenSceneMode.Single);
                int migrated = 0;
                foreach (GameObject root in scene.GetRootGameObjects())
                foreach (var eventSystem in root.GetComponentsInChildren<EventSystem>(true))
                {
                    var oldModule = eventSystem.GetComponent<StandaloneInputModule>();
                    var newModule = eventSystem.GetComponent<InputSystemUIInputModule>();
                    if (newModule == null)
                    {
                        newModule = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
                        // Reset assigns persistent references to the package's default UI action asset.
                        if (newModule.actionsAsset == null || newModule.point == null || newModule.leftClick == null)
                            throw new InvalidOperationException("UI action references were not assigned: " + entry.path);
                        newModule.moveRepeatDelay = oldModule != null ? oldModule.repeatDelay : 0.5f;
                        newModule.moveRepeatRate = oldModule != null ? 1f / oldModule.inputActionsPerSecond : 0.1f;
                        migrated++;
                    }
                    if (oldModule != null)
                        UnityEngine.Object.DestroyImmediate(oldModule);
                    EditorUtility.SetDirty(newModule);
                }
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("Could not save UI input migration: " + entry.path);
                Debug.Log("Input migration: " + entry.path + "; UI modules migrated=" + migrated);
            }
            AssetDatabase.SaveAssets();
        }
        finally
        {
            if (previousSetup.Length > 0)
                EditorSceneManager.RestoreSceneManagerSetup(previousSetup);
        }
    }
}
