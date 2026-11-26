using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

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
    private RectTransform paleWashRing;
    private RectTransform inkRing;
    private RectTransform goldDustRing;
    private RectTransform mainPulse;
    private TMP_FontAsset plaqueFont;
    private TMP_FontAsset sealFont;

    private void Awake()
    {
        if (playerMarker == null || mapCanvas == null) return;
        var mapRoot = (RectTransform)playerMarker.parent;
        // 给外圈飞白墨环留出安全边距，内部圆形实机舆图尺寸与坐标保持不变。
        mapRoot.anchoredPosition = new Vector2(56f, -104f);
        var oldTitle = mapRoot.Find("图名");
        if (oldTitle != null) oldTitle.gameObject.SetActive(false);

        int mapIndex = mapRoot.GetSiblingIndex();
        var center = mapRoot.anchoredPosition + new Vector2(mapRoot.sizeDelta.x * .5f, -mapRoot.sizeDelta.y * .5f);
        // 紧凑外圈：淡青墨晕 + 收敛小墨渍（不铺大晕染）+ 粗犷飞白墨环 + 微弱鎏金粉尘
        var compactSplat = GameplayOverlay.OrnateImage(mapCanvas.transform, "MapInkSplat", Vector2.up, new Vector2(.5f, .5f),
            center.x, center.y, 272f, 272f, "InkSplatCompact", new Color(0.05f, 0.08f, 0.10f, 0.36f));
        compactSplat.rectTransform.SetSiblingIndex(mapIndex);
        paleWashRing = GameplayOverlay.OrnateImage(mapCanvas.transform, "PaleWashRing", Vector2.up, new Vector2(.5f, .5f),
            center.x, center.y, 282f, 282f, "InkCircleRing", new Color(0.20f, 0.30f, 0.34f, 0.45f)).rectTransform;
        paleWashRing.localEulerAngles = new Vector3(0f, 0f, 72f);
        paleWashRing.SetSiblingIndex(mapIndex + 1);

        inkRing = GameplayOverlay.OrnateImage(mapCanvas.transform, "InkCircleRing", Vector2.up, new Vector2(.5f, .5f),
            center.x, center.y, 270f, 270f, "InkCircleRing", new Color(0.05f, 0.07f, 0.09f, 0.94f)).rectTransform;
        inkRing.localEulerAngles = new Vector3(0f, 0f, -18f);
        inkRing.SetSiblingIndex(mapIndex + 3);

        goldDustRing = GameplayOverlay.OrnateImage(mapCanvas.transform, "GoldDustRing", Vector2.up, new Vector2(.5f, .5f),
            center.x, center.y, 258f, 258f, "InkCircleRing", new Color(0.86f, 0.70f, 0.38f, 0.34f)).rectTransform;
        goldDustRing.localEulerAngles = new Vector3(0f, 0f, 140f);
        goldDustRing.SetSiblingIndex(mapIndex + 4);

        var plaque = GameplayOverlay.OrnateImage(mapCanvas.transform, "MapNameplate", Vector2.up, new Vector2(.5f, .5f),
            center.x, center.y - 144f, 240f, 50f, "InkBrushSweep", GameplayOverlay.InkDark);
        plaque.rectTransform.SetAsLastSibling();
        var theme = GameplayOverlay.Theme;
        if (theme != null && theme.textFont != null)
        {
            plaqueFont = GameplayOverlay.CreateFont(theme.textFont);
            sealFont = GameplayOverlay.CreateFont(theme.brushFont != null ? theme.brushFont : theme.textFont);
            GameplayOverlay.Label(GameplayOverlay.AnchoredRect(plaque.rectTransform, "Title", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), -10f, 0, 150, 30),
                plaqueFont, 18, GameplayOverlay.Paper, TextAlignmentOptions.Center, "越王楼舆图");
            var seal = GameplayOverlay.OrnateImage(plaque.rectTransform, "MapSeal", new Vector2(1f, .5f), new Vector2(.5f, .5f), -34f, 0, 24f, 24f, "SealBadge", Color.white);
            GameplayOverlay.Label(GameplayOverlay.AnchoredRect(seal.rectTransform, "SealChar", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), 0, 0, 22, 22),
                sealFont, 14, GameplayOverlay.Paper, TextAlignmentOptions.Center, "舆");
        }

        if (mainMarker != null)
        {
            var pulseRect = GameplayOverlay.AnchoredRect(mainMarker, "MainPulse", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), 0, 0, 24, 24);
            var pulseImg = GameplayOverlay.Fill(pulseRect, new Color(0.86f, 0.25f, 0.18f, 0.55f), GameplayOverlay.Ornate("InkCircleRing"));
            pulseImg.raycastTarget = false;
            mainPulse = pulseRect;
        }
    }

    private void OnDestroy()
    {
        GameplayOverlay.ReleaseFont(plaqueFont);
        GameplayOverlay.ReleaseFont(sealFont);
    }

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

        if (paleWashRing != null) paleWashRing.Rotate(0f, 0f, -Time.unscaledDeltaTime * 3.5f);
        if (goldDustRing != null) goldDustRing.Rotate(0f, 0f, Time.unscaledDeltaTime * 4.5f);
        if (mainPulse != null && mainMarker != null && mainMarker.gameObject.activeSelf)
        {
            float pulse = 1f + Mathf.PingPong(Time.unscaledTime * 1.4f, 0.65f);
            mainPulse.localScale = new Vector3(pulse, pulse, 1f);
        }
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
