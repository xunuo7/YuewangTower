using DG.Tweening;
using UnityEngine;

public class BombAction : MonoBehaviour, IBrushAction
{
    public GameObject bombPrefab;
    [Min(0.01f)] public float spawnScale = 1f;
    [Min(0f)] public float spawnDuration = 0.2f;
    [Min(0.1f)] public float maxDistance = 30f;
    [Min(0f)] public float surfaceOffset = 1f;
    public LayerMask placementLayers = Physics.DefaultRaycastLayers;

    public bool Execute(BrushGesture gesture)
    {
        if (bombPrefab == null) return false;
        Ray ray = gesture.Camera.ViewportPointToRay(gesture.Center);
        if (!Physics.Raycast(ray, out RaycastHit hit, maxDistance, placementLayers, QueryTriggerInteraction.Ignore))
            return false;

        GameObject bomb = Instantiate(bombPrefab, hit.point + hit.normal * surfaceOffset, Quaternion.identity);
        bomb.transform.localScale = Vector3.zero;
        bomb.transform.DOScale(spawnScale, spawnDuration).SetEase(Ease.OutBack).SetLink(bomb);
        return true;
    }
}
