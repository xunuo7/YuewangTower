using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>战斗信息与演出按钮；数值和流程由 MoYanBossController 持有。</summary>
public sealed class MoYanBossHUD : MonoBehaviour
{
    [SerializeField] private Font bodyFont;
    private MoYanBossController boss;
    private RectTransform overlay;
    private GameObject bars, result;
    private Image bossFill, playerFill, flash;
    private TMP_Text bossValue, playerValue, instruction, caption, resultTitle, resultText;
    private Button skip, primary, secondary;
    private TMP_FontAsset font;
    private float flashTime;
    private static readonly Color CaptionColor = new Color(.96f, .93f, .85f);

    private void Start()
    {
        boss = GetComponent<MoYanBossController>();
        font = GameplayOverlay.CreateFont(bodyFont);
        overlay = GameplayOverlay.CreateCanvas("MoYanBattleHUD", 225);
        flash = GameplayOverlay.Fill(GameplayOverlay.Rect(overlay, "DamageFlash", 0, 0, 1600, 900), Color.clear);
        GameplayOverlay.Stretch(flash.rectTransform);
        flash.raycastTarget = false;
        var panel = GameplayOverlay.Rect(overlay, "HealthBars", 400, 34, 800, 125);
        panel.anchorMin = panel.anchorMax = new Vector2(.5f, 0);
        panel.anchoredPosition = new Vector2(-400, 130);
        bars = panel.gameObject;
        var backing = GameplayOverlay.Fill(panel, new Color(.12f, .11f, .10f, .78f), GameplayOverlay.Theme.inkStroke);
        backing.raycastTarget = false;
        bossValue = GameplayOverlay.Label(GameplayOverlay.Rect(panel, "BossName", 20, 4, 760, 32), font, 24, CaptionColor, TextAlignmentOptions.Center, "墨魇");
        bossFill = Bar(panel, "BossHealth", 20, 44, 760, new Color(.57f, .2f, .16f));
        instruction = GameplayOverlay.Label(GameplayOverlay.Rect(panel, "WindowHint", 20, 67, 760, 46), font, 19, Color.white, TextAlignmentOptions.Center, "");
        var player = GameplayOverlay.Rect(overlay, "PlayerHealth", 42, 800, 310, 67);
        player.anchorMin = player.anchorMax = Vector2.zero;
        player.anchoredPosition = new Vector2(42, 110);
        GameplayOverlay.Fill(player, new Color(.12f, .11f, .10f, .78f), GameplayOverlay.Theme.inkStroke).raycastTarget = false;
        playerValue = GameplayOverlay.Label(GameplayOverlay.Rect(player, "Health", 0, 0, 310, 32), font, 20, CaptionColor, TextAlignmentOptions.Left, "");
        playerFill = Bar(player, "PlayerBar", 0, 39, 310, new Color(.32f, .58f, .52f));
        caption = GameplayOverlay.Label(GameplayOverlay.Rect(overlay, "CinematicCaption", 350, 700, 900, 80), font, 29, CaptionColor, TextAlignmentOptions.Center, "");
        caption.rectTransform.anchorMin = caption.rectTransform.anchorMax = new Vector2(.5f, 0);
        caption.rectTransform.anchoredPosition = new Vector2(-450, 155);
        skip = Button(overlay, "Skip", 1320, 800, 220, "跳过演出", boss.SkipCinematic);
        skip.GetComponent<RectTransform>().anchorMin = skip.GetComponent<RectTransform>().anchorMax = Vector2.one;
        skip.GetComponent<RectTransform>().anchoredPosition = new Vector2(-245, -805);
        var paper = GameplayOverlay.Rect(overlay, "Result", 490, 285, 620, 325);
        paper.anchorMin = paper.anchorMax = new Vector2(.5f, .5f);
        paper.anchoredPosition = new Vector2(-310, 165);
        result = paper.gameObject;
        GameplayOverlay.Fill(paper, Color.white, GameplayOverlay.Theme.paper);
        resultTitle = GameplayOverlay.Label(GameplayOverlay.Rect(paper, "Title", 30, 25, 560, 55), font, 30, GameplayOverlay.Ink, TextAlignmentOptions.Center, "");
        resultText = GameplayOverlay.Label(GameplayOverlay.Rect(paper, "Text", 40, 92, 540, 72), font, 21, GameplayOverlay.Ink, TextAlignmentOptions.Center, "");
        primary = Button(paper, "Primary", 45, 195, 250, "", boss.ConfirmResult);
        primary.image.color = GameplayOverlay.Cinnabar;
        secondary = Button(paper, "Leave", 325, 195, 250, "返回广场", boss.LeaveBattle);
        Button(paper, "Menu", 185, 258, 250, "返回主菜单", boss.ReturnToMenu);
        overlay.gameObject.SetActive(false);
    }

