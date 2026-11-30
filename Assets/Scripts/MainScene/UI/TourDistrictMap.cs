using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using YuewangTower.Input;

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
    private RectTransform atlasOverlay;
    private RectTransform atlasMap;
    private RectTransform atlasPlayer;
    private RectTransform atlasMain;
    private RectTransform atlasMainBanner;
    private RectTransform atlasRoute;
    private TMP_Text atlasMainTitle;
    private TMP_Text atlasSummary;
    private bool previousCursorMode;
    private readonly List<(StoryConfig.Act Act, Image Background, TMP_Text Title, TMP_Text Description, TMP_Text State)> chapterRows = new();
    private readonly List<(StoryObjective Objective, TMP_Text Title, TMP_Text State)> sideRows = new();
    private readonly List<(StoryObjective Objective, Transform Point, RectTransform Marker, RectTransform Banner)> atlasSideMarkers = new();
    private readonly List<(StoryObjective Objective, Transform Point, RectTransform Marker, RectTransform Banner)> activeSideMarkers = new();
    private readonly List<Rect> placedBannerRects = new();
    private readonly List<Rect> markerCoreRects = new();
    private static readonly Vector2[] SideBannerOffsets =
    {
        new(0f, -22f), new(0f, 22f),
        new(88f, 0f), new(-88f, 0f),
        new(64f, 22f), new(-64f, 22f),
        new(64f, -22f), new(-64f, -22f),
        new(0f, -48f), new(0f, 48f)
    };
    private bool IsAtlasOpen => atlasOverlay != null && atlasOverlay.gameObject.activeSelf;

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
                plaqueFont, 16, GameplayOverlay.Paper, TextAlignmentOptions.Center,
                "舆图 · " + GameInput.ToggleMap.GetBindingDisplayString());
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
        if (atlasOverlay != null) Destroy(atlasOverlay.gameObject);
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

    private void OnDisable()
    {
        StoryProgressionManager.OnProgressChanged -= RefreshObjectives;
        if (IsAtlasOpen) SetAtlasOpen(false);
    }

    private void RefreshObjectives()
    {
        var tracked = StoryProgressionManager.Instance?.GetTrackedObjectives();
        mainPoint = sidePoint = null;
        foreach (var location in locations)
        {
            if (location.objectiveId == tracked?.main?.id) mainPoint = location.point;
            if (location.objectiveId == tracked?.side?.id) sidePoint = location.point;
        }
        if (IsAtlasOpen) RefreshAtlas();
    }

    private void Update()
    {
        if (IsAtlasOpen)
        {
            if (!GameplayOverlay.IsMainSceneVisible || GameInput.ToggleMap.WasPressedThisFrame() ||
                GameInput.DialogueCancel.WasPressedThisFrame()) SetAtlasOpen(false);
            return;
        }
        if (GameInput.ToggleMap.WasPressedThisFrame() && GameplayOverlay.CanOpen(PlayerControlSource.Map) &&
            (TowerTeleportManager.Instance?.CurrentTowerLevel ?? 0) == 0 &&
            !(MoYanBossController.Instance?.IsEncounterRunning ?? false)) SetAtlasOpen(true);
    }

    private void SetAtlasOpen(bool open)
    {
        if (open == IsAtlasOpen) return;
        if (open)
        {
            if (atlasOverlay == null) BuildAtlas();
            previousCursorMode = CursorController.SystemUIMode;
            atlasOverlay.gameObject.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(null);
            GameFlowManager.Instance.PauseGame(PlayerControlSource.Map);
            CursorController.SetUIMode(true);
            RefreshObjectives();
        }
        else
        {
            atlasOverlay.gameObject.SetActive(false);
            GameFlowManager.Instance?.ResumeGame(PlayerControlSource.Map);
            CursorController.SetUIMode(previousCursorMode);
        }
    }

    private void BuildAtlas()
    {
        var story = StoryProgressionManager.Instance;
        atlasOverlay = GameplayOverlay.CreateCanvas("WorldMapOverlay", 920);
        GameplayOverlay.Fill(atlasOverlay, new Color(.025f, .035f, .03f, .88f));
        var panel = GameplayOverlay.AnchoredRect(atlasOverlay, "WorldMapScroll", Vector2.one * .5f,
            Vector2.one * .5f, Vector2.one * .5f, 0, 0, 1480, 790);
        GameplayOverlay.Fill(panel, Color.white, GameplayOverlay.Ornate("ScrollBrocadeFrame"));
        foreach (float x in new[] { -12f, 1492f })
        {
            var roller = GameplayOverlay.OrnateImage(panel, "SideRoller", Vector2.up, Vector2.one * .5f,
                x, -395, 800, 26, "ScrollRoller", Color.white);
            roller.rectTransform.localEulerAngles = new Vector3(0, 0, 90);
        }
        var ruleColor = new Color(.55f, .28f, .19f, .3f);
        GameplayOverlay.Fill(GameplayOverlay.Rect(panel, "Divider", 742, 60, 1, 660), ruleColor).raycastTarget = false;
        var seal = GameplayOverlay.OrnateImage(panel, "MapSeal", Vector2.up, Vector2.up, 62, -52, 30, 30, "SealBadge", Color.white);
        GameplayOverlay.Label(GameplayOverlay.Rect(seal.transform, "Glyph", 0, 0, 30, 30), sealFont, 18,
            GameplayOverlay.Paper, TextAlignmentOptions.Center, "舆");
        GameplayOverlay.Label(GameplayOverlay.Rect(panel, "Title", 108, 46, 430, 46), sealFont, 29,
            GameplayOverlay.Ink, TextAlignmentOptions.Left, "越王楼全区堪舆图");
        GameplayOverlay.Label(GameplayOverlay.Rect(panel, "NorthHint", 514, 54, 190, 30), plaqueFont, 16,
            GameplayOverlay.Muted, TextAlignmentOptions.Right, "北 · 越王楼中轴线");
        GameplayOverlay.OrnateImage(panel, "CompassRing", Vector2.up, Vector2.up, 70, -115, 610, 610,
            "BronzeCompassRing", Color.white);
        atlasMap = GameplayOverlay.Rect(panel, "AtlasMap", 96, 141, 558, 558);
        var image = atlasMap.gameObject.AddComponent<RawImage>();
        image.texture = playerMarker.parent.GetComponent<RawImage>().texture;
        image.raycastTarget = false;
        atlasRoute = GameplayOverlay.Rect(atlasMap, "ObjectiveDirection", 0, 0, 0, 2);
        atlasRoute.anchorMin = atlasRoute.anchorMax = Vector2.one * .5f;
        atlasRoute.pivot = new Vector2(0, .5f);
        GameplayOverlay.Fill(atlasRoute, new Color(.66f, .20f, .15f, .55f)).raycastTarget = false;
        atlasMain = GameplayOverlay.AnchoredRect(atlasMap, "MainObjective", Vector2.one * .5f, Vector2.one * .5f,
            Vector2.one * .5f, 0, 0, 36, 36);
        GameplayOverlay.Label(atlasMain, plaqueFont, 32, GameplayOverlay.Cinnabar, TextAlignmentOptions.Center, "●");
        atlasMainBanner = GameplayOverlay.OrnateImage(atlasMain, "Banner", Vector2.one * .5f, Vector2.one * .5f,
            0, 34, 238, 36, "InkBrushSweep", GameplayOverlay.Cinnabar).rectTransform;
        atlasMainTitle = GameplayOverlay.Label(GameplayOverlay.Rect(atlasMainBanner, "Title", 8, 0, 222, 36),
            plaqueFont, 16, GameplayOverlay.Paper, TextAlignmentOptions.Center, "");
        foreach (var location in locations)
        {
            var objective = story.Objectives.FirstOrDefault(o => o.id == location.objectiveId);
            if (objective == null || !objective.optional || location.point == null) continue;
            var marker = GameplayOverlay.AnchoredRect(atlasMap, "SideObjective_" + objective.id, Vector2.one * .5f,
                Vector2.one * .5f, Vector2.one * .5f, 0, 0, 28, 28);
            GameplayOverlay.Label(marker, plaqueFont, 24, new Color32(45, 111, 101, 255), TextAlignmentOptions.Center, "◆");
            var banner = GameplayOverlay.OrnateImage(marker, "Banner", Vector2.one * .5f, Vector2.one * .5f,
                0, -22, 146, 26, "InkBrushSweep", GameplayOverlay.InkDark).rectTransform;
            GameplayOverlay.Label(GameplayOverlay.Rect(banner, "Title", 6, 0, 134, 26), plaqueFont,
                14, GameplayOverlay.Paper, TextAlignmentOptions.Center, objective.title);
            atlasSideMarkers.Add((objective, location.point, marker, banner));
        }
        atlasPlayer = GameplayOverlay.AnchoredRect(atlasMap, "Player", Vector2.one * .5f, Vector2.one * .5f,
            Vector2.one * .5f, 0, 0, 38, 38);
        var player = GameplayOverlay.Label(atlasPlayer, plaqueFont, 34, GameplayOverlay.Jade, TextAlignmentOptions.Center, "▲");
        player.outlineColor = GameplayOverlay.InkDark;
        player.outlineWidth = .18f;
        GameplayOverlay.Label(GameplayOverlay.Rect(panel, "Legend", 72, 730, 630, 30), plaqueFont, 14,
            GameplayOverlay.Muted, TextAlignmentOptions.Left, "朱砂 · 主线　　青碧 · 可选支线　　箭头 · 当前朝向");
        GameplayOverlay.Label(GameplayOverlay.Rect(panel, "JourneyTitle", 786, 46, 400, 46), sealFont, 29,
            GameplayOverlay.Ink, TextAlignmentOptions.Left, "五章剧情行程");
        atlasSummary = GameplayOverlay.Label(GameplayOverlay.Rect(panel, "Summary", 1176, 55, 235, 30), plaqueFont,
            16, GameplayOverlay.Cinnabar, TextAlignmentOptions.Right, "");
        GameplayOverlay.Fill(GameplayOverlay.Rect(panel, "JourneyRule", 786, 96, 625, 1), ruleColor).raycastTarget = false;
        float chapterHeight = 336f / story.Acts.Count;
        int row = 0;
        foreach (var act in story.Acts)
        {
            var rect = GameplayOverlay.Rect(panel, "Chapter_" + act.actNumber, 778, 108 + row++ * chapterHeight, 645, chapterHeight - 2);
            var background = GameplayOverlay.Fill(GameplayOverlay.Rect(rect, "BrushWash", -12, -12, 682, 82), Color.clear, GameplayOverlay.Ornate("InkBrushSweep"));
            background.type = Image.Type.Simple;
            background.raycastTarget = false;
            var title = GameplayOverlay.Label(GameplayOverlay.Rect(rect, "Title", 12, 7, 468, 25), sealFont, 22,
                GameplayOverlay.Ink, TextAlignmentOptions.Left, act.actNumber.ToString("D2") + " · " + act.actName);
            var description = GameplayOverlay.Label(GameplayOverlay.Rect(rect, "Description", 12, 33, 594, 22), plaqueFont, 15,
                GameplayOverlay.Muted, TextAlignmentOptions.Left, act.mapDescription);
            var state = GameplayOverlay.Label(GameplayOverlay.Rect(rect, "State", 494, 7, 110, 25), plaqueFont, 16,
                GameplayOverlay.Muted, TextAlignmentOptions.Right, "");
            chapterRows.Add((act, background, title, description, state));
        }
        GameplayOverlay.Fill(GameplayOverlay.Rect(panel, "SideRule", 786, 457, 625, 1), ruleColor).raycastTarget = false;
        GameplayOverlay.Label(GameplayOverlay.Rect(panel, "SideTitle", 790, 473, 600, 30), sealFont, 22,
            GameplayOverlay.Cinnabar, TextAlignmentOptions.Left, "可选支线 · 不阻断通关");
        var viewport = GameplayOverlay.Rect(panel, "SideQuestList", 790, 518, 625, 184);
        GameplayOverlay.Fill(viewport, Color.clear);
        viewport.gameObject.AddComponent<RectMask2D>();
        var optional = story.Objectives.Where(o => o.optional).ToArray();
        var content = GameplayOverlay.Rect(viewport, "Content", 0, 0, 610, optional.Length * 66);
        var scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 24;
        for (int i = 0; i < optional.Length; i++)
        {
            var objective = optional[i];
            var title = GameplayOverlay.Label(GameplayOverlay.Rect(content, "Title_" + objective.id, 0, i * 66, 485, 26),
                plaqueFont, 18, GameplayOverlay.Ink, TextAlignmentOptions.Left, objective.title);
            GameplayOverlay.Label(GameplayOverlay.Rect(content, "Instruction_" + objective.id, 0, i * 66 + 28, 596, 36),
                plaqueFont, 14, GameplayOverlay.Muted, TextAlignmentOptions.TopLeft, objective.instruction);
            var state = GameplayOverlay.Label(GameplayOverlay.Rect(content, "State_" + objective.id, 490, i * 66, 110, 26),
                plaqueFont, 14, GameplayOverlay.Muted, TextAlignmentOptions.Right, "");
            sideRows.Add((objective, title, state));
        }
        GameplayOverlay.Label(GameplayOverlay.Rect(panel, "CloseHint", 790, 730, 445, 30), plaqueFont, 14,
            GameplayOverlay.Muted, TextAlignmentOptions.Left,
            "连线为目标方向 · " + GameInput.ToggleMap.GetBindingDisplayString() + " / " + GameInput.DialogueCancel.GetBindingDisplayString() + " 合卷");
        var closeRect = GameplayOverlay.Rect(panel, "CloseMap", 1255, 726, 150, 38);
        var closeImage = GameplayOverlay.Fill(closeRect, GameplayOverlay.InkDark, GameplayOverlay.Ornate("InkBrushSweep"));
        var close = closeRect.gameObject.AddComponent<Button>();
        close.targetGraphic = closeImage;
        close.onClick.AddListener(() => SetAtlasOpen(false));
        GameplayOverlay.Label(GameplayOverlay.Rect(closeRect, "Title", 0, 0, 150, 38), plaqueFont, 19,
            GameplayOverlay.Paper, TextAlignmentOptions.Center, "合卷　×");
        atlasOverlay.gameObject.SetActive(false);
    }

    private void RefreshAtlas()
    {
        var story = StoryProgressionManager.Instance;
        int complete = story.Objectives.Count(o => o.IsCompleted);
        bool mainDone = story.Objectives.Where(o => !o.optional).All(o => o.IsCompleted);
        atlasSummary.text = complete + " / " + story.Objectives.Count + " 项目标已完成";
        atlasMainTitle.text = "主线 · " + (story.GetTrackedObjectives().main?.title ?? "旅程已成");
        foreach (var row in chapterRows)
        {
            bool done = row.Act.actNumber < story.CurrentAct || mainDone;
            bool active = !done && row.Act.actNumber == story.CurrentAct;
            row.Background.color = active ? GameplayOverlay.Cinnabar : Color.clear;
            row.Title.color = active ? GameplayOverlay.Paper : GameplayOverlay.Ink;
            row.Description.color = active ? GameplayOverlay.Paper : GameplayOverlay.Muted;
            row.State.text = done ? "已毕" : active ? "进行中" : "待启";
            row.State.color = done ? new Color32(45, 111, 101, 255) : active ? GameplayOverlay.GoldBright : GameplayOverlay.Muted;
        }
        foreach (var row in sideRows)
        {
            row.State.text = row.Objective.IsCompleted ? "已完成" : row.Objective.IsAvailable ? "可探索" : "待开启";
            row.State.color = row.Objective.IsCompleted ? new Color32(45, 111, 101, 255) : GameplayOverlay.Muted;
            row.Title.color = row.Objective.IsAvailable || row.Objective.IsCompleted ? GameplayOverlay.Ink : GameplayOverlay.Muted;
        }
        var shown = new HashSet<Transform>();
        foreach (var marker in atlasSideMarkers)
            marker.Marker.gameObject.SetActive(marker.Objective.IsAvailable && !marker.Objective.IsCompleted &&
                marker.Point != mainPoint && shown.Add(marker.Point));
    }

    private void LateUpdate()
    {
        var rig = PlayerRigService.Active;
        if (IsAtlasOpen && rig != null)
        {
            UpdateMarker(atlasPlayer, rig.Root);
            UpdateMarker(atlasMain, mainPoint);
            atlasPlayer.localRotation = Quaternion.Euler(0, 0, -rig.ViewCamera.transform.eulerAngles.y);
            foreach (var marker in atlasSideMarkers)
                if (marker.Marker.gameObject.activeSelf) UpdateMarker(marker.Marker, marker.Point);
            atlasRoute.gameObject.SetActive(mainPoint != null);
            if (mainPoint != null)
            {
                var direction = atlasMain.anchoredPosition - atlasPlayer.anchoredPosition;
                atlasRoute.anchoredPosition = atlasPlayer.anchoredPosition;
                atlasRoute.sizeDelta = new Vector2(direction.magnitude, 2);
                atlasRoute.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            }
            ArrangeSideBanners();
        }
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

    private void ArrangeSideBanners()
    {
        if (atlasMap == null) return;
        activeSideMarkers.Clear();
        placedBannerRects.Clear();
        markerCoreRects.Clear();
        if (mainPoint != null && atlasMainBanner != null)
            placedBannerRects.Add(CenteredRect(atlasMain.anchoredPosition + atlasMainBanner.anchoredPosition, atlasMainBanner.sizeDelta, 2f));
        if (atlasPlayer != null) markerCoreRects.Add(CenteredRect(atlasPlayer.anchoredPosition, new Vector2(20f, 20f)));
        if (mainPoint != null) markerCoreRects.Add(CenteredRect(atlasMain.anchoredPosition, new Vector2(20f, 20f)));
        foreach (var marker in atlasSideMarkers)
        {
            if (!marker.Marker.gameObject.activeSelf) continue;
            activeSideMarkers.Add(marker);
            markerCoreRects.Add(CenteredRect(marker.Marker.anchoredPosition, new Vector2(18f, 18f)));
        }
        activeSideMarkers.Sort((a, b) =>
        {
            int yCmp = b.Marker.anchoredPosition.y.CompareTo(a.Marker.anchoredPosition.y);
            return yCmp != 0 ? yCmp : a.Marker.anchoredPosition.x.CompareTo(b.Marker.anchoredPosition.x);
        });
        float mapHalf = atlasMap.rect.width * .5f - 8f;
        foreach (var marker in activeSideMarkers)
        {
            var size = marker.Banner.sizeDelta;
            Vector2 bestOffset = SideBannerOffsets[0];
            Rect bestRect = default;
            float bestCost = float.MaxValue;
            for (int i = 0; i < SideBannerOffsets.Length; i++)
            {
                var center = marker.Marker.anchoredPosition + SideBannerOffsets[i];
                center.x = Mathf.Clamp(center.x, -mapHalf + size.x * .5f, mapHalf - size.x * .5f);
                center.y = Mathf.Clamp(center.y, -mapHalf + size.y * .5f, mapHalf - size.y * .5f);
                var candidate = CenteredRect(center, size, 2f);
                float cost = i * .01f;
                for (int j = 0; j < placedBannerRects.Count; j++) cost += OverlapArea(candidate, placedBannerRects[j]) * 100f;
                for (int j = 0; j < markerCoreRects.Count; j++) cost += OverlapArea(candidate, markerCoreRects[j]) * 25f;
                if (cost >= bestCost) continue;
                bestCost = cost;
                bestOffset = center - marker.Marker.anchoredPosition;
                bestRect = candidate;
            }
            marker.Banner.anchoredPosition = bestOffset;
            placedBannerRects.Add(bestRect);
        }
    }

    private static Rect CenteredRect(Vector2 center, Vector2 size, float padding = 0f) =>
        new(center.x - size.x * .5f - padding, center.y - size.y * .5f - padding, size.x + padding * 2f, size.y + padding * 2f);

    private static float OverlapArea(Rect a, Rect b)
    {
        float x = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
        float y = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
        return x > 0f && y > 0f ? x * y : 0f;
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
