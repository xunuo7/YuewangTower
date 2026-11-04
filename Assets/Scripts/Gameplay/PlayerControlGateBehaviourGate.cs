using UnityEngine;

public sealed class PlayerControlGateBehaviourGate : MonoBehaviour
{
    [SerializeField] private PlayerControlChannel channel;
    [SerializeField] private Behaviour[] targets;

    private void Update()
    {
        bool blocked = PlayerControlGate.IsBlocked(channel);

        for (int i = 0; i < targets.Length; i++)
        {
            if (targets[i] != null)
                targets[i].enabled = !blocked;
        }
    }
}
