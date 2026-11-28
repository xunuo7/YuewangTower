using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class BrushInkEffectTests
{
    private const string PreviewEnvironment = "YWT_BRUSH_PREVIEWS";
    private static readonly Type EffectType = Type.GetType("BrushInkEffect, Assembly-CSharp", true);
    private GameObject cameraObject;
    private Component effect;
    private RenderTexture target;

    private Component Play(BrushTechnique technique, bool arcs = false) => effect = (Component)EffectType.GetMethod("Play",
        BindingFlags.Public | BindingFlags.Static).Invoke(null,
        new object[] { technique, Vector3.zero, 1.2f, Vector3.right,
            Enum.Parse(EffectType.GetNestedType("BombStyle"), arcs ? "InkArcs" : "InkCloud") });

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = 1f;
        Time.captureFramerate = 0;
        if (effect != null) Object.DestroyImmediate(effect.gameObject);
        if (cameraObject != null) Object.DestroyImmediate(cameraObject);
        if (target != null) { target.Release(); Object.DestroyImmediate(target); }
    }

    [UnityTest]
    public IEnumerator Effects_ExpireWithGameTimeAndPauseInDrawingMode()
    {
        Play(BrushTechnique.Bomb);
        Assert.That(effect, Is.Not.Null);
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(.15f);
        Assert.That(effect != null, Is.True);
        Time.timeScale = 1f;
        yield return new WaitForSeconds(1.3f);
        Assert.That(effect == null, Is.True);
    }

    [UnityTest]
    public IEnumerator Effects_RenderInkWithSupportedShader()
    {
        Time.captureFramerate = 30;
        cameraObject = new GameObject("InkPreviewCamera");
        var camera = cameraObject.AddComponent<Camera>();
        camera.transform.position = new Vector3(0, 3.5f, -6f);
        camera.transform.LookAt(Vector3.zero);
        camera.orthographic = true;
        camera.orthographicSize = 2.2f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.86f, .82f, .73f);
        camera.cullingMask = 1 << 31;
        camera.allowHDR = false;
        target = new RenderTexture(640, 640, 24);
        camera.targetTexture = target;
        foreach (string preview in new[] { "Slash", "Bomb", "BombArc", "Repair" })
        {
            BrushTechnique technique = preview == "BombArc" ? BrushTechnique.Bomb :
                (BrushTechnique)Enum.Parse(typeof(BrushTechnique), preview);
            Play(technique, preview == "BombArc");
            foreach (Transform child in effect.GetComponentsInChildren<Transform>()) child.gameObject.layer = 31;
            foreach (Renderer renderer in effect.GetComponentsInChildren<Renderer>())
            {
                Assert.That(renderer.sharedMaterial.shader.isSupported, Is.True);
                if (technique == BrushTechnique.Slash)
                    Assert.That(renderer.sharedMaterial.shader.name, Is.EqualTo("YuewangTower/Brush Ink"));
            }
            if (technique != BrushTechnique.Bomb)
                Assert.That(effect.GetComponentsInChildren<ParticleSystem>().Length, Is.GreaterThan(2),
                    technique + " must include the adapted asset particles.");
            foreach (ParticleSystem particles in effect.GetComponentsInChildren<ParticleSystem>())
                Assert.That(particles.main.loop, Is.False);
            string directory = Environment.GetEnvironmentVariable(PreviewEnvironment);
            for (int frame = 0; frame < 34; frame++)
            {
                yield return null;
                if (frame != 6 && (string.IsNullOrEmpty(directory) || frame % 3 != 0)) continue;
                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = target;
                var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                image.Apply();
                RenderTexture.active = previous;
                if (frame == 6)
                {
                    int darkPixels = 0, pinkPixels = 0, visiblePixels = 0, lightInkPixels = 0;
                    foreach (Color32 pixel in image.GetPixels32())
                    {
                        if (pixel.r < 130 && pixel.g < 130 && pixel.b < 130) darkPixels++;
                        if (pixel.r > 235 && pixel.g > 235 && pixel.b > 230) lightInkPixels++;
                        if (pixel.r > 220 && pixel.b > 220 && pixel.g < 40) pinkPixels++;
                        if (Math.Abs(pixel.r - 219) + Math.Abs(pixel.g - 209) + Math.Abs(pixel.b - 186) > 45)
                            visiblePixels++;
                    }
                    Assert.That(visiblePixels, Is.GreaterThan(30), technique + " must render visible feedback.");
                    if (technique != BrushTechnique.Repair)
                        Assert.That(darkPixels, Is.GreaterThan(30), technique + " must render visible ink.");
                    if (technique == BrushTechnique.Slash)
                        Assert.That(lightInkPixels, Is.GreaterThan(30), "一闪必须有明亮的白墨，保证暗场可见。");
                    Assert.That(pinkPixels, Is.Zero, technique + " must not render missing-shader magenta.");
                }
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                    if (frame == 6) File.WriteAllBytes(Path.Combine(directory, preview + ".png"), image.EncodeToPNG());
                    string frames = Path.Combine(directory, "Frames");
                    Directory.CreateDirectory(frames);
                    File.WriteAllBytes(Path.Combine(frames, preview + "-" + (frame / 3).ToString("D2") + ".png"), image.EncodeToPNG());
                }
                Object.DestroyImmediate(image);
            }
            if (effect != null) Object.DestroyImmediate(effect.gameObject);
        }
    }

}
