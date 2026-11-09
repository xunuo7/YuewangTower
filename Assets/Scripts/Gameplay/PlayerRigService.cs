using UnityEngine;

public static class PlayerRigService
{
    public static IPlayerRig Active { get; private set; }

    public static void Register(IPlayerRig rig)
    {
        if (rig != null)
            Active = rig;
    }

    public static void Unregister(IPlayerRig rig)
    {
        if (Active == rig)
            Active = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => Active = null;
}
