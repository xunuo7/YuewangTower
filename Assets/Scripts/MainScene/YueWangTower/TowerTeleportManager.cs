using System;
using System.Collections;
using UnityEngine;

public class TowerTeleportManager : MonoBehaviour
{
    public static TowerTeleportManager Instance { get; private set; }

    [Header("传送目标点")]
    [SerializeField] private Transform tower1SpawnPoint;
    [SerializeField] private Transform tower2SpawnPoint;
    [SerializeField] private Transform tower3SpawnPoint;
    [SerializeField] private Transform towerExitPoint;
    [SerializeField] private float teleportFadeDuration = 0.5f;

    private Coroutine teleport;
    public bool IsTeleporting { get; private set; }
    public int CurrentTowerLevel { get; private set; }

    public void RestoreLevel(int level) => CurrentTowerLevel = level;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void OnDisable()
    {
        if (!IsTeleporting) return;
        StopCoroutine(teleport);
        IsTeleporting = false;
        PlayerControlGate.Release(PlayerControlSource.TowerTeleport);
    }

    public void TeleportToFloor(int floor)
    {
        if (floor < 1 || floor > 3)
        {
            Debug.LogError($"[TowerTeleport] 无效的楼层: {floor}");
            return;
        }
        TryTeleport(floor);
    }

    public void TeleportToExit() => TryTeleport(0);

    internal bool TryTeleport(int level, Action onComplete = null)
    {
        if (IsTeleporting || PlayerControlGate.IsBlocked(PlayerControlChannel.Teleport)) return false;

        Transform target = GetDestination(level);
        if (target == null)
        {
            Debug.LogError($"[TowerTeleport] 无效的塔层: {level}，或传送点未配置");
            return false;
        }

        var rig = PlayerRigService.Active;
        if (rig == null) return false;
        teleport = StartCoroutine(TeleportRoutine(rig, target, level, onComplete));
        return true;
    }

    internal Transform GetDestination(int level) => level switch
    {
        0 => towerExitPoint,
        1 => tower1SpawnPoint,
        2 => tower2SpawnPoint,
        3 => tower3SpawnPoint,
        _ => null
    };

    private IEnumerator TeleportRoutine(IPlayerRig rig, Transform target, int level, Action onComplete)
    {
        IsTeleporting = true;
        PlayerControlGate.Acquire(PlayerControlSource.TowerTeleport,
            PlayerControlChannel.Move | PlayerControlChannel.Look | PlayerControlChannel.Teleport);

        var transition = SceneTransitionManager.Instance;
        if (transition != null)
        {
            transition.SetFadeDuration(teleportFadeDuration);
            transition.FadeOut();
            while (transition.IsFading) yield return null;
        }
        else yield return new WaitForSeconds(teleportFadeDuration);

        rig.SetPose(target.position, Quaternion.Euler(0, target.eulerAngles.y, 0));
        rig.ForceReset();
        var camera = rig.ViewCamera != null ? rig.ViewCamera.GetComponent<PlayerCameraController>() : null;
        if (camera != null) camera.ForceReset(true);
        CurrentTowerLevel = level;

        if (transition != null)
        {
            transition.FadeIn();
            while (transition.IsFading) yield return null;
        }
        else yield return null;

        IsTeleporting = false;
        teleport = null;
        PlayerControlGate.Release(PlayerControlSource.TowerTeleport);
        NPCGameStateManager.Instance?.CaptureCheckpoint();
        NPCGameStateManager.Instance?.SaveNow();
        onComplete?.Invoke();
    }
}
