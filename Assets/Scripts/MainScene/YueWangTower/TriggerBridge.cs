using UnityEngine;

public class TriggerBridge : MonoBehaviour
{
    [SerializeField] private int fromFloor;
    [SerializeField] private int destinationFloor;
    [SerializeField] private float checkRadius = 1.5f;
    [SerializeField] private YueWangTowerInteraction ritual;
    private bool wasInRange;

    private void Update()
    {
        var tower = TowerTeleportManager.Instance;
        if (tower == null || tower.CurrentTowerLevel != fromFloor)
        {
            wasInRange = false;
            return;
        }
        if (!(GameFlowManager.Instance?.IsGameActive ?? false) ||
            (SceneTransitionManager.Instance?.IsFading ?? false) || tower.IsTeleporting ||
            PlayerControlGate.IsBlocked(PlayerControlChannel.Teleport)) return;

        var player = PlayerRigService.Active;
        bool inRange = player != null &&
            (player.Root.position - transform.position).sqrMagnitude < checkRadius * checkRadius;
        bool entered = inRange && !wasInRange;
        wasInRange = inRange;
        if (!entered) return;

        if (ritual != null && (ritual.IsRunning || ritual.TryStartAtExit())) return;
        tower.TryTeleport(destinationFloor);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, checkRadius);
    }
}
