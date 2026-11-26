using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Updates planar water reflection onto the pond material before scene rendering.</summary>
[ExecuteAlways]
[DefaultExecutionOrder(500)]
public sealed class WaterPlanarReflection : MonoBehaviour
{
    private const int ReflectionWidth = 768;
    private const int ReflectionHeight = 432;
    private static readonly int ReflectionTexId = Shader.PropertyToID("_ReflectionTex");
    private static readonly int HasReflectionId = Shader.PropertyToID("_HasReflection");

    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private float waterLevel = 9.15f;

    private Camera reflectionCamera;
    private RenderTexture reflectionTexture;
    private bool isRendering;

    public void Configure(Renderer waterSurface, float level)
    {
        targetRenderer = waterSurface;
        waterLevel = level;
    }

    private void OnDisable() => ReleaseResources();

    private void OnDestroy() => ReleaseResources();

    private void LateUpdate()
    {
        if (!Application.isPlaying) return;
        var activeCam = PlayerRigService.Active != null ? PlayerRigService.Active.ViewCamera : Camera.main;
        if (activeCam == null || !activeCam.isActiveAndEnabled) activeCam = Camera.main;
        RenderReflectionForCamera(activeCam);
    }

    /// <summary>Renders planar reflection for a perspective camera across the configured water height.</summary>
    public void RenderReflectionForCamera(Camera sourceCamera)
    {
        if (isRendering || targetRenderer == null || sourceCamera == null || sourceCamera.orthographic) return;
        var mat = targetRenderer.sharedMaterial;
        if (mat == null || !mat.HasProperty(ReflectionTexId)) return;

        EnsureResources();
        isRendering = true;
        bool prevWaterEnabled = targetRenderer.enabled;
        bool prevInvertCulling = GL.invertCulling;
        targetRenderer.enabled = false;
        try
        {
            reflectionCamera.CopyFrom(sourceCamera);
            reflectionCamera.enabled = false;
            reflectionCamera.orthographic = false;

            float d = -waterLevel;
            Matrix4x4 reflMat = Matrix4x4.identity;
            reflMat.m11 = -1f;
            reflMat.m13 = -2f * d;

            Vector3 camPos = sourceCamera.transform.position;
            reflectionCamera.transform.SetPositionAndRotation(
                new Vector3(camPos.x, 2f * waterLevel - camPos.y, camPos.z),
                sourceCamera.transform.rotation);
            reflectionCamera.worldToCameraMatrix = sourceCamera.worldToCameraMatrix * reflMat;

            Vector3 cpos = reflectionCamera.worldToCameraMatrix.MultiplyPoint(new Vector3(0f, waterLevel, 0f));
            Vector3 cnormal = reflectionCamera.worldToCameraMatrix.MultiplyVector(Vector3.up).normalized;
            Vector4 clipPlane = new(cnormal.x, cnormal.y, cnormal.z, -Vector3.Dot(cpos, cnormal));
            reflectionCamera.projectionMatrix = sourceCamera.CalculateObliqueMatrix(clipPlane);

            GL.invertCulling = true;
            RenderPipeline.SubmitRenderRequest(reflectionCamera, new RenderPipeline.StandardRequest
            {
                destination = reflectionTexture
            });
            mat.SetTexture(ReflectionTexId, reflectionTexture);
            mat.SetFloat(HasReflectionId, 1f);
        }
        finally
        {
            GL.invertCulling = prevInvertCulling;
            targetRenderer.enabled = prevWaterEnabled;
            isRendering = false;
        }
    }

    private void EnsureResources()
    {
        if (reflectionTexture == null)
        {
            reflectionTexture = new RenderTexture(ReflectionWidth, ReflectionHeight, 16, RenderTextureFormat.ARGB32)
            {
                name = "StormPondReflectionRT",
                hideFlags = HideFlags.DontSave
            };
            reflectionTexture.Create();
        }
        if (reflectionCamera == null)
        {
            var go = new GameObject("StormPondReflectionCamera") { hideFlags = HideFlags.HideAndDontSave };
            reflectionCamera = go.AddComponent<Camera>();
            reflectionCamera.enabled = false;
        }
    }

    private void ReleaseResources()
    {
        if (targetRenderer != null && targetRenderer.sharedMaterial != null
            && targetRenderer.sharedMaterial.HasProperty(HasReflectionId))
        {
            targetRenderer.sharedMaterial.SetFloat(HasReflectionId, 0f);
            targetRenderer.sharedMaterial.SetTexture(ReflectionTexId, null);
        }
        if (reflectionCamera != null)
        {
            if (Application.isPlaying) Destroy(reflectionCamera.gameObject);
            else DestroyImmediate(reflectionCamera.gameObject);
            reflectionCamera = null;
        }
        if (reflectionTexture != null)
        {
            reflectionTexture.Release();
            if (Application.isPlaying) Destroy(reflectionTexture);
            else DestroyImmediate(reflectionTexture);
            reflectionTexture = null;
        }
    }
}
