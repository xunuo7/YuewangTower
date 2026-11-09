using UnityEngine;

public interface IPlayerRig
{
    Transform Root { get; }
    Camera ViewCamera { get; }
    bool IsActive { get; }
    void SetPose(Vector3 position, Quaternion rotation);
    void ForceReset();
}
