using DG.Tweening;
using UnityEngine;

public static class CameraShake
{
    private static Camera activeCamera;
    private static Tweener activeTween;
    private static Vector3 restingLocalPosition;

    public static bool IsShaking(Camera camera) => activeCamera == camera;

    public static void Shake(float duration = 0.3f, float strength = 0.5f)
    {
        Stop();

        Camera camera = PlayerRigService.Active?.ViewCamera ?? Camera.main;
        if (camera == null || duration <= 0f || strength <= 0f)
            return;

        PlayerCameraController controller = camera.GetComponent<PlayerCameraController>();
        if (controller == null || !controller.enabled ||
            (PlayerControlGate.IsBlocked(PlayerControlChannel.Move) && !BrushGameManager.IsDrawing))
            return;

        activeCamera = camera;
        restingLocalPosition = controller.RestingLocalPosition;
        camera.transform.localPosition = restingLocalPosition;

        Tweener tween = camera.transform.DOShakePosition(duration, strength).SetUpdate(true);
        activeTween = tween;
        tween.OnComplete(() => Finish(tween));
        tween.OnKill(() => Finish(tween));
    }

    public static void Stop(Camera camera = null)
    {
        if (activeTween == null || (camera != null && activeCamera != camera))
            return;

        Tweener tween = activeTween;
        tween.Kill(false);
        Finish(tween);
    }

    private static void Finish(Tweener tween)
    {
        if (activeTween != tween)
            return;

        if (activeCamera != null)
            activeCamera.transform.localPosition = restingLocalPosition;

        activeCamera = null;
        activeTween = null;
    }
}
