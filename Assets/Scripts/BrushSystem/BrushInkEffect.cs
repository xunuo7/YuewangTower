using UnityEngine;
using UnityEngine.Rendering;

/// <summary>笔业共用的墨雾、飞墨和收笔反馈；使用游戏时间，进入画境时随世界暂停。</summary>
public sealed class BrushInkEffect : MonoBehaviour
{
    public enum BombStyle { InkCloud, InkArcs }
    private const string MaterialPath = "BrushVfx/InkParticle";
    private const string SlashPath = "BrushVfx/InkSlash";
    private const string RepairPath = "BrushVfx/RepairGold";
    private const float Lifetime = 1.15f;
    private const int BurstArcCount = 8;
    private static readonly int ParticleShape = Shader.PropertyToID("_Particle");
    private static readonly int Opacity = Shader.PropertyToID("_Opacity");
    private static readonly Color Ink = new Color(.004f, .004f, .005f);
    private static readonly Color Cinnabar = new Color(.62f, .12f, .075f);
    private static readonly Color Gold = new Color(.78f, .60f, .30f);
    private static Material material;
    private static GameObject slashPrefab;
    private static GameObject repairPrefab;
    private static readonly Gradient Fade = new Gradient
    {
        colorKeys = new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
        alphaKeys = new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .12f), new GradientAlphaKey(0, 1) }
    };
    private static readonly Gradient InkFade = new Gradient
    {
        colorKeys = new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
        alphaKeys = new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .06f),
            new GradientAlphaKey(1, .55f), new GradientAlphaKey(0, 1) }
    };
    private LineRenderer stroke;
    private float age;

    public static BrushInkEffect Play(BrushTechnique technique, Vector3 point, float radius,
        Vector3 direction, BombStyle bombStyle = BombStyle.InkCloud)
    {
        if (material == null)
        {
            material = Resources.Load<Material>(MaterialPath);
            slashPrefab = Resources.Load<GameObject>(SlashPath);
            repairPrefab = Resources.Load<GameObject>(RepairPath);
        }
        if (material == null) return null;
        var root = new GameObject("BrushInkImpact");
        root.transform.position = point;
        var effect = root.AddComponent<BrushInkEffect>();
        float size = radius;
        bool arcBurst = technique == BrushTechnique.Bomb && bombStyle == BombStyle.InkArcs;
        effect.CreateParticles(technique, size, true, arcBurst, direction);
        effect.CreateParticles(technique, size, false, arcBurst, direction);
        if (technique == BrushTechnique.Bomb)
        {
            if (!arcBurst) return effect;
            // 保留用户选定的交错墨弧版本，共用一闪网格与材质。
            var arcs = new GameObject("InkArcBurst");
            arcs.transform.SetParent(root.transform, false);
            var particles = arcs.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = BurstArcCount;
            main.startRotation3D = true;
            var emission = particles.emission;
            emission.enabled = false;
            var shape = particles.shape;
            shape.enabled = false;
            var fade = particles.colorOverLifetime;
            fade.enabled = true;
            fade.color = InkFade;
            var growth = particles.sizeOverLifetime;
            growth.enabled = true;
            growth.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0, .2f), new Keyframe(.18f, 1f), new Keyframe(1, 1.1f)));
            var renderer = arcs.GetComponent<ParticleSystemRenderer>();
            var source = slashPrefab.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.alignment = ParticleSystemRenderSpace.Local;
            renderer.mesh = source.mesh;
            renderer.sharedMaterial = source.sharedMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            particles.Play();
            for (int i = 0; i < BurstArcCount; i++)
            {
                float height = 1f - 2f * (i + .5f) / BurstArcCount;
                float angle = i * 137.5f * Mathf.Deg2Rad;
                float ring = Mathf.Sqrt(1f - height * height);
                var outward = new Vector3(Mathf.Cos(angle) * ring, height, Mathf.Sin(angle) * ring);
                particles.Emit(new ParticleSystem.EmitParams
                {
                    position = outward * radius * .12f,
                    velocity = outward * radius * .8f,
                    rotation3D = (Quaternion.FromToRotation(Vector3.left, outward) *
                        Quaternion.Euler(90f, 0, i * 37f)).eulerAngles,
                    startSize = radius * (.48f + .06f * (i % 3)),
                    startLifetime = .5f + .025f * (i % 3),
                    startColor = Color.white
                }, 1);
            }
            return effect;
        }

        var visual = Instantiate(technique == BrushTechnique.Slash ? slashPrefab : repairPrefab, root.transform);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localScale = Vector3.one * size * (technique == BrushTechnique.Slash ? .55f : .45f);
        if (technique == BrushTechnique.Slash)
            visual.transform.localRotation = Quaternion.FromToRotation(Vector3.right, direction.normalized);
        foreach (var particles in visual.GetComponentsInChildren<ParticleSystem>())
        {
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.loop = false;
            main.duration = Lifetime;
            main.startLifetime = .75f;
            main.startColor = Color.white;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.stopAction = ParticleSystemStopAction.None;
            var fade = particles.colorOverLifetime;
            fade.enabled = true;
            fade.color = technique == BrushTechnique.Repair ? Fade : InkFade;
            particles.Play(false);
        }
        if (technique == BrushTechnique.Slash) return effect;

        var lineObject = new GameObject("InkStroke");
        lineObject.transform.SetParent(root.transform, false);
        effect.stroke = lineObject.AddComponent<LineRenderer>();
        var line = effect.stroke;
        line.sharedMaterial = material;
        var properties = new MaterialPropertyBlock();
        properties.SetFloat(ParticleShape, 0f);
        line.SetPropertyBlock(properties);
        line.useWorldSpace = false;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.numCapVertices = 3;
        line.numCornerVertices = 2;
        line.textureMode = LineTextureMode.Stretch;
        line.startColor = line.endColor = Gold;
        line.widthMultiplier = .045f;
        line.positionCount = 3;
        line.SetPosition(0, -direction.normalized * size);
        line.SetPosition(1, Vector3.zero);
        line.SetPosition(2, direction.normalized * size);
        line.widthCurve = new AnimationCurve(new Keyframe(0, .05f), new Keyframe(.35f, 1f), new Keyframe(1, .02f));
        return effect;
    }

    private void CreateParticles(BrushTechnique technique, float radius, bool mist, bool arcBurst, Vector3 direction)
    {
        var child = new GameObject(mist ? "InkWash" : "InkDrops");
        child.transform.SetParent(transform, false);
        var particles = child.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.duration = Lifetime;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 72;
        main.startLifetime = mist ? new ParticleSystem.MinMaxCurve(.65f, 1.1f) : new ParticleSystem.MinMaxCurve(.25f, .7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(radius * (mist ? .25f : .9f), radius * (mist ? 1.1f : 2f));
        bool inkBurst = technique == BrushTechnique.Bomb;
        if (inkBurst)
        {
            main.startLifetime = mist ? new ParticleSystem.MinMaxCurve(.55f, .85f) :
                new ParticleSystem.MinMaxCurve(.35f, .55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(radius * (mist ? .12f : .6f),
                radius * (mist ? .35f : 1.1f));
            var drag = particles.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.limit = radius * .3f;
            drag.dampen = .35f;
        }
        main.startSize = mist ? new ParticleSystem.MinMaxCurve(radius * .6f, radius * 1.05f) :
            new ParticleSystem.MinMaxCurve(radius * .12f, radius * .32f);
        if (mist && technique == BrushTechnique.Slash)
            main.startSize = new ParticleSystem.MinMaxCurve(radius * .28f, radius * .45f);
        if (!mist)
        {
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(radius * .12f, radius * .32f);
            main.startSizeY = new ParticleSystem.MinMaxCurve(radius * .05f, radius * .14f);
        }
        Color accent = technique == BrushTechnique.Repair ? Gold : technique == BrushTechnique.Slash ? new Color(.96f, .97f, .95f) : Cinnabar;
        Color washColor = technique == BrushTechnique.Repair ? Gold : Ink;
        washColor.a = technique == BrushTechnique.Repair ? .2f : inkBurst ? (arcBurst ? .65f : .88f) : .78f;
        var colors = new Gradient
        {
            mode = GradientMode.Fixed,
            colorKeys = new[] { new GradientColorKey(Ink, 0), new GradientColorKey(Ink, technique == BrushTechnique.Slash ? .55f : .9f), new GradientColorKey(accent, 1) },
            alphaKeys = new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) }
        };
        main.startColor = mist ? new ParticleSystem.MinMaxGradient(washColor) :
            technique == BrushTechnique.Repair ? new ParticleSystem.MinMaxGradient(Gold) :
            new ParticleSystem.MinMaxGradient(colors) { mode = ParticleSystemGradientMode.RandomColor };
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = mist ? -.03f : inkBurst ? .08f : .35f;
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = radius * .08f;
        if (technique == BrushTechnique.Slash)
        {
            child.transform.localRotation = Quaternion.FromToRotation(Vector3.right, direction.normalized);
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(radius * 2.2f, radius * .08f, radius * .08f);
        }
        var emission = particles.emission;
        emission.enabled = false;
        var fade = particles.colorOverLifetime;
        fade.enabled = true;
        fade.color = technique == BrushTechnique.Repair ? Fade : InkFade;
        var growth = particles.sizeOverLifetime;
        growth.enabled = true;
        growth.size = new ParticleSystem.MinMaxCurve(1f,
            AnimationCurve.Linear(0, mist ? .35f : 1f, 1, mist ? 1.8f : .15f));
        var renderer = child.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        var properties = new MaterialPropertyBlock();
        properties.SetFloat(ParticleShape, mist ? 1f : 2f);
        properties.SetFloat(Opacity, technique == BrushTechnique.Repair ? 1f : mist ? 1.65f : 1.3f);
        renderer.SetPropertyBlock(properties);
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        particles.Play();
        int count = mist ? (inkBurst ? 26 : 12) : (inkBurst ? 40 : 28);
        if (arcBurst) count = mist ? 14 : 20;
        if (technique == BrushTechnique.Repair) count = mist ? 6 : 20;
        particles.Emit(count);
    }

    private void Update()
    {
        age += Time.deltaTime;
        float progress = age / Lifetime;
        if (progress >= 1f) { Destroy(gameObject); return; }
        if (stroke == null) return;
        Color tint = Gold;
        tint.a = 1f - Mathf.SmoothStep(0f, 1f, progress);
        stroke.startColor = stroke.endColor = tint;
        stroke.transform.localScale = Vector3.one * Mathf.Lerp(.85f, 1.35f, progress);
    }
}
