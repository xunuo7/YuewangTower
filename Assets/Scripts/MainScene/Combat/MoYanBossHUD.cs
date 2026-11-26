using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>战斗信息、山雨墨染滤镜与演出按钮；数值和流程由 MoYanBossController 持有。</summary>
public sealed class MoYanBossHUD : MonoBehaviour
{
    [SerializeField] private Font bodyFont;
    private MoYanBossController boss;
    private RectTransform overlay, playerOrbRing;
    private GameObject bars, playerBox, cinematicTop, cinematicBottom, result;
    private Image bossFill, bossTrail, playerFill, playerTrail, flash, windowHintBg, resultSeal;
    private RawImage[] rainLayers;
    private TMP_Text bossValue, bossHpText, playerValue, instruction, caption, cinematicTitle, resultTitle, resultText, resultSealText;
    private Button skip, primary, secondary;
    private TMP_FontAsset font;
    private Volume stormVolume;
    private VolumeProfile stormProfile;
    private float flashTime, bossTrailRatio = 1f, playerTrailRatio = 1f;
    private const float ResultButtonWidth = 242f, ResultPrimaryRowY = 240f, ResultCenteredX = 199f, ResultLeftX = 62f, ResultRightX = 336f, ResultMenuRowY = 302f;
    private static readonly Color CaptionColor = new Color(.98f, .94f, .84f);
    private static readonly Color Phase2Color = new Color(.22f, .72f, .64f, 1f);
    private static readonly Color PlayerJadeColor = new Color(.24f, .84f, .72f, 1f);
    private static readonly Vector2[] RainSpeeds = { new Vector2(.34f, 1.45f), new Vector2(.52f, 2.05f) };

    private void Start()
    {
        boss = GetComponent<MoYanBossController>();
        font = GameplayOverlay.CreateFont(bodyFont);
        overlay = GameplayOverlay.CreateCanvas("MoYanBattleHUD", 225);
        var rainTex = GameplayOverlay.Ornate("StormRainOverlay")?.texture;
        rainLayers = new[]
        {
            CreateRainLayer("StormRainFar", rainTex, new Rect(0f, 0f, 4.2f, 2.4f), new Color(0.76f, 0.87f, 0.94f, .18f)),
            CreateRainLayer("StormRainNear", rainTex, new Rect(.35f, .15f, 3.0f, 1.75f), new Color(0.84f, 0.93f, 0.98f, .24f))
        };
        flash = GameplayOverlay.Fill(GameplayOverlay.Rect(overlay, "DamageFlash", 0, 0, 1600, 900), Color.clear);
        GameplayOverlay.Stretch(flash.rectTransform);
        flash.raycastTarget = false;

        BuildStormFilter();
        BuildBossBar();
        BuildPlayerBar();
        BuildCinematicChrome();
        BuildResultPanel();
        overlay.gameObject.SetActive(false);
    }

    private void BuildStormFilter()
    {
        var host = new GameObject("MoYanStormFilter", typeof(Volume));
        DontDestroyOnLoad(host);
        stormVolume = host.GetComponent<Volume>();
        stormVolume.isGlobal = true;
        stormVolume.priority = 5f;
        stormVolume.weight = 0f;
        stormProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        var color = stormProfile.Add<ColorAdjustments>(true);
        color.saturation.Override(-50f);
        color.contrast.Override(20f);
        color.postExposure.Override(-0.08f);
        color.colorFilter.Override(new Color(0.74f, 0.87f, 0.95f, 1f));
        var vignette = stormProfile.Add<Vignette>(true);
        vignette.color.Override(new Color(0.03f, 0.06f, 0.08f, 1f));
        vignette.intensity.Override(0.30f);
        vignette.smoothness.Override(0.45f);
        var grain = stormProfile.Add<FilmGrain>(true);
        grain.intensity.Override(0.10f);
        stormVolume.sharedProfile = stormProfile;
    }

