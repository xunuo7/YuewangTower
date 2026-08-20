using DG.Tweening;
using UnityEngine;

public class BombAction : MonoBehaviour, IBrushAction
{
    public string GestureClass => "cherrybomb";

    [Header("炸弹预制体")]
    public GameObject bombPrefab;
    [Min(0.01f)] public float spawnScale = 1f;
    public float spawnDuration = 0.2f;

    public void Execute(Vector3 worldPosition)
    {
        if (bombPrefab == null) return;

        GameObject bomb = Instantiate(bombPrefab, worldPosition, Quaternion.identity);
        bomb.transform.localScale = Vector3.zero;
        bomb.transform.DOScale(spawnScale, spawnDuration).SetEase(Ease.OutBack).SetUpdate(true);
        CameraShake.Shake(0.3f, 0.5f);
    }
}
