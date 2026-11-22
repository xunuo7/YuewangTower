using System;
using UnityEngine;

public sealed class TourDistrictMap : MonoBehaviour
{
    [Serializable]
    public struct ObjectiveLocation
    {
        public string objectiveId;
        public Transform point;
    }

    [SerializeField] private Canvas mapCanvas;
    [SerializeField] private RectTransform playerMarker;
    [SerializeField] private RectTransform mainMarker;
    [SerializeField] private RectTransform sideMarker;
    [SerializeField] private Vector2 worldCenter;
    [SerializeField] private float worldRadius;
    [SerializeField] private ObjectiveLocation[] locations;

    private Transform mainPoint;
    private Transform sidePoint;

    public void Configure(Canvas canvas, RectTransform player, RectTransform main, RectTransform side,
        Vector2 center, float radius, ObjectiveLocation[] objectives)
    {
        mapCanvas = canvas;
        playerMarker = player;
        mainMarker = main;
        sideMarker = side;
        worldCenter = center;
        worldRadius = radius;
        locations = objectives;
    }

    private void OnEnable()
    {
        StoryProgressionManager.OnProgressChanged += RefreshObjectives;
        RefreshObjectives();
    }

    private void OnDisable() => StoryProgressionManager.OnProgressChanged -= RefreshObjectives;

    private void RefreshObjectives()
    {
        var tracked = StoryProgressionManager.Instance?.GetTrackedObjectives();
        mainPoint = sidePoint = null;
        foreach (var location in locations)
        {
            if (location.objectiveId == tracked?.main?.id) mainPoint = location.point;
            if (location.objectiveId == tracked?.side?.id) sidePoint = location.point;
        }
    }

    private void LateUpdate()
    {
        var rig = PlayerRigService.Active;
        mapCanvas.enabled = rig != null && GameplayOverlay.IsMainSceneVisible && !(MoYanBossController.Instance?.IsEncounterRunning ?? false) &&
            !PlayerControlGate.IsBlocked(PlayerControlChannel.UI) &&
            !PlayerControlGate.IsBlocked(PlayerControlChannel.Move) &&
            !(GameFlowManager.Instance?.IsPaused ?? false) &&
            (TowerTeleportManager.Instance?.CurrentTowerLevel ?? 0) == 0 &&
            !(DialoguesModern.Instance != null && DialoguesModern.Instance.IsDialogueActive);
        if (!mapCanvas.enabled) return;

        UpdateMarker(playerMarker, rig.Root);
        UpdateMarker(mainMarker, mainPoint);
        UpdateMarker(sideMarker, sidePoint);
        var heading = rig.ViewCamera.transform.forward;
        playerMarker.localRotation = Quaternion.Euler(0f,0f,-Mathf.Atan2(heading.x, heading.z)*Mathf.Rad2Deg);
    }

    private void UpdateMarker(RectTransform marker, Transform point)
    {
        marker.gameObject.SetActive(point != null);
        if (point == null) return;
        var normalized = (new Vector2(point.position.x,point.position.z) - worldCenter) / worldRadius;
        marker.anchoredPosition = Vector2.ClampMagnitude(normalized,.93f) *
            (((RectTransform)marker.parent).rect.width * .5f);
    }
}