    private void BuildBossBar()
    {
        var panel = GameplayOverlay.AnchoredRect(overlay, "HealthBars", new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(.5f, 1f), 0, -6, 1040, 148);
        bars = panel.gameObject;

        // 宽幅狂草重墨飞白横扫（左右笔锋伸出黑色屋檐之外）+ 紧凑墨渍飞溅
        var inkColor = new Color(0.02f, 0.03f, 0.04f, 0.97f);
        GameplayOverlay.OrnateImage(panel, "InkSplatLeft", new Vector2(.5f, 1f), new Vector2(.5f, .5f), -392, -42, 162, 138, "InkSplatCompact", inkColor);
        var rightSplat = GameplayOverlay.OrnateImage(panel, "InkSplatRight", new Vector2(.5f, 1f), new Vector2(.5f, .5f), 392, -42, 162, 138, "InkSplatCompact", inkColor);
        rightSplat.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
        GameplayOverlay.OrnateImage(panel, "InkSweepUpper", new Vector2(.5f, 1f), new Vector2(.5f, .5f), -12, -40, 940, 106, "InkBrushSweep", inkColor);
        GameplayOverlay.OrnateImage(panel, "InkSweepLower", new Vector2(.5f, 1f), new Vector2(.5f, .5f), 18, -50, 860, 78, "InkBrushSweep", new Color(0.04f, 0.05f, 0.06f, 0.90f));

        var phaseSeal = GameplayOverlay.OrnateImage(panel, "PhaseSeal", Vector2.up, Vector2.up, 278, -14, 34, 34, "SealBadge", Color.white);
        GameplayOverlay.Label(GameplayOverlay.AnchoredRect(phaseSeal.rectTransform, "Label", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), 0, 0, 32, 32),
            font, 17, CaptionColor, TextAlignmentOptions.Center, "潮");
        bossValue = GameplayOverlay.Label(GameplayOverlay.AnchoredRect(panel, "BossName", Vector2.up, Vector2.up, Vector2.up, 324, -8, 130, 42),
            font, 32, CaptionColor, TextAlignmentOptions.Left, "墨  魇");
        GameplayOverlay.Label(GameplayOverlay.AnchoredRect(panel, "BossSubtitle", Vector2.up, Vector2.up, Vector2.up, 428, -15, 160, 28),
            font, 18, new Color(.84f, .91f, .91f, .95f), TextAlignmentOptions.Left, "· 山雨聚墨");
        bossHpText = GameplayOverlay.Label(GameplayOverlay.AnchoredRect(panel, "HpValue", Vector2.one, Vector2.one, Vector2.one, -225, -18, 130, 26),
            font, 16, new Color(.97f, .91f, .76f, .95f), TextAlignmentOptions.Right, "300 / 300");

