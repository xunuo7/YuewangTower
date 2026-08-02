using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public class MaterialURPConverter : EditorWindow
{
    [MenuItem("Tools/Convert All Materials to URP")]
    static void ConvertMaterials()
    {
        string[] urpShaderNames = {
            "Universal Render Pipeline/Lit",
            "Universal Render Pipeline/Simple Lit",
            "Universal Render Pipeline/Baked Lit",
            "Universal Render Pipeline/Unlit",
            "Universal Render Pipeline/Terrain/Lit",
            "Universal Render Pipeline/Particles/Lit",
            "Universal Render Pipeline/Particles/Simple Lit",
            "Universal Render Pipeline/Particles/Unlit",
            "Universal Render Pipeline/2D/Sprite-Lit-Default",
            "Universal Render Pipeline/2D/Sprite-Unlit-Default",
        };

        Shader[] urpShaders = new Shader[urpShaderNames.Length];
        for (int i = 0; i < urpShaderNames.Length; i++)
        {
            urpShaders[i] = Shader.Find(urpShaderNames[i]);
        }

        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        Shader urpUnlit = Shader.Find("Universal Render Pipeline/Unlit");
        Shader urpTerrainLit = Shader.Find("Universal Render Pipeline/Terrain/Lit");

        string[] matGuids = AssetDatabase.FindAssets("t:Material");
        int converted = 0;
        int skipped = 0;

        foreach (string guid in matGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) continue;

            Shader currentShader = mat.shader;
            if (currentShader == null)
            {
                skipped++;
                continue;
            }

            string shaderName = currentShader.name;
            bool isBuiltin = false;
            Shader targetShader = null;

            if (shaderName == "Standard" || shaderName == "Standard (Specular setup)")
            {
                targetShader = urpLit;
                isBuiltin = true;
            }
            else if (shaderName == "Nature/Terrain/Standard")
            {
                targetShader = urpTerrainLit;
                isBuiltin = true;
            }
            else if (shaderName == "Nature/SpeedTree" || shaderName == "Nature/SpeedTree8")
            {
                targetShader = Shader.Find("Universal Render Pipeline/Nature/SpeedTree8");
                isBuiltin = true;
            }
            else if (shaderName == "Nature/SpeedTree Billboard")
            {
                targetShader = Shader.Find("Universal Render Pipeline/Nature/SpeedTree7 Billboard");
                isBuiltin = true;
            }
            else if (shaderName == "Nature/Tree Creator Leaves" || shaderName == "Nature/Tree Creator Bark" ||
                     shaderName == "Nature/Tree Creator Leaves Fast" || shaderName == "Nature/Tree Creator Bark Fast" ||
                     shaderName == "Nature/Tree Creator Leaves Optimized" || shaderName == "Nature/Tree Creator Bark Optimized")
            {
                targetShader = Shader.Find("Universal Render Pipeline/Nature/SpeedTree8");
                isBuiltin = true;
            }
            else if (shaderName == "Unlit/Texture" || shaderName == "Unlit/Color" ||
                     shaderName == "Unlit/Transparent" || shaderName == "Unlit/Transparent Cutout")
            {
                targetShader = urpUnlit;
                isBuiltin = true;
            }
            else if (shaderName.StartsWith("Legacy Shaders/") ||
                     shaderName.StartsWith("Mobile/") ||
                     shaderName.StartsWith("Nature/"))
            {
                targetShader = urpLit;
                isBuiltin = true;
            }
            else if (shaderName.Contains("Error") || shaderName.Contains("Hidden/"))
            {
                targetShader = urpLit;
                isBuiltin = true;
            }
            else
            {
                foreach (Shader urpShader in urpShaders)
                {
                    if (urpShader != null && shaderName == urpShader.name)
                    {
                        isBuiltin = false;
                        break;
                    }
                }
            }

            if (isBuiltin && targetShader != null)
            {
                mat.shader = targetShader;

                EditorUtility.SetDirty(mat);
                converted++;
                Debug.Log($"Converted: {path} ({shaderName} → {targetShader.name})");
            }
            else
            {
                skipped++;
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"Material URP Conversion done. Converted: {converted}, Skipped: {skipped}");
        EditorUtility.DisplayDialog("URP Material Converter",
            $"Conversion complete!\nConverted: {converted}\nSkipped: {skipped}",
            "OK");
    }
}
