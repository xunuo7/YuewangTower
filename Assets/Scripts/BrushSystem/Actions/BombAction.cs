using DG.Tweening;
using UnityEngine;

public class BombAction : MonoBehaviour, IBrushAction
{
    public string GestureClass => "cherrybomb";

    [Header("炸弹预制体")]
    public GameObject bombPrefab;
    public float spawnScale = 0f;
    public float spawnDuration = 0.2f;

    public void Execute(Vector3 worldPosition)
    {
        if (bombPrefab == null) return;

        GameObject bomb = Instantiate(bombPrefab, worldPosition, Quaternion.identity);
        bomb.transform.DOScale(spawnScale, spawnDuration).From().SetEase(Ease.OutBack).SetUpdate(true);
        CameraShake.Shake(0.3f, 0.5f);
    }
}
