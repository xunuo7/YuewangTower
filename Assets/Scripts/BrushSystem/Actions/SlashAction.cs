using UnityEngine;

public class SlashAction : MonoBehaviour, IBrushAction
{
    public string GestureClass => "line";

    [Header("切割参数")]
    public float sphereCastRadius = 3f;
    public float sphereCastDistance = 15f;
    public LayerMask slashableLayers;

    public void Execute(Vector3 worldPosition)
    {
        if (Camera.main == null) return;

        RaycastHit hit;
        if (Physics.SphereCast(worldPosition, sphereCastRadius, Camera.main.transform.forward, out hit, sphereCastDistance, slashableLayers))
        {
            ISlashable slashable = hit.collider.GetComponentInParent<ISlashable>();
            if (slashable != null)
                slashable.OnSlash(hit);
        }
    }
}

public interface ISlashable
{
    void OnSlash(RaycastHit hit);
}
