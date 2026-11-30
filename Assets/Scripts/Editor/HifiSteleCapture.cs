using System;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Temporary export entry. Reuses the existing district renderer and never saves the scene.
public static class HifiSteleCapture
{
    private const string ScenePath = "Assets/Scenes/MainScene.unity";
    private const string Output = "D:/project/越王楼/Docs/高保真设计图/工程取景_20261129";
    public static void Start() => EditorApplication.delayCall += Capture;

    private static void Capture()
    {
        try
        {
            EditorSceneManager.OpenScene(ScenePath);
            Directory.CreateDirectory(Output);
            foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                canvas.enabled = false;
            var render = typeof(TourDistrictAuthoring).GetMethod("RenderImage", BindingFlags.Static | BindingFlags.NonPublic);
            var report = new System.Text.StringBuilder("Current MainScene editor renders; no gameplay or persistence validation.\n");
            foreach (string name in new[] { "MemoryInscription_Pottery", "MemoryInscription_Horse", "PrayerPattern_Repair", "MemoryStele_Witnesses" })
            {
                Transform root = GameObject.Find("Building/" + name).transform;
                var state = root.GetComponentsInChildren<StoryWorldState>(true).Single();
                var data = new SerializedObject(state);
                var label = (TMP_Text)data.FindProperty("label").objectReferenceValue;
                var model = root.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.GetComponent<TMP_Text>() == null && r.transform.name != "BrokenPattern" && r.transform.name != "RestoredPattern").ToArray();
                Bounds bounds = model[0].bounds;
                foreach (var renderer in model) bounds.Encapsulate(renderer.bounds);
                Vector3 target = bounds.center;
                float size = bounds.extents.y * 1.24f;
                Vector3 front = -label.transform.forward;
                Vector3 position = target + front * (bounds.size.y * 2.3f) + Vector3.up * .12f;
                report.AppendLine(name + " | " + root.position.ToString("F3") + " | camera=" + position.ToString("F3") + " | size=" + size);
                for (int variant = 0; variant < 2; variant++)
                {
                    label.text = data.FindProperty(variant == 0 ? "beforeText" : "afterText").stringValue;
                    label.gameObject.SetActive(true);
                    label.ForceMeshUpdate(true, true);
                    var restored = (GameObject)data.FindProperty("revealedObject").objectReferenceValue;
                    var broken = (GameObject)data.FindProperty("unrestoredObject").objectReferenceValue;
                    if (restored != null) restored.SetActive(variant == 1);
                    if (broken != null) broken.SetActive(variant == 0);
                    var image = (Texture2D)render.Invoke(null, new object[] { position, Quaternion.LookRotation(target - position), size, 1200, 1200 });
                    File.WriteAllBytes(Path.Combine(Output, name + (variant == 0 ? "_Before.png" : "_After.png")), image.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(image);
                    var wide = (Texture2D)render.Invoke(null, new object[] { position, Quaternion.LookRotation(target - position), size, 1800, 900 });
                    File.WriteAllBytes(Path.Combine(Output, name + (variant == 0 ? "_Before_Wide.png" : "_After_Wide.png")), wide.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(wide);
                }
            }
            File.WriteAllText(Path.Combine(Output, "取景依据.txt"), report.ToString());
            Debug.Log("HIFI_STELE_CAPTURE_COMPLETE");
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }
}