    private Image Bar(Transform parent, string name, float x, float y, float width, Color color)
    {
        var track = GameplayOverlay.Rect(parent, name, x, y, width, 14);
        GameplayOverlay.Fill(track, new Color(.08f, .07f, .06f, .8f), GameplayOverlay.Theme.inkStroke).raycastTarget = false;
        var fill = GameplayOverlay.Fill(GameplayOverlay.Rect(track, "Fill", 2, 2, width - 4, 10), color);
        fill.raycastTarget = false;
        return fill;
    }

    private Button Button(Transform parent, string name, float x, float y, float width, string text, UnityEngine.Events.UnityAction click)
    {
        var rect = GameplayOverlay.Rect(parent, name, x, y, width, 45);
        GameplayOverlay.Fill(rect, GameplayOverlay.Ink, GameplayOverlay.Theme.inkStroke);
        var button = rect.gameObject.AddComponent<Button>();
        button.onClick.AddListener(click);
        GameplayOverlay.Label(GameplayOverlay.Rect(rect, "Label", 0, 0, width, 45), font, 21, CaptionColor, TextAlignmentOptions.Center, text);
        return button;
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
        if (!visible) { ClearDamage(); return; }
        bool fight = boss.IsFighting;
        bars.SetActive(fight && !BrushGameManager.IsDrawing);
        playerFill.transform.parent.parent.gameObject.SetActive(fight && !BrushGameManager.IsDrawing);
        if (fight)
        {
            bossValue.text = $"墨魇  ·  {(boss.IsSecondPhase ? "墨潮" : "伏墨")}   {boss.Health} / {boss.MaximumHealth}";
            bossFill.rectTransform.localScale = new Vector3(boss.Health / (float)boss.MaximumHealth, 1, 1);
            playerValue.text = $"气血  {boss.Player.Current} / {boss.Player.Maximum}";
            playerFill.rectTransform.localScale = new Vector3(boss.Player.Current / (float)boss.Player.Maximum, 1, 1);
            instruction.text = boss.WindowHint;
        }
        caption.text = boss.Caption;
        skip.gameObject.SetActive(boss.IsCinematic);
        result.SetActive(boss.ResultReady);
        if (boss.ResultReady)
        {
            bool won = boss.Health == 0;
            resultTitle.text = won ? "墨魇已散" : "未能击退墨魇";
            resultText.text = won ? "清雨墨痕已收入行囊。\n可以返回广场继续游览。" : "重试将恢复双方气血。";
            primary.GetComponentInChildren<TMP_Text>().text = won ? "继续游览" : "重新挑战";
            secondary.gameObject.SetActive(!won);
        }
        flashTime = Mathf.Max(0, flashTime - Time.deltaTime);
        flash.color = new Color(.55f, .03f, .02f, flashTime / .35f * .24f);
    }

    private void OnDestroy()
    {
        if (overlay != null) Destroy(overlay.gameObject);
        GameplayOverlay.ReleaseFont(font);
    }
}
