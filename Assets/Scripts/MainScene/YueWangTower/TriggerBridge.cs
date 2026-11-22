using UnityEngine;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using YuewangTower.Input;

public class TriggerBridge : MonoBehaviour
{
    [SerializeField] private int fromFloor;
    [SerializeField] private int destinationFloor;
    [SerializeField] private float checkRadius = 1.5f;
    [SerializeField] private YueWangTowerInteraction ritual;
    private static readonly List<TriggerBridge> bridges = new List<TriggerBridge>();
    public string InteractionHint => $"[{GameInput.Interact.GetBindingDisplayString()}] " +
        (ritual != null && !StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.TOWER_STORY_COMPLETED)
            ? "与越王交谈并离楼" : destinationFloor == 0 ? "返回楼外" : $"前往第 {destinationFloor} 层");

    private void OnEnable() => bridges.Add(this);
    private void OnDisable() => bridges.Remove(this);

    public static TriggerBridge FindNearest(Vector3 position)
    {
        var tower = TowerTeleportManager.Instance;
        if (tower == null || !(GameFlowManager.Instance?.IsGameActive ?? false) ||
            (SceneTransitionManager.Instance?.IsFading ?? false) || tower.IsTeleporting ||
            PlayerControlGate.IsBlocked(PlayerControlChannel.Teleport)) return null;
        TriggerBridge nearest = null;
        float closest = float.PositiveInfinity;
        foreach (var bridge in bridges)
        {
            if (tower.CurrentTowerLevel != bridge.fromFloor) continue;
            float distance = (position - bridge.transform.position).sqrMagnitude;
            if (distance >= bridge.checkRadius * bridge.checkRadius || distance >= closest) continue;
            nearest = bridge;
            closest = distance;
        }
        return nearest;
    }

    public void Interact()
    {
        if (ritual != null && (ritual.IsRunning || ritual.TryStartAtExit())) return;
        TowerTeleportManager.Instance.TryTeleport(destinationFloor);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, checkRadius);
    }
}