        // 一二阶段统一采用二阶段幽青墨潮鎏金镶边血槽 + 枯金残影 + 50% 金缮裂隙徽记
        var barFrame = GameplayOverlay.AnchoredRect(panel, "BossHealth", Vector2.up, Vector2.up, Vector2.up, 278, -56, 376, 14);
        GameplayOverlay.Fill(barFrame, new Color(.78f, .64f, .34f, .92f)).raycastTarget = false;
        var barTrack = GameplayOverlay.AnchoredRect(barFrame, "Track", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), 0, 0, 372, 10);
        GameplayOverlay.Fill(barTrack, new Color(0.08f, 0.11f, 0.12f, 0.94f)).raycastTarget = false;
        bossTrail = FillStrip(barTrack, "BossTrail", 372, 10, new Color(.88f, .69f, .30f, .95f), 0f);
        bossFill = FillStrip(barTrack, "BossFill", 372, 10, Phase2Color, 0f);
        GameplayOverlay.OrnateImage(barTrack, "KintsugiCrack", new Vector2(.5f, .5f), new Vector2(.5f, .5f), 0, 0, 34, 34, "GoldKintsugiCrack", Color.white);

        // 悬浮于淡墨云带中的时机提示（无框、无闪电）
        windowHintBg = GameplayOverlay.OrnateImage(panel, "WindowHintBand", new Vector2(.5f, 1f), new Vector2(.5f, 1f), 0, -104, 480, 34, "InkBrushSweep", new Color(0.04f, 0.05f, 0.07f, 0.42f));
        instruction = GameplayOverlay.Label(GameplayOverlay.AnchoredRect(windowHintBg.rectTransform, "WindowHint", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), 0, 0, 440, 28),
            font, 18, CaptionColor, TextAlignmentOptions.Center, "");
    }

    private void BuildPlayerBar()
    {
        var player = GameplayOverlay.AnchoredRect(overlay, "PlayerHealth", Vector2.zero, Vector2.zero, Vector2.zero, 28, 22, 356, 88);
        playerBox = player.gameObject;
        // 居中紧凑浓墨晕染 + 飞白横扫 + 飞白青玉墨环（魂）
        GameplayOverlay.OrnateImage(player, "OrbSplat", new Vector2(0f, .5f), new Vector2(.5f, .5f), 46, 0, 108, 102, "InkSplatCompact", new Color(0.02f, 0.03f, 0.04f, 0.94f));
        GameplayOverlay.OrnateImage(player, "Sweep", new Vector2(1f, .5f), new Vector2(1f, .5f), 0, -2, 298, 66, "InkBrushSweep", new Color(0.03f, 0.05f, 0.06f, 0.92f));
        playerOrbRing = GameplayOverlay.OrnateImage(player, "InkOrb", new Vector2(0f, .5f), new Vector2(.5f, .5f), 46, 0, 60, 60, "InkCircleRing", PlayerJadeColor).rectTransform;
        GameplayOverlay.Label(GameplayOverlay.AnchoredRect(player, "OrbChar", new Vector2(0f, .5f), new Vector2(0f, .5f), new Vector2(.5f, .5f), 46, 0, 34, 34),
            font, 22, new Color(.94f, 1f, .98f), TextAlignmentOptions.Center, "魂");

        GameplayOverlay.Label(GameplayOverlay.Rect(player, "Title", 90, 17, 120, 26), font, 19, new Color(.97f, .94f, .86f), TextAlignmentOptions.Left, "执笔人");
        playerValue = GameplayOverlay.Label(GameplayOverlay.Rect(player, "Health", 204, 19, 108, 24), font, 15, new Color(.80f, .90f, .88f), TextAlignmentOptions.Right, "");
        var track = GameplayOverlay.Rect(player, "PlayerBar", 90, 48, 222, 9);
        GameplayOverlay.Fill(track, new Color(.06f, .08f, .09f, .88f)).raycastTarget = false;
        playerTrail = FillStrip(track, "Trail", 222, 9, new Color(.92f, .74f, .36f, .88f), 0f);
        playerFill = FillStrip(track, "Fill", 222, 9, PlayerJadeColor, 0f);
    }

    private void BuildCinematicChrome()
    {
        var top = GameplayOverlay.AnchoredRect(overlay, "CinematicTop", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(.5f, 1f), 0, 0, 0, 62);
        cinematicTop = top.gameObject;
        GameplayOverlay.Fill(top, new Color(.03f, .03f, .03f, .88f)).raycastTarget = false;
        GameplayOverlay.Fill(GameplayOverlay.AnchoredRect(top, "GoldLine", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(.5f, 0f), 0, 0, 0, 2),
            new Color(0.84f, 0.68f, 0.39f, 0.5f)).raycastTarget = false;
        cinematicTitle = GameplayOverlay.Label(GameplayOverlay.AnchoredRect(top, "Title", new Vector2(0f, .5f), new Vector2(0f, .5f), new Vector2(0f, .5f), 36, 0, 320, 34),
            font, 18, GameplayOverlay.Gold, TextAlignmentOptions.Left, "越王楼 · 墨雨初生");

        var bottom = GameplayOverlay.AnchoredRect(overlay, "CinematicBottom", new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(.5f, 0f), 0, 18, 980, 94);
        cinematicBottom = bottom.gameObject;
        var bottomBg = bottom.gameObject.AddComponent<Image>();
        GameplayOverlay.ApplyDeckledFrame(bottomBg, GameplayOverlay.Theme.paper);
        bottomBg.color = new Color(1f, 1f, 1f, .90f);
        bottomBg.raycastTarget = false;

        caption = GameplayOverlay.Label(GameplayOverlay.AnchoredRect(bottom, "CinematicCaption", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), 0, 0, 900, 82),
            font, 27, Color.black, TextAlignmentOptions.Center, "");
        skip = Button(overlay, "Skip", 0, 0, 188, "跳过演出 ›", boss.SkipCinematic, true);
        var skipRect = skip.GetComponent<RectTransform>();
        skipRect.anchorMin = skipRect.anchorMax = Vector2.one;
        skipRect.pivot = Vector2.one;
        skipRect.anchoredPosition = new Vector2(-30, -10);
    }

    private void BuildResultPanel()
    {
        var paper = GameplayOverlay.Rect(overlay, "Result", 480, 262, 640, 376);
        paper.anchorMin = paper.anchorMax = new Vector2(.5f, .5f);
        paper.anchoredPosition = new Vector2(-320, 188);
        result = paper.gameObject;
        var bg = paper.gameObject.AddComponent<Image>();
        GameplayOverlay.ApplyDeckledFrame(bg, GameplayOverlay.Theme.paper);
        GameplayOverlay.AddSlimRollers(paper, 18f);

        resultSeal = GameplayOverlay.OrnateImage(paper, "ResultSeal", new Vector2(.5f, 1f), new Vector2(.5f, 1f), 0, -28, 54, 54, "SealBadge", Color.white);
        resultSealText = GameplayOverlay.Label(GameplayOverlay.AnchoredRect(resultSeal.rectTransform, "Char", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), 0, 0, 50, 50),
            font, 18, CaptionColor, TextAlignmentOptions.Center, "晴光");

        resultTitle = GameplayOverlay.Label(GameplayOverlay.Rect(paper, "Title", 40, 92, 560, 52), font, 32, GameplayOverlay.Ink, TextAlignmentOptions.Center, "");
        resultText = GameplayOverlay.Label(GameplayOverlay.Rect(paper, "Text", 50, 150, 540, 72), font, 20, GameplayOverlay.Ink, TextAlignmentOptions.Center, "");
        primary = Button(paper, "Primary", ResultLeftX, ResultPrimaryRowY, ResultButtonWidth, "", boss.ConfirmResult, false, true);
        secondary = Button(paper, "Leave", ResultRightX, ResultPrimaryRowY, ResultButtonWidth, "返回广场", boss.LeaveBattle, false, true);
        Button(paper, "Menu", ResultCenteredX, ResultMenuRowY, ResultButtonWidth, "返回主菜单", boss.ReturnToMenu, false, true);
    }

    private static Image FillStrip(Transform parent, string name, float width, float height, Color color, float leftOffset = 5f, Sprite sprite = null)
    {
        var rect = GameplayOverlay.AnchoredRect(parent, name, new Vector2(0f, .5f), new Vector2(0f, .5f), new Vector2(0f, .5f), leftOffset, 0, width, height);
        var fill = GameplayOverlay.Fill(rect, color, sprite);
        if (sprite != null) fill.type = Image.Type.Simple;
        fill.raycastTarget = false;
        return fill;
    }

    private Button Button(Transform parent, string name, float x, float y, float width, string text, UnityEngine.Events.UnityAction click, bool ornatePlaque = false, bool brushSweep = false)
    {
        var rect = GameplayOverlay.Rect(parent, name, x, y, width, 46);
        var sprite = brushSweep ? (GameplayOverlay.Ornate("InkBrushSweep") ?? GameplayOverlay.Theme.inkStroke)
            : ornatePlaque ? (GameplayOverlay.Ornate("NameplatePlaque") ?? GameplayOverlay.Theme.inkStroke)
            : GameplayOverlay.Theme.inkStroke;
        var tint = brushSweep ? GameplayOverlay.InkDark : ornatePlaque ? Color.white : GameplayOverlay.Ink;
        GameplayOverlay.Fill(rect, tint, sprite);
        if (brushSweep)
        {
            var topLine = GameplayOverlay.AnchoredRect(rect, "TopGold", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(.5f, 1f), 0, -5f, -44f, 1f);
            GameplayOverlay.Fill(topLine, new Color(0.84f, 0.68f, 0.38f, 0.65f)).raycastTarget = false;
        }
        var button = rect.gameObject.AddComponent<Button>();
        button.onClick.AddListener(click);
        GameplayOverlay.Label(GameplayOverlay.Rect(rect, "Label", 0, 0, width, 46), font, ornatePlaque ? 18 : 21,
            ornatePlaque || brushSweep ? GameplayOverlay.GoldBright : CaptionColor, TextAlignmentOptions.Center, text);
        return button;
    }

    private RawImage CreateRainLayer(string name, Texture texture, Rect uvRect, Color color)
    {
        var rect = GameplayOverlay.Rect(overlay, name, 0, 0, 1600, 900);
        GameplayOverlay.Stretch(rect);
        var raw = rect.gameObject.AddComponent<RawImage>();
        raw.texture = texture;
        raw.uvRect = uvRect;
        raw.color = texture != null ? color : Color.clear;
        raw.raycastTarget = false;
        raw.enabled = false;
        return raw;
    }

    public void ShowDamage() => flashTime = .35f;

    public void ClearDamage()
    {
        flashTime = 0;
        if (flash != null) flash.color = Color.clear;
    }

    private void Update()
    {
        bool visible = GameplayOverlay.IsMainSceneVisible && boss.IsEncounterRunning && !(GameFlowManager.Instance?.IsPaused ?? false);
        overlay.gameObject.SetActive(visible);
        if (stormVolume != null)
        {
            float targetFilter = visible && !BrushGameManager.IsDrawing ? 1f - boss.EnvironmentRestoration : 0f;
            stormVolume.weight = Mathf.MoveTowards(stormVolume.weight, targetFilter, Time.unscaledDeltaTime * 3.5f);
        }
        bool victoryRain = boss.IsCinematic && boss.Health == 0 && boss.EnvironmentRestoration < 1f;
        bool raining = visible && (boss.IsFighting && boss.IsSecondPhase || victoryRain) && !BrushGameManager.IsDrawing && !boss.ResultReady;
        for (int i = 0; i < rainLayers.Length; i++)
        {
            var layer = rainLayers[i];
            if (layer == null) continue;
            bool active = raining && layer.texture != null;
            layer.enabled = active;
            if (!active) continue;
            var tint = layer.color;
            tint.a = (i == 0 ? .18f : .24f) * (victoryRain ? 1.7f * (1f - boss.EnvironmentRestoration) : 1f);
            layer.color = tint;
            var uv = layer.uvRect;
            uv.x = Mathf.Repeat(uv.x + Time.deltaTime * RainSpeeds[i].x, 1f);
            uv.y = Mathf.Repeat(uv.y + Time.deltaTime * RainSpeeds[i].y, 1f);
            layer.uvRect = uv;
        }
        if (!visible) { ClearDamage(); return; }
        bool fight = boss.IsFighting;
        bool showFightBars = fight && !BrushGameManager.IsDrawing;
        bars.SetActive(showFightBars);
        playerBox.SetActive(showFightBars);

        if (fight)
        {
            float bossRatio = boss.Health / (float)boss.MaximumHealth;
            bossTrailRatio = bossRatio > bossTrailRatio ? bossRatio : Mathf.MoveTowards(bossTrailRatio, bossRatio, Time.deltaTime * .45f);
            bossFill.rectTransform.localScale = new Vector3(bossRatio, 1, 1);
            bossTrail.rectTransform.localScale = new Vector3(bossTrailRatio, 1, 1);
            bossHpText.text = $"{boss.Health} / {boss.MaximumHealth}";

            float playerRatio = boss.Player.Current / (float)boss.Player.Maximum;
            playerTrailRatio = playerRatio > playerTrailRatio ? playerRatio : Mathf.MoveTowards(playerTrailRatio, playerRatio, Time.deltaTime * .55f);
            playerFill.rectTransform.localScale = new Vector3(playerRatio, 1, 1);
            playerTrail.rectTransform.localScale = new Vector3(playerTrailRatio, 1, 1);
            playerValue.text = $"{boss.Player.Current} / {boss.Player.Maximum}";
            playerOrbRing.Rotate(0f, 0f, -Time.deltaTime * 10f);

            string hint = boss.WindowHint;
            instruction.text = hint;
            if (hint.StartsWith("金隙已现"))
            {
                windowHintBg.color = new Color(0.08f, 0.07f, 0.05f, 0.78f);
                instruction.color = GameplayOverlay.GoldBright;
            }
            else if (hint.StartsWith("蓄势可打断"))
            {
                windowHintBg.color = new Color(0.14f, 0.04f, 0.04f, 0.78f);
                instruction.color = new Color(1f, .88f, .82f);
            }
            else
            {
                windowHintBg.color = new Color(0.05f, 0.06f, 0.08f, 0.68f);
                instruction.color = CaptionColor;
            }
        }

        bool cinematic = boss.IsCinematic;
        cinematicTop.SetActive(cinematic);
        cinematicBottom.SetActive(cinematic);
        if (cinematic) cinematicTitle.text = boss.Health == 0 ? "越王楼 · 墨雨散去" : "越王楼 · 墨雨初生";
        caption.text = boss.Caption;
        skip.gameObject.SetActive(cinematic);

        result.SetActive(boss.ResultReady);
        if (boss.ResultReady)
        {
            bool won = boss.Health == 0;
            resultSeal.color = won ? Color.white : new Color(.45f, .4f, .36f, 1f);
            resultSealText.text = won ? "晴光" : "未散";
            resultTitle.text = won ? "墨魇已散" : "未能击退墨魇";
            resultText.text = won ? "清雨墨痕已收入行囊。\n可以返回广场继续游览。" : "重试将恢复双方气血。";
            primary.image.color = GameplayOverlay.Cinnabar;
            primary.GetComponentInChildren<TMP_Text>().text = won ? "继续游览" : "重新挑战";
            primary.GetComponentInChildren<TMP_Text>().color = CaptionColor;
            ((RectTransform)primary.transform).anchoredPosition = new Vector2(won ? ResultCenteredX : ResultLeftX, -ResultPrimaryRowY);
            secondary.gameObject.SetActive(!won);
        }
        flashTime = Mathf.Max(0, flashTime - Time.deltaTime);
        flash.color = new Color(.55f, .03f, .02f, flashTime / .35f * .28f);
        float restoration = boss.EnvironmentRestoration;
        if (cinematic && restoration > 0f && restoration < 1f)
            flash.color = new Color(1f, .94f, .76f, Mathf.Pow(Mathf.Sin(restoration * Mathf.PI), 8f));
    }

    private void OnDestroy()
    {
        if (overlay != null) Destroy(overlay.gameObject);
        if (stormVolume != null) Destroy(stormVolume.gameObject);
        if (stormProfile != null) Destroy(stormProfile);
        GameplayOverlay.ReleaseFont(font);
    }
}
