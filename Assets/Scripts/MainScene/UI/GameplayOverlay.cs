using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

internal static class GameplayOverlay
{
    private const string ThemePath = "TraditionalUI/Theme";
    private const string OrnatePrefix = "TraditionalUI/Ornate/";
    private static GameUITheme theme;
    private static readonly Dictionary<string, Sprite> ornateSprites = new Dictionary<string, Sprite>();
    public static GameUITheme Theme => theme != null ? theme : theme = Resources.Load<GameUITheme>(ThemePath);
    public static readonly Color Ink = new Color32(49, 45, 38, 255);
    public static readonly Color Muted = new Color32(87, 78, 66, 255);
    public static readonly Color Cinnabar = new Color32(142, 57, 43, 255);
    public static readonly Color Paper = new Color32(249, 246, 236, 255);
    public static readonly Color Gold = new Color32(214, 173, 99, 255);
    public static readonly Color GoldBright = new Color32(248, 218, 138, 255);
    public static readonly Color Ebony = new Color32(24, 18, 14, 238);
    public static readonly Color InkDark = new Color32(14, 18, 22, 240);
    public static readonly Color Jade = new Color32(98, 194, 173, 255);

    public static Sprite Ornate(string name)
    {
        if (ornateSprites.TryGetValue(name, out var cached) && cached != null) return cached;
        var sprite = Resources.Load<Sprite>(OrnatePrefix + name);
        ornateSprites[name] = sprite;
        return sprite;
    }

    public static bool IsSceneVisible(Scene scene) => scene.isLoaded && SceneManager.GetActiveScene() == scene &&
        (GameFlowManager.Instance == null || GameFlowManager.Instance.IsGameActive) &&
        !(OptimizedSceneManager.Instance?.IsTransitioning ?? false) && !(SceneTransitionManager.Instance?.IsFading ?? false);

    public static bool IsMainSceneVisible => (GameFlowManager.Instance?.IsGameActive ?? false) &&
        OptimizedSceneManager.Instance != null && string.IsNullOrEmpty(OptimizedSceneManager.Instance.CurrentSubScene) &&
        IsSceneVisible(SceneManager.GetSceneByName(OptimizedSceneManager.Instance.MainSceneName));

    public static bool CanOpen(PlayerControlSource source)
    {
        if ((source == PlayerControlSource.Inventory || source == PlayerControlSource.ItemReward) &&
            (MoYanBossController.Instance?.IsEncounterRunning ?? false)) return false;
        var flow = GameFlowManager.Instance;
        return IsMainSceneVisible && !flow.IsPaused &&
            !(DialoguesModern.Instance != null && DialoguesModern.Instance.IsDialogueActive) &&
            !PlayerControlGate.IsBlocked(PlayerControlChannel.All, source);
    }

    public static RectTransform CreateCanvas(string name, int order)
    {
        var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Object.DontDestroyOnLoad(root);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        return (RectTransform)root.transform;
    }

    public static RectTransform Rect(Transform parent, string name, float x, float y, float width, float height)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    public static RectTransform AnchoredRect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, float x, float y, float width, float height)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    public static Image Fill(RectTransform rect, Color color, Sprite sprite = null)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.sprite = sprite;
        if (sprite != null && sprite.border.sqrMagnitude > 0) image.type = Image.Type.Sliced;
        return image;
    }

    public static Image OrnateImage(Transform parent, string name, Vector2 anchor, Vector2 pivot, float x, float y, float w, float h, string spriteName, Color color)
    {
        var rect = AnchoredRect(parent, name, anchor, anchor, pivot, x, y, w, h);
        var image = Fill(rect, color, Ornate(spriteName));
        image.raycastTarget = false;
        return image;
    }

    public static void ApplyDeckledFrame(Image image, Sprite fallback = null)
    {
        var sprite = Ornate("DeckledPaperFrame") ?? fallback;
        image.sprite = sprite;
        image.type = sprite != null && sprite.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
        image.color = Color.white;
    }

    public static void AddGoldTrim(Transform parent, float insetX, float yFromTop, float yFromBottom)
    {
        var lineColor = new Color(0.84f, 0.68f, 0.38f, 0.72f);
        var top = AnchoredRect(parent, "TopGoldTrim", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(.5f, 1f), 0, -yFromTop, -insetX * 2f, 1f);
        Fill(top, lineColor).raycastTarget = false;
        var bottom = AnchoredRect(parent, "BottomGoldTrim", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(.5f, 0f), 0, yFromBottom, -insetX * 2f, 1f);
        Fill(bottom, lineColor).raycastTarget = false;
    }

    public static void AddSlimRollers(RectTransform parent, float height = 18f)
    {
        var top = AnchoredRect(parent, "TopRoller", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(.5f, .5f), 0, -2, 16f, height);
        Fill(top, Color.white, Ornate("ScrollRoller")).raycastTarget = false;
        var bottom = AnchoredRect(parent, "BottomRoller", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(.5f, .5f), 0, 2, 16f, height);
        Fill(bottom, Color.white, Ornate("ScrollRoller")).raycastTarget = false;
    }

    public static TMP_FontAsset CreateFont(Font source) =>
        TMP_FontAsset.CreateFontAsset(source, 56, 6, GlyphRenderMode.SDFAA, 1024, 1024);

    public static void ReleaseFont(TMP_FontAsset font)
    {
        if (font == null) return;
        foreach (var atlas in font.atlasTextures) Object.Destroy(atlas);
        Object.Destroy(font.material);
        Object.Destroy(font);
    }

    public static TMP_Text Label(RectTransform rect, TMP_FontAsset font, int size, Color color, TextAlignmentOptions alignment, string content)
    {
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.fontSize = size;
        label.color = color;
        label.alignment = alignment;
        label.text = content;
        label.raycastTarget = false;
        return label;
    }
}

