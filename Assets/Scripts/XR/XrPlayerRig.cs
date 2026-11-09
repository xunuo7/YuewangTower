using UnityEngine;

public sealed class XrPlayerRig : MonoBehaviour, IPlayerRig
{
    [SerializeField] private Transform root;
    [SerializeField] private Camera viewCamera;

    public Transform Root => root != null ? root : transform;
    public Camera ViewCamera => viewCamera;
    public bool IsActive => isActiveAndEnabled;

    public void SetPose(Vector3 position, Quaternion rotation)
    {
        Root.SetPositionAndRotation(position, rotation);
    }

    public void ForceReset()
    {
    }

    private void OnEnable()
    {
        PlayerRigService.Register(this);
    }

    private void OnDisable()
    {
        PlayerRigService.Unregister(this);
    }
}
