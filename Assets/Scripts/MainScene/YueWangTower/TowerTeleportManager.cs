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

    [Header("过渡配置")]
    [SerializeField] private float teleportFadeDuration = 0.5f;

    private int currentTowerLevel = 0;
    private bool isTeleporting = false;

    public bool IsTeleporting => isTeleporting;
    public int CurrentTowerLevel => currentTowerLevel;

    public void RestoreLevel(int level) => currentTowerLevel = level;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    private void OnDisable()
    {
        if (!isTeleporting)
            return;

        isTeleporting = false;
        PlayerControlGate.Release(PlayerControlSource.TowerTeleport);
    }

    public void TeleportToTower(int level)
    {
        if (PlayerControlGate.IsBlocked(PlayerControlChannel.Teleport))
            return;

        if (isTeleporting)
        {
            Debug.LogWarning("[TowerTeleport] 正在传送中，请稍后再试");
            return;
        }

        Transform targetPoint = level switch
        {
            1 => tower1SpawnPoint,
            2 => tower2SpawnPoint,
            3 => tower3SpawnPoint,
            _ => null
        };

        if (targetPoint == null)
        {
            Debug.LogError($"[TowerTeleport] 无效的塔层: {level}，或传送点未配置");
            return;
        }

        StartCoroutine(TeleportRoutine(targetPoint, level));
    }

    public void TeleportToExit()
    {
        if (PlayerControlGate.IsBlocked(PlayerControlChannel.Teleport))
            return;

        if (isTeleporting)
        {
            Debug.LogWarning("[TowerTeleport] 正在传送中，请稍后再试");
            return;
        }

        if (towerExitPoint == null)
        {
            Debug.LogError("[TowerTeleport] 塔外返回点未配置");
            return;
        }

        StartCoroutine(TeleportRoutine(towerExitPoint, 0));
    }

    public void TeleportToFloor(int floor)
    {
        if (floor < 1 || floor > 3)
        {
            Debug.LogError($"[TowerTeleport] 无效的楼层: {floor}");
            return;
        }
        TeleportToTower(floor);
    }

    private IEnumerator TeleportRoutine(Transform targetPoint, int targetLevel)
    {
        isTeleporting = true;
        PlayerControlGate.Acquire(
            PlayerControlSource.TowerTeleport,
            PlayerControlChannel.Move | PlayerControlChannel.Look | PlayerControlChannel.Teleport);

        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.SetFadeDuration(teleportFadeDuration);
            SceneTransitionManager.Instance.FadeOut();
            while (SceneTransitionManager.Instance.IsFading)
                yield return null;
        }
        else
        {
            yield return new WaitForSeconds(teleportFadeDuration);
        }

        PlayerControl player = FindPlayer();
        if (player != null)
        {
            Rigidbody rb = player.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            player.transform.position = targetPoint.position;
            Quaternion targetRotation = targetPoint.rotation;
            targetRotation.eulerAngles = new Vector3(0, targetRotation.eulerAngles.y, 0);
            player.transform.rotation = targetRotation;

            Debug.Log($"[TowerTeleport] 玩家已传送到: {targetPoint.name}, 位置: {targetPoint.position}");
        }

        currentTowerLevel = targetLevel;

        PlayerCameraController camCtrl = FindCameraController();
        if (camCtrl != null)
            camCtrl.ForceReset(true);

        yield return new WaitForSeconds(0.1f);

        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.FadeIn();
        }

        isTeleporting = false;
        PlayerControlGate.Release(PlayerControlSource.TowerTeleport);
        NPCGameStateManager.Instance?.CaptureCheckpoint();
        NPCGameStateManager.Instance?.SaveNow();
        Debug.Log($"[TowerTeleport] 传送完成，当前塔层: {currentTowerLevel}");
    }

    private PlayerControl FindPlayer()
    {
        PlayerControl player = FindFirstObjectByType<PlayerControl>();
        if (player == null)
            Debug.LogWarning("[TowerTeleport] 未找到PlayerControl");
        return player;
    }

    private PlayerCameraController FindCameraController()
    {
        PlayerCameraController camCtrl = FindFirstObjectByType<PlayerCameraController>();
        return camCtrl;
    }
}
