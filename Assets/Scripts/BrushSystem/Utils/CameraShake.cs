using DG.Tweening;
using UnityEngine;

public static class CameraShake
{
    public static void Shake(float duration = 0.3f, float strength = 0.5f)
    {
        if (Camera.main != null)
            Camera.main.DOShakePosition(duration, strength).SetUpdate(true);
    }
}
